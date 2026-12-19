using Noesis;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModManagerPlus.PopupWindow;
using static ModManagerPlus.PopupColors;

namespace ModManagerPlus
{
    internal static class TagFilterWindow
    {
        internal static Border Build(ModFilter filter, Button tagFilterBtn, Action changed)
        {
            var groups = BuildTagGroups();

            PopupWindowChrome tagWindow = CreatePopupWindow(UiText.Text("HeadingFILTERTAGS"), 540f, 470f);
            Border tagOverlay = tagWindow.Root;

            ScrollViewer overlayScroll = new ScrollViewer();
            overlayScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            overlayScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;

            StackPanel groupsPanel = new StackPanel { Orientation = Orientation.Vertical };

            Button clearTagsBtn = CreatePopupActionButton(UiText.Text("ClearAllFilters"), 120f);

            var allCheckBoxes = new List<(CheckBox cb, SteamTag tag)>();

            void RefreshTagFilter()
            {
                filter.RequiredTags = groups
                    .SelectMany(g => g.Tags)
                    .Where(t => t.TagSelected)
                    .Select(t => t.TagValue)
                    .ToList();

                int count = filter.RequiredTags.Count;
                tagFilterBtn.Content = count > 0 ? UiText.Format("FilterTags2", count) : UiText.Text("FilterTags3");

                changed();
            }

            foreach (SteamTagGroup group in groups)
            {
                TextBlock groupHeader = new TextBlock();
                groupHeader.Text = group.TagGroupName;
                groupHeader.FontSize = 13f;
                groupHeader.Foreground = new SolidColorBrush(PopupAccentColor);
                groupHeader.Margin = new Thickness(0f, 8f, 0f, 4f);
                groupsPanel.Children.Add(groupHeader);

                UniformGrid tagGrid = new UniformGrid { Columns = 3 };

                foreach (SteamTag steamTag in group.Tags)
                {
                    CheckBox cb = new CheckBox();
                    cb.Content = UiText.Tag(steamTag.TagValue);
                    cb.IsChecked = steamTag.TagSelected;
                    cb.Margin = new Thickness(2f, 2f, 10f, 2f);
                    cb.FontSize = 12f;

                    SteamTag capturedTag = steamTag;
                    cb.Click += (s, e) =>
                    {
                        capturedTag.TagSelected = cb.IsChecked ?? false;
                        RefreshTagFilter();
                    };

                    allCheckBoxes.Add((cb, steamTag));
                    tagGrid.Children.Add(cb);
                }

                groupsPanel.Children.Add(tagGrid);
            }

            clearTagsBtn.Click += (s, e) =>
            {
                foreach (var (cb, tag) in allCheckBoxes)
                {
                    tag.TagSelected = false;
                    cb.IsChecked = false;
                }
                RefreshTagFilter();
            };

            overlayScroll.Content = groupsPanel;
            overlayScroll.Margin = new Thickness(8f);
            tagWindow.Content.Children.Add(overlayScroll);

            TextBlock tagFooterNote = new TextBlock();
            tagFooterNote.Text = UiText.Text("FiltersApplyImmediately");
            tagFooterNote.FontSize = 11f;
            tagFooterNote.Foreground = new SolidColorBrush(PopupMutedTextColor);
            tagWindow.FooterMessage.Content = tagFooterNote;
            tagWindow.Actions.Children.Add(clearTagsBtn);

            Button closeTagsBtn = CreatePopupActionButton(UiText.Text("Close"), 82f);
            closeTagsBtn.Click += (s, e) => tagOverlay.Visibility = Visibility.Collapsed;
            tagWindow.Actions.Children.Add(closeTagsBtn);

            return tagOverlay;
        }

        private static List<SteamTagGroup> BuildTagGroups()
        {
            return new List<SteamTagGroup>
            {
                new SteamTagGroup
                {
                    TagGroupName = UiText.Text("TimeframeAndLocation"),
                    Tags = new List<SteamTag>
                    {
                        new SteamTag { TagValue = "1940s" }, new SteamTag { TagValue = "1950s" }, new SteamTag { TagValue = "1960s" },
                        new SteamTag { TagValue = "1970s" }, new SteamTag { TagValue = "1980s" }, new SteamTag { TagValue = "1990s" },
                        new SteamTag { TagValue = "2000s" }, new SteamTag { TagValue = "2010s" }, new SteamTag { TagValue = "2020s" },
                        new SteamTag { TagValue = "2030s" }, new SteamTag { TagValue = "Historical" }, new SteamTag { TagValue = "Fictional" },
                        new SteamTag { TagValue = "Atlantic" }, new SteamTag { TagValue = "Pacific" }, new SteamTag { TagValue = "Middle East" },
                    }
                },
                new SteamTagGroup
                {
                    TagGroupName = UiText.Text("ModType"),
                    Tags = new List<SteamTag>
                    {
                        new SteamTag { TagValue = "Mission Pack" }, new SteamTag { TagValue = "Single Mission" }, new SteamTag { TagValue = "Linear Campaign" },
                        new SteamTag { TagValue = "Dynamic Campaign" }, new SteamTag { TagValue = "Kitbash" }, new SteamTag { TagValue = "Reskin" },
                        new SteamTag { TagValue = "Custom Model" }, new SteamTag { TagValue = "Overhaul" }, new SteamTag { TagValue = "Realism" },
                        new SteamTag { TagValue = "Audio" }, new SteamTag { TagValue = "Scripting" }, new SteamTag { TagValue = "Effects" },
                    }
                },
                new SteamTagGroup
                {
                    TagGroupName = UiText.Text("ObjectType"),
                    Tags = new List<SteamTag>
                    {
                        new SteamTag { TagValue = "Aeroplane" }, new SteamTag { TagValue = "Helicopter" }, new SteamTag { TagValue = "Ship" },
                        new SteamTag { TagValue = "Submarine" }, new SteamTag { TagValue = "Land Unit" }, new SteamTag { TagValue = "Scenery" },
                        new SteamTag { TagValue = "Meme Ship" }, new SteamTag { TagValue = "Destroyer" }, new SteamTag { TagValue = "Frigate" },
                        new SteamTag { TagValue = "Aircraft Carrier" }, new SteamTag { TagValue = "Corvette" }, new SteamTag { TagValue = "Gun Cruiser" },
                        new SteamTag { TagValue = "Missile Cruiser" }, new SteamTag { TagValue = "Merchant" }, new SteamTag { TagValue = "Nuclear Submarine" },
                        new SteamTag { TagValue = "Diesel Submarine" }, new SteamTag { TagValue = "Attack Submarine" }, new SteamTag { TagValue = "Cruise Missile Submarine" },
                        new SteamTag { TagValue = "Ballistic Missile Submarine" }, new SteamTag { TagValue = "Fighter" }, new SteamTag { TagValue = "Bomber" },
                        new SteamTag { TagValue = "Interceptor" }, new SteamTag { TagValue = "Strategic Bomber" }, new SteamTag { TagValue = "Maritime Patrol Aircraft" },
                        new SteamTag { TagValue = "Airliner" }, new SteamTag { TagValue = "Ground Based Air Defences" }, new SteamTag { TagValue = "Armoured Vehicle" },
                        new SteamTag { TagValue = "Land Vehicle" }, new SteamTag { TagValue = "Building" }, new SteamTag { TagValue = "Battleship" },
                        new SteamTag { TagValue = "Artillery" }, new SteamTag { TagValue = "Fast Attack Craft" }, new SteamTag { TagValue = "Mine Countermeasures" },
                        new SteamTag { TagValue = "Amphibious Assault Ship" }, new SteamTag { TagValue = "Weapons" }, new SteamTag { TagValue = "Sensors" },
                        new SteamTag { TagValue = "Missile" }, new SteamTag { TagValue = "Bomb" }, new SteamTag { TagValue = "Radar" },
                    }
                },
                new SteamTagGroup
                {
                    TagGroupName = UiText.Text("Alignment"),
                    Tags = new List<SteamTag>
                    {
                        new SteamTag { TagValue = "NATO" }, new SteamTag { TagValue = "Warsaw Pact" },
                    }
                }
            };
        }
    }
}
