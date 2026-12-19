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
        // Read-only, batched metadata. No subscription/download or persona lookup.
        public WorkshopInfoRequest LoadDependencies(IEnumerable<ulong> ids,
            Action<List<WorkshopDependencyInfo>, string> completed)
        {
            var token = new WorkshopInfoRequest();
            StartCoroutine(QueryDependencies(WorkshopDependencyIds.Normalize(ids), token, completed));
            return token;
        }

        private IEnumerator QueryDependencies(List<ulong> ids, WorkshopInfoRequest token,
            Action<List<WorkshopDependencyInfo>, string> completed)
        {
            var items = new List<WorkshopDependencyInfo>();
            var byId = new Dictionary<ulong, WorkshopDependencyInfo>();
            var publishedIds = new PublishedFileId_t[ids.Count];
            for (int i = 0; i < ids.Count; i++)
            {
                var item = new WorkshopDependencyInfo { Id = ids[i] };
                items.Add(item); byId[item.Id] = item; publishedIds[i] = new PublishedFileId_t(item.Id);
            }
            if (ids.Count == 0) { Deliver(token, completed, items, string.Empty); yield break; }
            if (!SteamManager.Initialized)
            {
                Deliver(token, completed, items, UiText.Text("DependencyListUnavailable")); yield break;
            }
            var query = new SteamDetailsQuery();
            yield return query.Run(publishedIds, handle => SteamUGC.SetAllowCachedResponse(handle, 60u),
                (handle, count) =>
                {
                    for (uint i = 0; i < Math.Min(count, (uint)ids.Count); i++)
                    {
                        if (!SteamUGC.GetQueryUGCResult(handle, i, out var detail) ||
                            detail.m_eResult != EResult.k_EResultOK ||
                            !byId.TryGetValue(detail.m_nPublishedFileId.m_PublishedFileId, out var item)) continue;
                        item.Title = detail.m_rgchTitle;
                        if (SteamUGC.GetQueryUGCPreviewURL(handle, i, out string url, 4096) &&
                            WorkshopLinks.TryImageUrl(url, out string safe)) item.PreviewUrl = safe;
                    }
                }, token);
            Deliver(token, completed, items, query.Error);
        }
    }
}
