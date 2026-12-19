using Noesis;
using SeaPower;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModManagerPlus
{
    internal sealed partial class ModMenuController
    {
        private Border _tagOverlay = null!;
        private PresetWindow _presets = null!;
        private DependencyDownloadWindow _downloads = null!;
        private ModInfoWindow? _activeModInfo;

        private void RegisterOverlays(Grid root, Grid content, Button tagFilter, TextBlock activeLabel)
        {
            _tagOverlay = TagFilterWindow.Build(_filter, tagFilter, () => ScheduleFilterRefresh(0.04f));
            tagFilter.Click += (s, e) => ToggleTags();
            _presets = new PresetWindow(_vm, _order, root, activeLabel, assets,
                ResetLoadOrderBaseline, RefreshCards, ScheduleRepopulate);
            _presets.Attach(_thumbnails, _menuRequests);
            _downloads = new DependencyDownloadWindow(assets, ActivateDownloadedDependencies);
            _downloads.Attach(_thumbnails);

            AddOverlay(content, _tagOverlay, 100);
            AddOverlay(content, _presets.Root, 200);
            AddOverlay(content, _downloads.Root, 220);
        }

        private static void AddOverlay(Grid content, Border overlay, int zIndex)
        {
            Grid.SetRow(overlay, 2);
            Grid.SetRowSpan(overlay, 2);
            Panel.SetZIndex(overlay, zIndex);
            content.Children.Add(overlay);
        }

        private void ToggleTags()
        {
            _tagOverlay.Visibility = _tagOverlay.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
            _presets.Root.Visibility = Visibility.Collapsed;
            _downloads.Root.Visibility = Visibility.Collapsed;
        }

        private void TogglePresets()
        {
            _presets.Toggle();
            _tagOverlay.Visibility = Visibility.Collapsed;
            _downloads.Root.Visibility = Visibility.Collapsed;
        }

        private void OpenDependencyDownload(EnrichedDirectory entry)
        {
            if (!entry.Dir.IsSteam) return;
            _tagOverlay.Visibility = Visibility.Collapsed;
            _presets.Root.Visibility = Visibility.Collapsed;
            _downloads.Open(entry);
        }

        private void ShowModInfo(EnrichedDirectory entry)
        {
            if (_compactViewEnabled)
            {
                _list?.SelectCompactMod(entry);
                return;
            }
            if (!(_customPane is Grid host)) return;
            OpenModInfo(entry, host, embedded: false);
        }

        private void OpenModInfo(EnrichedDirectory entry, Grid host, bool embedded)
        {
            _activeModInfo?.Close();
            var session = new ModInfoWindow(host, entry, embedded, WorkshopInfoLoader.Instance,
                _thumbnails, _catalog, assets, OnModInfoClosed);
            _activeModInfo = session;
            session.Open();
        }

        private void OnModInfoClosed(ModInfoWindow window)
        {
            if (ReferenceEquals(_activeModInfo, window)) _activeModInfo = null;
        }
    }
}
