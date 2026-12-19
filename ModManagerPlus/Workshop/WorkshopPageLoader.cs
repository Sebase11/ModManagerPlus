using SeaPower;
using Steamworks;
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ModManagerPlus
{
    internal sealed partial class WorkshopInfoLoader
    {
        private const int WorkshopPageLimit = 2 * 1024 * 1024;
        private static string WorkshopPageUrl(ulong id) =>
            "https://steamcommunity.com/sharedfiles/filedetails/?id=" + id + "&l=english";

        private IEnumerator DownloadWorkshopPageWithSteam(ulong id, WorkshopInfoRequest token, Action<string?, string> completed)
        {
            HTTPRequestHandle handle = default;
            CallResult<HTTPRequestCompleted_t>? callback = null;
            bool done = false;
            string error = string.Empty;
            string? html = null;
            try
            {
                try
                {
                    if (!SteamManager.Initialized) throw new InvalidOperationException(UiText.Text("SteamIsNotInitialized"));
                    handle = SteamHTTP.CreateHTTPRequest(EHTTPMethod.k_EHTTPMethodGET, WorkshopPageUrl(id));
                    if (handle == default) throw new InvalidOperationException(UiText.Text("SteamCouldNotCreateTheHTTPRequest"));
                    SteamHTTP.SetHTTPRequestNetworkActivityTimeout(handle, 15);
                    SteamHTTP.SetHTTPRequestAbsoluteTimeoutMS(handle, 15000);
                    if (!SteamHTTP.SetHTTPRequestRequiresVerifiedCertificate(handle, true))
                        throw new InvalidOperationException(UiText.Text("SteamCouldNotEnableCertificateVerification"));
                    SteamHTTP.SetHTTPRequestHeaderValue(handle, "Accept", "text/html");
                    SteamHTTP.SetHTTPRequestHeaderValue(handle, "Accept-Language", "en-US,en;q=0.9");
                    SteamHTTP.SetHTTPRequestUserAgentInfo(handle, "ModManagerPlus");
                    if (!SteamHTTP.SendHTTPRequest(handle, out SteamAPICall_t call))
                        throw new InvalidOperationException(UiText.Text("SteamCouldNotSendTheHTTPRequest"));
                    callback = CallResult<HTTPRequestCompleted_t>.Create((result, failed) =>
                    {
                        try
                        {
                            if (failed || !result.m_bRequestSuccessful || (int)result.m_eStatusCode != 200)
                                error = UiText.Format("HTTPRequestSuccessful", (int)result.m_eStatusCode, result.m_bRequestSuccessful);
                            else if (result.m_unBodySize == 0 || result.m_unBodySize > WorkshopPageLimit)
                                error = UiText.Text("WorkshopPageIsEmptyOrExceeds2MiB");
                            else
                            {
                                var bytes = new byte[(int)result.m_unBodySize];
                                if (SteamHTTP.GetHTTPResponseBodyData(handle, bytes, (uint)bytes.Length))
                                    html = Encoding.UTF8.GetString(bytes);
                                else error = UiText.Text("SteamCouldNotReadTheWorkshopPageBody");
                            }
                        }
                        catch (Exception ex) { error = ex.Message; }
                        finally { done = true; }
                    });
                    callback.Set(call);
                }
                catch (Exception ex) { error = ex.Message; done = true; }
                float deadline = Time.realtimeSinceStartup + 16f;
                while (!done && !token.Cancelled && Time.realtimeSinceStartup < deadline) yield return null;
                if (!done) error = UiText.Text("WorkshopPageRequestTimedOut");
            }
            finally
            {
                callback?.Dispose();
                if (handle != default)
                {
                    try { SteamHTTP.ReleaseHTTPRequest(handle); }
                    catch (Exception ex) { Debug.LogWarning("[ModManagerPlus] Workshop HTTP cleanup: " + ex.Message); }
                }
            }
            if (!token.Cancelled) completed(html, error);
        }

        private IEnumerator DownloadWorkshopPageWithUnity(ulong id, WorkshopInfoRequest token, Action<string?, string> completed)
        {
            string error = UiText.Text("WorkshopPageUnavailable");
            for (int attempt = 0; attempt < 2 && !token.Cancelled; attempt++)
            {
                UnityWebRequest? web = null;
                UnityWebRequestAsyncOperation? operation = null;
                bool retry = false;
                string? html = null;
                try
                {
                    try
                    {
                        web = UnityWebRequest.Get(WorkshopPageUrl(id));
                        web.timeout = 15;
                        web.redirectLimit = 0;
                        web.SetRequestHeader("User-Agent", "ModManagerPlus/1.0");
                        web.SetRequestHeader("Accept", "text/html");
                        web.SetRequestHeader("Accept-Language", "en-US,en;q=0.9");
                        operation = web.SendWebRequest();
                    }
                    catch (Exception ex) { error = ex.Message; retry = true; }
                    if (web != null && operation != null)
                    {
                        float deadline = Time.realtimeSinceStartup + 16f;
                        while (!operation.isDone && !token.Cancelled && web.downloadedBytes <= WorkshopPageLimit &&
                            Time.realtimeSinceStartup < deadline) yield return null;
                        if (token.Cancelled) { web.Abort(); yield break; }
                        if (web.downloadedBytes > WorkshopPageLimit)
                        { web.Abort(); error = UiText.Text("WorkshopPageExceeds2MiB"); }
                        else if (!operation.isDone)
                        { web.Abort(); error = UiText.Text("WorkshopPageRequestTimedOut"); retry = true; }
                        else if (web.result != UnityWebRequest.Result.Success)
                        {
                            error = UiText.Format("HeadingHTTP", web.responseCode, web.error);
                            retry = WorkshopImageSizing.ShouldRetry(web.responseCode, web.result == UnityWebRequest.Result.ConnectionError);
                        }
                        else html = Encoding.UTF8.GetString(web.downloadHandler.data);
                    }
                }
                finally { web?.Dispose(); }
                if (html != null) { completed(html, string.Empty); yield break; }
                if (!retry || attempt == 1) break;
                float nextAttempt = Time.realtimeSinceStartup + 1f;
                while (!token.Cancelled && Time.realtimeSinceStartup < nextAttempt) yield return null;
            }
            if (!token.Cancelled) completed(null, error);
        }
    }
}
