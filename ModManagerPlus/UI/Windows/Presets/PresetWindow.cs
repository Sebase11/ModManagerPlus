using Noesis;
using SeaPower;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SeapowerUI.ViewModels;
using UnityEngine;
using Path = System.IO.Path;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed partial class PresetWindow
    {
        private readonly ModMenuViewModel _vm;
        private readonly LoadOrderService _order;
        private readonly Grid _host;
        private readonly IReadOnlyDictionary<string, object> _assets;
        private readonly Action _resetOrderBaseline;
        private readonly Action _refreshCards;
        private readonly Action _scheduleRepopulate;
        private WorkshopThumbLoader.Session? _thumbnails;
        private WorkshopInfoRequest? _menuRequests;
        private readonly TextBlock _activePresetLabel;
        private ModPreset? _activePreset;
        private bool _presetDirty;
        private ModPreset? _selectedPresetInOverlay;

        internal Border Root { get; }
        internal ModPreset? Active => _activePreset;

        internal PresetWindow(ModMenuViewModel vm, LoadOrderService order, Grid host, TextBlock activePresetLabel,
            IReadOnlyDictionary<string, object> assets, Action resetOrderBaseline, Action refreshCards, Action scheduleRepopulate)
        {
            _vm = vm;
            _order = order;
            _host = host;
            _activePresetLabel = activePresetLabel;
            _assets = assets;
            _resetOrderBaseline = resetOrderBaseline;
            _refreshCards = refreshCards;
            _scheduleRepopulate = scheduleRepopulate;
            Root = BuildPresetOverlay();
        }

        internal void Attach(WorkshopThumbLoader.Session thumbnails, WorkshopInfoRequest requests)
        {
            _thumbnails = thumbnails;
            _menuRequests = requests;
            if (Root.Visibility == Visibility.Visible) RefreshPresetOverlay();
        }

        internal void Detach()
        {
            _presetDetailPanel.Children.Clear();
            _thumbnails = null;
            _menuRequests = null;
        }

        internal void Toggle()
        {
            if (Root.Visibility == Visibility.Visible)
            {
                Root.Visibility = Visibility.Collapsed;
                return;
            }
            RefreshPresetOverlay();
            Root.Visibility = Visibility.Visible;
        }

        internal void RefreshActiveDetails()
        {
            if (_activePreset != null && _selectedPresetInOverlay == _activePreset)
                RefreshPresetDetail(_activePreset);
        }

        internal void SetActivePreset(ModPreset? preset)
        {
            _resetOrderBaseline();
            _activePreset = preset;
            _presetDirty = false;
            UpdateActivePresetLabel();
            _refreshCards();

            // Always rebuild the preset list so row colours are in sync,
            // regardless of whether the overlay is currently open.
            if (_presetListPanel != null)
                RefreshPresetOverlay();
        }

        private static bool SamePresetPath(string? left, string? right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
                return false;
            if (left.StartsWith("native-profile:", StringComparison.Ordinal) || right.StartsWith("native-profile:", StringComparison.Ordinal))
                return string.Equals(left, right, StringComparison.Ordinal);

            try
            {
                return string.Equals(
                    Path.GetFullPath(left),
                    Path.GetFullPath(right),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
            }
        }

        private void UpdateActivePresetLabel()
        {
            if (_activePresetLabel == null) return;
            if (_activePreset == null)
            {
                _activePresetLabel.Visibility = Visibility.Collapsed;
                _activePresetLabel.Text = "";
            }
            else
            {
                string dirty = _presetDirty ? " *" : "";
                _activePresetLabel.Text = UiText.Format("ActivePreset", _activePreset.Name, dirty);
                _activePresetLabel.Visibility = Visibility.Visible;
            }
        }

        /// <summary>
        /// Checks whether a given SearchDirectory is a member of the active preset.
        /// </summary>
        internal bool IsInActivePreset(SearchDirectory dir)
        {
            if (_activePreset == null) return false;
            return _activePreset.Mods.Any(m => PresetManager.Matches(m, dir));
        }

        /// <summary>
        /// Adds a mod to the active preset and saves immediately.
        /// </summary>
        internal void AddToActivePreset(SearchDirectory dir)
        {
            if (_activePreset == null) return;
            if (!IsLoadOrderEntry(dir)) return;
            if (IsInActivePreset(dir)) return;
            ModPreset previous = PresetIniCodec.Clone(_activePreset);

            PresetManager.SetModEnabled(_activePreset, dir, _order.Position(dir), true);
            if (!SavePresetEdit(_activePreset, previous)) return;
            Debug.Log($"[ModManagerPlus] Added '{dir.Name}' to active preset '{_activePreset.Name}'.");

            RefreshActiveDetails();
        }

        /// <summary>
        /// Removes a mod from the active preset and saves immediately.
        /// </summary>
        internal void RemoveFromActivePreset(SearchDirectory dir)
        {
            if (_activePreset == null) return;
            if (!IsLoadOrderEntry(dir)) return;

            ModPreset previous = PresetIniCodec.Clone(_activePreset);
            if (IsInActivePreset(dir) && PresetManager.SetModEnabled(_activePreset, dir, _order.Position(dir), false))
            {
                if (!SavePresetEdit(_activePreset, previous)) return;
                Debug.Log($"[ModManagerPlus] Removed '{dir.Name}' from active preset '{_activePreset.Name}'.");

                RefreshActiveDetails();
            }
        }

        private bool SavePresetEdit(ModPreset preset, ModPreset previous)
        {
            if (PresetManager.Save(preset) != null) return true;
            preset.Mods = previous.Mods;
            preset.DisabledMods = previous.DisabledMods;
            if (SamePresetPath(_selectedPresetInOverlay?.FilePath, preset.FilePath)) RefreshPresetDetail(preset);
            SetPresetFooterStatus(PresetManager.LastError);
            return false;
        }

        /// <summary>
        /// Checks all mods whose SteamId or Name match a preset entry,
        /// unchecks everything else, then sets this as the active preset.
        /// </summary>
        private void ApplyPreset(ModPreset preset)
        {
            if (_vm == null) return;
            var protectedRows = _vm.Directories.Select((dir, index) => (Dir: dir, Index: index))
                .Where(x => IsProtectedDirectory(x.Dir)).ToList();
            try
            {
                if (string.IsNullOrEmpty(preset.NativeProfileName) && PresetManager.Save(preset) == null)
                    throw new IOException(PresetManager.LastError);
                // Applying a profile must not immediately rewrite it just because
                // missing mods make the installed positions collapse.
                if (!Singleton<FileManager>.Instance.ApplyLoadOrderProfile(preset.NativeProfileName, _vm.Directories))
                    throw new IOException(UiText.Text("TheNativeLoadOrderProfileCouldNotBeLoaded"));
                _vm.ProfileName = preset.NativeProfileName;
                int matched = preset.Mods.Count(m => _vm.Directories.Any(d => IsLoadOrderEntry(d) && PresetManager.Matches(m, d)));
                Debug.Log($"[ModManagerPlus] Native preset '{preset.Name}' applied — {matched}/{preset.Mods.Count} mods matched.");
                SetActivePreset(preset);
            }
            catch (Exception ex)
            {
                SetPresetFooterStatus(ex.Message);
                Debug.LogError("[ModManagerPlus] ApplyPreset failed: " + ex);
            }
            finally
            {
                foreach (var row in protectedRows)
                {
                    row.Dir.IsChecked = true;
                    int current = _vm.Directories.IndexOf(row.Dir);
                    if (current >= 0 && current != row.Index)
                        _vm.Directories.Move(current, Math.Min(row.Index, _vm.Directories.Count - 1));
                }
                _resetOrderBaseline();
                _scheduleRepopulate();
            }
        }

        internal void UpdateActivePresetLoadOrders()
        {
            if (_activePreset == null || _vm == null) return;

            ModPreset previous = PresetIniCodec.Clone(_activePreset);
            if (PresetManager.ApplyInstalledOrder(_activePreset, _order.Entries()))
            {
                if (!SavePresetEdit(_activePreset, previous)) return;
                _presetDirty = true;
                UpdateActivePresetLabel();
            }
        }
    }
}
