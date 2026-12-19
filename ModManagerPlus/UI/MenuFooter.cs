using Noesis;
using SeaPower;
using SeapowerUI;
using SeapowerUI.ViewModels;
using System;
using UnityEngine;

namespace ModManagerPlus
{
    internal static class MenuFooter
    {
        internal static void Build(Grid content, ModMenuViewModel vm, StackPanel viewSwitcher,
            Action accept, Action togglePresets, Action create)
        {
            Grid bottom = new Grid();

            // 11 columns: 6 buttons separated by spacers
            for (int ci = 0; ci < 11; ci++)
            {
                if (ci % 2 == 1) // spacer
                    bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20f) });
                else
                    bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            }

            Button sync = new Button();
            sync.Content = UiText.Text("Sync");
            sync.Command = vm.SyncDependenciesCommand;
            Grid.SetColumn(sync, 4);
            bottom.Children.Add(sync);

            Button sort = new Button();
            sort.Content = UiText.Text("Sort");
            sort.Command = vm.SortByDependenciesCommand;
            Grid.SetColumn(sort, 2);
            bottom.Children.Add(sort);

            Button ack = new Button();
            ack.Content = UiText.Text("Accept");

            ack.Click += (s, e) => accept();
            Grid.SetColumn(ack, 10);
            bottom.Children.Add(ack);

            // ── Presets button ───────────────────────────────────────────
            Button presetsBtn = new Button();
            presetsBtn.Content = UiText.Text("Presets");
            presetsBtn.Click += (s, e) => togglePresets();
            Grid.SetColumn(presetsBtn, 6);
            bottom.Children.Add(presetsBtn);

            Button createMod = new Button();
            createMod.Content = UiText.Text("CreateMod");
            createMod.Click += (s, e) => create();
            Grid.SetColumn(createMod, 8);
            bottom.Children.Add(createMod);

            Button backToMain = new Button();
            backToMain.Content = UiText.Text("Back");
            backToMain.Click += (s, e) => BackToMain();
            Grid.SetColumn(backToMain, 0);
            bottom.Children.Add(backToMain);

            var footerRow = new Grid { Margin = new Thickness(30f, 10f, 30f, 20f) };
            footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14f) });
            footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1f, GridUnitType.Star) });
            footerRow.Children.Add(viewSwitcher);
            Grid.SetColumn(bottom, 2);
            footerRow.Children.Add(bottom);
            Grid.SetRow(footerRow, 3);
            content.Children.Add(footerRow);
        }

        private static void BackToMain()
        {
            try
            {
                Singleton<MenuSystemViewModel>.Instance.CurrentWindow = MainMenuView.Instance;
            }
            catch (Exception ex)
            {
                Debug.LogError("[ModManagerPlus] BackToMain failed: " + ex);
            }
        }
    }
}
