using SeaPower;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed class LoadOrderService
    {
        private readonly ObservableCollection<SearchDirectory> _directories;

        internal LoadOrderService(ObservableCollection<SearchDirectory> directories)
        {
            _directories = directories;
        }

        internal List<SearchDirectory> Entries() => _directories.Where(IsLoadOrderEntry).ToList();

        internal int Position(SearchDirectory dir)
        {
            int index = Entries().IndexOf(dir);
            return index >= 0 ? index + 1 : 0;
        }

        internal Dictionary<SearchDirectory, int> Positions()
        {
            var positions = new Dictionary<SearchDirectory, int>();
            foreach (SearchDirectory dir in Entries()) positions[dir] = positions.Count + 1;
            return positions;
        }

        // Only editable directories have a one-based position. Anchor insertions to
        // the neighboring editable directory, not the physical end of the list.
        internal bool TryMove(SearchDirectory dir, int requestedPosition, out bool moved)
        {
            moved = false;
            if (!IsLoadOrderEntry(dir)) return false;
            var entries = Entries();
            int current = entries.IndexOf(dir);
            if (current < 0) return false;
            int target = Math.Max(1, Math.Min(requestedPosition, entries.Count)) - 1;
            if (current == target) return true;

            entries.RemoveAt(current);
            _directories.Remove(dir);
            int index = target < entries.Count
                ? _directories.IndexOf(entries[target])
                : _directories.IndexOf(entries[entries.Count - 1]) + 1;
            _directories.Insert(index, dir);
            moved = true;
            return true;
        }
    }
}
