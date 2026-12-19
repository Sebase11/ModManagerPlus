using SeaPower;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed partial class PresetWindow
    {
        private void StartCreateEmptyPreset()
        {
            ShowNameInputPopup(
                UiText.Text("NewPreset"),
                UiText.Text("NewPreset"),
                name =>
                {
                    var preset = new ModPreset { Name = name };
                    if (string.IsNullOrEmpty(PresetManager.Save(preset)))
                    { SetPresetFooterStatus(PresetManager.LastError); return; }

                    _selectedPresetInOverlay = preset;
                    RefreshPresetOverlay();
                });
        }

        /// <summary>
        /// Shows a small name-entry popup, then saves a preset containing
        /// all currently checked mods.
        /// </summary>
        internal void StartSavePresetFromEnabled()
        {
            if (_vm == null) return;

            var checkedDirs = _vm.Directories.Where(d => d.IsChecked && IsLoadOrderEntry(d)).ToList();
            if (checkedDirs.Count == 0)
            {
                Debug.Log("[ModManagerPlus] No checked mods to save as preset.");
                return;
            }

            ShowNameInputPopup(UiText.Text("SaveEnabledModsAsPreset"),
                defaultName: UiText.Text("MyPreset"),
                onConfirm: name =>
                {
                    var preset = new ModPreset { Name = name };
                    foreach (SearchDirectory dir in checkedDirs)
                    {
                        preset.Mods.Add(new PresetModEntry
                        {
                            IsSteam = dir.IsSteam,
                            SteamId = dir.IsSteam ? (ulong)dir.steamId : 0UL,
                            Name = dir.Name,
                            DirectoryName = dir.DirectoryInfo.Name,
                            LoadOrder = _order.Position(dir)
                        });
                    }
                    if (PresetManager.Save(preset) == null)
                    { SetPresetFooterStatus(PresetManager.LastError); return; }
                    Debug.Log($"[ModManagerPlus] Preset '{name}' saved with {preset.Mods.Count} mods.");
                });
        }

        /// <summary>
        /// Fetches the Steam Workshop dependencies for <paramref name="dir"/>,
        /// then saves a preset with that mod + all its children.
        /// </summary>
        internal void StartSavePresetFromModWithDeps(SearchDirectory dir)
        {
            ShowNameInputPopup(UiText.Text("SaveModDependenciesAsPreset"),
                defaultName: dir.Name ?? UiText.Text("MyPreset"),
                onConfirm: name =>
                {
                    WorkshopThumbLoader.Instance.StartCoroutine(
                        FetchDepsAndSave((ulong)dir.steamId, dir, name));
                });
        }

        private IEnumerator FetchDepsAndSave(ulong workshopId, SearchDirectory rootDir, string presetName)
        {
            var query = new SteamDetailsQuery();
            var lifetime = _menuRequests;
            if (lifetime == null) yield break;
            var depIds = new List<ulong>();
            yield return query.RunItem(workshopId, SteamDetailsQuery.RequireChildren,
                (handle, details) => depIds.AddRange(SteamDetailsQuery.ReadChildren(handle, details)), lifetime);
            if (lifetime.Cancelled || !ReferenceEquals(lifetime, _menuRequests)) yield break;
            if (!query.Succeeded)
            {
                if (!string.IsNullOrEmpty(query.Error))
                {
                    SetPresetFooterStatus(query.Error);
                    Debug.LogWarning("[ModManagerPlus] Dependency preset not saved: " + query.Error);
                }
                yield break;
            }
            var preset = new ModPreset { Name = presetName };

            // Add the root mod first
            preset.Mods.Add(new PresetModEntry
            {
                IsSteam = rootDir.IsSteam,
                SteamId = rootDir.IsSteam ? (ulong)rootDir.steamId : 0UL,
                Name = rootDir.Name,
                DirectoryName = rootDir.DirectoryInfo.Name,
                LoadOrder = _order.Position(rootDir)
            });

            // For each dependency, try to find a matching SearchDirectory by steamId.
            // If not found in the current list, still record it by ID so the preset
            // is self-describing (user can find it in the workshop later).
            foreach (ulong depId in depIds)
            {
                SearchDirectory? match = _vm.Directories.FirstOrDefault(
                    d => d.IsSteam && (ulong)d.steamId == depId);

                if (match != null)
                {
                    preset.Mods.Add(new PresetModEntry
                    {
                        IsSteam = true,
                        SteamId = depId,
                        Name = match.Name,
                        DirectoryName = match.DirectoryInfo.Name,
                        LoadOrder = _order.Position(match)
                    });
                }
                else
                {
                    // Record by Steam ID alone — name is unknown until subscribed
                    preset.Mods.Add(new PresetModEntry
                    {
                        IsSteam = true,
                        SteamId = depId,
                        Name = UiText.Format("Workshop", depId),
                        LoadOrder = preset.Mods.Select(m => m.LoadOrder).DefaultIfEmpty(0).Max() + 1
                    });
                }
            }

            if (PresetManager.Save(preset) == null)
            { SetPresetFooterStatus(PresetManager.LastError); yield break; }
            Debug.Log($"[ModManagerPlus] Preset '{presetName}' saved — root + {depIds?.Count ?? 0} dep(s).");
        }

        /// <summary>
        /// Spawns a small modal-style name-input overlay on top of the custom pane.
        /// Calls <paramref name="onConfirm"/> with the entered name, then removes itself.
        /// </summary>
        private void ShowNameInputPopup(string title, string defaultName, Action<string> onConfirm)
        {
            TextInputWindow.Show(_host,
                title,
                UiText.Text("PresetName"),
                defaultName,
                UiText.Text("Save"),
                allowEmpty: false,
                onConfirm: enteredName =>
                {
                    string normalized = enteredName.Trim();
                    onConfirm?.Invoke(string.IsNullOrEmpty(normalized)
                        ? defaultName
                        : normalized);
                });
        }
    }
}
