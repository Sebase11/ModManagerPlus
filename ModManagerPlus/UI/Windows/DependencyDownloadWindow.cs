using Noesis;
using System;
using System.Collections.Generic;
using static ModManagerPlus.PopupWindow;
using static ModManagerPlus.PopupColors;

namespace ModManagerPlus
{
    internal sealed class DependencyDownloadWindow
    {
        private readonly IReadOnlyDictionary<string, object> _assets;
        private readonly Action<DependencyDownloadJob> _activate;
        private WorkshopThumbLoader.Session? _thumbnails;

        internal Border Root { get; }

        internal DependencyDownloadWindow(IReadOnlyDictionary<string, object> assets, Action<DependencyDownloadJob> activate)
        {
            _assets = assets;
            _activate = activate;
            Root = BuildDependencyDownloadOverlay();
        }

        internal void Attach(WorkshopThumbLoader.Session thumbnails)
        {
            _thumbnails = thumbnails;
            if (_dependencyDownloadJob == null) return;
            _dependencyDownloadJob.Changed = RefreshDependencyDownloadWindow;
            RefreshDependencyDownloadWindow();
        }

        internal void Detach()
        {
            if (_dependencyDownloadJob != null) _dependencyDownloadJob.Changed = null;
            _dependencyDownloadThumbnail.Source = null;
            _dependencyDownloadThumbnailRequestId = 0;
            _thumbnails = null;
        }

        private sealed class DependencyDownloadRowView
        {
            public Border Root { get; }
            public TextBlock StateGlyph { get; }
            public TextBlock Name { get; }
            public TextBlock Status { get; }

            public DependencyDownloadRowView(
                Border root,
                TextBlock stateGlyph,
                TextBlock name,
                TextBlock status)
            {
                Root = root;
                StateGlyph = stateGlyph;
                Name = name;
                Status = status;
            }
        }

        private Image _dependencyDownloadThumbnail = null!;
        private TextBlock _dependencyDownloadRootName = null!;
        private TextBlock _dependencyDownloadSummary = null!;
        private TextBlock _dependencyDownloadCurrentName = null!;
        private TextBlock _dependencyDownloadCurrentStatus = null!;
        private TextBlock _dependencyDownloadProgressText = null!;
        private TextBlock _dependencyDownloadQueueTitle = null!;
        private ProgressBar _dependencyDownloadProgressBar = null!;
        private StackPanel _dependencyDownloadQueuePanel = null!;
        private Button _dependencyDownloadActionButton = null!;
        private DependencyDownloadJob? _dependencyDownloadJob;
        private ulong _dependencyDownloadThumbnailRequestId;
        private readonly Dictionary<ulong, DependencyDownloadRowView> _dependencyDownloadRows =
            new Dictionary<ulong, DependencyDownloadRowView>();

        private Border BuildDependencyDownloadOverlay()
        {
            PopupWindowChrome window = CreatePopupWindow(
                UiText.Text("HeadingSTEAMDEPENDENCYDOWNLOADS"),
                860f,
                640f);
            Border overlay = window.Root;
            window.CloseButton.ToolTip =
                UiText.Text("HideThisWindowActiveSteamDownloadsContinueInThe");

            Grid layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition
            {
                Height = new GridLength(1f, GridUnitType.Star)
            });
            layout.Margin = new Thickness(7f);

            Border currentPanel = BuildDependencyDownloadCurrentPanel();
            Grid.SetRow(currentPanel, 0);
            layout.Children.Add(currentPanel);

            Grid queueArea = new Grid();
            queueArea.Margin = new Thickness(0f, 10f, 0f, 0f);
            queueArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            queueArea.RowDefinitions.Add(new RowDefinition
            {
                Height = new GridLength(1f, GridUnitType.Star)
            });

            _dependencyDownloadQueueTitle = new TextBlock();
            _dependencyDownloadQueueTitle.Text = UiText.Text("HeadingQUEUEDDOWNLOADS");
            _dependencyDownloadQueueTitle.FontSize = 13f;
            _dependencyDownloadQueueTitle.Foreground = new SolidColorBrush(PopupTextColor);
            _dependencyDownloadQueueTitle.Margin = new Thickness(0f, 0f, 0f, 6f);
            Grid.SetRow(_dependencyDownloadQueueTitle, 0);
            queueArea.Children.Add(_dependencyDownloadQueueTitle);

            ScrollViewer queueScroll = new ScrollViewer();
            queueScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            queueScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            queueScroll.Background = new SolidColorBrush(PopupPanelColor);
            _dependencyDownloadQueuePanel = new StackPanel
            {
                Orientation = Orientation.Vertical
            };
            queueScroll.Content = _dependencyDownloadQueuePanel;
            Grid.SetRow(queueScroll, 1);
            queueArea.Children.Add(queueScroll);

            Grid.SetRow(queueArea, 1);
            layout.Children.Add(queueArea);

            TextBlock note = new TextBlock();
            note.Text = UiText.Text("SteamWorkshopSubscriptionsAreChangedOnlyAfterYouConfirm");
            note.FontSize = 11f;
            note.Foreground = new SolidColorBrush(PopupMutedTextColor);
            note.TextWrapping = TextWrapping.Wrap;
            note.VerticalAlignment = VerticalAlignment.Center;
            window.FooterMessage.Content = note;

            _dependencyDownloadActionButton = CreatePopupActionButton(UiText.Text("Checking"), 240f);
            _dependencyDownloadActionButton.IsEnabled = false;
            _dependencyDownloadActionButton.Click += (s, e) =>
            {
                if (_dependencyDownloadJob == null)
                    return;

                if (_dependencyDownloadJob.Phase == DependencyDownloadPhase.AwaitingConfirmation)
                {
                    SteamDependencyDownloader.StartDownloads(_dependencyDownloadJob);
                }
                else if (_dependencyDownloadJob.Phase == DependencyDownloadPhase.Complete ||
                         _dependencyDownloadJob.Phase == DependencyDownloadPhase.Failed)
                {
                    if (!_dependencyDownloadJob.ActivationAttempted &&
                        _dependencyDownloadJob.InstalledDependencyCount > 0)
                    {
                        _activate(_dependencyDownloadJob);
                    }
                    else
                    {
                        overlay.Visibility = Visibility.Collapsed;
                    }
                }
            };
            window.Actions.Children.Add(_dependencyDownloadActionButton);
            window.Content.Children.Add(layout);
            return overlay;
        }

        private Border BuildDependencyDownloadCurrentPanel()
        {
            Border panel = new Border();
            panel.Padding = new Thickness(12f);
            panel.Background = new SolidColorBrush(PopupPanelColor);
            panel.BorderBrush = new SolidColorBrush(PopupDividerColor);
            panel.BorderThickness = new Thickness(1f);

            Grid content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(174f) });
            content.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(1f, GridUnitType.Star)
            });

            Border imageFrame = new Border();
            imageFrame.Width = 154f;
            imageFrame.Height = 154f;
            imageFrame.HorizontalAlignment = HorizontalAlignment.Left;
            imageFrame.VerticalAlignment = VerticalAlignment.Top;
            imageFrame.BorderBrush = new SolidColorBrush(PopupDividerColor);
            imageFrame.BorderThickness = new Thickness(1f);
            imageFrame.Background = new SolidColorBrush(
                new Color { R = 25, G = 28, B = 30, A = 255 });

            _dependencyDownloadThumbnail = new Image();
            _dependencyDownloadThumbnail.Width = 150f;
            _dependencyDownloadThumbnail.Height = 150f;
            _dependencyDownloadThumbnail.HorizontalAlignment = HorizontalAlignment.Center;
            _dependencyDownloadThumbnail.VerticalAlignment = VerticalAlignment.Center;
            imageFrame.Child = _dependencyDownloadThumbnail;
            Grid.SetColumn(imageFrame, 0);
            content.Children.Add(imageFrame);

            StackPanel details = new StackPanel { Orientation = Orientation.Vertical };

            _dependencyDownloadRootName = new TextBlock();
            _dependencyDownloadRootName.Text = UiText.Text("SelectedMod");
            _dependencyDownloadRootName.FontSize = 23f;
            _dependencyDownloadRootName.Foreground = new SolidColorBrush(PopupTextColor);
            _dependencyDownloadRootName.TextWrapping = TextWrapping.Wrap;
            details.Children.Add(_dependencyDownloadRootName);

            _dependencyDownloadSummary = new TextBlock();
            _dependencyDownloadSummary.Text = UiText.Text("CheckingDeclaredSteamDependencies");
            _dependencyDownloadSummary.FontSize = 13f;
            _dependencyDownloadSummary.Foreground = new SolidColorBrush(PopupMutedTextColor);
            _dependencyDownloadSummary.TextWrapping = TextWrapping.Wrap;
            _dependencyDownloadSummary.Margin = new Thickness(0f, 3f, 0f, 14f);
            details.Children.Add(_dependencyDownloadSummary);

            _dependencyDownloadCurrentName = new TextBlock();
            _dependencyDownloadCurrentName.Text = UiText.Text("ReadingDependencyGraph");
            _dependencyDownloadCurrentName.FontSize = 17f;
            _dependencyDownloadCurrentName.Foreground = new SolidColorBrush(PopupAccentColor);
            _dependencyDownloadCurrentName.TextWrapping = TextWrapping.Wrap;
            details.Children.Add(_dependencyDownloadCurrentName);

            _dependencyDownloadCurrentStatus = new TextBlock();
            _dependencyDownloadCurrentStatus.Text = UiText.Text("WaitingForSteam");
            _dependencyDownloadCurrentStatus.FontSize = 12f;
            _dependencyDownloadCurrentStatus.Foreground = new SolidColorBrush(
                new Color { R = 170, G = 175, B = 180, A = 255 });
            _dependencyDownloadCurrentStatus.Margin = new Thickness(0f, 2f, 0f, 6f);
            details.Children.Add(_dependencyDownloadCurrentStatus);

            _dependencyDownloadProgressBar = new ProgressBar();
            _dependencyDownloadProgressBar.Minimum = 0f;
            _dependencyDownloadProgressBar.Maximum = 100f;
            _dependencyDownloadProgressBar.Value = 0f;
            _dependencyDownloadProgressBar.Height = 20f;
            details.Children.Add(_dependencyDownloadProgressBar);

            _dependencyDownloadProgressText = new TextBlock();
            _dependencyDownloadProgressText.Text = "0%";
            _dependencyDownloadProgressText.FontSize = 12f;
            _dependencyDownloadProgressText.HorizontalAlignment = HorizontalAlignment.Right;
            _dependencyDownloadProgressText.Foreground = new SolidColorBrush(
                new Color { R = 200, G = 205, B = 208, A = 255 });
            _dependencyDownloadProgressText.Margin = new Thickness(0f, 3f, 0f, 0f);
            details.Children.Add(_dependencyDownloadProgressText);

            Grid.SetColumn(details, 1);
            content.Children.Add(details);

            panel.Child = content;
            return panel;
        }

        internal void Open(EnrichedDirectory entry)
        {
            if (!entry.Dir.IsSteam || _thumbnails == null) return;
            Root.Visibility = Visibility.Visible;

            if (_dependencyDownloadJob != null &&
                (_dependencyDownloadJob.Phase == DependencyDownloadPhase.Discovering ||
                 _dependencyDownloadJob.Phase == DependencyDownloadPhase.Downloading))
            {
                RefreshDependencyDownloadWindow();
                return;
            }

            _dependencyDownloadRows.Clear();
            _dependencyDownloadQueuePanel.Children.Clear();
            _dependencyDownloadThumbnailRequestId = 0UL;
            if (_dependencyDownloadJob != null) _dependencyDownloadJob.Changed = null;
            _dependencyDownloadJob = new DependencyDownloadJob(entry.Dir);
            _dependencyDownloadJob.Changed = RefreshDependencyDownloadWindow;

            RefreshDependencyDownloadWindow();
            SteamDependencyDownloader.StartDiscovery(_dependencyDownloadJob);
        }

        private void RefreshDependencyDownloadWindow()
        {
            DependencyDownloadJob? job = _dependencyDownloadJob;
            if (_thumbnails == null || job == null || _dependencyDownloadRootName == null)
                return;

            _dependencyDownloadRootName.Text = job.RootName;
            _dependencyDownloadSummary.Text = job.Summary;
            _dependencyDownloadQueueTitle.Text = UiText.Format("HeadingDEPENDENCIES", job.Items.Count);
            EnsureDependencyDownloadRows(job);

            foreach (DependencyDownloadItem item in job.Items)
            {
                if (_dependencyDownloadRows.TryGetValue(
                    item.WorkshopId,
                    out DependencyDownloadRowView row))
                {
                    RefreshDependencyDownloadRow(row, item);
                }
            }

            DependencyDownloadItem? active = job.ActiveItem;
            ShowDependencyDownloadThumbnail(active?.WorkshopId ?? job.RootWorkshopId);
            if (active != null)
            {
                _dependencyDownloadCurrentName.Text = active.Name;
                _dependencyDownloadCurrentStatus.Text = active.StatusText;
                _dependencyDownloadProgressBar.Value = active.Progress01 * 100f;
                _dependencyDownloadProgressText.Text = FormatDependencyProgress(active);
            }
            else
            {
                RefreshDependencyDownloadIdleState(job);
            }

            switch (job.Phase)
            {
                case DependencyDownloadPhase.Discovering:
                    _dependencyDownloadActionButton.Content = UiText.Text("Checking");
                    _dependencyDownloadActionButton.IsEnabled = false;
                    break;
                case DependencyDownloadPhase.AwaitingConfirmation:
                    int count = job.DownloadCount;
                    _dependencyDownloadActionButton.Content = UiText.Format(count == 1 ? "DownloadDependency" : "DownloadDependencies", count);
                    _dependencyDownloadActionButton.IsEnabled = count > 0;
                    break;
                case DependencyDownloadPhase.Downloading:
                    _dependencyDownloadActionButton.Content = UiText.Text("Downloading");
                    _dependencyDownloadActionButton.IsEnabled = false;
                    break;
                case DependencyDownloadPhase.Complete:
                case DependencyDownloadPhase.Failed:
                    bool canActivate = !job.ActivationAttempted &&
                        job.InstalledDependencyCount > 0;
                    _dependencyDownloadActionButton.Content = canActivate
                        ? UiText.Text("ActivateDownloadedDependencies")
                        : UiText.Text("Close");
                    _dependencyDownloadActionButton.IsEnabled = true;
                    break;
                default:
                    _dependencyDownloadActionButton.Content = UiText.Text("Close");
                    _dependencyDownloadActionButton.IsEnabled = true;
                    break;
            }
        }

        private void ShowDependencyDownloadThumbnail(ulong requestedId)
        {
            var session = _thumbnails;
            if (session == null || requestedId == 0 || _dependencyDownloadThumbnail == null ||
                _dependencyDownloadThumbnailRequestId == requestedId)
            {
                return;
            }

            _dependencyDownloadThumbnailRequestId = requestedId;

            if (_assets.TryGetValue("img_not_found", out object placeholder))
                _dependencyDownloadThumbnail.Source = placeholder as ImageSource;

            session.LoadThumbnail(requestedId, texture =>
            {
                if (!ReferenceEquals(_thumbnails, session) || texture == null || _dependencyDownloadThumbnailRequestId != requestedId)
                {
                    return;
                }

                try
                {
                    _dependencyDownloadThumbnail.Source = new TextureSource(texture);
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogWarning(
                        "[ModManagerPlus] Could not display dependency thumbnail " +
                        requestedId + ": " + ex.Message);
                }
            });
        }

        private void RefreshDependencyDownloadIdleState(DependencyDownloadJob job)
        {
            switch (job.Phase)
            {
                case DependencyDownloadPhase.Discovering:
                    _dependencyDownloadCurrentName.Text = UiText.Text("ReadingDependencyGraph");
                    _dependencyDownloadCurrentStatus.Text = UiText.Text("WaitingForSteamWorkshopDetails");
                    _dependencyDownloadProgressBar.Value = 0f;
                    _dependencyDownloadProgressText.Text = UiText.Text("Checking");
                    break;
                case DependencyDownloadPhase.AwaitingConfirmation:
                    _dependencyDownloadCurrentName.Text = UiText.Text("ReadyToDownload");
                    _dependencyDownloadCurrentStatus.Text =
                        UiText.Text("ReviewTheQueueBelowThenConfirmTheSteamSubscriptions");
                    _dependencyDownloadProgressBar.Value = 0f;
                    _dependencyDownloadProgressText.Text = UiText.Format("Queued", job.DownloadCount);
                    break;
                case DependencyDownloadPhase.Complete:
                    _dependencyDownloadCurrentName.Text = job.ActivationAttempted
                        ? UiText.Text("DependenciesActivated")
                        : UiText.Text("DependencyCheckComplete");
                    _dependencyDownloadCurrentStatus.Text = job.ActivationAttempted
                        ? job.Summary
                        : job.RestartRecommended
                            ? UiText.Text("DownloadsFinishedActivateTheDependenciesThenPressAcceptAnd")
                            : job.Summary;
                    _dependencyDownloadProgressBar.Value = 100f;
                    _dependencyDownloadProgressText.Text = "100%";
                    break;
                case DependencyDownloadPhase.Failed:
                    _dependencyDownloadCurrentName.Text = job.ActivationAttempted
                        ? UiText.Text("AvailableDependenciesActivated")
                        : UiText.Text("CompletedWithAProblem");
                    _dependencyDownloadCurrentStatus.Text = job.Summary;
                    _dependencyDownloadProgressBar.Value = CalculateDependencyOverallProgress(job);
                    _dependencyDownloadProgressText.Text = UiText.Text("SeeQueueDetails");
                    break;
                default:
                    _dependencyDownloadCurrentName.Text = UiText.Text("PreparingDownload");
                    _dependencyDownloadCurrentStatus.Text = job.Summary;
                    _dependencyDownloadProgressBar.Value = 0f;
                    _dependencyDownloadProgressText.Text = "0%";
                    break;
            }
        }

        private void EnsureDependencyDownloadRows(DependencyDownloadJob job)
        {
            if (job.Items.Count == 0 && _dependencyDownloadQueuePanel.Children.Count == 0)
            {
                TextBlock empty = new TextBlock();
                empty.Text = UiText.Text("NoDeclaredDependenciesFoundYet");
                empty.FontSize = 13f;
                empty.Foreground = new SolidColorBrush(
                    new Color { R = 145, G = 151, B = 155, A = 255 });
                empty.Margin = new Thickness(12f);
                _dependencyDownloadQueuePanel.Children.Add(empty);
                return;
            }

            if (job.Items.Count > 0 && _dependencyDownloadRows.Count == 0)
                _dependencyDownloadQueuePanel.Children.Clear();

            foreach (DependencyDownloadItem item in job.Items)
            {
                if (_dependencyDownloadRows.ContainsKey(item.WorkshopId))
                    continue;

                DependencyDownloadRowView row = BuildDependencyDownloadRow();
                _dependencyDownloadRows.Add(item.WorkshopId, row);
                _dependencyDownloadQueuePanel.Children.Add(row.Root);
            }
        }

        private DependencyDownloadRowView BuildDependencyDownloadRow()
        {
            Border row = new Border();
            row.Margin = new Thickness(6f, 3f, 6f, 3f);
            row.Padding = new Thickness(10f, 7f, 10f, 7f);
            row.Background = new SolidColorBrush(PopupBodyColor);
            row.BorderBrush = new SolidColorBrush(PopupDividerColor);
            row.BorderThickness = new Thickness(1f);

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30f) });
            grid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(1f, GridUnitType.Star)
            });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(260f) });

            TextBlock glyph = new TextBlock();
            glyph.Text = "○";
            glyph.FontSize = 17f;
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            glyph.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(glyph, 0);
            grid.Children.Add(glyph);

            TextBlock name = new TextBlock();
            name.Text = UiText.Text("WorkshopItem2");
            name.FontSize = 14f;
            name.Foreground = new SolidColorBrush(PopupTextColor);
            name.TextWrapping = TextWrapping.Wrap;
            name.VerticalAlignment = VerticalAlignment.Center;
            name.Margin = new Thickness(6f, 0f, 10f, 0f);
            Grid.SetColumn(name, 1);
            grid.Children.Add(name);

            TextBlock status = new TextBlock();
            status.Text = UiText.Text("Queued2");
            status.FontSize = 12f;
            status.Foreground = new SolidColorBrush(
                new Color { R = 170, G = 175, B = 180, A = 255 });
            status.TextWrapping = TextWrapping.Wrap;
            status.VerticalAlignment = VerticalAlignment.Center;
            status.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(status, 2);
            grid.Children.Add(status);

            row.Child = grid;
            return new DependencyDownloadRowView(row, glyph, name, status);
        }

        private void RefreshDependencyDownloadRow(
            DependencyDownloadRowView row,
            DependencyDownloadItem item)
        {
            row.Name.Text = item.Name + "  [" + item.WorkshopId + "]";
            row.Status.Text = item.StatusText;

            switch (item.State)
            {
                case DependencyDownloadItemState.AlreadyInstalled:
                case DependencyDownloadItemState.Installed:
                    row.StateGlyph.Text = "✓";
                    row.StateGlyph.Foreground = new SolidColorBrush(
                        new Color { R = 112, G = 200, B = 130, A = 255 });
                    break;
                case DependencyDownloadItemState.Downloading:
                case DependencyDownloadItemState.Subscribing:
                    row.StateGlyph.Text = "↓";
                    row.StateGlyph.Foreground = new SolidColorBrush(
                        new Color { R = 255, G = 185, B = 176, A = 255 });
                    if (item.State == DependencyDownloadItemState.Downloading &&
                        item.BytesTotal > 0UL)
                    {
                        row.Status.Text = FormatDependencyProgress(item);
                    }
                    break;
                case DependencyDownloadItemState.Failed:
                    row.StateGlyph.Text = "!";
                    row.StateGlyph.Foreground = new SolidColorBrush(
                        new Color { R = 235, G = 90, B = 76, A = 255 });
                    break;
                case DependencyDownloadItemState.Discovering:
                    row.StateGlyph.Text = "…";
                    row.StateGlyph.Foreground = new SolidColorBrush(
                        new Color { R = 175, G = 181, B = 185, A = 255 });
                    break;
                default:
                    row.StateGlyph.Text = "○";
                    row.StateGlyph.Foreground = new SolidColorBrush(
                        new Color { R = 215, G = 76, B = 62, A = 255 });
                    break;
            }
        }

        private static float CalculateDependencyOverallProgress(DependencyDownloadJob job)
        {
            if (job.Items.Count == 0)
                return 0f;

            float total = 0f;
            foreach (DependencyDownloadItem item in job.Items)
                total += item.Progress01;
            return 100f * total / job.Items.Count;
        }

        private static string FormatDependencyProgress(DependencyDownloadItem item)
        {
            int percentage = (int)Math.Round(item.Progress01 * 100f);
            if (item.BytesTotal == 0UL)
                return percentage + "%";

            return percentage + "%  ·  " + FormatDependencyBytes(item.BytesDownloaded) +
                " / " + FormatDependencyBytes(item.BytesTotal);
        }

        private static string FormatDependencyBytes(ulong bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double value = bytes;
            int unit = 0;
            while (value >= 1024d && unit < units.Length - 1)
            {
                value /= 1024d;
                unit++;
            }

            return value.ToString(value >= 100d || unit == 0 ? "0" : "0.0") + " " + units[unit];
        }
    }
}
