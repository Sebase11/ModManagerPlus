using Noesis;
using SeaPower;
using Steamworks;
using System.Collections.Generic;
using UnityEngine;
using static ModManagerPlus.PopupColors;

namespace ModManagerPlus
{
    internal sealed partial class ModInfoWindow
    {
        private readonly StackPanel _dependencyList = new StackPanel();
        private TextBlock _dependencyMessage = null!;
        private ScrollViewer _dependencyViewport = null!;
        private WorkshopInfoRequest? _dependencyRequest;
        private float _nextDependencyCheck;
        private sealed class DependencyRow
        {
            public Image Image = null!;
            public Border Frame = null!;
            public TextBlock Name = null!;
            public TextBlock Status = null!;
            public TextBlock ImageStatus = null!;
            public bool HasThumbnail;
        }
        private readonly Dictionary<ulong, DependencyRow> _dependencyRows = new Dictionary<ulong, DependencyRow>();

        private void InitializeDependencyList(StackPanel left, ScrollViewer viewport)
        {
            _dependencyViewport = viewport;
            viewport.CanContentScroll = false;
            viewport.ScrollChanged += (s, e) => PumpInlineImages();
            _dependencyMessage = InfoText(UiText.Text("CheckingWorkshopDetails"), 11f, muted: true);
            if (!_entry.Dir.IsSteam) return;
            left.Children.Add(InfoText(UiText.Text("Dependencies"), 14f));
            left.Children.Add(InfoText(UiText.Text("DependencyListHint"), 11f, muted: true));
            left.Children.Add(_dependencyMessage);
            left.Children.Add(_dependencyList);
        }

        private void ShowDependencies(WorkshopInfo info)
        {
            if (info.TooManyDependencies)
            {
                _dependencyMessage.Text = UiText.Format("DependencyListTooLarge", WorkshopDependencyIds.Limit); return;
            }
            if (!info.DependenciesAvailable)
            {
                _dependencyMessage.Text = UiText.Text("DependencyListUnavailable"); return;
            }
            if (info.Dependencies.Count == 0)
            {
                _dependencyMessage.Text = UiText.Text("NoWorkshopDependencies"); return;
            }
            foreach (ulong id in info.Dependencies) AddDependencyRow(id);
            RefreshDependencyStates();
            _dependencyRequest = _loader.LoadDependencies(info.Dependencies, (items, error) =>
            {
                if (_closed) return;
                _dependencyMessage.Text = error;
                foreach (var item in items)
                {
                    if (!_dependencyRows.TryGetValue(item.Id, out var row)) continue;
                    if (!string.IsNullOrWhiteSpace(item.Title)) row.Name.Text = item.Title;
                    else row.Name.ToolTip = UiText.Text("DependencyListUnavailable");
                    if (item.PreviewUrl.Length > 0 && !row.HasThumbnail)
                        QueueInfoImage(row.Image, item.PreviewUrl, row.ImageStatus, row.Frame,
                            _dependencyViewport, 128 * 128);
                }
                PumpInlineImages();
            });
        }

        private void AddDependencyRow(ulong id)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68f) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            var row = new DependencyRow
            {
                Image = new Image { Width = 60f, Height = 60f, Stretch = Stretch.Uniform },
                Name = InfoText(UiText.Format("WorkshopItem", id), 13f),
                Status = InfoText(UiText.Text("DependencyInstallUnknown"), 11f, muted: true),
                ImageStatus = InfoText(string.Empty, 10f, muted: true)
            };
            foreach (var entry in _catalog.Entries.Values)
                if (entry.Dir.IsSteam && (ulong)entry.Dir.steamId == id)
                {
                    row.Name.Text = entry.Dir.Name;
                    row.Image.Source = entry.ResolvedThumbnail;
                    break;
                }
            if (row.Image.Source == null && _thumbnails.TryGetCachedTexture(id, out var cached) && cached != null)
                row.Image.Source = new TextureSource(cached); // Shared cache owns this texture.
            row.HasThumbnail = row.Image.Source != null;
            if (!row.HasThumbnail && _assets.TryGetValue("img_not_found", out var placeholder))
                row.Image.Source = placeholder as ImageSource;
            grid.Children.Add(row.Image);
            var text = new StackPanel();
            text.Children.Add(row.Name); text.Children.Add(row.Status); text.Children.Add(row.ImageStatus);
            Grid.SetColumn(text, 1); grid.Children.Add(text);
            row.Frame = new Border { Child = grid, MinHeight = 68f, Padding = new Thickness(4f),
                Margin = new Thickness(0f, 2f, 0f, 3f), Background = new SolidColorBrush(PopupPanelColor),
                ToolTip = UiText.Format("WorkshopID", id) };
            // Read-only: clicking opens the Workshop page, never enables/subscribes.
            row.Name.Foreground = new SolidColorBrush(ModInfoAccentColor);
            row.Name.MouseLeftButtonUp += (s, e) =>
            { OpenLink("https://steamcommunity.com/sharedfiles/filedetails/?id=" + id); e.Handled = true; };
            _dependencyRows.Add(id, row); _dependencyList.Children.Add(row.Frame);
        }

        private void RefreshDependencyStates()
        {
            if (_closed || _dependencyRows.Count == 0 || Time.realtimeSinceStartup < _nextDependencyCheck) return;
            _nextDependencyCheck = Time.realtimeSinceStartup + 1f;
            foreach (var pair in _dependencyRows)
            {
                bool detected = false;
                foreach (var dir in _catalog.Directories)
                        if (dir.IsSteam && (ulong)dir.steamId == pair.Key) { detected = true; break; }
                bool steamKnown = false, installed = false, needsUpdate = false;
                try
                {
                    if (SteamManager.Initialized)
                    {
                        var state = (EItemState)SteamUGC.GetItemState(new PublishedFileId_t(pair.Key));
                        steamKnown = true;
                        installed = state.HasFlag(EItemState.k_EItemStateInstalled);
                        needsUpdate = state.HasFlag(EItemState.k_EItemStateNeedsUpdate);
                    }
                }
                catch { /* Keep the detected/unknown state when Steam is unavailable. */ }
                string text = WorkshopDependencyState.Get(detected, steamKnown, installed, needsUpdate) switch
                {
                    WorkshopDependencyInstallation.Installed => UiText.Text("AlreadyInstalled"),
                    WorkshopDependencyInstallation.UpdateAvailable => UiText.Text("DependencyInstalledUpdate"),
                    WorkshopDependencyInstallation.Missing => UiText.Text("DependencyNotInstalled"),
                    _ => UiText.Text("DependencyInstallUnknown")
                };
                if (pair.Value.Status.Text != text) pair.Value.Status.Text = text;
            }
        }
    }
}
