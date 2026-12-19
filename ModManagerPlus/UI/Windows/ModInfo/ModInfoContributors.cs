using Noesis;
using System;
using System.Collections.Generic;
using UnityEngine;
using static ModManagerPlus.PopupColors;

namespace ModManagerPlus
{
    internal sealed partial class ModInfoWindow
    {
        private readonly List<WorkshopInfoRequest> _peopleRequests = new List<WorkshopInfoRequest>();
        private readonly List<(Image View, Texture2D Texture)> _peopleTextures = new List<(Image, Texture2D)>();
        private readonly Queue<(Image View, ulong Id, string Url)> _avatarQueue = new Queue<(Image, ulong, string)>();
        private int _activeAvatars;
        private bool _pumpingAvatars;
        private bool _contributorsLoaded;
        private ulong _ownerId;

        private void LoadContributors()
        {
            if (_closed || _contributorsLoaded) return;
            _contributorsLoaded = true;
            _contributors.Items.Clear();
            _contributors.Items.Add(new MenuItem { Header = UiText.Text("LoadingContributors"), IsEnabled = false });
            _peopleRequests.Add(_loader.LoadContributors((ulong)_entry.Dir.steamId, (people, error) =>
            {
                if (_closed) return;
                _contributors.Items.Clear();
                if (people == null)
                {
                    _contributorsLoaded = false; // Opening again retries the public-page request.
                      var retry = new MenuItem { Header = UiText.Text("RetryLoadingContributors"), ToolTip = error };
                      retry.Click += (s, e) => { LoadContributors(); e.Handled = true; };
                      _contributors.Items.Add(retry);
                      var workshop = new MenuItem { Header = UiText.Text("OpenWorkshop") };
                      workshop.Click += (s, e) => { OpenLink("https://steamcommunity.com/sharedfiles/filedetails/?id=" + _entry.Dir.steamId); e.Handled = true; };
                      _contributors.Items.Add(workshop);
                    _contributors.ToolTip = error;
                    return;
                }
                int count = 0;
                  _contributors.ToolTip = UiText.Text("ShowOtherPeopleListedInTheWorkshopCreatedBy");
                foreach (var person in people)
                {
                    if (person.SteamId == _ownerId) continue;
                    count++;
                    var avatar = new Image { Width = 30f, Height = 30f, Stretch = Stretch.Uniform };
                    var row = new Grid { Width = 230f };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40f) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
                    row.Children.Add(AvatarFrame(avatar));
                    var name = InfoText(person.Name, 13f);
                    name.VerticalAlignment = VerticalAlignment.Center;
                    Grid.SetColumn(name, 1); row.Children.Add(name);
                    var item = new MenuItem { Header = row, ToolTip = UiText.Format("OpenSSteamProfile", person.Name),
                        Foreground = new SolidColorBrush(ModInfoAccentColor) };
                    ulong id = person.SteamId;
                    item.Click += (s, e) => { OpenLink("https://steamcommunity.com/profiles/" + id); e.Handled = true; };
                    _contributors.Items.Add(item);
                    QueueAvatar(avatar, id, person.AvatarUrl);
                }
                _contributors.Header = UiText.Format("Contributors2", count);
                if (count == 0) _contributors.Items.Add(new MenuItem { Header = UiText.Text("NoOtherContributorsListed"), IsEnabled = false });
            }));
        }

        private void QueueAvatar(Image view, ulong id, string fallbackUrl = "")
        {
            _avatarQueue.Enqueue((view, id, fallbackUrl));
            PumpAvatars();
        }

        private void PumpAvatars()
        {
            if (_closed || _pumpingAvatars) return;
            _pumpingAvatars = true;
            try
            {
                while (!_closed && _activeAvatars < 3 && _avatarQueue.Count > 0)
                {
                    _activeAvatars++;
                    var item = _avatarQueue.Dequeue();
                    _peopleRequests.Add(_loader.LoadAvatar(item.Id, (texture, error) =>
                    {
                        _activeAvatars--;
                        if (_closed) { if (texture != null) UnityEngine.Object.Destroy(texture); return; }
                        if (texture != null)
                        {
                            _peopleTextures.Add((item.View, texture));
                            item.View.Source = new TextureSource(texture);
                        }
                        else item.View.ToolTip = error;
                        PumpAvatars();
                    }, item.Url, (ulong)_entry.Dir.steamId));
                }
            }
            finally { _pumpingAvatars = false; }
        }

        private static Border AvatarFrame(Image image)
        {
            var placeholder = new Grid();
            var initial = InfoText("?", 16f, muted: true);
            initial.HorizontalAlignment = HorizontalAlignment.Center;
            initial.VerticalAlignment = VerticalAlignment.Center;
            placeholder.Children.Add(initial); placeholder.Children.Add(image);
            return new Border { Child = placeholder, Width = image.Width + 2f, Height = image.Height + 2f,
                Background = new SolidColorBrush(PopupPanelColor), BorderBrush = new SolidColorBrush(PopupDividerColor),
                BorderThickness = new Thickness(1f), HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center };
        }

        private void PrepareContributorAnimation()
        {
            if (_closed) return;
            _contributors.ApplyTemplate();
            var popup = _contributors.GetTemplateChild("PART_Popup") as Popup;
            if (popup == null)
            {
                // Accommodate a themed template with a different part name.
                // Limit traversal to this MenuItem, never the whole game UI.
                var pending = new Stack<DependencyObject>();
                pending.Push(_contributors);
                int visited = 0;
                while (pending.Count > 0 && visited++ < 128)
                {
                    var element = pending.Pop();
                    if (element is Popup candidate) { popup = candidate; break; }
                    int children = VisualTreeHelper.GetChildrenCount(element);
                    for (int i = children - 1; i >= 0; i--)
                        pending.Push(VisualTreeHelper.GetChild(element, i));
                }
            }
            if (popup == null || popup.IsOpen) return;
            // Fade only the flyout, not its button or the information window.
            // No item recreation, per-frame coroutine, or texture ownership
            // change is needed; native playback handles closing/reopening.
            popup.AllowsTransparency = true;
            popup.PopupAnimation = PopupAnimation.Fade;
        }
    }
}
