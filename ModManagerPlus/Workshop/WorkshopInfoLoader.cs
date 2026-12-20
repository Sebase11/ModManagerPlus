using SeaPower;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace ModManagerPlus
{
    /// <summary>On-demand, cancellable metadata and media requests, separate from card loading.</summary>
    internal sealed partial class WorkshopInfoLoader : MonoBehaviour
    {
        private static WorkshopInfoLoader? _instance;
        private readonly Dictionary<ulong, (float Time, WorkshopInfo Info)> _cache =
            new Dictionary<ulong, (float, WorkshopInfo)>();

        public static WorkshopInfoLoader Instance
        {
            get
            {
                if (_instance == null)
                {
                    var host = new GameObject("WorkshopInfoLoader");
                    _instance = host.AddComponent<WorkshopInfoLoader>();
                    DontDestroyOnLoad(host);
                }
                return _instance;
            }
        }

        internal static void Shutdown()
        {
            if (_instance != null) Destroy(_instance.gameObject);
            _instance = null;
        }

        public WorkshopInfoRequest Load(ulong id, Action<WorkshopInfo?, string> completed)
        {
            var request = new WorkshopInfoRequest();
            if (_cache.TryGetValue(id, out var cached) && Time.realtimeSinceStartup - cached.Time < 300f)
                Deliver(request, completed, cached.Info, string.Empty);
            else
                StartCoroutine(Query(id, request, completed));
            return request;
        }

        public WorkshopInfoRequest LoadImage(string url, Action<Texture2D?, string> completed, long maxPixels = 8 * 1024 * 1024)
        {
            var request = new WorkshopInfoRequest();
            StartCoroutine(DownloadImage(url, request, completed, maxPixels));
            return request;
        }

        private IEnumerator Query(ulong id, WorkshopInfoRequest request, Action<WorkshopInfo?, string> completed)
        {
            if (id == 0 || !SteamManager.Initialized)
            {
                Deliver(request, completed, null, UiText.Text("SteamIsOfflineOrNotInitializedShowingLocalInformation"));
                yield break;
            }

            var query = new SteamDetailsQuery();
            WorkshopInfo? info = null;
            bool childrenRequested = false;
            yield return query.RunItem(id, handle =>
            {
                SteamUGC.SetReturnLongDescription(handle, true);
                SteamUGC.SetReturnAdditionalPreviews(handle, true);
                childrenRequested = SteamUGC.SetReturnChildren(handle, true);
                SteamUGC.SetAllowCachedResponse(handle, 60u);
            }, (handle, details) => info = ReadInfo(handle, details), request);
            string error = query.Error;
            if (info == null && error.Length == 0) error = UiText.Text("SteamDidNotReturnWorkshopInformation");
            if (request.Cancelled) yield break;
            if (info != null && !childrenRequested) info.DependenciesAvailable = false;
            if (info != null && info.OwnerId != 0)
            {
                // Steam may not have the owner's persona cached yet. Wait without blocking the UI.
                bool namePending = false;
                var owner = new CSteamID(info.OwnerId);
                try { namePending = SteamFriends.RequestUserInformation(owner, true); }
                catch (Exception ex) { Debug.LogWarning("[ModManagerPlus] Author lookup: " + ex.Message); }
                float deadline = Time.realtimeSinceStartup + 8f;
                do
                {
                    try { info.Author = SteamFriends.GetFriendPersonaName(owner); }
                    catch { break; }
                    if (!namePending || IsKnownName(info.Author)) break;
                    yield return null;
                } while (!request.Cancelled && Time.realtimeSinceStartup < deadline);
                if (!IsKnownName(info.Author)) info.Author = UiText.Format("SteamUser", info.OwnerId);
            }
            if (info != null && !request.Cancelled)
            {
                if (_cache.Count >= 32) _cache.Clear();
                _cache[id] = (Time.realtimeSinceStartup, info);
            }
            Deliver(request, completed, info, error);
        }

        private static bool IsKnownName(string name) =>
            !string.IsNullOrWhiteSpace(name) && name != "[unknown]";

        private static WorkshopInfo ReadInfo(UGCQueryHandle_t handle, SteamUGCDetails_t details)
        {
            var info = new WorkshopInfo
            {
                Title = details.m_rgchTitle,
                Description = details.m_rgchDescription,
                OwnerId = details.m_ulSteamIDOwner,
                VotesUp = details.m_unVotesUp,
                VotesDown = details.m_unVotesDown,
                Score = float.IsNaN(details.m_flScore) ? 0f : Math.Max(0f, Math.Min(1f, details.m_flScore))
            };
            info.TooManyDependencies = details.m_unNumChildren > WorkshopDependencyIds.Limit;
            if (!info.TooManyDependencies)
            {
                try
                {
                    info.Dependencies.AddRange(SteamDetailsQuery.ReadChildren(handle, details));
                    info.DependenciesAvailable = true;
                }
                catch (InvalidOperationException) { info.DependenciesAvailable = false; }
            }
            if (SteamUGC.GetQueryUGCStatistic(handle, 0, EItemStatistic.k_EItemStatistic_NumSubscriptions, out ulong subs))
                info.Subscribers = subs;
            if (SteamUGC.GetQueryUGCStatistic(handle, 0, EItemStatistic.k_EItemStatistic_NumUniqueWebsiteViews, out ulong views))
                info.Visitors = views;
            if (SteamUGC.GetQueryUGCPreviewURL(handle, 0, out string preview, 4096) &&
                WorkshopLinks.TryImageUrl(preview, out string image))
                info.Previews.Add(new WorkshopPreview(image, UiText.Text("Thumbnail"), isPrimary: true));
            uint count = Math.Min(100u, SteamUGC.GetQueryUGCNumAdditionalPreviews(handle, 0));
            for (uint i = 0; i < count; i++)
            {
                if (!SteamUGC.GetQueryUGCAdditionalPreview(handle, 0, i, out string url, 4096,
                    out string name, 1024, out EItemPreviewType type)) continue;
                if (type == EItemPreviewType.k_EItemPreviewType_Image && WorkshopLinks.TryImageUrl(url, out image))
                    info.Previews.Add(new WorkshopPreview(image, string.IsNullOrWhiteSpace(name) ? UiText.Format("Image", (i + 1)) : name));
                else if (type == EItemPreviewType.k_EItemPreviewType_YouTubeVideo &&
                    System.Text.RegularExpressions.Regex.IsMatch(url, "^[A-Za-z0-9_-]{11}$"))
                    info.Previews.Add(new WorkshopPreview("https://www.youtube.com/watch?v=" + url, UiText.Text("Video"), false));
                else if (type == EItemPreviewType.k_EItemPreviewType_Sketchfab &&
                    System.Text.RegularExpressions.Regex.IsMatch(url, "^[A-Za-z0-9_-]+$"))
                    info.Previews.Add(new WorkshopPreview("https://sketchfab.com/models/" + url, UiText.Text("3DPreview"), false));
            }
            return info;
        }

        private static bool Deliver<T>(WorkshopInfoRequest request, Action<T, string> callback, T result, string error)
        {
            if (request.Cancelled) return false;
            try { callback(result, error); return true; }
            catch (Exception ex) { Debug.LogError("[ModManagerPlus] Workshop info callback failed: " + ex); return false; }
        }
    }
}
