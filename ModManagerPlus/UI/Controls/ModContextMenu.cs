using Noesis;
using SeaPower;
using SeapowerUI.ViewModels;
using System;
using System.Collections.Generic;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed class ModContextMenu
    {
        private readonly ModMenuViewModel _vm;
        private readonly PresetWindow _presets;
        private readonly Action<IEnumerable<SearchDirectory>, bool> _setEnabled;
        private readonly Action<EnrichedDirectory> _showInfo;
        private readonly Action<EnrichedDirectory> _download;

        internal ModContextMenu(ModMenuViewModel vm, PresetWindow presets,
            Action<IEnumerable<SearchDirectory>, bool> setEnabled, Action<EnrichedDirectory> showInfo,
            Action<EnrichedDirectory> download)
        {
            _vm = vm;
            _presets = presets;
            _setEnabled = setEnabled;
            _showInfo = showInfo;
            _download = download;
        }

        internal ContextMenu Create(EnrichedDirectory entry, out MenuItem add, out MenuItem remove,
            Action<ContextMenu, MenuItem, EnrichedDirectory>? addBatchActions = null)
        {
            SearchDirectory dir = entry.Dir;
            bool canEdit = IsLoadOrderEntry(dir);
            Noesis.ContextMenu menu = new Noesis.ContextMenu();

            MenuItem moreInfo = new MenuItem();
            moreInfo.Header = UiText.Text("ShowMoreInfo");
            moreInfo.Click += (s, e) => _showInfo(entry);
            menu.Items.Add(moreInfo);

            MenuItem openFolder = new MenuItem();
            openFolder.Header = UiText.Text("OpenFolder");
            openFolder.Command = _vm.OpenFolderCommand;
            openFolder.CommandParameter = dir;

            menu.Items.Add(openFolder);
            menu.Items.Add(new Separator());

            AddSelectionMenu(menu, entry, addBatchActions);
            AddLoadOrderMenu(menu, dir, canEdit);
            if (dir.IsSteam) AddDependencyMenu(menu, entry);
            AddPresetMenu(menu, dir, out add, out remove);
            return menu;
        }

        private void AddSelectionMenu(ContextMenu menu, EnrichedDirectory entry,
            Action<ContextMenu, MenuItem, EnrichedDirectory>? addBatchActions)
        {
            MenuItem selectAll = new MenuItem();
            selectAll.Header = UiText.Text("SelectAll");
            selectAll.Click += (s, e) => _setEnabled(_vm.Directories, true);

            MenuItem selectNone = new MenuItem();
            selectNone.Header = UiText.Text("SelectNone");
            selectNone.Click += (s, e) => _setEnabled(_vm.Directories, false);

            MenuItem selectionMenu = new MenuItem();
            selectionMenu.Header = UiText.Text("Selection");
            addBatchActions?.Invoke(menu, selectionMenu, entry);
            selectionMenu.Items.Add(selectAll);
            selectionMenu.Items.Add(selectNone);
            menu.Items.Add(selectionMenu);
        }

        private void AddLoadOrderMenu(ContextMenu menu, SearchDirectory dir, bool canEdit)
        {
            MenuItem moveTop = new MenuItem();
            moveTop.Header = UiText.Text("MoveToTop");
            moveTop.Command = _vm.LoadOrderTopCommand;
            moveTop.CommandParameter = dir;
            moveTop.IsEnabled = canEdit;

            MenuItem moveBottom = new MenuItem();
            moveBottom.Header = UiText.Text("MoveToBottom");
            moveBottom.Command = _vm.LoadOrderBottomCommand;
            moveBottom.CommandParameter = dir;
            moveBottom.IsEnabled = canEdit;

            MenuItem loadOrderMenu = new MenuItem();
            loadOrderMenu.Header = UiText.Text("LoadOrder2");
            loadOrderMenu.Items.Add(moveTop);
            loadOrderMenu.Items.Add(moveBottom);
            menu.Items.Add(loadOrderMenu);
        }

        private void AddDependencyMenu(ContextMenu menu, EnrichedDirectory entry)
        {
            MenuItem downloadDependencies = new MenuItem();
            downloadDependencies.Header = UiText.Text("DownloadMissingSteamDependencies");
            downloadDependencies.ToolTip =
                UiText.Text("InspectThisModSDeclaredWorkshopDependencyChainThen");
            downloadDependencies.Click += (s, e) => _download(entry);

            MenuItem dependenciesMenu = new MenuItem();
            dependenciesMenu.Header = UiText.Text("Dependencies");
            dependenciesMenu.Items.Add(downloadDependencies);
            menu.Items.Add(dependenciesMenu);
        }

        private void AddPresetMenu(ContextMenu menu, SearchDirectory dir, out MenuItem addToActivePreset,
            out MenuItem removeFromActivePreset)
        {
            // Save this mod + its Steam dependencies as a preset.
            MenuItem savePresetDeps = new MenuItem();
            if (dir.IsSteam)
            {
                savePresetDeps.Header = UiText.Text("SaveAsPresetThisModDependencies");
                savePresetDeps.Click += (s, e) => _presets.StartSavePresetFromModWithDeps(dir);
            }

            // Save all currently enabled/checked mods as a preset.
            MenuItem savePresetEnabled = new MenuItem();
            savePresetEnabled.Header = UiText.Text("SaveAsPresetAllEnabledMods");
            savePresetEnabled.Click += (s, e) => _presets.StartSavePresetFromEnabled();

            // Keep the same item instances so cached-card refreshes still update
            // the active-preset labels and enabled states inside the submenu.
            MenuItem presetsMenu = new MenuItem();
            presetsMenu.Header = UiText.Text("Presets");

            addToActivePreset = new MenuItem();
            addToActivePreset.Click += (s, e) => _presets.AddToActivePreset(dir);
            removeFromActivePreset = new MenuItem();
            removeFromActivePreset.Click += (s, e) => _presets.RemoveFromActivePreset(dir);
            RefreshPresetActions(dir, addToActivePreset, removeFromActivePreset);

            presetsMenu.Items.Add(addToActivePreset);
            presetsMenu.Items.Add(removeFromActivePreset);

            presetsMenu.Items.Add(new Separator());

            if (dir.IsSteam)
                presetsMenu.Items.Add(savePresetDeps);
            presetsMenu.Items.Add(savePresetEnabled);
            menu.Items.Add(presetsMenu);
        }

        internal void RefreshPresetActions(SearchDirectory dir, MenuItem addToActivePreset, MenuItem removeFromActivePreset)
        {
            var active = _presets.Active;
            bool canEdit = IsLoadOrderEntry(dir) && active != null;
            bool included = canEdit && _presets.IsInActivePreset(dir);
            addToActivePreset.Header = active != null ? UiText.Format("AddTo", active.Name) : UiText.Text("AddToActivePreset");
            addToActivePreset.IsEnabled = canEdit && !included;
            removeFromActivePreset.Header = active != null ? UiText.Format("RemoveFrom", active.Name) : UiText.Text("RemoveFromActivePreset");
            removeFromActivePreset.IsEnabled = included;
        }
    }
}
