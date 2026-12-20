using HarmonyLib;
using SeapowerUI.ViewModels;
using Steamworks;
using System.Collections.Generic;

namespace ModManagerPlus
{
    // The game recognizes Anchor Chain dependencies only. Extend its DLL flag
    // without replacing its list of dependencies or changing any subscriptions.
    [HarmonyPatch(typeof(ModMenuViewModel), "GetRelevantDependencies")]
    internal static class KeelBadgePatch
    {
        private static readonly PublishedFileId_t KeelId = new PublishedFileId_t(3835527459UL);

        [HarmonyPostfix]
        private static void Postfix(List<PublishedFileId_t> dependencies, ref bool isDllMod)
        {
            if (dependencies.Contains(KeelId)) isDllMod = true;
        }
    }
}
