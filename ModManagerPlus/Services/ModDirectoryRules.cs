using SeaPower;
using System.Linq;

namespace ModManagerPlus
{
    internal static class ModDirectoryRules
    {
        internal static bool IsProtectedDirectory(SearchDirectory dir)
        {
            if (dir == null)
                return false;

            // Sea Power creates User Data and Original/Base Game with
            // isEditable:false. Keep the game's own flag authoritative and
            // retain the directory check as a safeguard for unusual refreshes.
            return !dir.IsEnabled ||
                   Singleton<FileManager>.Instance.specialDirectories.Contains(dir.DirectoryInfo);
        }

        internal static bool IsLoadOrderEntry(SearchDirectory dir)
        {
            return dir != null && !IsProtectedDirectory(dir);
        }

        internal static void RestoreProtectedDirectoryState(SearchDirectory dir)
        {
            if (IsProtectedDirectory(dir) && !dir.IsChecked)
                dir.IsChecked = true;
        }
    }
}
