using Noesis;
using SeaPower;
using System;
using System.Collections.Generic;
using UnityEngine;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed class ModDragController
    {
        private readonly Canvas _dragLayer;
        private readonly ScrollViewer _modScrollRef;
        private readonly UniformGrid _ugRef;
        private readonly IReadOnlyDictionary<string, object> assets;
        private readonly Action<VisibleDrop<SearchDirectory>, int> _commit;

        private const float ModDragThreshold = 8f;
        private bool _modDragArmed = false;
        private bool _modDragging = false;
        private EnrichedDirectory? _draggedEntry;
        private Border? _dragVisual;
        private Border? _dropGhostVisual;
        private Border? _dragSourceCard;
        private UIElement? _dragCaptureElement;
        private Point _modDragStart;
        private Point _modDragGrabOffset;
        private VisibleDrop<SearchDirectory>? _drop;
        private int _dropCell = -1;

        internal bool IsDragging => _modDragging;
        internal IReadOnlyList<SearchDirectory> VisibleOrder { get; set; } = Array.Empty<SearchDirectory>();

        internal ModDragController(Canvas layer, ScrollViewer scroll, UniformGrid grid,
            IReadOnlyDictionary<string, object> images, Action<VisibleDrop<SearchDirectory>, int> commit)
        {
            _dragLayer = layer;
            _modScrollRef = scroll;
            _ugRef = grid;
            assets = images;
            _commit = commit;
        }

        private bool IsDragStartInControlColumn(Point pos)
        {
            // Keep the existing load-order arrows/textbox easy to click.
            // Noesis' MouseButtonEventArgs in this game build does not expose OriginalSource,
            // so coordinate-gating is the safest way to avoid eating those controls.
            return pos.X <= 52f;
        }

        internal void WireModCardDrag(Border cardShell, EnrichedDirectory entry)
        {
            cardShell.PreviewMouseLeftButtonDown += (s, e) =>
            {
                Point local = e.GetPosition(cardShell);
                if (_modDragging || !IsLoadOrderEntry(entry.Dir) || IsDragStartInControlColumn(local))
                    return;

                _modDragArmed = true;
                _draggedEntry = entry;
                UIElement relative = _dragLayer != null ? (UIElement)_dragLayer : cardShell;
                _modDragStart = e.GetPosition(relative);
                _modDragGrabOffset = e.GetPosition(cardShell);
                _drop = new VisibleDrop<SearchDirectory>(VisibleOrder, entry.Dir, IsLoadOrderEntry);
                if (!_drop.CanMove) CleanupModDragVisuals();
            };

            cardShell.PreviewMouseMove += (s, e) =>
            {
                if (!_modDragArmed || _draggedEntry == null || _dragLayer == null)
                    return;

                if (e.LeftButton != MouseButtonState.Pressed)
                {
                    CleanupModDragVisuals();
                    return;
                }
                Point current = e.GetPosition(_dragLayer);
                float dx = current.X - _modDragStart.X;
                float dy = current.Y - _modDragStart.Y;
                if (!_modDragging && Mathf.Sqrt(dx * dx + dy * dy) >= ModDragThreshold)
                    BeginModCardDrag(cardShell, e);

                if (_modDragging)
                {
                    UpdateDraggedCardPosition(current);
                    UpdateGhostInsertIndex(current);
                    e.Handled = true;
                }
            };

            cardShell.IsMouseCapturedChanged += (s, e) =>
            {
                if (_modDragging && ReferenceEquals(_dragCaptureElement, cardShell) && !cardShell.IsMouseCaptured)
                    CleanupModDragVisuals();
            };

            cardShell.PreviewMouseLeftButtonUp += (s, e) =>
            {
                if (_modDragging)
                {
                    if (_dragLayer != null) UpdateGhostInsertIndex(e.GetPosition(_dragLayer));
                    FinishModCardDrag(commit: true);
                    e.Handled = true;
                }
                else if (_modDragArmed) CleanupModDragVisuals();
            };
        }

        private void BeginModCardDrag(Border sourceCard, MouseEventArgs e)
        {
            if (_dragLayer == null || _draggedEntry == null)
                return;

            _modDragging = true;
            _dragSourceCard = sourceCard;
            _dragSourceCard.Opacity = 0.28f;
            _dragCaptureElement = sourceCard;
            if (!_dragCaptureElement.CaptureMouse())
            {
                CleanupModDragVisuals();
                return;
            }

            _dragVisual = DragPreview.BuildDragVisual(_draggedEntry, assets);
            _dragVisual.Width = sourceCard.ActualWidth > 0f ? sourceCard.ActualWidth : 520f;
            _dragVisual.Height = sourceCard.ActualHeight > 0f ? sourceCard.ActualHeight : 220f;
            _dragVisual.IsHitTestVisible = false;
            _dragLayer.Children.Add(_dragVisual);

            _dropGhostVisual = DragPreview.BuildDragGhostCard(_draggedEntry);
            _dropGhostVisual.Width = Math.Max(220f, Math.Min(360f, sourceCard.ActualWidth));
            _dropGhostVisual.IsHitTestVisible = false;
            _dragLayer.Children.Add(_dropGhostVisual);

            Point current = e.GetPosition(_dragLayer);
            UpdateDraggedCardPosition(current);
            UpdateGhostInsertIndex(current);
        }

        private void UpdateDraggedCardPosition(Point cursor)
        {
            if (_dragVisual == null)
                return;

            float left = cursor.X - _modDragGrabOffset.X;
            float top = cursor.Y - _modDragGrabOffset.Y;
            _dragVisual.Margin = new Thickness(left, top, 0f, 0f);
        }

        private void UpdateGhostInsertIndex(Point cursor)
        {
            if (_drop == null || _dropGhostVisual == null || _ugRef == null) return;
            Thickness margin = GetModListMargin();
            int columns = Math.Max(1, _ugRef.Columns);
            float cellWidth = Math.Max(1f, _ugRef.ActualWidth / columns);
            int rows = (_drop.Count + columns - 1) / columns;
            float cellHeight = _ugRef.ActualHeight > 0 ? _ugRef.ActualHeight / rows : 240f;
            float scroll = (float)_modScrollRef.VerticalOffset;
            int column = Mathf.Clamp((int)((cursor.X - margin.Left) / cellWidth), 0, columns - 1);
            int row = Math.Max(0, (int)((cursor.Y - margin.Top + scroll) / cellHeight));
            _dropCell = _drop.TargetCell(row * columns + column);

            // Hit testing and the ghost use the same measured, visible grid geometry.
            float left = margin.Left + _dropCell % columns * cellWidth + 8f;
            float top = margin.Top + _dropCell / columns * cellHeight - scroll + 8f;
            _dropGhostVisual.Width = Math.Max(1f, cellWidth - 16f);
            _dropGhostVisual.Margin = new Thickness(left, top, 0f, 0f);
        }
        private Thickness GetModListMargin()
        {
            return _modScrollRef != null
                ? _modScrollRef.Margin
                : new Thickness(30f, 10f, 30f, 10f);
        }

        private void FinishModCardDrag(bool commit)
        {
            var drop = _drop;
            int cell = _dropCell;
            CleanupModDragVisuals();
            if (commit && drop != null)
                _commit(drop, cell);
        }
        internal void CleanupModDragVisuals()
        {
            _modDragArmed = false;
            _modDragging = false;

            try
            {
                if (_dragVisual != null && _dragLayer != null)
                    _dragLayer.Children.Remove(_dragVisual);
                if (_dropGhostVisual != null && _dragLayer != null)
                    _dragLayer.Children.Remove(_dropGhostVisual);
                if (_dragSourceCard != null)
                    _dragSourceCard.Opacity = 1f;
                _dragCaptureElement?.ReleaseMouseCapture();
            }
            catch { }

            _dragVisual = null;
            _dropGhostVisual = null;
            _dragSourceCard = null;
            _dragCaptureElement = null;
            _draggedEntry = null;
            _drop = null;
            _dropCell = -1;
        }
    }
}
