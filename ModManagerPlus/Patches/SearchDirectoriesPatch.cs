using HarmonyLib;
using SeaPower;

namespace ModManagerPlus
{
    [HarmonyPatch(typeof(FileManager), "RefreshSearchDirectories")]
    internal static class SearchDirectoriesPatch
    {
        static void Postfix()
        {
            ModManagerPlus.LoadOptions();

            if (ModManagerPlus.assetsLoaded) return;
            ModManagerPlus.assetsLoaded = AssetCatalog.TryLoadUiImages(ModManagerPlus.assets);
        }
    }
}
