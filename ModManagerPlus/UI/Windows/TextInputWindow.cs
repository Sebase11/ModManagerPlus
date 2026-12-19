using Noesis;
using System;
using static ModManagerPlus.PopupWindow;
using static ModManagerPlus.PopupColors;

namespace ModManagerPlus
{
    internal static class TextInputWindow
    {
        internal static void Show(
            Grid paneRoot,
            string title,
            string label,
            string initialText,
            string confirmLabel,
            bool allowEmpty,
            Action<string> onConfirm)
        {
            if (paneRoot == null)
                return;

            Border dimmer = new Border();
            dimmer.Background = new SolidColorBrush(
                new Noesis.Color { R = 0, G = 0, B = 0, A = 150 });
            dimmer.HorizontalAlignment = HorizontalAlignment.Stretch;
            dimmer.VerticalAlignment = VerticalAlignment.Stretch;
            if (paneRoot.RowDefinitions.Count > 0)
                Grid.SetRowSpan(dimmer, paneRoot.RowDefinitions.Count);
            Panel.SetZIndex(dimmer, 400);

            PopupWindowChrome prompt = CreatePopupWindow(title, 470f, 220f);
            Border card = prompt.Root;
            card.Visibility = Visibility.Visible;

            StackPanel cardContent = new StackPanel { Orientation = Orientation.Vertical };
            cardContent.Margin = new Thickness(18f, 16f, 18f, 12f);

            TextBlock labelTb = new TextBlock();
            labelTb.Text = label;
            labelTb.FontSize = 13f;
            labelTb.Foreground = new SolidColorBrush(PopupTextColor);
            labelTb.Margin = new Thickness(0f, 0f, 0f, 8f);
            cardContent.Children.Add(labelTb);

            TextBox inputBox = CreatePopupTextBox(initialText);
            cardContent.Children.Add(inputBox);
            prompt.Content.Children.Add(cardContent);
            dimmer.Child = card;
            paneRoot.Children.Add(dimmer);

            Button cancelBtn = CreatePopupActionButton(UiText.Text("Cancel"), 84f);
            cancelBtn.Click += (s, e) =>
            {
                paneRoot.Children.Remove(dimmer);
            };
            prompt.Actions.Children.Add(cancelBtn);

            Button confirmBtn = CreatePopupActionButton(confirmLabel, 84f);
            Action confirm = () =>
            {
                string entered = inputBox.Text?.Trim() ?? string.Empty;
                if (!allowEmpty && string.IsNullOrEmpty(entered))
                    entered = initialText ?? string.Empty;
                paneRoot.Children.Remove(dimmer);
                onConfirm?.Invoke(entered);
            };
            confirmBtn.Click += (s, e) =>
            {
                confirm();
            };
            prompt.Actions.Children.Add(confirmBtn);

            prompt.CloseButton.Click += (s, e) => paneRoot.Children.Remove(dimmer);
            inputBox.KeyDown += (s, e) =>
            {
                if (e.Key != Key.Return)
                    return;
                confirm();
                e.Handled = true;
            };

            inputBox.Focus();
        }
    }
}
