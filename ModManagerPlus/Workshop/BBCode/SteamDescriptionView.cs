using Noesis;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModManagerPlus
{
    /// <summary>Steam BBCode rendered as native controls, without executing downloaded markup.</summary>
    internal static class SteamDescriptionView
    {
        private static readonly Color TextColor = new Color { R = 190, G = 194, B = 197, A = 255 };
        private static readonly Color Accent = new Color { R = 215, G = 76, B = 62, A = 255 };
        private static readonly Color PanelColor = new Color { R = 38, G = 41, B = 45, A = 255 };
        private struct TextStyle
        {
            public bool Bold, Italic;
            public float Size;
            public TextDecorations Decoration;
        }

        public static StackPanel Build(string text, Action<string> openLink, Action<Image, string, TextBlock, FrameworkElement> loadImage)
        {
            var panel = new StackPanel { Orientation = Orientation.Vertical };
            Render(panel, SteamBbCode.Parse(text).Children, new TextStyle { Size = 13f }, openLink, loadImage);
            return panel;
        }

        private static TextBlock NewText(TextStyle style) => new TextBlock
        {
            FontSize = style.Size,
            FontWeight = style.Bold ? FontWeight.Bold : FontWeight.Normal,
            FontStyle = style.Italic ? FontStyle.Italic : FontStyle.Normal,
            Foreground = new SolidColorBrush(TextColor),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0f, 0f, 0f, 5f)
        };

        private static void Render(StackPanel parent, IEnumerable<SteamBbNode> nodes, TextStyle style,
            Action<string> openLink, Action<Image, string, TextBlock, FrameworkElement> loadImage)
        {
            TextBlock? text = null;
            foreach (SteamBbNode node in nodes)
            {
                if (IsBlock(node.Tag))
                {
                    text = null;
                    parent.Children.Add(Block(node, style, openLink, loadImage));
                }
                else
                {
                    if (text == null) { text = NewText(style); parent.Children.Add(text); }
                    AddInline(text.Inlines, node, style, openLink, loadImage);
                }
            }
        }

        private static bool IsBlock(string tag) => tag == "h1" || tag == "h2" || tag == "h3" ||
            tag == "list" || tag == "olist" || tag == "quote" || tag == "code" || tag == "hr" ||
            tag == "table" || tag == "img" || tag == "previewyoutube";

        private static UIElement Block(SteamBbNode node, TextStyle style, Action<string> openLink,
            Action<Image, string, TextBlock, FrameworkElement> loadImage)
        {
            var content = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0f, 5f, 0f, 8f) };
            if (node.Tag == "h1" || node.Tag == "h2" || node.Tag == "h3")
            {
                style.Bold = true;
                style.Size = node.Tag == "h1" ? 20f : node.Tag == "h2" ? 17f : 15f;
                Render(content, node.Children, style, openLink, loadImage);
                return content;
            }
            if (node.Tag == "hr")
                return new Border { Height = 1f, Margin = new Thickness(0f, 8f, 0f, 8f),
                    Background = new SolidColorBrush(new Color { R = 63, G = 67, B = 71, A = 255 }) };
            if (node.Tag == "code")
            {
                var code = NewText(style);
                code.Text = node.Value;
                code.FontFamily = new FontFamily("Consolas");
                var scroll = new ScrollViewer { Content = code, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
                return new Border { Child = scroll, Padding = new Thickness(10f), Margin = new Thickness(0f, 6f, 0f, 6f),
                    Background = new SolidColorBrush(PanelColor) };
            }
            if (node.Tag == "quote")
            {
                if (!string.IsNullOrEmpty(node.Value))
                {
                    var author = NewText(style);
                    author.Text = UiText.Format("OriginallyPostedBy", node.Value.Trim('"', '\''));
                    author.Foreground = new SolidColorBrush(Accent);
                    content.Children.Add(author);
                }
                Render(content, node.Children, style, openLink, loadImage);
                return new Border { Child = content, Background = new SolidColorBrush(PanelColor),
                    Padding = new Thickness(12f, 4f, 8f, 4f), Margin = new Thickness(0f, 4f, 0f, 6f),
                    BorderBrush = new SolidColorBrush(Accent), BorderThickness = new Thickness(2f, 0f, 0f, 0f) };
            }
            if (node.Tag == "list" || node.Tag == "olist")
            {
                int index = 0;
                foreach (var item in node.Children)
                {
                    if (item.Tag != "*")
                    {
                        if (!string.IsNullOrWhiteSpace(item.PlainText())) Render(content, new[] { item }, style, openLink, loadImage);
                        continue;
                    }
                    var row = new Grid();
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32f) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
                    var marker = NewText(style);
                    marker.Text = node.Tag == "olist" ? (++index) + "." : "•";
                    row.Children.Add(marker);
                    var body = new StackPanel { Orientation = Orientation.Vertical };
                    Render(body, item.Children, style, openLink, loadImage);
                    Grid.SetColumn(body, 1);
                    row.Children.Add(body);
                    content.Children.Add(row);
                }
                return content;
            }
            if (node.Tag == "table")
            {
                var rows = node.Children.Where(n => n.Tag == "tr").Take(128).ToList();
                int columns = Math.Min(12, rows.Select(r => r.Children.Count(c => c.Tag == "td" || c.Tag == "th")).DefaultIfEmpty(1).Max());
                if (columns == 0) columns = 1;
                var grid = new Grid { Margin = new Thickness(0f, 5f, 0f, 8f) };
                for (int c = 0; c < columns; c++)
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
                for (int r = 0; r < rows.Count; r++)
                {
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    int c = 0;
                    foreach (var cell in rows[r].Children.Where(n => n.Tag == "td" || n.Tag == "th").Take(columns))
                    {
                        var body = new StackPanel { Orientation = Orientation.Vertical };
                        var cellStyle = style;
                        cellStyle.Bold |= cell.Tag == "th";
                        Render(body, cell.Children, cellStyle, openLink, loadImage);
                        var frame = new Border { Child = body, Padding = new Thickness(6f),
                            BorderThickness = new Thickness(1f), Background = new SolidColorBrush(PanelColor),
                            BorderBrush = new SolidColorBrush(new Color { R = 63, G = 67, B = 71, A = 255 }) };
                        Grid.SetRow(frame, r); Grid.SetColumn(frame, c++);
                        grid.Children.Add(frame);
                    }
                }
                return grid;
            }
            if (node.Tag == "img")
            {
                string url = DescriptionMedia.ImageUrl(node);
                var image = new Image { Height = 220f, Stretch = Stretch.Uniform, Margin = new Thickness(0f, 4f, 0f, 4f) };
                // An empty Image can measure as zero in Noesis. Reserve layout independently
                // of its Source, and use this frame for lazy-loading visibility checks.
                var frame = new Border { Child = image, MinHeight = 228f, MinWidth = 64f };
                var status = NewText(new TextStyle { Size = 11f });
                status.Text = UiText.Text("LoadingImage");
                content.Children.Add(frame);
                content.Children.Add(status);
                loadImage(image, url, status, frame);
                return content;
            }
            if (node.Tag == "previewyoutube")
            {
                string id = node.Value.Split(';')[0];
                if (System.Text.RegularExpressions.Regex.IsMatch(id, "^[A-Za-z0-9_-]{11}$"))
                    AddLink(content, UiText.Text("WatchVideoOnYouTube"), "https://www.youtube.com/watch?v=" + id, openLink);
                else
                {
                    var fallback = NewText(style); fallback.Text = node.PlainText(); content.Children.Add(fallback);
                }
                return content;
            }
            Render(content, node.Children, style, openLink, loadImage);
            return content;
        }

        private static void AddInline(InlineCollection target, SteamBbNode node, TextStyle style,
            Action<string> openLink, Action<Image, string, TextBlock, FrameworkElement> loadImage)
        {
            switch (node.Tag)
            {
                case "text": case "noparse":
                    target.Add(new Run { Text = node.Value, FontWeight = style.Bold ? FontWeight.Bold : FontWeight.Normal,
                        FontStyle = style.Italic ? FontStyle.Italic : FontStyle.Normal,
                        TextDecorations = style.Decoration, FontSize = style.Size });
                    return;
                case "b": style.Bold = true; break;
                case "i": style.Italic = true; break;
                case "u": style.Decoration = TextDecorations.Underline; break;
                case "strike": style.Decoration = TextDecorations.Strikethrough; break;
                case "url":
                    string value = string.IsNullOrEmpty(node.Value) ? node.PlainText() : node.Value;
                    if (WorkshopLinks.TryWebUrl(value, out string url))
                    {
                        var link = new Hyperlink { Foreground = new SolidColorBrush(Accent), TextDecorations = TextDecorations.Underline };
                        foreach (var child in node.Children) AddInline(link.Inlines, child, style, openLink, loadImage);
                        if (node.Children.Count == 0) link.Inlines.Add(new Run { Text = url });
                        link.Click += (s, e) => { openLink(url); e.Handled = true; };
                        target.Add(link);
                    }
                    else foreach (var child in node.Children) AddInline(target, child, style, openLink, loadImage);
                    return;
                case "spoiler":
                    var spoiler = new Button { Content = UiText.Text("SpoilerClickToReveal"), Padding = new Thickness(4f),
                        Background = new SolidColorBrush(PanelColor), Foreground = new SolidColorBrush(TextColor),
                        MaxWidth = 480f };
                    bool revealed = false;
                    StackPanel? body = null;
                    spoiler.Click += (s, e) =>
                    {
                        revealed = !revealed;
                        if (revealed && body == null)
                        {
                            body = new StackPanel { Orientation = Orientation.Vertical };
                            Render(body, node.Children, style, openLink, loadImage);
                        }
                        spoiler.Content = revealed ? (object?)body : UiText.Text("SpoilerClickToReveal");
                        e.Handled = true;
                    };
                    target.Add(new InlineUIContainer(spoiler));
                    return;
            }
            if (IsBlock(node.Tag)) target.Add(new InlineUIContainer(Block(node, style, openLink, loadImage)));
            else foreach (var child in node.Children) AddInline(target, child, style, openLink, loadImage);
        }

        private static void AddLink(StackPanel panel, string label, string value, Action<string> openLink)
        {
            var text = NewText(new TextStyle { Size = 12f });
            if (WorkshopLinks.TryWebUrl(value, out string url))
            {
                var link = new Hyperlink { Foreground = new SolidColorBrush(Accent), TextDecorations = TextDecorations.Underline };
                link.Inlines.Add(new Run { Text = label });
                link.Click += (s, e) => { openLink(url); e.Handled = true; };
                text.Inlines.Add(link);
            }
            else text.Text = UiText.Text("UnsupportedMediaLink");
            panel.Children.Add(text);
        }
    }
}
