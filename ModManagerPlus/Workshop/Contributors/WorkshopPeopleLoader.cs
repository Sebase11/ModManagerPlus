using SeaPower;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ModManagerPlus
{
    internal sealed partial class WorkshopInfoLoader
    {
        private readonly Dictionary<ulong, (float Time, List<WorkshopPerson> People)> _peopleCache =
            new Dictionary<ulong, (float, List<WorkshopPerson>)>();

        public WorkshopInfoRequest LoadContributors(ulong id, Action<List<WorkshopPerson>?, string> completed)
        {
            var token = new WorkshopInfoRequest();
            if (_peopleCache.TryGetValue(id, out var cached) && Time.realtimeSinceStartup - cached.Time < 300f)
                Deliver(token, completed, cached.People, string.Empty);
            else StartCoroutine(QueryContributors(id, token, completed));
            return token;
        }

        public WorkshopInfoRequest LoadAvatar(ulong id, Action<Texture2D?, string> completed, string fallbackUrl = "", ulong workshopId = 0)
        {
            var token = new WorkshopInfoRequest();
            StartCoroutine(QueryAvatar(id, token, completed, fallbackUrl, workshopId));
            return token;
        }

        private IEnumerator QueryContributors(ulong id, WorkshopInfoRequest token, Action<List<WorkshopPerson>?, string> completed)
        {
            string error = UiText.Text("ContributorLookupFailed");
            // Prefer Steam's HTTP transport. Unity's web stack can fail independently
            // of the native Steam API used for Workshop metadata and owner avatars.
            for (int transport = 0; transport < 2 && !token.Cancelled; transport++)
            {
                string? html = null;
                Action<string?, string> receive = (page, message) => { html = page; error = message; };
                if (transport == 0) yield return DownloadWorkshopPageWithSteam(id, token, receive);
                else yield return DownloadWorkshopPageWithUnity(id, token, receive);
                if (token.Cancelled) yield break;
                if (html != null && WorkshopContributors.TryParse(html, out var people, out error))
                {
                    if (_peopleCache.Count >= 32) _peopleCache.Clear();
                    _peopleCache[id] = (Time.realtimeSinceStartup, people);
                    Debug.Log("[ModManagerPlus] Loaded " + people.Count + " Workshop creators for " + id +
                        " via " + (transport == 0 ? "Steam HTTP" : "Unity HTTP") + ".");
                    Deliver(token, completed, people, string.Empty);
                    yield break;
                }
                Debug.LogWarning("[ModManagerPlus] Contributors for " + id + " via " +
                    (transport == 0 ? "Steam HTTP" : "Unity HTTP") + " failed: " + error);
            }
            Deliver(token, completed, null, UiText.Format("ContributorLookupFailedReopenToRetryOrUseOpen", error));
        }

        private IEnumerator QueryAvatar(ulong id, WorkshopInfoRequest token, Action<Texture2D?, string> completed, string fallbackUrl, ulong workshopId)
        {
            string cacheKey = "avatar:" + id;
            byte[]? cached = _mediaCache.Get(cacheKey);
            if (cached != null)
            {
                Texture2D? cachedTexture = DecodeImage(cached, 128 * 128, out _, out _);
                if (cachedTexture != null)
                {
                    if (!Deliver(token, completed, cachedTexture, string.Empty)) Destroy(cachedTexture);
                    yield break;
                }
                _mediaCache.Remove(cacheKey);
            }
            var person = new CSteamID(id);
            string error = string.Empty;
            int handle = -1;
            if (id != 0 && SteamManager.Initialized)
            {
                bool known = false;
                Callback<PersonaStateChange_t>? changed = null;
                try
                {
                    changed = Callback<PersonaStateChange_t>.Create(update =>
                    {
                        if (update.m_ulSteamID == id) known = true;
                    });
                    known = !SteamFriends.RequestUserInformation(person, false);
                }
                catch (Exception ex) { error = ex.Message; }
                try
                {
                    float deadline = Time.realtimeSinceStartup + 4f;
                    while (string.IsNullOrEmpty(error) && !token.Cancelled && Time.realtimeSinceStartup < deadline)
                    {
                        // Unlike the medium getter, this actively requests a missing avatar (-1).
                        try { handle = SteamFriends.GetLargeFriendAvatar(person); }
                        catch (Exception ex) { error = ex.Message; break; }
                        if (handle > 0 || (handle == 0 && known)) break;
                        yield return null;
                    }
                }
                finally { changed?.Dispose(); }
            }
            if (token.Cancelled) yield break;
            Texture2D? texture = null;
            try
            {
                if (handle > 0 && SteamUtils.GetImageSize(handle, out uint width, out uint height) &&
                    width > 0 && height > 0 && width <= 256 && height <= 256)
                {
                    byte[] rgba = new byte[checked((int)(width * height * 4))];
                    if (SteamUtils.GetImageRGBA(handle, rgba, rgba.Length))
                    {
                        // Steam rows are top-to-bottom; Unity's raw texture rows are bottom-to-top.
                        int stride = (int)width * 4;
                        byte[] flipped = WorkshopAvatarPixels.FlipRows(rgba, stride);
                        texture = new Texture2D((int)width, (int)height, TextureFormat.RGBA32, false);
                        texture.LoadRawTextureData(flipped); texture.Apply(false, false);
                        _mediaCache.Put(cacheKey, texture.EncodeToPNG());
                        UiImageTexture.PremultiplyAlpha(texture);
                        texture.Apply(false, true);
                    }
                }
            }
            catch (Exception ex)
            {
                if (texture != null) Destroy(texture); texture = null; error = ex.Message;
            }
            if (texture != null)
            {
                if (!Deliver(token, completed, texture, string.Empty)) Destroy(texture);
                yield break;
            }
            if (string.IsNullOrEmpty(fallbackUrl) && workshopId != 0)
            {
                List<WorkshopPerson>? people = null;
                if (_peopleCache.TryGetValue(workshopId, out var entry) && Time.realtimeSinceStartup - entry.Time < 300f)
                    people = entry.People;
                else yield return QueryContributors(workshopId, token, (result, message) => { people = result; error = message; });
                if (token.Cancelled) yield break;
                if (people != null)
                    foreach (var contributor in people)
                        if (contributor.SteamId == id) { fallbackUrl = contributor.AvatarUrl; break; }
            }
            if (!string.IsNullOrEmpty(fallbackUrl))
            {
                string avatarUrl = fallbackUrl;
                yield return DownloadImage(avatarUrl, token, (image, message) =>
                {
                    if (image != null && WorkshopLinks.TryImageUrl(avatarUrl, out string normalized))
                    {
                        byte[]? encoded = _mediaCache.Get("image:" + (128 * 128) + ":" + normalized);
                        if (encoded != null) _mediaCache.Put(cacheKey, encoded);
                    }
                    if (!Deliver(token, completed, image, message) && image != null) Destroy(image);
                }, 128 * 128);
                yield break;
            }
            Deliver(token, completed, null, UiText.Format("AvatarUnavailable", error));
        }
    }
}
