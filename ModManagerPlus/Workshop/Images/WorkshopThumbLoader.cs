using SeaPower;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Task = System.Threading.Tasks.Task;
using Path = System.IO.Path;

namespace ModManagerPlus
{
    /// <summary>
    /// Lazily loads workshop thumbnails and metadata. Requests for the same item are
    /// coalesced, only a small number run concurrently, and every external wait has
    /// a timeout so a failed Steam callback cannot leave a mod permanently loading.
    /// </summary>
    public sealed class WorkshopThumbLoader : MonoBehaviour
    {
        private const int MaxConcurrentDetailRequests = 4;
        private static WorkshopThumbLoader? _instance;
        public static WorkshopThumbLoader Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("WorkshopThumbLoader");
                    _instance = go.AddComponent<WorkshopThumbLoader>();
                    DontDestroyOnLoad(go);
                }

                return _instance;
            }
        }

        internal static void Shutdown()
        {
            if (_instance != null) Destroy(_instance.gameObject);
            _instance = null;
        }

        private static string ThumbnailCacheFolder => Path.Combine(
            ModLocationResolver.PluginFolder,
            "ui",
            "workshop_thumbnails");

        // The persistent coroutine runner owns no menu, UI callback or texture.
        // Cards, presets and the details pane borrow from one menu's session.
        internal sealed class Session : IDisposable
        {
            private sealed class Request
            {
                public readonly ulong Id;
                public readonly List<Action<Texture2D?>> Images = new List<Action<Texture2D?>>();
                public readonly List<Action<List<string>>> Tags = new List<Action<List<string>>>();
                public Request(ulong id) { Id = id; }
            }

            private readonly Dictionary<ulong, (Texture2D Image, List<string> Tags)> _loaded =
                new Dictionary<ulong, (Texture2D, List<string>)>();
            private readonly Dictionary<ulong, Request> _pending = new Dictionary<ulong, Request>();
            private readonly Queue<Request> _queue = new Queue<Request>();
            private readonly WorkshopInfoRequest _lifetime = new WorkshopInfoRequest();
            private readonly long _pixels;
            private int _running;

            public Session(int installed) { _pixels = ThumbnailStorage.PixelLimit(installed); }

            public bool TryGetCachedTexture(ulong id, out Texture2D? texture)
            {
                texture = _loaded.TryGetValue(id, out var item) ? item.Image : null;
                return texture != null;
            }

            public void LoadThumbnail(ulong id, Action<Texture2D?> callback) => LoadDetails(id, callback, null);

            public void LoadDetails(ulong id, Action<Texture2D?> image, Action<List<string>>? tags)
            {
                if (_lifetime.Cancelled) return;
                if (_loaded.TryGetValue(id, out var hit))
                {
                    InvokeSafely(image, hit.Image);
                    InvokeSafely(tags, new List<string>(hit.Tags));
                    return;
                }
                if (!_pending.TryGetValue(id, out var request))
                {
                    _pending.Add(id, request = new Request(id));
                    _queue.Enqueue(request);
                }
                request.Images.Add(image);
                if (tags != null) request.Tags.Add(tags);
                Pump();
            }

            private void Pump()
            {
                while (!_lifetime.Cancelled && _running < MaxConcurrentDetailRequests && _queue.Count != 0)
                {
                    _running++;
                    Instance.StartCoroutine(Process(_queue.Dequeue()));
                }
            }

            private IEnumerator Process(Request request)
            {
                ulong id = request.Id;
                var tags = new List<string>();
                string? preview = null;
                uint updated = 0;
                Texture2D? texture = null;
                try
                {
                    // A transient Steam failure shouldn't poison future loads.
                    for (int attempt = 0; attempt < 2 && SteamManager.Initialized; attempt++)
                    {
                        var query = new SteamDetailsQuery();
                        yield return query.RunItem(id, null, (handle, details) =>
                        {
                            updated = details.m_rtimeUpdated;
                            foreach (string part in (details.m_rgchTags ?? string.Empty).Split(','))
                                if (!string.IsNullOrWhiteSpace(part)) tags.Add(part.Trim());
                            if (SteamUGC.GetQueryUGCPreviewURL(handle, 0, out var url, 4096)) preview = url;
                        }, _lifetime);
                        if (_lifetime.Cancelled) yield break;
                        if (query.Succeeded) break;
                        if (attempt == 0) yield return new WaitForSecondsRealtime(1f);
                        if (_lifetime.Cancelled) yield break;
                    }

                    string path = Path.Combine(ThumbnailCacheFolder, id + ".png");
                    var disk = Task.Run(() => ThumbnailStorage.Read(path, updated, DateTime.UtcNow));
                    while (!disk.IsCompleted) yield return null;
                    if (disk.IsFaulted) Debug.LogWarning("[ModManagerPlus] Reading thumbnail: " + disk.Exception?.GetBaseException().Message);
                    if (_lifetime.Cancelled) yield break;

                    byte[]? bytes = disk.IsFaulted ? null : disk.Result.Data;
                    if (bytes != null && disk.Result.Fresh)
                        texture = WorkshopInfoLoader.DecodeImage(bytes, _pixels, out _, out _);
                    if (texture == null && !string.IsNullOrWhiteSpace(preview))
                    {
                        byte[]? encoded = null;
                        yield return WorkshopInfoLoader.Instance.DownloadImage(preview!, _lifetime,
                            (image, _) => texture = image, _pixels, data => encoded = data);
                        if (encoded != null && !_lifetime.Cancelled)
                            Instance.StartCoroutine(WriteThumbnail(path, encoded));
                    }
                    // A stale local preview is still useful if Steam is offline.
                    if (!_lifetime.Cancelled && texture == null && bytes != null && !disk.Result.Fresh)
                        texture = WorkshopInfoLoader.DecodeImage(bytes, _pixels, out _, out _);
                }
                finally
                {
                    _pending.Remove(id);
                    _running--;
                    if (_lifetime.Cancelled)
                    {
                        if (texture != null) Destroy(texture);
                    }
                    else
                    {
                        if (texture != null) _loaded.Add(id, (texture, tags));
                        foreach (var callback in request.Images)
                            if (!_lifetime.Cancelled) InvokeSafely(callback, texture);
                        foreach (var callback in request.Tags)
                            if (!_lifetime.Cancelled) InvokeSafely(callback, new List<string>(tags));
                        Pump();
                    }
                }
            }

            private static IEnumerator WriteThumbnail(string path, byte[] bytes)
            {
                var write = Task.Run(() => ThumbnailStorage.Write(path, bytes));
                while (!write.IsCompleted) yield return null;
                if (write.IsFaulted)
                    Debug.LogWarning("[ModManagerPlus] Caching thumbnail: " + write.Exception?.GetBaseException().Message);
            }

            public void Dispose()
            {
                _lifetime.Cancel();
                foreach (var request in _pending.Values)
                {
                    request.Images.Clear();
                    request.Tags.Clear();
                }
                _pending.Clear();
                _queue.Clear();
                foreach (var item in _loaded.Values) Destroy(item.Image);
                _loaded.Clear();
            }
        }

        private static void InvokeSafely<T>(Action<T>? callback, T value)
        {
            if (callback == null)
                return;

            try
            {
                callback(value);
            }
            catch (Exception ex)
            {
                Debug.LogError("[ModManagerPlus] Workshop callback failed: " + ex);
            }
        }
    }
}
