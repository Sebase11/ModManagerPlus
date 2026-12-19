using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace ModManagerPlus
{
    // Compare settled snapshots, never the temporary removal in a remove/insert.
    // Installing or losing a mod alone is not an edit of the remaining order.
    internal sealed class LoadOrderChanges<T> where T : class
    {
        private T[] _previous = Array.Empty<T>();

        public void Reset(IEnumerable<T> order) => _previous = order.ToArray();

        public bool Record(IEnumerable<T> order)
        {
            var before = _previous;
            Reset(order);
            if (before.SequenceEqual(_previous)) return false;
            var common = new HashSet<T>(before);
            common.IntersectWith(_previous);
            return !before.Where(common.Contains).SequenceEqual(_previous.Where(common.Contains));
        }
    }

    // Cells include protected cards. Only the editable, visible slots participate
    // in the rotation. Slots belonging to hidden mods keep their absolute index.
    internal sealed class VisibleDrop<T> where T : class
    {
        private readonly T[] _visible;
        private readonly int[] _cells;
        private readonly int _source;

        public VisibleDrop(IEnumerable<T> visible, T dragged, Func<T, bool> editable)
        {
            _visible = visible.ToArray();
            _cells = Enumerable.Range(0, _visible.Length).Where(i => editable(_visible[i])).ToArray();
            _source = Array.FindIndex(_cells, cell => ReferenceEquals(_visible[cell], dragged));
        }

        public int Count => _visible.Length;
        public bool CanMove => _source >= 0 && _cells.Length > 1;
        public int TargetCell(int cell)
        {
            if (!CanMove) return -1;
            int index = Array.BinarySearch(_cells, cell);
            return _cells[index >= 0 ? index : Math.Min(~index, _cells.Length - 1)];
        }

        public bool Apply(ObservableCollection<T> all, IEnumerable<T> currentVisible, int cell)
        {
            int target = Array.IndexOf(_cells, cell);
            if (!CanMove || target < 0 || target == _source || !_visible.SequenceEqual(currentVisible)) return false;
            int first = Math.Min(target, _source);
            int last = Math.Max(target, _source);
            var items = _cells.Skip(first).Take(last - first + 1).Select(i => _visible[i]).ToList();
            int[] slots = items.Select(all.IndexOf).ToArray();
            if (slots[0] < 0) return false;
            for (int i = 1; i < slots.Length; i++)
                if (slots[i] <= slots[i - 1]) return false;

            if (slots[slots.Length - 1] - slots[0] == last - first)
            {
                all.Move(slots[_source - first], slots[target - first]);
                return true;
            }

            T dragged = items[_source - first];
            items.RemoveAt(_source - first);
            items.Insert(target - first, dragged);
            for (int i = slots.Length - 1; i >= 0; i--) all.RemoveAt(slots[i]);
            for (int i = 0; i < slots.Length; i++) all.Insert(slots[i], items[i]);
            return true;
        }
    }
}
