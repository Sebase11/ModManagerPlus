using HarmonyLib;
using Noesis;
using SeapowerUI;
using SeapowerUI.ViewModels;
using System;
using UnityEngine;

namespace ModManagerPlus
{
    [HarmonyPatch(typeof(ModMenuView), "InitializeComponent")]
    internal static class ModMenuPatch
    {
        private static WeakReference<ModMenuController>? _menu;

        internal static void Shutdown()
        {
            if (ModMenuView.Instance is ModMenuView view) view.Loaded -= OnModMenuLoaded;
            if (_menu != null && _menu.TryGetTarget(out var menu)) menu.Shutdown();
            _menu = null;
        }

        [HarmonyPostfix]
        static void Postfix(ModMenuView __instance)
        {
            __instance.Loaded += OnModMenuLoaded;
        }

        private static void OnModMenuLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!(sender is ModMenuView view) || !(view.DataContext is ModMenuViewModel vm)) return;
                view.Loaded -= OnModMenuLoaded;

                if (view.Content is FrameworkElement menuPageFE)
                {
                    Thickness cur = menuPageFE.Margin;
                    float gap = cur.Left > 0f ? cur.Left : (float)(menuPageFE.ActualWidth * 0.0417f);
                    menuPageFE.Margin = new Thickness(cur.Left, cur.Top, gap, cur.Bottom);
                }

                // Keel may start us after the initial RefreshSearchDirectories.
                // Load the UI resources only when a menu actually needs them.
                ModManagerPlus.LoadOptions();
                if (!ModManagerPlus.assetsLoaded)
                    ModManagerPlus.assetsLoaded = AssetCatalog.TryLoadUiImages(ModManagerPlus.assets);
                _menu = new WeakReference<ModMenuController>(new ModMenuController(view, vm, ModManagerPlus.assets));

                Debug.Log("[ModManagerPlus] ModMenuController attached (Background untouched).");
            }
            catch (Exception ex)
            {
                Debug.LogError("[ModManagerPlus] OnModMenuLoaded failed: " + ex);
            }
        }
    }
}
