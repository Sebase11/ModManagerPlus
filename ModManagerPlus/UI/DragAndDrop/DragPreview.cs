using Noesis;
using System.Collections.Generic;

namespace ModManagerPlus
{
    internal static class DragPreview
    {
        internal static Border BuildDragGhostCard(EnrichedDirectory entry)
        {
            Border ghost = new Border();
            ghost.Margin = new Thickness(8f);
            ghost.BorderThickness = new Thickness(3f);
            ghost.Padding = new Thickness(10f);
            ghost.MinHeight = 210f;
            ghost.MaxHeight = 240f;
            ghost.HorizontalAlignment = HorizontalAlignment.Stretch;
            ghost.VerticalAlignment = VerticalAlignment.Top;
            ghost.BorderBrush = new SolidColorBrush(new Noesis.Color { R = 215, G = 76, B = 62, A = 235 });
            ghost.Background = new SolidColorBrush(new Noesis.Color { R = 215, G = 76, B = 62, A = 34 });
            ghost.Opacity = 0.82f;
            ghost.IsHitTestVisible = false;

            TextBlock label = new TextBlock();
            label.Text = UiText.Format("DropHere", entry.Dir.Name);
            label.FontSize = 18f;
            label.TextWrapping = TextWrapping.Wrap;
            label.Foreground = new SolidColorBrush(new Noesis.Color { R = 255, G = 185, B = 176, A = 255 });
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            ghost.Child = label;

            return ghost;
        }

        internal static Border BuildDragVisual(EnrichedDirectory entry, IReadOnlyDictionary<string, object> assets)
        {
            Border visual = new Border();
            visual.Margin = new Thickness(0f);
            visual.Padding = new Thickness(0f);
            visual.BorderThickness = new Thickness(5f);
            visual.BorderBrush = new SolidColorBrush(new Noesis.Color { R = 215, G = 76, B = 62, A = 255 });
            visual.Background = new SolidColorBrush(new Noesis.Color { R = 43, G = 45, B = 49, A = 245 });
            visual.Opacity = 0.95f;
            visual.IsHitTestVisible = false;
            Panel.SetZIndex(visual, 100);

            Grid card = new Grid();
            card.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            card.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            card.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            card.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42f) });
            card.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(155f) });
            card.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            card.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80f) });

            TextBlock order = new TextBlock();
            order.Text = "⇅";
            order.FontSize = 22f;
            order.Foreground = new SolidColorBrush(new Noesis.Color { R = 255, G = 185, B = 176, A = 255 });
            order.HorizontalAlignment = HorizontalAlignment.Center;
            order.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(order, 0);
            Grid.SetRowSpan(order, 2);
            Grid.SetColumn(order, 0);
            card.Children.Add(order);

            CheckBox chk = new CheckBox();
            chk.Content = entry.Dir.Name;
            chk.Foreground = new SolidColorBrush(Noesis.Colors.Azure);
            chk.FontSize = 20f;
            chk.IsChecked = entry.Dir.IsChecked;
            chk.IsHitTestVisible = false;
            chk.VerticalAlignment = VerticalAlignment.Center;
            chk.Margin = new Thickness(5f, 0f, 5f, 0f);
            Grid.SetRow(chk, 0);
            Grid.SetRowSpan(chk, 2);
            Grid.SetColumn(chk, 1);
            Grid.SetColumnSpan(chk, 2);
            card.Children.Add(chk);

            Image tagBadge = new Image();
            tagBadge.Margin = new Thickness(4f);
            tagBadge.HorizontalAlignment = HorizontalAlignment.Right;
            tagBadge.VerticalAlignment = VerticalAlignment.Top;
            tagBadge.MaxHeight = 30f;
            tagBadge.MaxWidth = 30f;
            if (entry.Dir.IsSteam)
            {
                if (assets.TryGetValue("steam", out object steam))
                    tagBadge.Source = steam as ImageSource;
            }
            else if (assets.TryGetValue("local", out object local))
            {
                tagBadge.Source = local as ImageSource;
            }
            Grid.SetColumn(tagBadge, 3);
            Grid.SetRow(tagBadge, 0);
            card.Children.Add(tagBadge);

            Image thumb = new Image();
            thumb.Width = 150f;
            thumb.Height = 150f;
            thumb.Margin = new Thickness(0f, 0f, 0f, 8f);
            thumb.HorizontalAlignment = HorizontalAlignment.Left;
            thumb.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetRow(thumb, 2);
            Grid.SetColumn(thumb, 1);
            if (entry.Dir.IsSteam && entry.ResolvedThumbnail != null)
                thumb.Source = entry.ResolvedThumbnail;
            else if (!entry.Dir.IsSteam && assets.TryGetValue("local_mod", out object localMod))
                thumb.Source = localMod as ImageSource;
            else if (assets.TryGetValue("img_not_found", out object placeholder))
                thumb.Source = placeholder as ImageSource;
            card.Children.Add(thumb);

            TextBlock desc = new TextBlock();
            desc.Text = entry.Dir.Description;
            desc.TextWrapping = TextWrapping.Wrap;
            desc.Foreground = new SolidColorBrush(Noesis.Colors.Azure);
            desc.FontSize = 15f;
            desc.MaxHeight = 150f;
            desc.Margin = new Thickness(0f, 0f, entry.Dir.IsDllMod ? 42f : 0f, 0f);
            Grid.SetRow(desc, 2);
            Grid.SetColumn(desc, 2);
            Grid.SetColumnSpan(desc, 2);
            card.Children.Add(desc);

            var dragDllBadge = AnchorChainBadge.Create(entry.Dir);
            Grid.SetRow(dragDllBadge, 2); Grid.SetColumn(dragDllBadge, 3);
            card.Children.Add(dragDllBadge);

            visual.Child = card;

            return visual;
        }
    }
}
