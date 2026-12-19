using SeapowerUI.ViewModels;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModManagerPlus
{
    /// <summary>
    /// Owns ModManager+'s small, always-resident UI asset set.
    /// Workshop thumbnails are deliberately excluded and loaded lazily by
    /// <see cref="WorkshopThumbLoader"/>.
    /// </summary>
    internal static class AssetCatalog
    {
        public static bool TryLoadUiImages(Dictionary<string, object> destination)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));

            try
            {
                // MissionBriefViewModel.LoadAssets clears its destination before loading.
                // Always load into a temporary dictionary so adding another asset folder can
                // never erase assets that were loaded previously.
                var loaded = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                MissionBriefViewModel.LoadAssets(loaded, @"ui\images", null, true);

                destination.Clear();
                foreach (KeyValuePair<string, object> asset in loaded)
                    destination[asset.Key] = asset.Value;

                Debug.Log($"[ModManagerPlus] Loaded {destination.Count} static UI asset(s).");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[ModManagerPlus] Failed to load static UI assets: " + ex);
                return false;
            }
        }
    }
}
