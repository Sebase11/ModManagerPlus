using Noesis;
using SeaPower;
using System;
using static ModManagerPlus.ModDirectoryRules;
using static ModManagerPlus.PopupColors;

namespace ModManagerPlus
{
    internal sealed class ModLoadOrderInput
    {
        private readonly LoadOrderService _order;
        private readonly Action<SearchDirectory, int> _move;
        private readonly Func<bool> _isAttached;

        internal ModLoadOrderInput(LoadOrderService order, Action<SearchDirectory, int> move, Func<bool> isAttached)
        {
            _order = order;
            _move = move;
            _isAttached = isAttached;
        }

        internal StackPanel CreateControls(SearchDirectory dir, out TextBox orderInput)
        {
            bool canEdit = IsLoadOrderEntry(dir);
            StackPanel orderControls = new StackPanel();
            orderControls.Orientation = Orientation.Vertical;
            orderControls.HorizontalAlignment = HorizontalAlignment.Center;
            orderControls.VerticalAlignment = VerticalAlignment.Center;

            Button up = new Button();
            up.Content = "▲";
            up.Width = 32f; up.Height = 18f;
            up.Padding = new Thickness(0f);
            up.Margin = new Thickness(0f, 0f, 0f, 1f);
            up.FontSize = 9f;
            up.HorizontalAlignment = HorizontalAlignment.Center;
            up.IsEnabled = canEdit;
            up.Click += (s, e) => _move(dir, _order.Position(dir) - 1);
            orderControls.Children.Add(up);

            orderInput = CreateLoadOrderInput(dir);
            orderControls.Children.Add(orderInput);

            Button down = new Button();
            down.Content = "▼";
            down.Width = 32f; down.Height = 18f;
            down.Padding = new Thickness(0f);
            down.Margin = new Thickness(0f, 1f, 0f, 0f);
            down.FontSize = 9f;
            down.HorizontalAlignment = HorizontalAlignment.Center;
            down.IsEnabled = canEdit;
            down.Click += (s, e) => _move(dir, _order.Position(dir) + 1);
            orderControls.Children.Add(down);
            return orderControls;
        }

        private TextBox CreateLoadOrderInput(SearchDirectory dir)
        {
            var input = new TextBox
            {
                Text = _order.Position(dir).ToString(),
                Width = 32f, Height = 24f, FontSize = 12f, MaxLength = 11,
                Padding = new Thickness(2f, 1f, 2f, 1f),
                Margin = new Thickness(0f, 1f, 0f, 1f),
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush(PopupTextColor),
                Background = new SolidColorBrush(PopupPanelColor),
                BorderBrush = new SolidColorBrush(PopupDividerColor),
                BorderThickness = new Thickness(1f),
                ToolTip = UiText.Text("LoadOrderPositionClickToEnterANewPosition"),
                IsEnabled = IsLoadOrderEntry(dir),
                IsReadOnly = !IsLoadOrderEntry(dir)
            };
            bool committing = false;
            void Commit()
            {
                if (!_isAttached() || committing) return;
                committing = true;
                try
                {
                    int current = _order.Position(dir);
                    if (IsLoadOrderEntry(dir) && current > 0 &&
                        LoadOrderInput.TryPosition(input.Text, _order.Entries().Count, out int requested) && requested != current)
                    {
                        // Commit the entire number, never each intermediate keystroke.
                        // Use the existing deferred reorder/preset/thumbnail-safe path.
                        input.Text = requested.ToString();
                        _move(dir, requested);
                    }
                    input.Text = _order.Position(dir).ToString();
                }
                finally { committing = false; }
            }
            input.GotKeyboardFocus += (s, e) => input.SelectAll();
            input.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (input.IsKeyboardFocusWithin) return;
                input.Focus(); input.SelectAll(); e.Handled = true;
            };
            input.LostKeyboardFocus += (s, e) =>
            {
                if (!input.IsKeyboardFocusWithin) Commit();
            };
            input.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Return)
                {
                    e.Handled = true;
                    Commit(); input.SelectAll();
                }
                else if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    input.Text = _order.Position(dir).ToString();
                    input.SelectAll();
                }
            };
            return input;
        }
    }
}
