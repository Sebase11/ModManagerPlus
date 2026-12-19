using Noesis;
using System;

namespace ModManagerPlus
{
    internal static class MenuHeader
    {
        internal static void BuildHeader(Grid content, TextBlock activePresetLabel, Action clearPreset, Action showClassic)
        {
            Grid header = new Grid();
            header.Margin = new Thickness(30f, 20f, 30f, 10f);
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Title + active-preset sub-label stacked vertically
            StackPanel titleStack = new StackPanel { Orientation = Orientation.Vertical };
            titleStack.HorizontalAlignment = HorizontalAlignment.Center;

            TextBlock title = new TextBlock();
            title.Text = UiText.Text("HeadingMODMANAGER");
            title.FontSize = 35f;
            title.Foreground = new SolidColorBrush(Noesis.Colors.Azure);
            title.VerticalAlignment = VerticalAlignment.Center;
            title.HorizontalAlignment = HorizontalAlignment.Center;
            titleStack.Children.Add(title);

            titleStack.Children.Add(BuildPresetIndicator(activePresetLabel, clearPreset));

            Grid.SetColumn(titleStack, 0);
            header.Children.Add(titleStack);

            Button back = new Button();
            back.Content = UiText.Text("ClassicView");
            back.Padding = new Thickness(12f, 6f, 12f, 6f);
            back.Width = 120f;
            back.Height = 42f;
            back.Click += (s, e) => showClassic();
            Grid.SetColumn(back, 1);
            header.Children.Add(back);

            Border optionsMenu = BuildOptionsMenu();
            Grid.SetColumn(optionsMenu, 2);
            header.Children.Add(optionsMenu);

            Grid.SetRow(header, 0);
            content.Children.Add(header);
        }

        private static Grid BuildPresetIndicator(TextBlock activePresetLabel, Action clearPreset)
        {
            Grid presetIndicatorRow = new Grid();
            presetIndicatorRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            presetIndicatorRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            presetIndicatorRow.HorizontalAlignment = HorizontalAlignment.Center;

            activePresetLabel.Text = "";
            activePresetLabel.FontSize = 13f;
            activePresetLabel.Foreground = new SolidColorBrush(new Noesis.Color { R = 120, G = 200, B = 120, A = 255 });
            activePresetLabel.HorizontalAlignment = HorizontalAlignment.Center;
            activePresetLabel.VerticalAlignment = VerticalAlignment.Center;
            activePresetLabel.Visibility = Visibility.Collapsed;
            Grid.SetColumn(activePresetLabel, 0);
            presetIndicatorRow.Children.Add(activePresetLabel);

            Button deactivatePresetBtn = new Button();
            deactivatePresetBtn.Content = "✕";
            deactivatePresetBtn.FontSize = 10f;
            deactivatePresetBtn.Padding = new Thickness(4f, 1f, 4f, 1f);
            deactivatePresetBtn.Margin = new Thickness(6f, 0f, 0f, 0f);
            deactivatePresetBtn.VerticalAlignment = VerticalAlignment.Center;
            deactivatePresetBtn.Visibility = Visibility.Collapsed;
            deactivatePresetBtn.Click += (s, e) => clearPreset();
            Grid.SetColumn(deactivatePresetBtn, 1);
            presetIndicatorRow.Children.Add(deactivatePresetBtn);

            // Keep deactivate button visibility in sync with label
            activePresetLabel.IsVisibleChanged += (s, e) =>
            {
                deactivatePresetBtn.Visibility = activePresetLabel.Visibility;
            };

            return presetIndicatorRow;
        }

        internal static Button BuildSearchBar(Grid content, Action<string> search)
        {
            Grid searchRow = new Grid();
            searchRow.Margin = new Thickness(30f, 0f, 30f, 10f);
            searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10f) });
            searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Search box
            Border searchBorder = new Border();
            searchBorder.Padding = new Thickness(8f, 4f, 8f, 4f);
            searchBorder.Background = new SolidColorBrush(new Noesis.Color { R = 57, G = 61, B = 64, A = 255 });
            searchBorder.BorderThickness = new Thickness(1f);
            searchBorder.BorderBrush = new SolidColorBrush(new Noesis.Color { R = 57, G = 61, B = 64, A = 255 });

            Grid searchGrid = new Grid();
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });

            TextBlock searchIcon = new TextBlock();
            searchIcon.Text = UiText.Text("SearchByName");
            searchIcon.FontSize = 16f;
            searchIcon.VerticalAlignment = VerticalAlignment.Center;
            searchIcon.Margin = new Thickness(0f, 0f, 6f, 0f);
            Grid.SetColumn(searchIcon, 0);
            searchGrid.Children.Add(searchIcon);

            TextBox searchBox = new TextBox();
            searchBox.FontSize = 16f;
            searchBox.Foreground = new SolidColorBrush(Noesis.Colors.Azure);
            searchBox.Background = new SolidColorBrush(new Noesis.Color { R = 0, G = 0, B = 0, A = 0 });
            searchBox.BorderThickness = new Thickness(0f);
            searchBox.VerticalAlignment = VerticalAlignment.Center;
            searchBox.Text = "";
            searchBox.TextChanged += (s, e) => search(searchBox.Text);
            Grid.SetColumn(searchBox, 1);
            searchGrid.Children.Add(searchBox);

            searchBorder.Child = searchGrid;
            Grid.SetColumn(searchBorder, 0);
            searchRow.Children.Add(searchBorder);

            // ── Tag filter button ────────────────────────────────────────
            Button tagFilterBtn = new Button();
            tagFilterBtn.Content = UiText.Text("FilterTags");
            tagFilterBtn.Padding = new Thickness(10f, 4f, 10f, 4f);
            Grid.SetColumn(tagFilterBtn, 2);
            searchRow.Children.Add(tagFilterBtn);

            Grid.SetRow(searchRow, 1);
            content.Children.Add(searchRow);

            return tagFilterBtn;
        }

        private static Border BuildOptionsMenu()
        {
            // Keep a real Menu/MenuItem so Noesis handles opening and submenu focus using
            // its native menu input path. The surrounding border supplies the permanent
            // button-like background that the MenuItem template only shows on hover.
            Border buttonFrame = new Border();
            buttonFrame.Width = 120f;
            buttonFrame.Height = 42f;
            buttonFrame.Margin = new Thickness(5f, 0f, 0f, 0f);
            buttonFrame.Background = new SolidColorBrush(
                new Noesis.Color { R = 57, G = 61, B = 64, A = 255 });
            buttonFrame.BorderBrush = new SolidColorBrush(
                new Noesis.Color { R = 68, G = 72, B = 76, A = 255 });
            buttonFrame.BorderThickness = new Thickness(1f);

            Menu menu = new Menu();
            menu.Width = 118f;
            menu.Height = 40f;
            menu.HorizontalAlignment = HorizontalAlignment.Center;
            menu.VerticalAlignment = VerticalAlignment.Center;
            menu.Background = new SolidColorBrush(
                new Noesis.Color { R = 0, G = 0, B = 0, A = 0 });

            MenuItem options = new MenuItem();
            options.Header = UiText.Text("Options");
            options.ToolTip = UiText.Text("ModManagerUtilityAndBehaviorOptions");
            options.Width = 118f;
            options.Height = 40f;
            options.Padding = new Thickness(12f, 6f, 12f, 6f);
            options.HorizontalContentAlignment = HorizontalAlignment.Center;
            options.VerticalContentAlignment = VerticalAlignment.Center;

            MenuItem alwaysEnabledItem = new MenuItem();
            alwaysEnabledItem.Header = UiText.Text("AlwaysEnabled");
            alwaysEnabledItem.ToolTip = UiText.Text("KeepModManagerEnabledWhenTheLoadOrderIsSaved");
            alwaysEnabledItem.IsCheckable = true;
            alwaysEnabledItem.IsChecked = ModManagerPlus.alwaysActive;
            alwaysEnabledItem.Click += (s, e) =>
            {
                ModManagerPlus.alwaysActive = alwaysEnabledItem.IsChecked;
                ModConfiguration.SaveOption("alwaysEnabled", ModManagerPlus.alwaysActive);
            };
            options.Items.Add(alwaysEnabledItem);

            MenuItem ignoreCompatibilityItem = new MenuItem();
            ignoreCompatibilityItem.Header = UiText.Text("AutomaticallyIgnoreCompatibilityWarnings");
            ignoreCompatibilityItem.ToolTip =
                UiText.Text("SkipTheStartupWarningForEnabledModsThatDo");
            ignoreCompatibilityItem.IsCheckable = true;
            ignoreCompatibilityItem.IsChecked = ModManagerPlus.autoIgnoreCompatibilityWarnings;
            ignoreCompatibilityItem.Click += (s, e) =>
            {
                ModManagerPlus.autoIgnoreCompatibilityWarnings = ignoreCompatibilityItem.IsChecked;
                ModConfiguration.SaveOption("autoIgnoreCompatibilityWarnings", ModManagerPlus.autoIgnoreCompatibilityWarnings);
            };
            options.Items.Add(ignoreCompatibilityItem);

            menu.Items.Add(options);
            buttonFrame.Child = menu;
            return buttonFrame;
        }
    }
}
