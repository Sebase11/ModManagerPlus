using Noesis;
using SeaPower;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed class ModGridCard
    {
        private readonly ModCardControls _controls;
        private readonly ModDragController _drag;

        internal ModGridCard(ModCardControls controls, ModDragController drag)
        {
            _controls = controls;
            _drag = drag;
        }

        internal ModCardView BuildModCard(EnrichedDirectory entry)
        {
            SearchDirectory dir = entry.Dir;
            RestoreProtectedDirectoryState(dir);

            Border cardShell = CreateCardShell();
            Grid card = CreateCardLayout();
            var orderInput = AddOrderControls(card, dir);
            var chk = AddEnabledCheckBox(card, dir);
            AddOriginBadge(card, dir);
            var thumb = AddThumbnail(card, entry);
            var descScroll = AddDescription(card, dir);

            var dllBadge = AnchorChainBadge.Create(dir);
            Grid.SetRow(dllBadge, 2); Grid.SetColumn(dllBadge, 3);
            card.Children.Add(dllBadge);
            descScroll.Margin = new Thickness(0f, 0f, dir.IsDllMod ? 42f : 0f, 0f);

            Noesis.ContextMenu menu = _controls.Menu.Create(entry, out MenuItem addToActivePreset, out MenuItem removeFromActivePreset);

            card.ContextMenu = menu;
            cardShell.Child = card;
            cardShell.ContextMenu = menu;
            _drag.WireModCardDrag(cardShell, entry);
            return new ModCardView(
                cardShell,
                orderInput,
                chk,
                thumb,
                dllBadge,
                descScroll,
                addToActivePreset,
                removeFromActivePreset);
        }

        private static Border CreateCardShell()
        {
            Border cardShell = new Border();
            cardShell.Margin = new Thickness(8f);
            cardShell.BorderThickness = new Thickness(5f);
            cardShell.Padding = new Thickness(0f);
            cardShell.HorizontalAlignment = HorizontalAlignment.Stretch;
            cardShell.VerticalAlignment = VerticalAlignment.Top;
            cardShell.MaxHeight = 240f;
            cardShell.BorderBrush = new SolidColorBrush(new Noesis.Color { R = 43, G = 45, B = 49, A = 255 });
            cardShell.Background = new SolidColorBrush(new Noesis.Color { R = 43, G = 45, B = 49, A = 255 });

            return cardShell;
        }

        private static Grid CreateCardLayout()
        {
            Grid card = new Grid();
            card.HorizontalAlignment = HorizontalAlignment.Stretch;
            card.VerticalAlignment = VerticalAlignment.Top;
            card.Background = new SolidColorBrush(new Noesis.Color { R = 0, G = 0, B = 0, A = 0 });

            card.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            card.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            card.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            card.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42f) });
            card.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(155f) });
            card.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            card.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80f) });

            return card;
        }

        private TextBox AddOrderControls(Grid card, SearchDirectory dir)
        {
            StackPanel orderControls = _controls.LoadOrder.CreateControls(dir, out TextBox orderInput);

            Grid.SetRow(orderControls, 0);
            Grid.SetRowSpan(orderControls, 2);
            Grid.SetColumn(orderControls, 0);
            card.Children.Add(orderControls);

            return orderInput;
        }

        private CheckBox AddEnabledCheckBox(Grid card, SearchDirectory dir)
        {
            CheckBox chk = _controls.CreateModEnabledCheckBox(dir, showName: true);
            Grid.SetRow(chk, 0); Grid.SetColumn(chk, 1);
            Grid.SetRowSpan(chk, 2); Grid.SetColumnSpan(chk, 2);
            card.Children.Add(chk);

            return chk;
        }

        private void AddOriginBadge(Grid card, SearchDirectory dir)
        {
            Image tagBadge = new Image();
            tagBadge.Margin = new Thickness(4f, 4f, 4f, 4f);
            tagBadge.HorizontalAlignment = HorizontalAlignment.Right;
            tagBadge.VerticalAlignment = VerticalAlignment.Top;
            tagBadge.MaxHeight = 30;
            tagBadge.MaxWidth = 30;
            if (dir.IsSteam)
            {
                tagBadge.ToolTip = UiText.Text("ThisModIsFromTheSteamWorkshop");
                if (_controls.Assets.TryGetValue("steam", out object steam))
                    tagBadge.Source = steam as ImageSource;
            }
            else
            {
                tagBadge.ToolTip = UiText.Text("ThisModIsFromALocalFolder");
                if (_controls.Assets.TryGetValue("local", out object local))
                    tagBadge.Source = local as ImageSource;
            }

            Grid.SetColumn(tagBadge, 3); Grid.SetRow(tagBadge, 0);
            card.Children.Add(tagBadge);
        }

        private Image AddThumbnail(Grid card, EnrichedDirectory entry)
        {
            Image thumb = new Image();
            thumb.Width = 150; thumb.Height = 150f;
            thumb.Margin = new Thickness(0f, 0f, 0f, 8f);
            thumb.HorizontalAlignment = HorizontalAlignment.Left;
            thumb.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetRow(thumb, 2); Grid.SetColumn(thumb, 1);

            card.Children.Add(thumb);

            _controls.InitializeCardThumbnail(entry, thumb);

            return thumb;
        }

        private static ScrollViewer AddDescription(Grid card, SearchDirectory dir)
        {
            ScrollViewer descScroll = new ScrollViewer();
            descScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            descScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            descScroll.MaxHeight = 150f;

            descScroll.PreviewMouseWheel += (s, e) =>
            {
                var parent = FindParentScrollViewer((DependencyObject)s);
                if (parent != null)
                    parent.ScrollToVerticalOffset(parent.VerticalOffset - e.Delta * 0.2f);
                e.Handled = true;
            };

            TextBlock desc = new TextBlock();
            desc.Text = dir.Description;
            desc.TextWrapping = TextWrapping.Wrap;
            desc.Foreground = new SolidColorBrush(Noesis.Colors.Azure);
            desc.FontSize = 15f;

            descScroll.Content = desc;
            Grid.SetRow(descScroll, 2); Grid.SetColumn(descScroll, 2);
            Grid.SetColumnSpan(descScroll, 2);
            card.Children.Add(descScroll);

            return descScroll;
        }

        private static ScrollViewer? FindParentScrollViewer(DependencyObject obj)
        {
            while (obj != null)
            {
                obj = VisualTreeHelper.GetParent(obj);
                if (obj is ScrollViewer sv)
                    return sv;
            }
            return null;
        }
    }
}
