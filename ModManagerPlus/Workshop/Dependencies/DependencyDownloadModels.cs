using SeaPower;
using System;
using System.Collections.Generic;

namespace ModManagerPlus
{
    internal enum DependencyDownloadPhase
    {
        Discovering,
        AwaitingConfirmation,
        Downloading,
        Complete,
        Failed
    }

    internal enum DependencyDownloadItemState
    {
        Discovering,
        AlreadyInstalled,
        Queued,
        Subscribing,
        Downloading,
        Installed,
        Failed
    }

    internal sealed class DependencyDownloadItem
    {
        public ulong WorkshopId { get; }
        public string Name { get; set; }
        public DependencyDownloadItemState State { get; set; }
        public string StatusText { get; set; }
        public float Progress01 { get; set; }
        public ulong BytesDownloaded { get; set; }
        public ulong BytesTotal { get; set; }
        public bool CanDownload { get; set; } = true;

        public bool RequiresDownload =>
            CanDownload &&
            State != DependencyDownloadItemState.AlreadyInstalled &&
            State != DependencyDownloadItemState.Installed &&
            State != DependencyDownloadItemState.Failed;

        public DependencyDownloadItem(ulong workshopId)
        {
            WorkshopId = workshopId;
            Name = UiText.Format("WorkshopItem", workshopId);
            State = DependencyDownloadItemState.Discovering;
            StatusText = UiText.Text("CheckingWorkshopDetails");
        }
    }

    internal sealed class DependencyDownloadJob
    {
        public ulong RootWorkshopId { get; }
        public string RootName { get; }
        public List<DependencyDownloadItem> Items { get; } =
            new List<DependencyDownloadItem>();

        public DependencyDownloadPhase Phase { get; set; } =
            DependencyDownloadPhase.Discovering;
        public string Summary { get; set; } = UiText.Text("CheckingDeclaredSteamDependencies");
        public DependencyDownloadItem? ActiveItem { get; set; }
        public bool RestartRecommended { get; set; }
        public bool ActivationAttempted { get; set; }
        public int ActivatedDependencyCount { get; set; }
        public Action? Changed { get; set; }

        public int DownloadCount
        {
            get
            {
                int count = 0;
                foreach (DependencyDownloadItem item in Items)
                {
                    if (item.RequiresDownload)
                        count++;
                }

                return count;
            }
        }

        public int InstalledDependencyCount
        {
            get
            {
                int count = 0;
                foreach (DependencyDownloadItem item in Items)
                {
                    if (item.State == DependencyDownloadItemState.AlreadyInstalled ||
                        item.State == DependencyDownloadItemState.Installed)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public DependencyDownloadJob(SearchDirectory rootDirectory)
        {
            if (rootDirectory == null) throw new ArgumentNullException(nameof(rootDirectory));
            RootWorkshopId = (ulong)rootDirectory.steamId;
            RootName = string.IsNullOrWhiteSpace(rootDirectory.Name)
                ? UiText.Format("WorkshopItem", RootWorkshopId)
                : rootDirectory.Name;
        }

        public void NotifyChanged()
        {
            try
            {
                Changed?.Invoke();
            }
            catch
            {
                // The menu can be replaced while Steam is still completing a request.
                // A detached UI must not abort the underlying Workshop operation.
            }
        }

    }
}
