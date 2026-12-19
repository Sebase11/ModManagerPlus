using System.Collections;
using ModManagerPlus;
using Steamworks;
using UnityEngine;

// Exercise the real download queue with simulated Unity frames and Steam callbacks.
namespace SeaPower
{
    internal sealed class SearchDirectory
    {
        public string Name = "Root";
        public ulong steamId = 99;
    }
}

namespace UnityEngine
{
    internal static class Mathf { internal static float Clamp01(float n) => Math.Clamp(n, 0f, 1f); }
}

namespace ModManagerPlus
{
    internal sealed class WorkshopThumbLoader
    {
        internal static WorkshopThumbLoader Instance { get; } = new();
        internal void StartCoroutine(IEnumerator routine)
        {
            while (routine.MoveNext())
            {
                if (routine.Current is IEnumerator child) StartCoroutine(child);
                else Time.realtimeSinceStartup += 1f;
                if (Time.realtimeSinceStartup > 4000) throw new Exception("Stalled download coroutine");
            }
        }
    }
}

namespace Steamworks
{
    [Flags]
    internal enum EItemState
    {
        k_EItemStateSubscribed = 1, k_EItemStateInstalled = 2, k_EItemStateNeedsUpdate = 4,
        k_EItemStateDownloading = 8, k_EItemStateDownloadPending = 16
    }
    internal record struct RemoteStorageSubscribePublishedFileResult_t(EResult m_eResult);
    internal static partial class SteamUGC
    {
        internal static readonly List<ulong> Requests = new();
        internal static readonly HashSet<ulong> Finished = new();
        internal static uint GetItemState(PublishedFileId_t id)
        {
            if (id.m_PublishedFileId is 1 or 5) return 0;
            return (uint)(EItemState.k_EItemStateSubscribed |
                (Finished.Contains(id.m_PublishedFileId) ? EItemState.k_EItemStateInstalled : EItemState.k_EItemStateDownloading));
        }
        internal static SteamAPICall_t SubscribeItem(PublishedFileId_t id)
        {
            if (id.m_PublishedFileId == 1)
                CallResult<RemoteStorageSubscribePublishedFileResult_t>.Callback!(new(EResult.Failed), false);
            return new(1);
        }
        internal static bool DownloadItem(PublishedFileId_t id, bool priority)
        {
            Requests.Add(id.m_PublishedFileId);
            return id.m_PublishedFileId != 2;
        }
        internal static bool GetItemDownloadInfo(PublishedFileId_t id, out ulong received, out ulong total)
        {
            received = 25;
            total = 100;
            if (id.m_PublishedFileId != 3) Finished.Add(id.m_PublishedFileId);
            return true;
        }
    }
}

internal static class DownloadChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Time.realtimeSinceStartup = 0;
        var job = new DependencyDownloadJob(new SeaPower.SearchDirectory());
        foreach (ulong id in new ulong[] { 1, 2, 3, 5, 4 }) job.Items.Add(new DependencyDownloadItem(id));
        job.Items.Add(new DependencyDownloadItem(6) { State = DependencyDownloadItemState.AlreadyInstalled });
        SteamDependencyDownloader.StartDownloads(job);
        check(SteamUGC.Requests.Count == 0, "Downloading waits for confirmation");
        bool sawProgress = false;
        job.Changed = () => sawProgress |= job.ActiveItem?.Progress01 == 0.25f;
        job.Phase = DependencyDownloadPhase.AwaitingConfirmation;
        SteamDependencyDownloader.StartDownloads(job);
        check(SteamUGC.Requests.SequenceEqual([2UL, 3UL, 4UL]), "Skip rejected subscriptions and installed items");
        check(job.Items.Take(4).All(i => i.State == DependencyDownloadItemState.Failed),
            "Subscription failure, rejection and both timeouts mark only the affected item");
        check(sawProgress && job.Items[4].Progress01 == 1f && job.InstalledDependencyCount == 2,
            "A later item still publishes progress and installs after earlier failures");
        check(job.RestartRecommended && job.ActiveItem == null && job.Phase == DependencyDownloadPhase.Failed,
            "Mixed queue completion clears the active item and reports failures");
        var success = new DependencyDownloadJob(new SeaPower.SearchDirectory()) { Phase = DependencyDownloadPhase.AwaitingConfirmation };
        success.Items.Add(new DependencyDownloadItem(7));
        SteamDependencyDownloader.StartDownloads(success);
        check(success.Phase == DependencyDownloadPhase.Complete && success.InstalledDependencyCount == 1 &&
            success.ActiveItem == null, "Successful queue completes and clears the active item");
    }
}
