using System;
using System.Collections;
using UnityEngine;

namespace ModManagerPlus
{
    internal sealed partial class ModMenuController
    {
        private bool _repopulatePending;
        private bool _filterRefreshPending;
        private float _filterRefreshAt;

        private void SearchByName(string query)
        {
            _filter.NameQuery = query;
            ScheduleFilterRefresh();
        }

        private void ScheduleRepopulate()
        {
            if (!_attached || _repopulatePending) return;
            _repopulatePending = true;
            WorkshopThumbLoader.Instance.StartCoroutine(RepopulateNextFrame(_menuGeneration));
        }

        private void ScheduleFilterRefresh(float delay = 0.12f)
        {
            _filterRefreshAt = Time.unscaledTime + Math.Max(0f, delay);
            if (!_attached || _filterRefreshPending)
                return;

            _filterRefreshPending = true;
            WorkshopThumbLoader.Instance.StartCoroutine(RefreshFilterWhenDue(_menuGeneration));
        }

        private IEnumerator RefreshFilterWhenDue(int generation)
        {
            while (generation == _menuGeneration && (Time.unscaledTime < _filterRefreshAt || _drag.IsDragging))
                yield return null;
            if (generation != _menuGeneration) yield break;

            _filterRefreshPending = false;
            RefreshCards();
        }

        // Visual refresh only. Metadata, images and filters must never save a profile.
        private IEnumerator RepopulateNextFrame(int generation)
        {
            do { yield return null; } while (generation == _menuGeneration && _drag.IsDragging);
            if (generation != _menuGeneration) yield break;
            _repopulatePending = false;
            _catalog.Prune();
            RefreshCards();
        }

        private void RefreshCards()
        {
            if (!_attached) return;

            // On menu reuse the filter can already be active before a single
            // card is visible. Load tags even for currently hidden candidates.
            if (_filter.RequiredTags.Count > 0)
                foreach (var entry in _catalog.Entries.Values)
                    if (entry.Dir.IsSteam && entry.ThumbnailState == EnrichedDirectory.ThumbState.Pending)
                        _controls.RequestCardDetails(entry);

            var visible = _catalog.Visible(_filter);
            var positions = _order.Positions();
            if (_compactViewEnabled) _list?.Populate(visible, positions);
            else _grid.Populate(visible, _catalog, positions);
        }
    }
}
