using Noesis;
using static ModManagerPlus.PopupColors;

namespace ModManagerPlus
{
    internal sealed class PopupWindowChrome
    {
        public Border Root { get; }
        public Grid Content { get; }
        public Grid Footer { get; }
        public ContentControl FooterMessage { get; }
        public StackPanel Actions { get; }
        public Button CloseButton { get; }

        public PopupWindowChrome(
            Border root,
            Grid content,
            Grid footer,
            ContentControl footerMessage,
            StackPanel actions,
            Button closeButton)
        {
            Root = root;
            Content = content;
            Footer = footer;
            FooterMessage = footerMessage;
            Actions = actions;
            CloseButton = closeButton;
        }
    }

    internal static class PopupWindow
    {
        internal static PopupWindowChrome CreatePopupWindow(
            string title,
            float width,
            float height,
            bool embedded = false)
        {
            Border root = new Border();
            root.Width = embedded ? float.NaN : width;
            root.Height = embedded ? float.NaN : height;
            root.HorizontalAlignment = embedded ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
            root.VerticalAlignment = embedded ? VerticalAlignment.Stretch : VerticalAlignment.Center;
            root.ClipToBounds = embedded;
            root.Background = new SolidColorBrush(PopupBodyColor);
            root.BorderThickness = new Thickness(0f);
            root.Visibility = Visibility.Collapsed;

            Grid frame = new Grid();
            frame.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28f) });
            frame.RowDefinitions.Add(new RowDefinition
            {
                Height = new GridLength(1f, GridUnitType.Star)
            });
            frame.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid titleBar = new Grid();
            titleBar.Background = new SolidColorBrush(PopupTitleBarColor);
            if (!embedded) titleBar.Cursor = Cursors.Hand;
            titleBar.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(1f, GridUnitType.Star)
            });
            titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(embedded ? 0f : 28f) });

            TextBlock titleText = new TextBlock();
            titleText.Text = (title ?? string.Empty).ToUpperInvariant();
            titleText.FontSize = 11f;
            titleText.Foreground = new SolidColorBrush(PopupMutedTextColor);
            titleText.VerticalAlignment = VerticalAlignment.Center;
            titleText.Margin = new Thickness(5f, 0f, 0f, 0f);
            Grid.SetColumn(titleText, 0);
            titleBar.Children.Add(titleText);

            Button closeButton = CreatePopupActionButton("X", 28f);
            closeButton.Width = 28f;
            closeButton.Height = 28f;
            closeButton.Padding = new Thickness(0f);
            closeButton.Margin = new Thickness(0f);
            closeButton.ToolTip = UiText.Text("Close");
            closeButton.Click += (s, e) => root.Visibility = Visibility.Collapsed;
            Grid.SetColumn(closeButton, 1);
            titleBar.Children.Add(closeButton);

            if (embedded) closeButton.Visibility = Visibility.Collapsed;
            else WirePopupWindowDrag(titleBar, root);
            Grid.SetRow(titleBar, 0);
            frame.Children.Add(titleBar);

            Grid content = new Grid();
            content.Background = new SolidColorBrush(PopupBodyColor);
            content.Margin = new Thickness(0f);
            Grid.SetRow(content, 1);
            frame.Children.Add(content);

            Grid footer = new Grid();
            footer.Background = new SolidColorBrush(PopupBodyColor);
            footer.MinHeight = 37f;
            footer.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(1f, GridUnitType.Star)
            });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            ContentControl footerMessage = new ContentControl();
            footerMessage.VerticalAlignment = VerticalAlignment.Center;
            footerMessage.Margin = new Thickness(7f, 4f, 8f, 4f);
            Grid.SetColumn(footerMessage, 0);
            footer.Children.Add(footerMessage);

            StackPanel actions = new StackPanel();
            actions.Orientation = Orientation.Horizontal;
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            actions.VerticalAlignment = VerticalAlignment.Center;
            actions.Margin = new Thickness(3f, 4f, 5f, 4f);
            Grid.SetColumn(actions, 1);
            footer.Children.Add(actions);

            Grid.SetRow(footer, 2);
            frame.Children.Add(footer);

            root.Child = frame;
            return new PopupWindowChrome(
                root,
                content,
                footer,
                footerMessage,
                actions,
                closeButton);
        }

        internal static Button CreatePopupActionButton(string text, float minWidth = 82f)
        {
            Button button = new Button();
            button.Content = text;
            button.MinWidth = minWidth;
            button.Height = 27f;
            button.FontSize = 11f;
            button.Padding = new Thickness(8f, 2f, 8f, 2f);
            button.Margin = new Thickness(4f, 0f, 0f, 0f);
            button.Background = new SolidColorBrush(PopupButtonColor);
            button.BorderBrush = new SolidColorBrush(PopupBorderColor);
            button.BorderThickness = new Thickness(1f);
            button.Foreground = new SolidColorBrush(PopupTextColor);
            return button;
        }

        internal static TextBlock CreatePopupHeading(string text)
        {
            TextBlock heading = new TextBlock();
            heading.Text = text;
            heading.FontSize = 13f;
            heading.Foreground = new SolidColorBrush(PopupTextColor);
            heading.VerticalAlignment = VerticalAlignment.Center;
            return heading;
        }

        internal static TextBox CreatePopupTextBox(string initialText)
        {
            TextBox input = new TextBox();
            input.Text = initialText ?? string.Empty;
            input.FontSize = 14f;
            input.Foreground = new SolidColorBrush(PopupTextColor);
            input.Background = new SolidColorBrush(PopupPanelColor);
            input.BorderBrush = new SolidColorBrush(PopupDividerColor);
            input.BorderThickness = new Thickness(1f);
            input.Padding = new Thickness(8f, 5f, 8f, 5f);
            input.Height = 35f;
            return input;
        }

        private static void WirePopupWindowDrag(Grid titleBar, Border root)
        {
            TranslateTransform translation = new TranslateTransform();
            root.RenderTransform = translation;

            bool dragging = false;
            Point dragStart = new Point();
            float originX = 0f;
            float originY = 0f;

            titleBar.MouseLeftButtonDown += (s, e) =>
            {
                dragging = true;
                dragStart = e.GetPosition(null);
                originX = translation.X;
                originY = translation.Y;
                titleBar.CaptureMouse();
                e.Handled = true;
            };

            titleBar.MouseMove += (s, e) =>
            {
                if (!dragging)
                    return;

                Point current = e.GetPosition(null);
                translation.X = originX + current.X - dragStart.X;
                translation.Y = originY + current.Y - dragStart.Y;
                e.Handled = true;
            };

            titleBar.MouseLeftButtonUp += (s, e) =>
            {
                if (!dragging)
                    return;

                dragging = false;
                titleBar.ReleaseMouseCapture();
                e.Handled = true;
            };
        }
    }
}
