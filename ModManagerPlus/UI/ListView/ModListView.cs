using Noesis;
using SeaPower;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModManagerPlus.ModDirectoryRules;
using static ModManagerPlus.PopupColors;

namespace ModManagerPlus
{
    internal sealed class ModListView
    {
        private readonly ModCardControls _controls;
        private readonly ModCatalog _catalog;
        private readonly Func<bool> _canShowDetails;
        private readonly Action<EnrichedDirectory, Grid> _showDetails;
        private readonly Action _closeDetails;
        private readonly ModCardCollection _cards;
        internal Grid Root { get; }
        private bool IsVisible => Root.Visibility == Visibility.Visible;

        private StackPanel? _compactRows;
        private Grid? _compactDetails;
        private TextBlock? _compactCount;
        private TextBlock? _compactHint;
        private readonly CompactModSelection<SearchDirectory> _compactSelection = new CompactModSelection<SearchDirectory>();
        private IReadOnlyList<SearchDirectory> _compactVisibleOrder = Array.Empty<SearchDirectory>();
        private SolidColorBrush? _compactSelectedBorder;
        private SolidColorBrush? _compactNormalBorder;

        internal ModListView(ModCardControls controls, ModCatalog catalog, Func<bool> canShowDetails,
            Action<EnrichedDirectory, Grid> showDetails, Action closeDetails)
        {
            _controls = controls;
            _catalog = catalog;
            _canShowDetails = canShowDetails;
            _showDetails = showDetails;
            _closeDetails = closeDetails;
            Root = BuildCompactView();
            _cards = new ModCardCollection(_compactRows!, controls, BuildCompactModCard);
        }

        internal void Forget(SearchDirectory directory) => _cards.Forget(directory);
        internal void Clear() => _cards.Clear();

        private Grid BuildCompactView()
        {
            _compactSelectedBorder = new SolidColorBrush(ModInfoAccentColor);
            _compactNormalBorder = new SolidColorBrush(Colors.Transparent);
            var split = new Grid { Margin = new Thickness(30f, 10f, 30f, 10f), ClipToBounds = true };
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.28f, GridUnitType.Star), MinWidth = 240f, MaxWidth = 390f });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10f) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });

            var left = new Grid { Background = new SolidColorBrush(PopupPanelColor), ClipToBounds = true };
            left.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28f) });
            left.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1f, GridUnitType.Star) });
            _compactCount = new TextBlock { Foreground = new SolidColorBrush(PopupMutedTextColor), FontSize = 12f,
                Margin = new Thickness(8f, 0f, 8f, 0f), VerticalAlignment = VerticalAlignment.Center,
                ToolTip = UiText.Text("CompactMultiSelectHint") };
            left.Children.Add(_compactCount);
            _compactRows = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(4f, 0f, 4f, 4f) };
            var scroll = new ScrollViewer { Content = _compactRows, CanContentScroll = false,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            Grid.SetRow(scroll, 1); left.Children.Add(scroll);
            split.Children.Add(left);

            _compactDetails = new Grid { Background = new SolidColorBrush(PopupBodyColor), ClipToBounds = true };
            _compactHint = new TextBlock { Text = UiText.Text("SelectModForDetails"), TextWrapping = TextWrapping.Wrap, FontSize = 16f,
                Foreground = new SolidColorBrush(PopupMutedTextColor), Margin = new Thickness(18f),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _compactDetails.Children.Add(_compactHint);
            Grid.SetColumn(_compactDetails, 2); split.Children.Add(_compactDetails);
            return split;
        }

        private ModCardView BuildCompactModCard(EnrichedDirectory entry)
        {
            SearchDirectory dir = entry.Dir;
            RestoreProtectedDirectoryState(dir);
            var root = new Border { Height = 70f, Margin = new Thickness(0f, 0f, 0f, 4f), ClipToBounds = true,
                Background = new SolidColorBrush(PopupBodyColor), BorderThickness = new Thickness(3f, 0f, 0f, 0f),
                BorderBrush = _compactNormalBorder };
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38f) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24f) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            row.Children.Add(_controls.LoadOrder.CreateControls(dir, out TextBox orderInput));
            CheckBox enabled = _controls.CreateModEnabledCheckBox(dir, showName: false);
            Grid.SetColumn(enabled, 1); row.Children.Add(enabled);

            var selectContent = new Grid();
            selectContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64f) });
            selectContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            selectContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20f) });
            var thumbnail = new Image { Width = 60f, Height = 60f, Stretch = Stretch.Uniform };
            _controls.InitializeCardThumbnail(entry, thumbnail);
            selectContent.Children.Add(thumbnail);
            var name = new TextBlock { Text = dir.Name, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis,
                MaxHeight = 52f, FontSize = 14f, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5f, 0f, 4f, 0f),
                Foreground = new SolidColorBrush(Colors.Azure) };
            Grid.SetColumn(name, 1); selectContent.Children.Add(name);
            var origin = new Image { Width = 16f, Height = 16f, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0f, 4f, 0f, 0f) };
            if (_controls.Assets.TryGetValue(dir.IsSteam ? "steam" : "local", out object icon)) origin.Source = icon as ImageSource;
            Grid.SetColumn(origin, 2); selectContent.Children.Add(origin);
            var badge = AnchorChainBadge.Create(dir);
            badge.Width = 16f; badge.Height = 32f; badge.Margin = new Thickness(0f, 0f, 2f, 2f);
            Grid.SetColumn(badge, 2); selectContent.Children.Add(badge);
            var select = new Button { Content = selectContent, ToolTip = dir.Name, Padding = new Thickness(2f),
                Margin = new Thickness(0f, 2f, 2f, 2f), BorderThickness = new Thickness(0f),
                Background = new SolidColorBrush(Colors.Transparent), HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch };
            select.Click += (s, e) =>
            {
                ModifierKeys keys = select.Keyboard?.Modifiers ?? ModifierKeys.None;
                SelectCompactMod(entry, (keys & ModifierKeys.Control) != 0, (keys & ModifierKeys.Shift) != 0);
            };
            Grid.SetColumn(select, 2); row.Children.Add(select);

            root.ContextMenu = _controls.Menu.Create(entry, out MenuItem add, out MenuItem remove, AddCompactBatchMenuItems);
            root.Child = row;
            return new ModCardView(root, orderInput, enabled, thumbnail, badge, null, add, remove);
        }

        internal void Populate(List<EnrichedDirectory> entries, IReadOnlyDictionary<SearchDirectory, int> positions)
        {
            _cards.Populate(entries, _catalog, positions);
            _compactVisibleOrder = entries.Select(entry => entry.Dir).ToArray();
            _compactSelection.KeepVisible(_compactVisibleOrder);
            RefreshCompactSelection();
        }

        private void RefreshCompactSelection()
        {
            foreach (SearchDirectory dir in _compactVisibleOrder)
                _cards.SetBorder(dir, _compactSelection.Contains(dir) ? _compactSelectedBorder : _compactNormalBorder);
            if (_compactCount != null)
            {
                _compactCount.Text = UiText.Format("ModS", _compactVisibleOrder.Count);
                if (_compactSelection.Count > 0) _compactCount.Text += " · " + UiText.Format("SelectedModCount", _compactSelection.Count);
            }
            if (_compactSelection.Primary is SearchDirectory primary && _catalog.Entries.TryGetValue(primary, out var selected))
                ShowCompactDetails(selected);
            else
            {
                _closeDetails();
                if (_compactHint != null)
                {
                    _compactHint.Text = UiText.Text(_compactVisibleOrder.Count == 0 ? "NoMatchingMods" : "SelectModForDetails");
                    _compactHint.Visibility = Visibility.Visible;
                }
            }
        }

        internal void SelectCompactMod(EnrichedDirectory entry, bool control = false, bool shift = false)
        {
            if (!IsVisible || !_catalog.IsCurrent(entry)) return;
            _compactSelection.Click(_compactVisibleOrder, entry.Dir, control, shift);
            RefreshCompactSelection();
        }

        private void AddCompactBatchMenuItems(ContextMenu menu, MenuItem selection, EnrichedDirectory entry)
        {
            var enable = new MenuItem { Header = UiText.Text("EnableSelectedMods"), IsEnabled = false };
            var disable = new MenuItem { Header = UiText.Text("DisableSelectedMods"), IsEnabled = false };
            enable.Click += (s, e) => ApplyCompactBatch(true);
            disable.Click += (s, e) => ApplyCompactBatch(false);
            selection.Items.Add(enable);
            selection.Items.Add(disable);
            selection.Items.Add(new Separator());
            menu.Opened += (s, e) =>
            {
                bool current = IsVisible && _catalog.IsCurrent(entry) && _compactVisibleOrder.Contains(entry.Dir);
                if (current && _compactSelection.ContextClick(_compactVisibleOrder, entry.Dir)) RefreshCompactSelection();
                enable.IsEnabled = current && CompactBatchTargets().Any(dir => !dir.IsChecked);
                disable.IsEnabled = current && CompactBatchTargets().Any(dir => dir.IsChecked);
            };
        }

        private IEnumerable<SearchDirectory> CompactBatchTargets() => _compactVisibleOrder.Where(dir =>
            _compactSelection.Contains(dir) && _catalog.Entries.ContainsKey(dir) && IsLoadOrderEntry(dir));

        private void ApplyCompactBatch(bool enabled)
        {
            if (IsVisible) _controls.SetEnabled(CompactBatchTargets(), enabled);
        }

        private void ShowCompactDetails(EnrichedDirectory entry)
        {
            if (_compactDetails == null || !_canShowDetails()) return;
            if (_compactHint != null) _compactHint.Visibility = Visibility.Collapsed;
            _showDetails(entry, _compactDetails);
        }
    }
}
