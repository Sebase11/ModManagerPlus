using Noesis;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModManagerPlus.PopupColors;

namespace ModManagerPlus
{
    internal sealed partial class PresetWindow
    {
        /// <summary>
        /// Rebuilds the left-panel preset list. Called each time the overlay opens
        /// and also whenever the active preset changes (to keep row colours fresh).
        /// </summary>
        private void RefreshPresetOverlay()
        {
            if (_presetListPanel == null) return;
            _presetListPanel.Children.Clear();

            // Preserve the currently-selected preset reference across rebuilds.
            ModPreset? previousSelection = _selectedPresetInOverlay;
            _selectedPresetInOverlay = null;

            if (_presetDetailPanel != null) _presetDetailPanel.Children.Clear();
            if (_presetDetailTitle != null) _presetDetailTitle.Text = UiText.Text("SelectAPreset");
            if (_addCheckedBtnRef != null) _addCheckedBtnRef.IsEnabled = false;
            if (_exportSelectedPresetBtnRef != null) _exportSelectedPresetBtnRef.IsEnabled = false;
            if (_applySelectedPresetBtnRef != null)
            {
                _applySelectedPresetBtnRef.IsEnabled = false;
                _applySelectedPresetBtnRef.Content = UiText.Text("Activate");
            }

            List<ModPreset> presets = PresetManager.LoadAll();

            // PresetManager.LoadAll creates new objects. Rebind the active preset to the
            // canonical instance from this load so the detail panel and card actions never
            // edit separate snapshots of the same file.
            if (_activePreset != null)
            {
                ModPreset? canonicalActive = presets.FirstOrDefault(p =>
                    SamePresetPath(p.FilePath, _activePreset.FilePath));

                if (canonicalActive != null)
                {
                    _activePreset = canonicalActive;
                }
                else
                {
                    _activePreset = null;
                    _presetDirty = false;
                }

                UpdateActivePresetLabel();
            }

            if (presets.Count == 0)
            {
                TextBlock empty = new TextBlock();
                empty.Text = UiText.Text("NoPresetsFoundUseNewPresetBelowToCreate");
                empty.Foreground = new SolidColorBrush(PopupMutedTextColor);
                empty.FontSize = 13f;
                empty.TextWrapping = TextWrapping.Wrap;
                empty.Margin = new Thickness(0f, 6f, 0f, 0f);
                _presetListPanel.Children.Add(empty);
                return;
            }

            foreach (ModPreset preset in presets)
            {
                _presetListPanel.Children.Add(BuildPresetRow(preset));
            }

            // Re-select whichever preset was selected before, falling back to the active one.
            ModPreset? toSelect =
                presets.FirstOrDefault(p => SamePresetPath(p.FilePath, previousSelection?.FilePath)) ??
                presets.FirstOrDefault(p => SamePresetPath(p.FilePath, _activePreset?.FilePath));

            if (toSelect != null)
                SelectPresetInOverlay(toSelect);
        }

        /// <summary>
        /// Builds one left-panel row for a preset.
        /// </summary>
        private UIElement BuildPresetRow(ModPreset preset)
        {
            Border row = new Border();
            row.BorderThickness = new Thickness(1f);
            row.Padding = new Thickness(10f, 8f, 10f, 8f);
            row.Margin = new Thickness(0f, 4f, 0f, 4f);
            row.Cursor = Cursors.Hand;

            // Highlight the active preset with the shared muted window accent.
            bool isActive = SamePresetPath(_activePreset?.FilePath, preset.FilePath);
            row.Background = isActive
                ? new SolidColorBrush(new Noesis.Color { R = 55, G = 58, B = 61, A = 255 })
                : new SolidColorBrush(PopupPanelColor);
            row.BorderBrush = isActive
                ? new SolidColorBrush(PopupAccentColor)
                : new SolidColorBrush(PopupDividerColor);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel nameStack = new StackPanel { Orientation = Orientation.Vertical };
            nameStack.VerticalAlignment = VerticalAlignment.Center;

            TextBlock nameTb = new TextBlock();
            nameTb.Text = preset.Name;
            nameTb.FontSize = 17f;
            nameTb.Foreground = new SolidColorBrush(Noesis.Colors.White);
            nameTb.TextWrapping = TextWrapping.Wrap;
            nameStack.Children.Add(nameTb);

            TextBlock countTb = new TextBlock();
            countTb.Text = UiText.Format("ModS", preset.Mods.Count);
            countTb.FontSize = 12f;
            countTb.Foreground = new SolidColorBrush(new Noesis.Color { R = 180, G = 185, B = 190, A = 255 });
            nameStack.Children.Add(countTb);

            Grid.SetColumn(nameStack, 0);
            Grid.SetRow(nameStack, 0);
            g.Children.Add(nameStack);

            StackPanel buttonRow = new StackPanel { Orientation = Orientation.Horizontal };
            buttonRow.HorizontalAlignment = HorizontalAlignment.Right;
            buttonRow.Margin = new Thickness(0f, 8f, 0f, 0f);
            Grid.SetColumn(buttonRow, 0);
            Grid.SetRow(buttonRow, 1);

            // Load / Activate button
            Button loadBtn = new Button();
            loadBtn.Content = isActive ? UiText.Text("Disable") : UiText.Text("Activate");
            loadBtn.Padding = new Thickness(9f, 4f, 9f, 4f);
            loadBtn.FontSize = 12f;
            loadBtn.VerticalAlignment = VerticalAlignment.Center;
            loadBtn.Click += (s, e) =>
            {
                if (isActive)
                    SetActivePreset(null);
                else
                    ApplyPreset(preset);
                // RefreshPresetOverlay is already called by SetActivePreset → ApplyPreset chain.
            };
            buttonRow.Children.Add(loadBtn);

            // Rename button
            Button renameBtn = new Button();
            renameBtn.Content = UiText.Text("Rename");
            renameBtn.Padding = new Thickness(8f, 4f, 8f, 4f);
            renameBtn.Margin = new Thickness(6f, 0f, 0f, 0f);
            renameBtn.FontSize = 12f;
            renameBtn.VerticalAlignment = VerticalAlignment.Center;
            renameBtn.Click += (s, e) =>
            {
                ShowNameInputPopup(UiText.Text("RenamePreset"), preset.Name, newName =>
                {
                    string oldName = preset.Name;
                    string oldPath = preset.FilePath;
                    bool wasActive = _activePreset == preset ||
                                     SamePresetPath(_activePreset?.FilePath, oldPath);

                    preset.Name = newName;
                    string? newPath = PresetManager.Save(preset);
                    if (string.IsNullOrEmpty(newPath))
                    {
                        preset.Name = oldName;
                        preset.FilePath = oldPath;
                        SetPresetFooterStatus(PresetManager.LastError);
                        return;
                    }

                    if (wasActive)
                        _activePreset = preset;

                    RefreshPresetOverlay();
                });
            };
            buttonRow.Children.Add(renameBtn);

            // Delete button
            Button delBtn = new Button();
            delBtn.Content = UiText.Text("Delete");
            delBtn.Padding = new Thickness(8f, 4f, 8f, 4f);
            delBtn.Margin = new Thickness(6f, 0f, 0f, 0f);
            delBtn.FontSize = 12f;
            delBtn.VerticalAlignment = VerticalAlignment.Center;
            delBtn.Click += (s, e) =>
            {
                try
                {
                    if (!PresetManager.Delete(preset))
                    { SetPresetFooterStatus(PresetManager.LastError); return; }
                    if (SamePresetPath(_activePreset?.FilePath, preset.FilePath))
                        SetActivePreset(null);
                    Debug.Log("[ModManagerPlus] Deleted preset: " + preset.FilePath);
                    RefreshPresetOverlay();
                }
                catch (Exception ex)
                {
                    Debug.LogError("[ModManagerPlus] Failed to delete preset: " + ex);
                }
            };
            buttonRow.Children.Add(delBtn);
            g.Children.Add(buttonRow);

            row.Child = g;

            // Clicking anywhere on the row selects it (shows mods in right panel)
            row.MouseLeftButtonDown += (s, e) => SelectPresetInOverlay(preset);

            return row;
        }

        /// <summary>
        /// Selects a preset in the overlay: highlights its row and populates the right panel.
        /// </summary>
        private void SelectPresetInOverlay(ModPreset preset)
        {
            _selectedPresetInOverlay = preset;
            if (_addCheckedBtnRef != null) _addCheckedBtnRef.IsEnabled = true;
            if (_exportSelectedPresetBtnRef != null) _exportSelectedPresetBtnRef.IsEnabled = true;
            if (_applySelectedPresetBtnRef != null)
            {
                bool isActive = SamePresetPath(_activePreset?.FilePath, preset.FilePath);
                _applySelectedPresetBtnRef.Content = isActive ? UiText.Text("Active") : UiText.Text("Activate");
                _applySelectedPresetBtnRef.IsEnabled = !isActive;
            }
            RefreshPresetDetail(preset);
        }

        /// <summary>
        /// Rebuilds the right-panel mod list for a given preset.
        /// </summary>
        private void RefreshPresetDetail(ModPreset preset)
        {
            if (_presetDetailPanel == null) return;
            _presetDetailPanel.Children.Clear();

            if (_presetDetailTitle != null)
                _presetDetailTitle.Text = UiText.Format("PresetDetailTitle", preset.Name, preset.Mods.Count);

            if (preset.Mods.Count == 0)
            {
                TextBlock empty = new TextBlock();
                empty.Text = UiText.Text("NoModsInThisPresetYet");
                empty.FontSize = 12f;
                empty.Foreground = new SolidColorBrush(new Noesis.Color { R = 160, G = 160, B = 160, A = 255 });
                empty.Margin = new Thickness(0f, 4f, 0f, 0f);
                _presetDetailPanel.Children.Add(empty);
                return;
            }

            foreach (PresetModEntry mod in preset.Mods
                .OrderBy(m => m.LoadOrder > 0 ? m.LoadOrder : int.MaxValue)
                .ToList())
            {
                PresetModEntry captured = mod;
                _presetDetailPanel.Children.Add(BuildModDetailRow(preset, captured));
            }
        }

        /// <summary>
        /// One row in the right panel: thumbnail + mod name + source badge + remove button.
        /// </summary>
        private UIElement BuildModDetailRow(ModPreset preset, PresetModEntry mod)
        {
            Border row = new Border();
            row.Background = new SolidColorBrush(PopupPanelColor);
            row.BorderBrush = new SolidColorBrush(PopupDividerColor);
            row.BorderThickness = new Thickness(1f);
            row.Padding = new Thickness(10f, 8f, 10f, 8f);
            row.Margin = new Thickness(0f, 5f, 0f, 5f);
            row.MinHeight = 112f;

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100f) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12f) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10f) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border thumbFrame = new Border();
            thumbFrame.Width = 96f;
            thumbFrame.Height = 96f;
            thumbFrame.Background = new SolidColorBrush(new Noesis.Color { R = 20, G = 22, B = 24, A = 255 });
            thumbFrame.BorderBrush = new SolidColorBrush(new Noesis.Color { R = 85, G = 90, B = 96, A = 255 });
            thumbFrame.BorderThickness = new Thickness(1f);
            thumbFrame.Padding = new Thickness(2f);
            thumbFrame.VerticalAlignment = VerticalAlignment.Top;

            Image thumb = new Image();
            thumb.Width = 92f;
            thumb.Height = 92f;
            ImageSource? presetThumb = GetPresetModThumbnail(mod);
            if (presetThumb != null)
                thumb.Source = presetThumb;
            thumbFrame.Child = thumb;
            Grid.SetColumn(thumbFrame, 0);
            g.Children.Add(thumbFrame);

            StackPanel infoStack = new StackPanel { Orientation = Orientation.Vertical };
            infoStack.VerticalAlignment = VerticalAlignment.Center;

            TextBlock nameTb = new TextBlock();
            string modName = mod.Name ?? (mod.IsSteam ? UiText.Format("Workshop", mod.SteamId) : UiText.Text("Unknown"));
            nameTb.Text = modName;
            nameTb.FontSize = 17f;
            nameTb.Foreground = new SolidColorBrush(Noesis.Colors.White);
            nameTb.TextWrapping = TextWrapping.Wrap;
            infoStack.Children.Add(nameTb);

            TextBlock orderTb = new TextBlock();
            orderTb.Text = mod.LoadOrder > 0 ? UiText.Format("LoadOrder", mod.LoadOrder) : UiText.Text("LoadOrderNotSet");
            orderTb.FontSize = 12f;
            orderTb.Foreground = new SolidColorBrush(new Noesis.Color { R = 180, G = 185, B = 190, A = 255 });
            orderTb.Margin = new Thickness(0f, 4f, 0f, 0f);
            infoStack.Children.Add(orderTb);

            Image sourceIcon = new Image();
            sourceIcon.Width = 28f;
            sourceIcon.Height = 28f;
            sourceIcon.Margin = new Thickness(0f, 6f, 0f, 0f);
            sourceIcon.HorizontalAlignment = HorizontalAlignment.Left;
            sourceIcon.ToolTip = mod.IsSteam
                ? UiText.Text("ThisModIsFromTheSteamWorkshop")
                : UiText.Text("ThisModIsFromALocalFolder");
            if (mod.IsSteam)
            {
                if (_assets.TryGetValue("steam", out object steam))
                    sourceIcon.Source = steam as ImageSource;
            }
            else
            {
                if (_assets.TryGetValue("local", out object local))
                    sourceIcon.Source = local as ImageSource;
            }
            infoStack.Children.Add(sourceIcon);
            Grid.SetColumn(infoStack, 2);
            g.Children.Add(infoStack);

            // Remove button
            Button removeBtn = new Button();
            removeBtn.Content = UiText.Text("Remove");
            removeBtn.Padding = new Thickness(10f, 5f, 10f, 5f);
            removeBtn.FontSize = 12f;
            removeBtn.VerticalAlignment = VerticalAlignment.Center;
            removeBtn.Click += (s, e) =>
            {
                ModPreset previous = PresetIniCodec.Clone(preset);
                preset.Mods.Remove(mod);
                if (!SavePresetEdit(preset, previous)) return;
                Debug.Log($"[ModManagerPlus] Removed '{mod.Name}' from preset '{preset.Name}'.");

                // If this was the active preset, keep active preset in sync
                if (SamePresetPath(_activePreset?.FilePath, preset.FilePath))
                    _activePreset = preset;

                RefreshPresetDetail(preset);

                // Update the mod count in the left panel without a full rebuild
                RefreshPresetOverlay();
            };
            Grid.SetColumn(removeBtn, 4);
            g.Children.Add(removeBtn);

            row.Child = g;
            return row;
        }

        private ImageSource? GetPresetModThumbnail(PresetModEntry mod)
        {
            if (mod == null) return null;

            if (mod.IsSteam && _thumbnails != null && _thumbnails.TryGetCachedTexture(mod.SteamId, out var texture) && texture != null)
                return new TextureSource(texture);
            if (mod.IsSteam && _assets.TryGetValue("img_not_found", out object placeholder))
                return placeholder as ImageSource;

            if (!mod.IsSteam && _assets.TryGetValue("local_mod", out object local))
                return local as ImageSource;

            return null;
        }
    }
}
