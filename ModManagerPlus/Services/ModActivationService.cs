using SeaPower;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal static class ModActivationService
    {
        // Stage the whole batch against the same order. Publish newly discovered
        // directories to the live collection only after the native profile was saved.
        internal static bool TryApply(ObservableCollection<SearchDirectory> directories, ModPreset? active,
            IEnumerable<SearchDirectory> targets, bool enabled, IReadOnlyList<SearchDirectory>? discovered)
        {
            var requested = new HashSet<SearchDirectory>(targets);
            var order = directories.Where(IsLoadOrderEntry).ToList();
            var changes = order.Select((dir, index) => (Dir: dir, Position: index + 1))
                .Where(item => requested.Contains(item.Dir) && item.Dir.IsChecked != enabled).ToList();
            var additions = discovered?.Where(IsLoadOrderEntry).ToList();
            if (additions != null)
                for (int i = 0; i < additions.Count; i++)
                    changes.Add((additions[i], order.Count + i + 1));
            if (changes.Count == 0) return true;

            if (!PresetManager.TrySetModsEnabled(active, changes, enabled)) return false;
            if (additions != null)
                foreach (var dir in additions)
                    directories.Insert(Math.Max(0, directories.Count - 1), dir);
            return true;
        }
    }
}
