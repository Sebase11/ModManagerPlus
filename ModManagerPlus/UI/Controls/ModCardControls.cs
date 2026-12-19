using Noesis;
using SeaPower;
using System;
using System.Collections.Generic;
using UnityEngine;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed class ModCardControls
    {
        private readonly ModCatalog _catalog;
        private readonly ModFilter _filter;
        private readonly Action _refresh;
        private WorkshopThumbLoader.Session? _thumbnails;

        internal ModLoadOrderInput LoadOrder { get; }
        internal ModContextMenu Menu { get; }
        internal IReadOnlyDictionary<string, object> Assets { get; }
        internal Action<IEnumerable<SearchDirectory>, bool> SetEnabled { get; }

        internal ModCardControls(ModCatalog catalog, ModFilter filter, ModLoadOrderInput order, ModContextMenu menu,
            IReadOnlyDictionary<string, object> assets, Action<IEnumerable<SearchDirectory>, bool> setEnabled, Action refresh)
        {
            _catalog = catalog;
            _filter = filter;
            _refresh = refresh;
            LoadOrder = order;
            Menu = menu;
            Assets = assets;
            SetEnabled = setEnabled;
        }

        internal void Attach(WorkshopThumbLoader.Session thumbnails) => _thumbnails = thumbnails;
        internal void Detach() => _thumbnails = null;

        internal CheckBox CreateModEnabledCheckBox(SearchDirectory dir, bool showName)
        {
            bool canEdit = IsLoadOrderEntry(dir);
            CheckBox chk = new CheckBox();
            chk.Content = showName ? dir.Name : string.Empty;
            chk.Foreground = new SolidColorBrush(Noesis.Colors.Azure);
            chk.FontSize = showName ? 20f : 14f;
            chk.IsChecked = dir.IsChecked;
            chk.IsEnabled = canEdit;
            if (!canEdit)
                chk.ToolTip = UiText.Text("UserDataAndBaseGameAreAlwaysActive");
            chk.VerticalAlignment = VerticalAlignment.Center;
            chk.Margin = showName ? new Thickness(5f, 0f, 5f, 0f) : new Thickness(2f, 0f, 2f, 0f);
            chk.Click += (s, e) =>
            {
                if (!IsLoadOrderEntry(dir))
                {
                    RestoreProtectedDirectoryState(dir);
                    chk.IsChecked = true;
                    return;
                }

                // Noesis toggles the visual before Click. Restore it if the native save failed.
                SetEnabled(new[] { dir }, chk.IsChecked ?? false);
                chk.IsChecked = dir.IsChecked;
            };
            return chk;
        }

        internal void InitializeCardThumbnail(EnrichedDirectory entry, Image thumb)
        {
            SearchDirectory dir = entry.Dir;
            if (Assets.TryGetValue("img_not_found", out object placeholder))
                thumb.Source = placeholder as ImageSource;

            if (!dir.IsSteam)
            {
                if (Assets.TryGetValue("local_mod", out object local)) thumb.Source = local as ImageSource;
                return;
            }
            // A reordered card needs a new wrapper, not another Steam download.
            if (entry.ThumbnailState == EnrichedDirectory.ThumbState.Loaded &&
                _thumbnails != null && _thumbnails.TryGetCachedTexture((ulong)dir.steamId, out var cached) && cached != null)
            {
                entry.ResolvedThumbnail = new TextureSource(cached);
                thumb.Source = entry.ResolvedThumbnail;
            }
            else if (entry.ThumbnailState != EnrichedDirectory.ThumbState.Loading)
                RequestCardDetails(entry);
        }

        internal void RequestCardDetails(EnrichedDirectory entry)
        {
            var session = _thumbnails;
            if (session == null) return;
            entry.ThumbnailState = EnrichedDirectory.ThumbState.Loading;
            session.LoadDetails((ulong)entry.Dir.steamId, texture =>
            {
                if (!ReferenceEquals(session, _thumbnails) || !_catalog.IsCurrent(entry)) return;
                entry.ThumbnailState = EnrichedDirectory.ThumbState.Failed;
                if (texture != null)
                {
                    entry.ResolvedThumbnail = new TextureSource(texture);
                    entry.ThumbnailState = EnrichedDirectory.ThumbState.Loaded;
                }
                _refresh();
            }, tags =>
            {
                if (!ReferenceEquals(session, _thumbnails) || !_catalog.IsCurrent(entry)) return;
                entry.SteamTags = tags;
                if (_filter.RequiredTags.Count > 0) _refresh();
            });
        }

        internal void Refresh(ModCardView cardView, EnrichedDirectory entry, int position)
        {
            if (cardView == null || entry == null)
                return;

            SearchDirectory dir = entry.Dir;
            RestoreProtectedDirectoryState(dir);
            bool canEdit = IsLoadOrderEntry(dir);
            cardView.EnabledCheckBox.IsChecked = dir.IsChecked;
            cardView.EnabledCheckBox.IsEnabled = canEdit;
            // Thumbnail/status refreshes must not overwrite an unfinished edit.
            if (!cardView.OrderInput.IsKeyboardFocusWithin || !canEdit)
                cardView.OrderInput.Text = position.ToString();
            cardView.OrderInput.IsEnabled = canEdit;
            cardView.OrderInput.IsReadOnly = !canEdit;
            AnchorChainBadge.Update(cardView.DllBadge, dir);
            if (cardView.Description != null)
                cardView.Description.Margin = new Thickness(0f, 0f, dir.IsDllMod ? 42f : 0f, 0f);

            ImageSource? thumbnail = null;
            if (dir.IsSteam)
            {
                thumbnail = entry.ResolvedThumbnail;
                if (thumbnail == null && Assets.TryGetValue("img_not_found", out object placeholder))
                    thumbnail = placeholder as ImageSource;
            }
            else if (Assets.TryGetValue("local_mod", out object localMod))
            {
                thumbnail = localMod as ImageSource;
            }

            cardView.Thumbnail.Source = thumbnail;
            Menu.RefreshPresetActions(dir, cardView.AddToActivePreset, cardView.RemoveFromActivePreset);
        }
    }
}
