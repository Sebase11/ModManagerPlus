using HarmonyLib;
using SeaPower;
using System.Collections;
using UnityEngine;

namespace ModManagerPlus
{
    [HarmonyPatch(typeof(FileManager), "CheckCompatibility")]
    internal static class CompatibilityPatch
    {
        static bool Prefix(ref IEnumerator __result)
        {
            if (!ModManagerPlus.autoIgnoreCompatibilityWarnings)
                return true;

            Debug.Log("[ModManagerPlus] Automatically ignored the mod compatibility warning.");
            __result = SkipCompatibilityWarning();
            return false;
        }

        private static IEnumerator SkipCompatibilityWarning()
        {
            yield break;
        }
    }
}
