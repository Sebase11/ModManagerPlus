using System.Collections.Generic;
using System.Linq;

namespace ModManagerPlus
{
    /// <summary>Selection is independent of enable state and follows the visible row order.</summary>
    internal sealed class CompactModSelection<T> where T : class
    {
        private readonly HashSet<T> _selected = new HashSet<T>();
        private T? _anchor;
        public T? Primary { get; private set; }
        public int Count => _selected.Count;
        public bool Contains(T item) => _selected.Contains(item);

        public bool ContextClick(IReadOnlyList<T> visible, T item)
        {
            // Keep the group when its context menu is opened. A right-click
            // outside the group uses only the clicked row, like a file list.
            if (_selected.Contains(item) || IndexOf(visible, item) < 0) return false;
            Click(visible, item, control: false, shift: false);
            return true;
        }

        public void Click(IReadOnlyList<T> visible, T item, bool control, bool shift)
        {
            int index = IndexOf(visible, item);
            if (index < 0) return;
            int anchor = shift && _anchor != null ? IndexOf(visible, _anchor) : -1;
            if (anchor >= 0)
            {
                if (!control) _selected.Clear();
                for (int i = System.Math.Min(anchor, index); i <= System.Math.Max(anchor, index); i++)
                    _selected.Add(visible[i]);
                Primary = item;
                return;
            }

            if (!control) _selected.Clear();
            if (control && !shift)
            {
                if (!_selected.Add(item)) _selected.Remove(item);
            }
            else _selected.Add(item);
            _anchor = item;
            if (_selected.Contains(item)) Primary = item;
            else if (Primary == null || !_selected.Contains(Primary)) Primary = visible.FirstOrDefault(_selected.Contains);
        }

        public void KeepVisible(IReadOnlyList<T> visible)
        {
            var allowed = new HashSet<T>(visible);
            _selected.IntersectWith(allowed);
            if (Primary == null || !_selected.Contains(Primary)) Primary = visible.FirstOrDefault(_selected.Contains);
            if (_anchor != null && !allowed.Contains(_anchor)) _anchor = Primary;
        }

        private static int IndexOf(IReadOnlyList<T> items, T value)
        {
            for (int i = 0; i < items.Count; i++)
                if (EqualityComparer<T>.Default.Equals(items[i], value)) return i;
            return -1;
        }
    }
}
