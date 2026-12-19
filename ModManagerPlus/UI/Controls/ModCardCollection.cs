using Noesis;
using SeaPower;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModManagerPlus
{
    internal sealed class ModCardCollection
    {
        private readonly Dictionary<SearchDirectory, ModCardView> _cards = new Dictionary<SearchDirectory, ModCardView>();
        private readonly Panel _panel;
        private readonly ModCardControls _controls;
        private readonly Func<EnrichedDirectory, ModCardView> _build;

        internal ModCardCollection(Panel panel, ModCardControls controls, Func<EnrichedDirectory, ModCardView> build)
        {
            _panel = panel;
            _controls = controls;
            _build = build;
        }

        internal void Forget(SearchDirectory directory) => _cards.Remove(directory);

        internal void Clear()
        {
            foreach (var card in _cards.Values) card.Thumbnail.Source = null;
            _panel.Children.Clear();
            _cards.Clear();
        }

        internal void SetBorder(SearchDirectory dir, SolidColorBrush? brush)
        {
            if (_cards.TryGetValue(dir, out var card)) card.Root.BorderBrush = brush;
        }

        // Refresh visible roots only. Positions refer to all editable mods, including
        // filtered-out rows. Both view modes reuse the same synchronization rules.
        internal void Populate(IReadOnlyList<EnrichedDirectory> entries, ModCatalog catalog,
            IReadOnlyDictionary<SearchDirectory, int> positions, Action<UIElement, SearchDirectory, int>? animate = null)
        {
            foreach (var stale in _cards.Keys.Where(dir => !catalog.Entries.ContainsKey(dir)).ToList())
                _cards.Remove(stale);

            var visible = new List<ModCardView>(entries.Count);
            foreach (var entry in entries)
            {
                if (!_cards.TryGetValue(entry.Dir, out var card))
                {
                    card = _build(entry);
                    _cards[entry.Dir] = card;
                }
                visible.Add(card);
            }

            bool changed = SynchronizeCardChildren(_panel, visible);
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                positions.TryGetValue(entry.Dir, out int position);
                _controls.Refresh(visible[i], entry, position);
                if (changed) animate?.Invoke(visible[i].Root, entry.Dir, i);
            }
        }

        private static bool SynchronizeCardChildren(Panel panel, IReadOnlyList<ModCardView> cards)
        {
            bool structureChanged = panel.Children.Count != cards.Count;
            if (!structureChanged)
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    if (ReferenceEquals(panel.Children[i], cards[i].Root)) continue;
                    structureChanged = true;
                    break;
                }
            }

            if (!structureChanged) return false;
            var desiredRoots = new HashSet<UIElement>(
                cards.Select(cardView => (UIElement)cardView.Root));

            // Remove cards that are no longer visible without detaching every card.
            for (int i = panel.Children.Count - 1; i >= 0; i--)
            {
                if (!desiredRoots.Contains(panel.Children[i]))
                    panel.Children.RemoveAt(i);
            }

            // Move or insert only the roots that differ at this position.
            for (int i = 0; i < cards.Count; i++)
            {
                UIElement desired = cards[i].Root;
                if (i < panel.Children.Count && ReferenceEquals(panel.Children[i], desired))
                    continue;

                int existingIndex = panel.Children.IndexOf(desired);
                if (existingIndex >= 0)
                    panel.Children.RemoveAt(existingIndex);

                panel.Children.Insert(i, desired);
            }

            return true;
        }
    }
}
