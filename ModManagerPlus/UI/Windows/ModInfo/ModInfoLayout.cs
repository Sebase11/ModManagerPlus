using Noesis;
using System;
using static ModManagerPlus.PopupColors;
using static ModManagerPlus.PopupWindow;

namespace ModManagerPlus
{
    internal sealed partial class ModInfoWindow
    {
        private Image _thumbnail = null!;
        private Image _gallery = null!;
        private Image _galleryOutgoing = null!;

        private Grid _galleryArea = null!;
        private Grid _galleryViewport = null!;
        private TextBlock _title = null!;
        private TextBlock _author = null!;
        private Image _authorAvatar = null!;
        private MenuItem _contributors = null!;
        private RowDefinition _galleryRow = null!;
        private TextBlock _stats = null!;
        private TextBlock _ratingText = null!;
        private StackPanel _stars = null!;
        private TextBlock _galleryStatus = null!;
        private TextBlock _status = null!;
        private ScrollViewer _description = null!;
        private Button _previous = null!;
        private Button _next = null!;

        private void BuildMetadataColumn(Grid layout)
        {
            var entry = _entry;
            var leftScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(0f, 0f, 8f, 0f) };
            var left = new StackPanel { Orientation = Orientation.Vertical };
            _thumbnail = new Image { Height = 256f, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0f, 0f, 0f, 8f) };
            left.Children.Add(_thumbnail);
            _title = InfoText(entry.Dir.Name, 20f); left.Children.Add(_title);
            left.Children.Add(InfoText(UiText.Text("HeadingAUTHOR"), 11f, muted: true));
            _author = InfoText(entry.Dir.IsSteam ? UiText.Text("Loading") : UiText.Text("NotAvailableForLocalMods"), 14f);
            var authorRow = new Grid { Margin = new Thickness(0f, 3f, 0f, 6f) };
            authorRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42f) });
            authorRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            _authorAvatar = new Image { Width = 34f, Height = 34f, Stretch = Stretch.Uniform };
            authorRow.Children.Add(AvatarFrame(_authorAvatar));
            _author.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_author, 1); authorRow.Children.Add(_author);
            left.Children.Add(authorRow);

            AddContributorMenu(left);

            left.Children.Add(InfoText(UiText.Text("HeadingWORKSHOPRATING"), 11f, muted: true));
            _stars = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0f, 3f, 0f, 3f) };
            left.Children.Add(_stars);
            _ratingText = InfoText(entry.Dir.IsSteam ? UiText.Text("Loading") : UiText.Text("NotAvailable"), 12f);
            left.Children.Add(_ratingText);
            _stats = InfoText(entry.Dir.IsSteam ? UiText.Text("SubscribersLoadingVisitorsLoading") : UiText.Text("LocalModNoWorkshopStatistics"), 14f);
            _stats.Margin = new Thickness(0f, 14f, 0f, 8f); left.Children.Add(_stats);
            if (entry.Dir.IsSteam) left.Children.Add(InfoText(UiText.Format("WorkshopID", entry.Dir.steamId), 11f, muted: true));
            InitializeDependencyList(left, leftScroll);
            leftScroll.Content = left;
            layout.Children.Add(leftScroll);
        }

        private void AddContributorMenu(StackPanel left)
        {
            var contributorsMenu = new Menu { Background = new SolidColorBrush(PopupButtonColor), Height = 30f };
            _contributors = new MenuItem { Header = UiText.Text("Contributors"), IsEnabled = false,
                Foreground = new SolidColorBrush(ModInfoAccentColor), Height = 30f, Width = 250f,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                ToolTip = UiText.Text("ShowOtherPeopleListedInTheWorkshopCreatedBy") };
            _contributors.Items.Add(new MenuItem { Header = UiText.Text("Loading"), IsEnabled = false });
            // Configure before mouse/keyboard opening, not only after the
            // submenu has already appeared. The native popup owns playback.
            _contributors.Loaded += (s, e) => PrepareContributorAnimation();
            _contributors.PreviewMouseLeftButtonDown += (s, e) => PrepareContributorAnimation();
            _contributors.PreviewKeyDown += (s, e) => PrepareContributorAnimation();
            _contributors.MouseEnter += (s, e) => PrepareContributorAnimation();
            _contributors.SubmenuOpened += (s, e) =>
            { PrepareContributorAnimation(); LoadContributors(); };
            contributorsMenu.Items.Add(_contributors);
            left.Children.Add(contributorsMenu);
            if (!_entry.Dir.IsSteam) contributorsMenu.Visibility = Visibility.Collapsed;
        }

        private void BuildMediaColumn(Grid layout)
        {
            var right = new Grid();
            _galleryRow = new RowDefinition { Height = GridLength.Auto };
            right.RowDefinitions.Add(_galleryRow);
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1f, GridUnitType.Star) });

            BuildGallery();

            right.Children.Add(_galleryArea);
            var heading = InfoText(UiText.Text("HeadingDESCRIPTION"), 11f, muted: true);
            Grid.SetRow(heading, 1); right.Children.Add(heading);
            _description = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, CanContentScroll = false,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Background = new SolidColorBrush(PopupPanelColor), Padding = new Thickness(10f) };
            _description.ScrollChanged += (s, e) => PumpInlineImages();
            _description.LayoutUpdated += (s, e) => PumpInlineImages();
            Grid.SetRow(_description, 2); right.Children.Add(_description);
            Grid.SetColumn(right, 1); layout.Children.Add(right);
        }

        private void BuildGallery()
        {
            _galleryArea = new Grid { Margin = new Thickness(0f, 0f, 0f, 6f) };
            _galleryArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _galleryArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _galleryViewport = new Grid { ClipToBounds = true };
            _galleryOutgoing = new Image { Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false, RenderTransform = _outgoingTranslation, Opacity = 0f };
            _gallery = new Image { Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false, RenderTransform = _galleryTranslation };
            _galleryViewport.Children.Add(_galleryOutgoing);
            _galleryViewport.Children.Add(_gallery);
            _galleryArea.Children.Add(_galleryViewport);

            _previous = CreatePopupActionButton("<", 30f);
            _previous.ToolTip = UiText.Text("PreviousImage");
            _previous.Height = 46f;
            _previous.HorizontalAlignment = HorizontalAlignment.Left;
            _previous.VerticalAlignment = VerticalAlignment.Center;
            _previous.Margin = new Thickness(6f, 0f, 0f, 0f);
            _previous.Click += (s, e) => SelectPreview(_galleryIndex - 1);
            _galleryViewport.Children.Add(_previous);
            _galleryStatus = InfoText(UiText.Text("LoadingWorkshopImages"), 11f);
            _galleryStatus.Margin = new Thickness(4f, 5f, 4f, 0f);
            _galleryStatus.MouseLeftButtonUp += (s, e) =>
            {
                if (_previews.Count == 0 || _previews[_galleryIndex].IsImage) return;
                OpenLink(_previews[_galleryIndex].Url); e.Handled = true;
            };
            Grid.SetRow(_galleryStatus, 1); _galleryArea.Children.Add(_galleryStatus);

            _next = CreatePopupActionButton(">", 30f); _next.ToolTip = UiText.Text("NextImage");
            _next.Height = 46f;
            _next.HorizontalAlignment = HorizontalAlignment.Right;
            _next.VerticalAlignment = VerticalAlignment.Center;
            _next.Margin = new Thickness(0f, 0f, 6f, 0f);
            _next.Click += (s, e) => SelectPreview(_galleryIndex + 1);
            _galleryViewport.Children.Add(_next);

            _previous.IsEnabled = _next.IsEnabled = false;

            _window.Root.SizeChanged += (s, e) => UpdateInfoSize();
            UpdateInfoSize();
        }

        private void BuildFooter()
        {
            _status = InfoText(_entry.Dir.IsSteam ? UiText.Text("LoadingWorkshopDetails") : UiText.Text("ShowingLocalModInformation"), 11f, muted: true);
            _window.FooterMessage.Content = _status;
            if (_entry.Dir.IsSteam)
            {
                var workshop = CreatePopupActionButton(UiText.Text("OpenWorkshop"), 115f);
                workshop.Click += (s, e) => OpenLink("https://steamcommunity.com/sharedfiles/filedetails/?id=" + _entry.Dir.steamId);
                _window.Actions.Children.Add(workshop);
            }
            if (!_embedded)
            {
                var close = CreatePopupActionButton(UiText.Text("Close"));
                close.Click += (s, e) => Close(); _window.Actions.Children.Add(close);
                _window.CloseButton.Click += (s, e) => Close();
                _window.Root.KeyDown += (s, e) =>
                {
                    if (e.Key == Key.Escape) { Close(); e.Handled = true; }
                };
            }
        }

        private void UpdateInfoSize()
        {
            if (_closed) return;
            if (_embedded)
            {
                float width = _window.Root.ActualWidth > 0f ? _window.Root.ActualWidth : _host.ActualWidth;
                float metadataWidth = CompactViewLayout.MetadataWidth(width);
                _metadataColumn.Width = new GridLength(metadataWidth);
                _thumbnail.Height = metadataWidth - 12f;
                _contributors.Width = metadataWidth - 18f;
            }
            UpdateGallerySize();
        }

        private static UIElement Star(float fraction)
        {
            // Geometry avoids relying on a font containing the star glyph; clipping gives fractional stars.
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                for (int i = 0; i < 10; i++)
                {
                    double angle = -Math.PI / 2 + i * Math.PI / 5;
                    float radius = i % 2 == 0 ? 10f : 4.4f;
                    var point = new Point(11f + (float)Math.Cos(angle) * radius, 11f + (float)Math.Sin(angle) * radius);
                    if (i == 0) context.BeginFigure(point, true, true);
                    else context.LineTo(point, true, false);
                }
            }
            var grid = new Grid { Width = 22f, Height = 22f, Margin = new Thickness(0f, 0f, 4f, 0f) };
            grid.Children.Add(new Noesis.Path { Data = geometry, Fill = new SolidColorBrush(PopupDividerColor) });
            grid.Children.Add(new Noesis.Path { Data = geometry, Fill = new SolidColorBrush(ModInfoAccentColor),
                Clip = new RectangleGeometry(new Noesis.Rect(0f, 0f, 22f * fraction, 22f)) });
            return grid;
        }
    }
}
