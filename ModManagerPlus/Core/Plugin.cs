using BepInEx;
using HarmonyLib;
using SeaPower;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModManagerPlus
{
    [BepInPlugin(PluginId, "ModManagerPlus", "0.2.0")]
    public sealed class ModManagerPlus : BaseUnityPlugin
    {
        private const string PluginId = "sebase11.ModManagerPlus";
        public static string HarmonyName => PluginId;
        private Harmony? _harmony;
        public static Dictionary<string, object> assets = new Dictionary<string, object>();
        public static bool assetsLoaded = false;
        public static bool alwaysActive = false;

        // Keel selects enabled plugins before Awake. The game's directory list
        // need not be ready yet and must not veto an already selected plugin.
        private void Awake()
        {
            _harmony = new Harmony(HarmonyName);
            try
            {
                _harmony.PatchAll(typeof(ModManagerPlus).Assembly);
            }
            catch
            {
                _harmony.UnpatchSelf();
                _harmony = null;
                throw; // Let Keel record the failed start.
            }
            Logger.LogInfo("ModManager+ initialized from " + ModLocationResolver.PluginPath);
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
            try
            {
                ModMenuPatch.Shutdown();
            }
            finally
            {
                GameLocalization.Shutdown();
                WorkshopThumbLoader.Shutdown();
                WorkshopInfoLoader.Shutdown();
                AnchorChainBadge.Shutdown();
                assets.Clear();
                assetsLoaded = false;
            }
        }

        internal static SearchDirectory? FindRunningMod(IEnumerable<SearchDirectory> directories) =>
            ModLocationResolver.FindOwner(ModLocationResolver.PluginPath,
                directories.Where(d => d.IsEnabled), d => d.DirectoryInfo?.FullName);

        // Keep the earlier public entry points available to other plugins.
        public static string GetOwnModID() =>
            FindRunningMod(Singleton<FileManager>.Instance.Directories)?.DirectoryInfo.Name ?? string.Empty;

        public static bool CheckModActive(string modID)
        {
            var owner = FindRunningMod(Singleton<FileManager>.Instance.Directories);
            bool ownWorkshop = owner != null && owner.IsSteam &&
                string.Equals(owner.DirectoryInfo.Name, modID, StringComparison.OrdinalIgnoreCase);
            return IsEnabledInSettings(modID, ownWorkshop ? (ulong)owner!.steamId : 0UL);
        }

        private static bool IsEnabledInSettings(string modID, ulong workshopId)
        {
            if (string.IsNullOrWhiteSpace(modID)) return false;
            var settings = Utils.openPersistentIniFile("", "usersettings.ini", true, false);
            if (settings == null) return false;
            int count = settings.readValue("LoadOrder", "NumberOfModFiles", 0, true);
            for (int i = 1; i <= count; i++)
            {
                string row = settings.readValue("LoadOrder", $"Mod{i}Directory", string.Empty, true);
                if (ModLocationResolver.EnabledRow(row, modID, workshopId)) return true;
            }
            return false;
        }

        public static void LoadOptions() => ModConfiguration.Load();
    }
}
