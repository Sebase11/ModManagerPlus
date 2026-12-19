using Noesis;
using System;
using static ModManagerPlus.PopupColors;
using static ModManagerPlus.PopupWindow;

namespace ModManagerPlus
{
    internal sealed class ModViewSwitcher
    {
        private readonly Action<bool> _select;
        private bool _list;

        internal ModViewSwitcher(Action<bool> select) => _select = select;

        private Button? _gridViewButton;
        private Button? _listViewButton;

        internal StackPanel Build(bool list)
        {
            var strip = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _gridViewButton = CreateViewButton(UiText.Text("GridView"), list: false);
            _listViewButton = CreateViewButton(UiText.Text("ListView"), list: true);
            _listViewButton.Margin = new Thickness(2f, 0f, 0f, 0f);
            strip.Children.Add(_gridViewButton);
            strip.Children.Add(_listViewButton);
            Refresh(list);
            return strip;
        }

        private Button CreateViewButton(string label, bool list)
        {
            var button = CreatePopupActionButton(label, 0f);
            button.Width = 34f;
            button.Height = 26f;
            button.Padding = new Thickness(0f);
            button.Margin = new Thickness(0f);
            button.BorderThickness = new Thickness(0f, 0f, 0f, 2f);
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            button.VerticalContentAlignment = VerticalAlignment.Center;
            button.ToolTip = label;
            button.Content = new Path { Data = Geometry.Parse(ViewModeIcons.ReadPath(list)), Width = 16f, Height = 16f,
                Stretch = Stretch.Uniform, IsHitTestVisible = false };
            button.Click += (s, e) =>
            {
                if (_list == list) return;
                _select(list);
                ModConfiguration.PreferListView = list;
                ModConfiguration.SaveOption("listView", list);
            };
            return button;
        }

        internal void Refresh(bool list)
        {
            _list = list;
            SetViewButtonAppearance(_gridViewButton, !_list);
            SetViewButtonAppearance(_listViewButton, _list);
        }

        private static void SetViewButtonAppearance(Button? button, bool selected)
        {
            if (button == null) return;
            button.Background = new SolidColorBrush(selected ? PopupButtonColor : PopupTitleBarColor);
            button.BorderBrush = new SolidColorBrush(selected ? ModInfoAccentColor : PopupDividerColor);
            if (button.Content is Path icon)
            {
                icon.Fill = new SolidColorBrush(ModInfoAccentColor);
                icon.Opacity = selected ? 1f : 0.78f;
            }
        }
    }
}
