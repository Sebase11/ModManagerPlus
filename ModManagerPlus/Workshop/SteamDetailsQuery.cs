using SeaPower;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ModManagerPlus
{
    // One instance per request. All Steam handle access, including result parsing,
    // is confined to this coroutine on the Unity thread.
    internal sealed class SteamDetailsQuery
    {
        public string Error { get; private set; } = string.Empty;
        public bool Succeeded { get; private set; }

        public static void RequireChildren(UGCQueryHandle_t handle)
        {
            if (!SteamUGC.SetReturnChildren(handle, true))
                throw new InvalidOperationException(UiText.Text("DependencyListUnavailable"));
        }

        public static List<ulong> ReadChildren(UGCQueryHandle_t handle, SteamUGCDetails_t details)
        {
            if (details.m_unNumChildren > WorkshopDependencyIds.Limit)
                throw new InvalidOperationException(UiText.Format("DependencyListTooLarge", WorkshopDependencyIds.Limit));
            var children = new PublishedFileId_t[details.m_unNumChildren];
            if (children.Length != 0 && !SteamUGC.GetQueryUGCChildren(handle, 0, children, (uint)children.Length))
                throw new InvalidOperationException(UiText.Text("DependencyListUnavailable"));
            return WorkshopDependencyIds.Normalize(Array.ConvertAll(children, child => child.m_PublishedFileId),
                details.m_nPublishedFileId.m_PublishedFileId);
        }

        public IEnumerator RunItem(ulong id, Action<UGCQueryHandle_t>? configure,
            Action<UGCQueryHandle_t, SteamUGCDetails_t> read, WorkshopInfoRequest? token = null,
            float timeoutSeconds = 15f)
        {
            return Run(new[] { new PublishedFileId_t(id) }, configure, (handle, count) =>
            {
                if (count == 0 || !SteamUGC.GetQueryUGCResult(handle, 0, out var item))
                    Error = UiText.Text("SteamReturnedNoDetailsForThisWorkshopItem");
                else if (item.m_bBanned)
                    Error = UiText.Text("ThisWorkshopItemIsBannedOrUnavailable");
                else if (item.m_eResult != EResult.k_EResultOK)
                    Error = UiText.Format("WorkshopItemIsUnavailable", item.m_eResult);
                else if (item.m_nPublishedFileId.m_PublishedFileId != id)
                    Error = UiText.Text("WorkshopInformationUnavailablePrivateRemovedOrSteamConnectionFailed");
                else
                    read(handle, item);
            }, token, timeoutSeconds);
        }

        public IEnumerator Run(PublishedFileId_t[] ids, Action<UGCQueryHandle_t>? configure,
            Action<UGCQueryHandle_t, uint> read, WorkshopInfoRequest? token, float timeoutSeconds = 15f)
        {
            if (token?.Cancelled == true) yield break;
            if (!SteamManager.Initialized)
            {
                Error = UiText.Text("SteamIsNotInitialized");
                yield break;
            }
            UGCQueryHandle_t handle = UGCQueryHandle_t.Invalid;
            CallResult<SteamUGCQueryCompleted_t>? callback = null;
            bool finished = false;
            try
            {
                try
                {
                    handle = SteamUGC.CreateQueryUGCDetailsRequest(ids, (uint)ids.Length);
                    if (handle == UGCQueryHandle_t.Invalid)
                    {
                        Error = UiText.Text("InvalidSteamQueryHandle");
                        yield break;
                    }
                    configure?.Invoke(handle);
                    callback = CallResult<SteamUGCQueryCompleted_t>.Create((result, failed) =>
                    {
                        if (finished || token?.Cancelled == true) return;
                        finished = true;
                        try
                        {
                            if (failed) Error = UiText.Text("SteamQueryFailedBecauseOfAnIOError");
                            else if (result.m_eResult != EResult.k_EResultOK)
                                Error = UiText.Format("SteamQueryFailed", result.m_eResult);
                            else
                            {
                                read(handle, result.m_unNumResultsReturned);
                                Succeeded = Error.Length == 0;
                            }
                        }
                        catch (Exception ex) { Error = UiText.Format("CouldNotReadWorkshopInformation", ex.Message); }
                    });
                    var call = SteamUGC.SendQueryUGCRequest(handle);
                    if (call == SteamAPICall_t.Invalid)
                    {
                        Error = UiText.Text("SteamReturnedAnInvalidQueryHandle");
                        yield break;
                    }
                    callback.Set(call);
                }
                catch (Exception ex)
                {
                    Error = UiText.Format("CouldNotStartWorkshopRequest", ex.Message);
                    yield break;
                }

                float deadline = Time.realtimeSinceStartup + timeoutSeconds;
                while (!finished && token?.Cancelled != true && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!finished && token?.Cancelled != true)
                    Error = token == null ? UiText.Text("WorkshopDetailsQueryTimedOut")
                        : UiText.Text("WorkshopRequestTimedOutPleaseTryAgain");
            }
            finally
            {
                finished = true;
                try { callback?.Dispose(); }
                finally
                {
                    if (handle != UGCQueryHandle_t.Invalid) SteamUGC.ReleaseQueryUGCRequest(handle);
                }
            }
        }
    }
}
