using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace ModManagerPlus
{
    internal sealed partial class WorkshopInfoLoader
    {
        private readonly WorkshopMediaCache _mediaCache = new WorkshopMediaCache(16 * 1024 * 1024);

        internal IEnumerator DownloadImage(string url, WorkshopInfoRequest token, Action<Texture2D?, string> completed,
            long maxPixels, Action<byte[]>? cacheThumbnail = null)
        {
            if (!WorkshopLinks.TryImageUrl(url, out string safeUrl))
            {
                Deliver(token, completed, null, UiText.Text("UnsupportedImageHost")); yield break;
            }
            string key = "image:" + maxPixels + ":" + safeUrl;
            // A thumbnail refresh must not pick up an expired copy via the gallery cache.
            byte[]? cached = cacheThumbnail == null ? _mediaCache.Get(key) : null;
            if (cached != null)
            {
                Texture2D? cachedTexture = DecodeImage(cached, maxPixels, out _, out _);
                if (cachedTexture != null)
                {
                    if (!Deliver(token, completed, cachedTexture, string.Empty)) Destroy(cachedTexture);
                    yield break;
                }
                _mediaCache.Remove(key);
            }
            string error = UiText.Text("ImageUnavailable");
            for (int attempt = 0; attempt < 3 && !token.Cancelled; attempt++)
            {
                string currentUrl = safeUrl;
                bool retry = false;
                float deadline = Time.realtimeSinceStartup + 25f;
                for (int hop = 0; hop < 4 && !token.Cancelled; hop++)
                {
                    UnityWebRequest? web = null;
                    UnityWebRequestAsyncOperation? operation = null;
                    try
                    {
                        try
                        {
                            web = UnityWebRequest.Get(currentUrl);
                            // Prefer formats Unity can decode; browsers may otherwise get WebP/AVIF.
                            web.SetRequestHeader("Accept", "image/png,image/jpeg;q=0.9,*/*;q=0.1");
                            web.timeout = 25;
                            // Follow redirects ourselves, validating each target before sending a request.
                            web.redirectLimit = 0;
                            operation = web.SendWebRequest();
                        }
                        catch (Exception ex) { error = ex.Message; retry = true; }
                        if (web == null || operation == null) break;
                        const ulong limit = 12 * 1024 * 1024;
                        while (!operation.isDone && !token.Cancelled && web.downloadedBytes <= limit && Time.realtimeSinceStartup < deadline)
                            yield return null;
                        if (token.Cancelled) { web.Abort(); yield break; }
                        if (web.downloadedBytes > limit)
                        {
                            web.Abort(); error = UiText.Text("ImageExceeds12MiB"); break;
                        }
                        if (!operation.isDone)
                        {
                            web.Abort(); error = UiText.Text("ImageDownloadTimedOut"); retry = true; break;
                        }
                        if (web.responseCode >= 300 && web.responseCode <= 399)
                        {
                            string location = web.GetResponseHeader("Location");
                            if (hop < 3 && Uri.TryCreate(new Uri(currentUrl), location, out Uri? target) && target != null &&
                                WorkshopLinks.TryImageUrl(target.AbsoluteUri, out string nextUrl))
                            { currentUrl = nextUrl; continue; }
                            error = UiText.Text("ImageRedirectedToUnsupportedHost"); break;
                        }
                        if (web.result != UnityWebRequest.Result.Success)
                        {
                            error = UiText.Format("ImageUnavailable2", web.error);
                            retry = WorkshopImageSizing.ShouldRetry(web.responseCode, web.result == UnityWebRequest.Result.ConnectionError);
                            break;
                        }
                        Texture2D? texture = DecodeImage(web.downloadHandler.data, maxPixels, out byte[]? encoded, out error);
                        if (texture != null && encoded != null)
                        {
                            if (cacheThumbnail != null) cacheThumbnail(encoded);
                            else _mediaCache.Put(key, encoded);
                        }
                        if (texture == null) Debug.LogWarning("[ModManagerPlus] Workshop image decode failed: " + safeUrl + " — " + error);
                        if (!Deliver(token, completed, texture, error) && texture != null) Destroy(texture);
                        yield break;
                    }
                    finally { web?.Dispose(); }
                }
                if (!retry || attempt == 2) break;
                float nextAttempt = Time.realtimeSinceStartup + attempt + 1f;
                while (!token.Cancelled && Time.realtimeSinceStartup < nextAttempt) yield return null;
            }
            if (!token.Cancelled) Debug.LogWarning("[ModManagerPlus] Workshop image failed: " + safeUrl + " — " + error);
            Deliver(token, completed, null, error);
        }

        internal static Texture2D? DecodeImage(byte[] data, long maxPixels, out byte[]? encoded, out string error)
        {
            encoded = null; error = string.Empty;
            Texture2D? texture = null;
            try
            {
                if (data.Length > 12 * 1024 * 1024 ||
                    !WorkshopImageHeader.TryGetSize(data, out int width, out int height) ||
                    !WorkshopImageSizing.TryTarget(width, height, maxPixels, out int targetWidth, out int targetHeight))
                    throw new InvalidOperationException(UiText.Text("UnsupportedImageFormatOrUnsafeSourceDimensions"));
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(data, false) || texture.width != width || texture.height != height)
                    throw new InvalidOperationException(UiText.Text("CouldNotDecodeImage"));
                if (targetWidth != width || targetHeight != height)
                {
                    Texture2D resized = ResizeImage(texture, targetWidth, targetHeight);
                    Destroy(texture); texture = resized;
                    encoded = texture.EncodeToPNG();
                }
                else encoded = data;
                // Cache straight-alpha bytes, not Noesis-ready pixels: a cache
                // hit must not multiply alpha again and darken translucent edges.
                UiImageTexture.PremultiplyAlpha(texture);
                texture.Apply(false, true);
                return texture;
            }
            catch (Exception ex)
            {
                if (texture != null) Destroy(texture);
                encoded = null; error = ex.Message; return null;
            }
        }

        private static Texture2D ResizeImage(Texture2D source, int width, int height)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture temporary = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            Texture2D? result = null;
            try
            {
                Graphics.Blit(source, temporary);
                RenderTexture.active = temporary;
                result = new Texture2D(width, height, TextureFormat.RGBA32, false);
                result.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                result.Apply(false, false);
                return result;
            }
            catch { if (result != null) Destroy(result); throw; }
            finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(temporary); }
        }
    }
}
