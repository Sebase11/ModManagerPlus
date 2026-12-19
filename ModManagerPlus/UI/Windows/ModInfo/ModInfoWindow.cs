using Noesis;
using System;
using System.Collections.Generic;
using UnityEngine;
using Color = Noesis.Color;
using static ModManagerPlus.PopupColors;
using static ModManagerPlus.PopupWindow;

namespace ModManagerPlus
{
    internal sealed partial class ModInfoWindow
    {
        private readonly WorkshopInfoLoader _loader;
        private readonly WorkshopThumbLoader.Session _thumbnails;
        private readonly ModCatalog _catalog;
        private readonly IReadOnlyDictionary<string, object> _assets;
        private readonly Action<ModInfoWindow> _onClosed;

        private readonly Grid _host;
        private readonly EnrichedDirectory _entry;
        private readonly bool _embedded;
        private readonly ColumnDefinition _metadataColumn;
        private readonly PopupWindowChrome _window;
        private readonly Border _layer;

        private readonly List<WorkshopInfoRequest> _requests = new List<WorkshopInfoRequest>();
        private WorkshopInfoRequest? _thumbnailRequest;
        private Texture2D? _ownedThumbnail;
        private bool _hasThumbnail;
        private bool _closed;

        public bool IsEmbeddedFor(EnrichedDirectory entry) =>
            !_closed && _embedded && ReferenceEquals(_entry.Dir, entry.Dir);

        internal ModInfoWindow(Grid host, EnrichedDirectory entry, bool embedded,
            WorkshopInfoLoader loader, WorkshopThumbLoader.Session thumbnails, ModCatalog catalog,
            IReadOnlyDictionary<string, object> assets, Action<ModInfoWindow> onClosed)
        {
            _host = host;
            _entry = entry;
            _embedded = embedded;
            _loader = loader;
            _thumbnails = thumbnails;
            _catalog = catalog;
            _assets = assets;
            _onClosed = onClosed;

            float width = host.ActualWidth > 0f ? Math.Min(1060f, host.ActualWidth - 30f) : 1060f;
            // Fill the mod-manager height, retaining a small margin on each side.
            float height = host.ActualHeight > 30f ? host.ActualHeight - 30f : 930f;
            _window = CreatePopupWindow(UiText.Text("HeadingMODINFORMATION"), width, height, embedded);
            _layer = new Border { Child = _window.Root };
            if (!embedded) _layer.Background = new SolidColorBrush(new Color { R = 0, G = 0, B = 0, A = 90 });
            Grid.SetRowSpan(_layer, Math.Max(1, host.RowDefinitions.Count));
            Panel.SetZIndex(_layer, 300);

            var layout = new Grid { Margin = new Thickness(8f) };
            _metadataColumn = new ColumnDefinition { Width = new GridLength(268f) };
            layout.ColumnDefinitions.Add(_metadataColumn);
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });

            BuildMetadataColumn(layout);
            BuildMediaColumn(layout);
            _window.Content.Children.Add(layout);
            BuildFooter();
            _window.Root.Unloaded += (s, e) => Close();
        }

        public void Open()
        {
            _host.Children.Add(_layer);
            _window.Root.Visibility = Visibility.Visible;
            if (!_embedded) _window.CloseButton.Focus();
            if (_entry.Dir.IsSteam)
            {
                _thumbnail.Source = _entry.ResolvedThumbnail;
                _hasThumbnail = _thumbnail.Source != null;
                if (_thumbnail.Source == null && _assets.TryGetValue("img_not_found", out object placeholder))
                    _thumbnail.Source = placeholder as ImageSource;
                _thumbnails.LoadThumbnail((ulong)_entry.Dir.steamId, texture =>
                {
                    if (_closed || texture == null) return;
                    _thumbnailRequest?.Cancel();
                    _thumbnail.Source = new TextureSource(texture);
                    _hasThumbnail = true;
                    if (_ownedThumbnail != null) UnityEngine.Object.Destroy(_ownedThumbnail);
                    _ownedThumbnail = null;
                });
                _description.Content = SteamDescriptionView.Build(_entry.Dir.Description, OpenLink, (image, url, status, anchor) =>
                {
                    image.Visibility = Visibility.Collapsed;
                    status.Text = UiText.Text("WorkshopDescriptionLoading");
                });
                _requests.Add(_loader.Load((ulong)_entry.Dir.steamId, OnInfoLoaded));
            }
            else
            {
                if (_assets.TryGetValue("local_mod", out object local)) _thumbnail.Source = local as ImageSource;
                _description.Content = SteamDescriptionView.Build(_entry.Dir.Description, OpenLink, QueueInlineImage);
                NoGallery(UiText.Text("NoWorkshopGalleryForLocalMods"));
            }
            // LayoutUpdated is not guaranteed to fire again after a synchronous
            // cache hit. A low-frequency pump also covers initial layout/spoilers.
            _inlineImagePump = _loader.StartCoroutine(PumpDescriptionMedia());
        }

        private void OnInfoLoaded(WorkshopInfo? info, string error)
        {
            if (_closed) return;
            if (info == null)
            {
                _author.Text = UiText.Text("Unavailable"); _ratingText.Text = UiText.Text("Unavailable");
                _contributors.Header = UiText.Text("ContributorsUnavailable");
                _stats.Text = UiText.Text("SubscribersUnavailableVisitorsUnavailable");
                _status.Text = error;
                _dependencyMessage.Text = UiText.Text("DependencyListUnavailable");
                _description.Content = SteamDescriptionView.Build(_entry.Dir.Description, OpenLink, QueueInlineImage);
                NoGallery(UiText.Text("WorkshopImagesUnavailable"));
                return;
            }
            if (!string.IsNullOrWhiteSpace(info.Title)) _title.Text = info.Title;
            _author.Text = string.Empty;
            if (info.OwnerId != 0)
            {
                _ownerId = info.OwnerId;
                QueueAvatar(_authorAvatar, info.OwnerId);
                _contributors.IsEnabled = true;
                var link = new Hyperlink { Foreground = new SolidColorBrush(ModInfoAccentColor) };
                link.Inlines.Add(new Run { Text = info.Author });
                link.Click += (s, e) => { OpenLink("https://steamcommunity.com/profiles/" + info.OwnerId); e.Handled = true; };
                _author.Inlines.Add(link);
                _author.ToolTip = UiText.Text("WorkshopOwner");
            }
            else _author.Text = UiText.Text("Unavailable");
            _stats.Text = UiText.Format("SubscribersVisitors", Count(info.Subscribers), Count(info.Visitors));
            ulong votes = (ulong)info.VotesUp + info.VotesDown;
            _stars.Children.Clear();
            if (votes == 0) _ratingText.Text = UiText.Text("NoRatingsYet");
            else
            {
                float score = info.Score * 5f;
                for (int i = 0; i < 5; i++) _stars.Children.Add(Star(Math.Max(0f, Math.Min(1f, score - i))));
                _ratingText.Text = UiText.Format("WorkshopRatingVotes", score.ToString("0.0"), votes.ToString("N0"));
                _ratingText.ToolTip = UiText.Format("SteamSBayesianWorkshopScoreScaledToFiveStars", info.VotesUp.ToString("N0"), info.VotesDown.ToString("N0"));
            }
            // Only render the full Workshop description once. Local text is a loading fallback.
            ClearInlineImages();
            _description.Content = SteamDescriptionView.Build(
                string.IsNullOrWhiteSpace(info.Description) ? _entry.Dir.Description : info.Description,
                OpenLink, QueueInlineImage);
            ShowDependencies(info);
            foreach (var preview in info.Previews)
            {
                if (!preview.IsPrimary) _previews.Add(preview);
                else if (!_hasThumbnail)
                {
                    // The detail query may succeed before the queued card request.
                    _thumbnailRequest = _loader.LoadImage(preview.Url, (texture, message) =>
                    {
                        if (_closed || _hasThumbnail)
                        {
                            if (texture != null) UnityEngine.Object.Destroy(texture);
                            return;
                        }
                        if (texture == null) { _thumbnail.ToolTip = message; return; }
                        _ownedThumbnail = texture;
                        _thumbnail.Source = new TextureSource(texture);
                        _hasThumbnail = true;
                    }, maxPixels: 2 * 1024 * 1024);
                }
            }
            if (_previews.Count == 0) NoGallery(UiText.Text("NoAdditionalWorkshopImages"));
            else SelectPreview(0);
            _status.Text = UiText.Text("WorkshopInformation");
        }

        public void Close()
        {
            if (_closed) return;
            _closed = true;
            _dependencyRequest?.Cancel();
            foreach (var dependency in _dependencyRows.Values) dependency.Image.Source = null;
            _dependencyRows.Clear();
            _contributors.IsSubmenuOpen = false;
            foreach (var request in _peopleRequests) request.Cancel();
            _peopleRequests.Clear(); _avatarQueue.Clear();
            foreach (var item in _peopleTextures)
            {
                item.View.Source = null;
                UnityEngine.Object.Destroy(item.Texture);
            }
            _peopleTextures.Clear();
            _galleryRequest?.Cancel();
            _thumbnailRequest?.Cancel();
            if (_inlineImagePump != null) _loader.StopCoroutine(_inlineImagePump);
            _inlineImagePump = null;
            StopGalleryTransition();
            _gallery.Source = null; _thumbnail.Source = null;
            _description.Content = null;
            ClearInlineImages();
            if (_galleryTexture != null) UnityEngine.Object.Destroy(_galleryTexture);
            _galleryTexture = null;
            if (_ownedThumbnail != null) UnityEngine.Object.Destroy(_ownedThumbnail);
            _ownedThumbnail = null;
            _host.Children.Remove(_layer);
            _onClosed(this);
        }

        private static string Count(ulong? count) => count.HasValue ? count.Value.ToString("N0") : UiText.Text("Unavailable2");
        private static void OpenLink(string value)
        {
            if (WorkshopLinks.TryWebUrl(value, out string url)) UnityEngine.Application.OpenURL(url);
        }

        private static TextBlock InfoText(string text, float size, bool muted = false) => new TextBlock
        {
            Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(muted ? PopupMutedTextColor : PopupTextColor),
            Margin = new Thickness(0f, 4f, 0f, 6f)
        };
    }
}
