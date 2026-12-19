using Noesis;
using static ModManagerPlus.PopupColors;
using static ModManagerPlus.PopupWindow;

namespace ModManagerPlus
{
    internal sealed partial class PresetWindow
    {
        private StackPanel _presetListPanel = null!;
        private StackPanel _presetDetailPanel = null!;
        private TextBlock _presetDetailTitle = null!;
        private TextBlock _presetFooterStatus = null!;

        private Button _addCheckedBtnRef = null!;
        private Button _applySelectedPresetBtnRef = null!;
        private Button _exportSelectedPresetBtnRef = null!;

        /// <summary>
        /// Builds the floating two-panel preset overlay (initially Collapsed).
        /// Left panel = preset list, Right panel = mods of selected preset.
        /// The shared title bar acts as the drag handle.
        /// </summary>
        private Border BuildPresetOverlay()
        {
            PopupWindowChrome window = CreatePopupWindow(UiText.Text("HeadingPRESETS"), 980f, 610f);

            Grid twoPanel = new Grid();
            twoPanel.Margin = new Thickness(6f);
            twoPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(330f) });  // left: preset list
            twoPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f) });    // divider
            twoPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });  // right: mod detail

            BuildPresetList(twoPanel);

            // Vertical divider
            Border divider = new Border();
            divider.Background = new SolidColorBrush(PopupDividerColor);
            divider.Width = 1f;
            Grid.SetColumn(divider, 1);
            twoPanel.Children.Add(divider);

            BuildDetailsPanel(twoPanel);
            window.Content.Children.Add(twoPanel);
            BuildActions(window);
            return window.Root;
        }

        private void BuildPresetList(Grid twoPanel)
        {
            Grid leftPanel = new Grid();
            leftPanel.Margin = new Thickness(6f, 4f, 8f, 4f);
            leftPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // header
            leftPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // separator
            leftPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1f, GridUnitType.Star) }); // list

            TextBlock leftTitle = CreatePopupHeading(UiText.Text("HeadingSAVEDPRESETS"));
            leftTitle.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(leftTitle, 0);
            leftPanel.Children.Add(leftTitle);

            Border leftSep = new Border();
            leftSep.Height = 1f;
            leftSep.Background = new SolidColorBrush(PopupDividerColor);
            leftSep.Margin = new Thickness(0f, 6f, 0f, 6f);
            Grid.SetRow(leftSep, 1);
            leftPanel.Children.Add(leftSep);

            ScrollViewer leftScroll = new ScrollViewer();
            leftScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            leftScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _presetListPanel = new StackPanel { Orientation = Orientation.Vertical };
            leftScroll.Content = _presetListPanel;
            Grid.SetRow(leftScroll, 2);
            leftPanel.Children.Add(leftScroll);

            Grid.SetColumn(leftPanel, 0);
            twoPanel.Children.Add(leftPanel);
        }

        private void BuildDetailsPanel(Grid twoPanel)
        {
            Grid rightPanel = new Grid();
            rightPanel.Margin = new Thickness(8f, 4f, 6f, 4f);
            rightPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // title/actions
            rightPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // helper text
            rightPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // separator
            rightPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1f, GridUnitType.Star) }); // mod list

            Grid detailHeader = new Grid();
            detailHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });

            _presetDetailTitle = new TextBlock();
            _presetDetailTitle.Text = UiText.Text("SelectAPreset");
            _presetDetailTitle.FontSize = 18f;
            _presetDetailTitle.Foreground = new SolidColorBrush(PopupMutedTextColor);
            _presetDetailTitle.TextWrapping = TextWrapping.Wrap;
            _presetDetailTitle.Margin = new Thickness(0f, 0f, 0f, 4f);
            _presetDetailTitle.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_presetDetailTitle, 0);
            detailHeader.Children.Add(_presetDetailTitle);

            Grid.SetRow(detailHeader, 0);
            rightPanel.Children.Add(detailHeader);

            TextBlock helperText = new TextBlock();
            helperText.Text = UiText.Text("ModsInTheSelectedPresetUseRemoveToTake");
            helperText.FontSize = 12f;
            helperText.Foreground = new SolidColorBrush(PopupMutedTextColor);
            helperText.TextWrapping = TextWrapping.Wrap;
            helperText.Margin = new Thickness(0f, 2f, 0f, 6f);
            Grid.SetRow(helperText, 1);
            rightPanel.Children.Add(helperText);

            Border rightSep = new Border();
            rightSep.Height = 1f;
            rightSep.Background = new SolidColorBrush(PopupDividerColor);
            rightSep.Margin = new Thickness(0f, 4f, 0f, 6f);
            Grid.SetRow(rightSep, 2);
            rightPanel.Children.Add(rightSep);

            ScrollViewer rightScroll = new ScrollViewer();
            rightScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            rightScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _presetDetailPanel = new StackPanel { Orientation = Orientation.Vertical };
            rightScroll.Content = _presetDetailPanel;
            Grid.SetRow(rightScroll, 3);
            rightPanel.Children.Add(rightScroll);

            Grid.SetColumn(rightPanel, 2);
            twoPanel.Children.Add(rightPanel);
        }

        private void BuildActions(PopupWindowChrome window)
        {
            // "Add currently checked mods" button — only active when a preset is selected
            Button addCheckedBtn = CreatePopupActionButton(UiText.Text("AddEnabled"), 105f);
            addCheckedBtn.IsEnabled = false;

            addCheckedBtn.Click += (s, e) => AddCheckedMods();

            Button applySelectedBtn = CreatePopupActionButton(UiText.Text("Activate"), 90f);
            applySelectedBtn.IsEnabled = false;
            applySelectedBtn.Click += (s, e) =>
            {
                if (_selectedPresetInOverlay == null) return;
                ApplyPreset(_selectedPresetInOverlay);
            };

            Button newPresetBtn = CreatePopupActionButton(UiText.Text("NewPreset"), 100f);
            newPresetBtn.Click += (s, e) => StartCreateEmptyPreset();
            window.Actions.Children.Add(newPresetBtn);
            window.Actions.Children.Add(addCheckedBtn);
            window.Actions.Children.Add(applySelectedBtn);

            Button exportBtn = CreatePopupActionButton(UiText.Text("Export"), 72f);
            exportBtn.IsEnabled = false;
            exportBtn.ToolTip = UiText.Text("ChooseWhereToSaveTheSelectedPreset");
            exportBtn.Click += (s, e) => ExportSelectedPreset();
            window.Actions.Children.Add(exportBtn);

            Button importBtn = CreatePopupActionButton(UiText.Text("Import"), 72f);
            importBtn.ToolTip = UiText.Text("ChooseAPresetINIFileToImport");
            importBtn.Click += (s, e) => ImportPresetFiles();
            window.Actions.Children.Add(importBtn);

            Button folderBtn = CreatePopupActionButton(UiText.Text("Folder"), 72f);
            folderBtn.ToolTip = UiText.Text("OpenThePresetImportExportFolder");
            folderBtn.Click += (s, e) => OpenPresetExchangeFolder();
            window.Actions.Children.Add(folderBtn);

            Button closeBtn = CreatePopupActionButton(UiText.Text("Close"), 82f);
            closeBtn.Click += (s, e) => window.Root.Visibility = Visibility.Collapsed;
            window.Actions.Children.Add(closeBtn);

            _presetFooterStatus = new TextBlock
            {
                FontSize = 11f,
                Foreground = new SolidColorBrush(PopupMutedTextColor),
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            window.FooterMessage.Content = _presetFooterStatus;

            // Store reference so RefreshPresetOverlay can enable/disable it.
            _addCheckedBtnRef = addCheckedBtn;
            _applySelectedPresetBtnRef = applySelectedBtn;
            _exportSelectedPresetBtnRef = exportBtn;
        }

        private void AddCheckedMods()
        {
            if (_selectedPresetInOverlay == null || _vm == null) return;
            ModPreset previous = PresetIniCodec.Clone(_selectedPresetInOverlay);
            bool changed = false;
            var entries = _order.Entries();
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].IsChecked)
                    changed |= PresetManager.SetModEnabled(_selectedPresetInOverlay, entries[i], i + 1, true);
            if (!changed || !SavePresetEdit(_selectedPresetInOverlay, previous)) return;
            RefreshPresetDetail(_selectedPresetInOverlay);
            // If this is also the active preset, sync dirty state
            if (_selectedPresetInOverlay == _activePreset ||
                SamePresetPath(_selectedPresetInOverlay.FilePath, _activePreset?.FilePath))
            {
                _activePreset = _selectedPresetInOverlay;
                UpdateActivePresetLabel();
            }
        }
    }
}
