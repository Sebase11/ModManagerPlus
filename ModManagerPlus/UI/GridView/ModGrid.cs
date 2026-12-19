using Noesis;
using SeaPower;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ModManagerPlus
{
    internal sealed class ModGrid
    {
        private readonly ModCardCollection _cards;
        private readonly ModDragController _drag;
        private readonly UniformGrid _grid;
        private readonly ScrollViewer _scroll;
        private readonly Canvas _layer;
        private int _animationGeneration;

        internal ModGrid(UniformGrid grid, ScrollViewer scroll, Canvas layer, ModCardControls controls, ModDragController drag)
        {
            _grid = grid;
            _scroll = scroll;
            _layer = layer;
            _drag = drag;
            _cards = new ModCardCollection(grid, controls, new ModGridCard(controls, drag).BuildModCard);
        }

        internal void SetVisible(bool visible)
        {
            _scroll.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            _layer.Visibility = _scroll.Visibility;
            if (visible) _drag.VisibleOrder = Array.Empty<SearchDirectory>();
        }

        internal void Forget(SearchDirectory directory) => _cards.Forget(directory);

        internal void Clear()
        {
            _animationGeneration++;
            _cards.Clear();
            _drag.VisibleOrder = Array.Empty<SearchDirectory>();
        }

        internal void Populate(List<EnrichedDirectory> entries, ModCatalog catalog, IReadOnlyDictionary<SearchDirectory, int> positions)
        {
            var previousOrder = _drag.VisibleOrder.ToList();
            _cards.Populate(entries, catalog, positions, (root, dir, index) =>
            {
                if (!_drag.IsDragging) AnimateCardFromPreviousPosition(root, dir, previousOrder, index);
            });
            _drag.VisibleOrder = entries.Select(entry => entry.Dir).ToList();
        }

        private void AnimateCardFromPreviousPosition(UIElement card, SearchDirectory dir, List<SearchDirectory> previousOrder, int newIndex)
        {
            if (card == null || previousOrder == null || previousOrder.Count == 0 || dir == null || _grid == null)
                return;

            int oldIndex = previousOrder.IndexOf(dir);
            if (oldIndex < 0 || oldIndex == newIndex)
                return;

            int columns = Math.Max(1, _grid.Columns);
            float cellWidth = Math.Max(1f, (_grid.ActualWidth > 0f ? _grid.ActualWidth : 900f) / columns);
            float cellHeight = 240f;

            int oldCol = oldIndex % columns;
            int oldRow = oldIndex / columns;
            int newCol = newIndex % columns;
            int newRow = newIndex / columns;

            TranslateTransform tt = new TranslateTransform();
            tt.X = (oldCol - newCol) * cellWidth;
            tt.Y = (oldRow - newRow) * cellHeight;
            card.RenderTransform = tt;

            WorkshopThumbLoader.Instance.StartCoroutine(AnimateTranslateToZero(tt, 0.14f, _animationGeneration));
        }

        private IEnumerator AnimateTranslateToZero(TranslateTransform tt, float duration, int generation)
        {
            if (tt == null)
                yield break;

            float startX = tt.X;
            float startY = tt.Y;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (generation != _animationGeneration) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                t = t * t * (3f - 2f * t);
                tt.X = Mathf.Lerp(startX, 0f, t);
                tt.Y = Mathf.Lerp(startY, 0f, t);
                yield return null;
            }
            if (generation != _animationGeneration) yield break;
            tt.X = 0f;
            tt.Y = 0f;
        }
    }
}
