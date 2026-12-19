using SeaPower;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ModManagerPlus
{
    /// <summary>
    /// Discovers one Workshop mod's declared child-item dependency graph and, after
    /// explicit UI confirmation, subscribes to and downloads only missing/outdated items.
    /// All Steam and Unity interaction stays on the main thread through coroutines.
    /// </summary>
    internal static class SteamDependencyDownloader
    {
        private const int MaxDependencyDepth = 10;
        private const int MaxDependencyItems = 256;
        private const float QueryTimeoutSeconds = 30f;
        private const float SubscribeTimeoutSeconds = 20f;
        private const float DownloadTimeoutSeconds = 1800f;
        private const float ProgressRefreshSeconds = 0.10f;

        private sealed class PendingWorkshopItem
        {
            public ulong WorkshopId { get; }
            public int Depth { get; }

            public PendingWorkshopItem(ulong workshopId, int depth)
            {
                WorkshopId = workshopId;
                Depth = depth;
            }
        }

        private sealed class WorkshopItemDetails
        {
            public string Name { get; set; } = string.Empty;
            public bool Accessible { get; set; }
            public string Error { get; set; } = string.Empty;
            public List<ulong> Children { get; } = new List<ulong>();
        }

        public static void StartDiscovery(DependencyDownloadJob job)
        {
            if (job == null)
                throw new ArgumentNullException(nameof(job));

            WorkshopThumbLoader.Instance.StartCoroutine(DiscoverDependencies(job));
        }

        public static void StartDownloads(DependencyDownloadJob job)
        {
            if (job == null || job.Phase != DependencyDownloadPhase.AwaitingConfirmation)
                return;

            WorkshopThumbLoader.Instance.StartCoroutine(DownloadDependencies(job));
        }

        private static IEnumerator DiscoverDependencies(DependencyDownloadJob job)
        {
            job.Phase = DependencyDownloadPhase.Discovering;
            job.Summary = UiText.Text("CheckingDeclaredSteamDependencies");
            job.Items.Clear();
            job.ActiveItem = null;
            job.NotifyChanged();

            if (!SteamManager.Initialized)
            {
                FailJob(job, UiText.Text("SteamIsNotInitializedStartSeaPowerThroughSteam"));
                yield break;
            }

            if (job.RootWorkshopId == 0UL)
            {
                FailJob(job, UiText.Text("TheSelectedModDoesNotHaveAValidSteam"));
                yield break;
            }

            var queue = new Queue<PendingWorkshopItem>();
            var seen = new HashSet<ulong> { job.RootWorkshopId };
            var itemsById = new Dictionary<ulong, DependencyDownloadItem>();
            queue.Enqueue(new PendingWorkshopItem(job.RootWorkshopId, 0));

            while (queue.Count > 0)
            {
                PendingWorkshopItem pending = queue.Dequeue();
                WorkshopItemDetails? details = null;
                yield return QueryWorkshopItem(
                    pending.WorkshopId,
                    result => details = result);

                bool isRoot = pending.WorkshopId == job.RootWorkshopId;
                DependencyDownloadItem? currentItem = null;
                if (!isRoot)
                    itemsById.TryGetValue(pending.WorkshopId, out currentItem);

                if (details == null || !details.Accessible)
                {
                    string error = details?.Error ?? UiText.Text("SteamDidNotReturnWorkshopDetails");
                    if (isRoot)
                    {
                        FailJob(job, UiText.Format("CouldNotInspectTheSelectedMod", error));
                        yield break;
                    }

                    if (currentItem != null)
                    {
                        currentItem.State = DependencyDownloadItemState.Failed;
                        currentItem.StatusText = error;
                        currentItem.CanDownload = false;
                    }

                    job.NotifyChanged();
                    continue;
                }

                if (currentItem != null)
                {
                    if (!string.IsNullOrWhiteSpace(details.Name))
                        currentItem.Name = details.Name;
                    ApplyInstalledState(currentItem);
                    job.NotifyChanged();
                }

                if (pending.Depth >= MaxDependencyDepth)
                    continue;

                foreach (ulong childId in details.Children)
                {
                    if (childId == 0UL || !seen.Add(childId))
                        continue;

                    if (itemsById.Count >= MaxDependencyItems)
                    {
                        FailJob(job, UiText.Format("DependencyInspectionStoppedBecauseTheGraphExceededUniqueItems", MaxDependencyItems));
                        yield break;
                    }

                    var childItem = new DependencyDownloadItem(childId);
                    itemsById.Add(childId, childItem);
                    job.Items.Add(childItem);
                    queue.Enqueue(new PendingWorkshopItem(childId, pending.Depth + 1));
                    job.NotifyChanged();
                }
            }

            int downloadCount = job.DownloadCount;
            int discoveryFailures = 0;
            foreach (DependencyDownloadItem item in job.Items)
            {
                if (item.State == DependencyDownloadItemState.Failed)
                    discoveryFailures++;
            }

            if (job.Items.Count == 0)
            {
                job.Phase = DependencyDownloadPhase.Complete;
                job.Summary = UiText.Text("ThisModDeclaresNoSteamWorkshopDependencies");
                job.NotifyChanged();
                yield break;
            }

            if (downloadCount == 0)
            {
                job.Phase = discoveryFailures > 0
                    ? DependencyDownloadPhase.Failed
                    : DependencyDownloadPhase.Complete;
                job.Summary = discoveryFailures > 0
                    ? UiText.Format(discoveryFailures == 1 ? "CouldNotInspectDependency" : "CouldNotInspectDependencies", discoveryFailures)
                    : UiText.Format("AllDeclaredDependenciesAreAlreadyInstalled", job.Items.Count);
                job.NotifyChanged();
                yield break;
            }

            job.Phase = DependencyDownloadPhase.AwaitingConfirmation;
            job.Summary = UiText.Format(downloadCount == 1 ? "DependencyNeedsDownload" : "DependenciesNeedDownload", downloadCount);
            if (discoveryFailures > 0)
            {
                job.Summary += " " + UiText.Format(discoveryFailures == 1 ? "UninspectableDependency" : "UninspectableDependencies", discoveryFailures);
            }
            job.NotifyChanged();
        }

        private static void ApplyInstalledState(DependencyDownloadItem item)
        {
            var state = (EItemState)SteamUGC.GetItemState(new PublishedFileId_t(item.WorkshopId));
            bool installed = state.HasFlag(EItemState.k_EItemStateInstalled);
            bool needsUpdate = state.HasFlag(EItemState.k_EItemStateNeedsUpdate);
            bool subscribed = state.HasFlag(EItemState.k_EItemStateSubscribed);

            if (installed && !needsUpdate)
            {
                item.State = DependencyDownloadItemState.AlreadyInstalled;
                item.StatusText = UiText.Text("AlreadyInstalled");
                item.Progress01 = 1f;
                return;
            }

            item.State = DependencyDownloadItemState.Queued;
            item.Progress01 = 0f;
            if (installed && needsUpdate)
                item.StatusText = UiText.Text("QueuedUpdateRequired");
            else if (subscribed)
                item.StatusText = UiText.Text("QueuedSubscribedButNotInstalled");
            else
                item.StatusText = UiText.Text("QueuedSubscriptionRequired");
        }

        private static IEnumerator DownloadDependencies(DependencyDownloadJob job)
        {
            job.Phase = DependencyDownloadPhase.Downloading;
            job.Summary = UiText.Text("DownloadingRequiredWorkshopItems");
            job.NotifyChanged();

            int total = job.DownloadCount;
            int processed = 0;
            foreach (DependencyDownloadItem item in job.Items)
            {
                if (!item.RequiresDownload)
                    continue;

                job.ActiveItem = item;
                processed++;
                job.Summary = UiText.Format("DownloadingDependencyOf", processed, total);
                job.NotifyChanged();
                yield return DownloadOne(job, item);
            }
            FinishDownloads(job);
        }

        private static IEnumerator DownloadOne(DependencyDownloadJob job, DependencyDownloadItem item)
        {
            var publishedId = new PublishedFileId_t(item.WorkshopId);
            var state = (EItemState)SteamUGC.GetItemState(publishedId);
            if (!state.HasFlag(EItemState.k_EItemStateSubscribed))
            {
                item.State = DependencyDownloadItemState.Subscribing;
                item.StatusText = UiText.Text("Subscribing");
                job.NotifyChanged();

                bool subscribed = false;
                string subscribeError = string.Empty;
                yield return SubscribeItem(
                    publishedId,
                    (success, error) =>
                    {
                        subscribed = success;
                        subscribeError = error;
                    });

                if (!subscribed)
                {
                    MarkFailed(item, string.IsNullOrWhiteSpace(subscribeError)
                        ? UiText.Text("SteamSubscriptionFailed")
                        : subscribeError);
                    job.NotifyChanged();
                    yield break;
                }
            }

            item.State = DependencyDownloadItemState.Downloading;
            item.StatusText = UiText.Text("WaitingForSteam");
            item.Progress01 = 0f;
            job.NotifyChanged();

            if (!SteamUGC.DownloadItem(publishedId, true))
            {
                MarkFailed(item, UiText.Text("SteamRejectedTheDownloadRequest"));
                job.NotifyChanged();
                yield break;
            }

            yield return WaitForInstallation(job, item, publishedId);
        }

        private static IEnumerator WaitForInstallation(DependencyDownloadJob job, DependencyDownloadItem item, PublishedFileId_t publishedId)
        {
            bool completed = false;
            float timeoutAt = Time.realtimeSinceStartup + DownloadTimeoutSeconds;
            float nextRefreshAt = 0f;
            while (Time.realtimeSinceStartup < timeoutAt)
            {
                var state = (EItemState)SteamUGC.GetItemState(publishedId);
                bool installed = state.HasFlag(EItemState.k_EItemStateInstalled);
                bool needsUpdate = state.HasFlag(EItemState.k_EItemStateNeedsUpdate);
                bool downloading = state.HasFlag(EItemState.k_EItemStateDownloading);
                bool pending = state.HasFlag(EItemState.k_EItemStateDownloadPending);

                if (installed && !needsUpdate && !downloading && !pending)
                {
                    completed = true;
                    break;
                }

                RefreshProgress(item, publishedId);
                if (Time.unscaledTime >= nextRefreshAt)
                {
                    nextRefreshAt = Time.unscaledTime + ProgressRefreshSeconds;
                    job.NotifyChanged();
                }

                yield return null;
                }

            if (completed)
            {
                item.State = DependencyDownloadItemState.Installed;
                item.StatusText = UiText.Text("Installed");
                item.Progress01 = 1f;
                job.RestartRecommended = true;
            }
            else
            {
                MarkFailed(item, UiText.Text("DownloadTimedOutBeforeSteamReportedTheItemAs"));
            }

            job.NotifyChanged();
        }

        private static void RefreshProgress(DependencyDownloadItem item, PublishedFileId_t publishedId)
        {
            if (SteamUGC.GetItemDownloadInfo(
                publishedId,
                out ulong bytesDownloaded,
                out ulong bytesTotal))
            {
                item.BytesDownloaded = bytesDownloaded;
                item.BytesTotal = bytesTotal;
                item.Progress01 = bytesTotal > 0UL
                    ? Mathf.Clamp01((float)((double)bytesDownloaded / bytesTotal))
                    : 0f;
                item.StatusText = bytesTotal > 0UL
                    ? UiText.Text("Downloading")
                    : UiText.Text("WaitingForSteam");
            }
        }

        private static void FinishDownloads(DependencyDownloadJob job)
        {
            job.ActiveItem = null;
            int failed = 0;
            int installedCount = 0;
            foreach (DependencyDownloadItem item in job.Items)
            {
                if (item.State == DependencyDownloadItemState.Failed)
                    failed++;
                if (item.State == DependencyDownloadItemState.Installed ||
                    item.State == DependencyDownloadItemState.AlreadyInstalled)
                {
                    installedCount++;
                }
            }

            job.Phase = failed > 0
                ? DependencyDownloadPhase.Failed
                : DependencyDownloadPhase.Complete;
            job.Summary = failed > 0
                ? UiText.Format("InstalledFailed", installedCount, failed)
                : UiText.Text("AllDeclaredDependenciesAreInstalled");
            job.NotifyChanged();
        }

        private static IEnumerator QueryWorkshopItem(
            ulong workshopId,
            Action<WorkshopItemDetails> completed)
        {
            var query = new SteamDetailsQuery();
            var item = new WorkshopItemDetails();
            yield return query.RunItem(workshopId, SteamDetailsQuery.RequireChildren,
                (handle, details) =>
                {
                    item.Name = details.m_rgchTitle;
                    item.Children.AddRange(SteamDetailsQuery.ReadChildren(handle, details));
                }, timeoutSeconds: QueryTimeoutSeconds);
            item.Accessible = query.Succeeded;
            item.Error = query.Error;
            completed(item);
        }
        private static IEnumerator SubscribeItem(
            PublishedFileId_t workshopId,
            Action<bool, string> completed)
        {
            bool callbackFinished = false;
            bool success = false;
            string error = string.Empty;
            using CallResult<RemoteStorageSubscribePublishedFileResult_t> callResult =
                CallResult<RemoteStorageSubscribePublishedFileResult_t>.Create((result, ioFailure) =>
                {
                    callbackFinished = true;
                    success = !ioFailure && result.m_eResult == EResult.k_EResultOK;
                    if (!success)
                    {
                        error = ioFailure
                            ? UiText.Text("SteamSubscriptionFailedBecauseOfAnIOError")
                            : UiText.Format("SteamSubscriptionFailed2", result.m_eResult);
                    }
                });

            try
            {
                callResult.Set(SteamUGC.SubscribeItem(workshopId));
            }
            catch (Exception ex)
            {
                error = ex.Message;
                callbackFinished = true;
            }

            float timeoutAt = Time.realtimeSinceStartup + SubscribeTimeoutSeconds;
            while (!callbackFinished && Time.realtimeSinceStartup < timeoutAt)
                yield return null;

            if (!callbackFinished)
            {
                callResult.Cancel();
                error = UiText.Text("SteamSubscriptionTimedOut");
            }

            completed(success, error);
        }

        private static void MarkFailed(DependencyDownloadItem item, string message)
        {
            item.State = DependencyDownloadItemState.Failed;
            item.StatusText = message;
            item.CanDownload = false;
        }

        private static void FailJob(DependencyDownloadJob job, string message)
        {
            job.Phase = DependencyDownloadPhase.Failed;
            job.Summary = message;
            job.ActiveItem = null;
            job.NotifyChanged();
        }
    }
}
