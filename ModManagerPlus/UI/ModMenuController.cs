using Noesis;
using SeaPower;
using SeapowerUI;
using SeapowerUI.ViewModels;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed partial class ModMenuController
    {
        private readonly ModMenuView _view;
        private readonly ModMenuViewModel _vm;
        private readonly object _originalContent;
        private Button? _toggleButton;
        private bool _hasNativeDialogs;
        private UIElement _customPane = null!;
        private readonly IReadOnlyDictionary<string, object> assets;

        private readonly LoadOrderService _order;
        private readonly ModCatalog _catalog;
        private readonly ModFilter _filter = new ModFilter();

        private Grid _modViewHost = null!;
        private ModViewSwitcher _switcher = null!;
        private ModCardControls _controls = null!;
        private ModDragController _drag = null!;
        private ModGrid _grid = null!;
        private ModListView? _list;
        private bool _compactViewEnabled;

        internal ModMenuController(ModMenuView view, ModMenuViewModel vm, IReadOnlyDictionary<string, object> images)
        {
            GameLocalization.Initialize();
            Debug.Log("[ModManagerPlus] Initializing ModMenuController...");

            assets = images;
            Debug.Log("[ModManagerPlus] Assets loaded: " + assets.Count);
            _view = view;
            _vm = vm;
            _order = new LoadOrderService(vm.Directories);
            _catalog = new ModCatalog(vm.Directories);
            _originalContent = view.Content;
            try
            {
                AttachMenu();
                InjectToggleButton();
                SwitchTo(true);
            }
            catch
            {
                Shutdown();
                throw;
            }
        }

        private void SwitchTo(bool custom)
        {
            if (!_attached) return;
            if (!custom)
            {
                FlushPendingOrder();
                _drag.CleanupModDragVisuals();
                _activeModInfo?.Close();
            }
            if (custom && _customPane == null)
                _customPane = BuildCustomPane();

            _view.Content = custom ? _customPane : _originalContent;

            if (_customPane is FrameworkElement fe)
            {
                fe.HorizontalAlignment = HorizontalAlignment.Stretch;
                fe.VerticalAlignment = VerticalAlignment.Stretch;
            }
            if (custom && _compactViewEnabled) RefreshCards();

            Debug.Log("[ModManagerPlus] Switched to " + (custom ? "custom" : "original"));
        }

        private void InjectToggleButton()
        {
            if (!(_view.Content is MenuPage menuPage)) return;

            if (!(VisualTreeHelper.GetChild(menuPage, 0) is Grid rootGrid)) return;

            Button btn = new Button();
            btn.Content = UiText.Text("ModManager");
            btn.Margin = new Thickness(10f, 10f, 0f, 0f);
            btn.HorizontalAlignment = HorizontalAlignment.Left;
            btn.VerticalAlignment = VerticalAlignment.Top;
            btn.Click += (s, e) => SwitchTo(true);
            rootGrid.Children.Add(btn);
            _toggleButton = btn;
        }

        private UIElement BuildCustomPane()
        {
            Grid root = CreateMenuRoot(out Grid content);
            var activeLabel = new TextBlock();
            MenuHeader.BuildHeader(content, activeLabel, () => _presets.SetActivePreset(null), () => SwitchTo(false));
            Button tagFilter = MenuHeader.BuildSearchBar(content, SearchByName);
            RegisterOverlays(root, content, tagFilter, activeLabel);
            BuildModList(content);
            _switcher = new ModViewSwitcher(SetCompactView);
            SetCompactView(ModConfiguration.PreferListView);
            MenuFooter.Build(content, _vm, _switcher.Build(_compactViewEnabled), AcceptChanges, TogglePresets, OpenCreateMod);
            // The native page normally presents WindowHost.Windows. Its content is
            // detached in custom view, so reuse its templates with the same source.
            if (_originalContent is MenuPage { Overlay: ItemsControl native } && native.ItemsSource != null)
            {
                var windows = new ItemsControl
                {
                    ItemsPanel = native.ItemsPanel,
                    ItemTemplate = native.ItemTemplate,
                    ItemsSource = native.ItemsSource
                };
                root.Children.Add(windows);
                _hasNativeDialogs = true;
            }
            return root;
        }

        private static Grid CreateMenuRoot(out Grid content)
        {
            Grid root = new Grid();
            root.HorizontalAlignment = HorizontalAlignment.Stretch;
            root.VerticalAlignment = VerticalAlignment.Stretch;
            root.Margin = new Thickness(60f, 60f, 60f, 60f);

            Border background = new Border();
            Noesis.Color bg = new Noesis.Color();
            bg.R = 36; bg.G = 38; bg.B = 41; bg.A = 255;
            background.Background = new SolidColorBrush(bg);
            background.HorizontalAlignment = HorizontalAlignment.Stretch;
            background.VerticalAlignment = VerticalAlignment.Stretch;
            root.Children.Add(background);

            content = new Grid();
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // row 0: header
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // row 1: search bar
            content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1f, GridUnitType.Star) }); // row 2: mod list
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // row 3: footer
            root.Children.Add(content);

            return root;
        }

        private void BuildModList(Grid content)
        {
            Grid modListLayer = new Grid();
            _modViewHost = modListLayer;

            ScrollViewer scroll = new ScrollViewer();
            scroll.Margin = new Thickness(30f, 10f, 30f, 10f);
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroll.Background = new SolidColorBrush(new Noesis.Color { R = 57, G = 61, B = 64, A = 255 });

            UniformGrid ug = new UniformGrid();
            ug.Columns = 3;
            ug.HorizontalAlignment = HorizontalAlignment.Stretch;
            ug.VerticalAlignment = VerticalAlignment.Top;
            _catalog.Rebuild();

            scroll.Content = ug;
            modListLayer.Children.Add(scroll);

            var layer = new Canvas();
            layer.Background = new SolidColorBrush(new Noesis.Color { R = 0, G = 0, B = 0, A = 0 });
            layer.IsHitTestVisible = false;
            Panel.SetZIndex(layer, 50);
            modListLayer.Children.Add(layer);

            Grid.SetRow(modListLayer, 2);
            content.Children.Add(modListLayer);

            _drag = new ModDragController(layer, scroll, ug, assets, CommitDrop);
            var input = new ModLoadOrderInput(_order, MoveDirectoryToLoadOrder, () => _attached);
            var menu = new ModContextMenu(_vm, _presets, ToggleMods, ShowModInfo, OpenDependencyDownload);
            _controls = new ModCardControls(_catalog, _filter, input, menu, assets, ToggleMods, ScheduleRepopulate);
            _controls.Attach(_thumbnails);
            _grid = new ModGrid(ug, scroll, layer, _controls, _drag);
        }

        private void ToggleMods(IEnumerable<SearchDirectory> targets, bool enabled) => SetModsEnabled(targets, enabled);

        private void SetCompactView(bool enabled)
        {
            if (_compactViewEnabled != enabled)
            {
                _drag.CleanupModDragVisuals();
                _activeModInfo?.Close();
            }
            if (enabled && _list == null)
            {
                _list = new ModListView(_controls, _catalog, () => _attached && ReferenceEquals(_view.Content, _customPane),
                    ShowEmbeddedInfo, () => _activeModInfo?.Close());
                _modViewHost.Children.Add(_list.Root);
            }
            _compactViewEnabled = enabled;
            if (_list != null) _list.Root.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            _grid.SetVisible(!enabled);
            _switcher.Refresh(enabled);
            RefreshCards();
        }

        private void ShowEmbeddedInfo(EnrichedDirectory entry, Grid host)
        {
            if (_activeModInfo?.IsEmbeddedFor(entry) != true) OpenModInfo(entry, host, embedded: true);
        }

        private void CommitDrop(VisibleDrop<SearchDirectory> drop, int cell)
        {
            drop.Apply(_vm.Directories, _catalog.Visible(_filter).Select(entry => entry.Dir), cell);
        }

        private void MoveDirectoryToLoadOrder(SearchDirectory dir, int requestedPosition)
        {
            if (!_attached || !_order.TryMove(dir, requestedPosition, out bool moved)) return;
            if (moved) ScheduleRepopulate();
            else RefreshCards();
        }

        private void AcceptChanges()
        {
            try
            {
                FlushPendingOrder();
                if (ModManagerPlus.alwaysActive)
                {
                    SearchDirectory? owner = ModManagerPlus.FindRunningMod(_vm.Directories);
                    if (owner != null && IsLoadOrderEntry(owner)) owner.IsChecked = true;
                }

                // Keel hooks this dialog's Reload and Restart actions. A direct
                // scene reload bypasses its code-mod lifecycle.
                if (!_hasNativeDialogs) SwitchTo(false);
                _vm.WriteLoadOrderCommand.Execute(null);
            }
            catch (Exception ex)
            {
                Debug.LogError("[ModManagerPlus] Accept failed: " + ex);
            }
        }

        private void OpenCreateMod()
        {
            try
            {
                SwitchTo(false);
                _vm.CreateModCommand.Execute(null);
                WorkshopThumbLoader.Instance.StartCoroutine(WaitForCreateModClose(_menuGeneration));
            }
            catch (Exception ex)
            {
                if (_attached) SwitchTo(true);
                Debug.LogError("[ModManagerPlus] CreateMod failed: " + ex);
            }
        }

        private IEnumerator WaitForCreateModClose(int generation)
        {
            yield return null;
            while (generation == _menuGeneration && IsTypeInVisualTree(_view, typeof(CreateModMenuView)))
                yield return null;
            if (generation == _menuGeneration) SwitchTo(true);
        }

        private static bool IsTypeInVisualTree(DependencyObject root, Type targetType)
        {
            if (root == null || targetType == null) return false;
            if (root.GetType() == targetType) return true;

            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, i);
                if (IsTypeInVisualTree(child, targetType)) return true;
            }
            return false;
        }
    }
}
