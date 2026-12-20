using Noesis;
using SeaPower;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace ModManagerPlus
{
    internal sealed partial class ModMenuController
    {
        private readonly LoadOrderChanges<SearchDirectory> _orderChanges = new LoadOrderChanges<SearchDirectory>();
        private bool _orderCheckPending;

        private bool _attached;
        private int _menuGeneration;
        private WorkshopInfoRequest _menuRequests = new WorkshopInfoRequest();

        private WorkshopThumbLoader.Session _thumbnails = null!;

        private IEnumerable<SearchDirectory> CurrentDirectories() => _vm.Directories;

        private void RefreshProfileNames()
        {
            _vm.ProfileNames.Clear();
            foreach (string name in Singleton<FileManager>.Instance.GetLoadOrderProfileNames())
                _vm.ProfileNames.Add(name);
            if (!_vm.ProfileNames.Contains(_vm.ProfileName)) _vm.ProfileName = string.Empty;
        }

        private void AttachMenu()
        {
            if (_attached) return;
            _attached = true;
            _menuRequests = new WorkshopInfoRequest();
            _view.Unloaded += OnMenuUnloaded;
            _vm.Directories.CollectionChanged += OnDirectoriesChanged;
            PresetManager.CurrentDirectories = CurrentDirectories;
            PresetManager.ProfilesChanged = RefreshProfileNames;
            ResetLoadOrderBaseline();
            _thumbnails = new WorkshopThumbLoader.Session(_vm.Directories.Count(d => d.IsSteam));
        }

        private void OnMenuUnloaded(object sender, RoutedEventArgs args)
        {
            if (!_attached) return;
            // Sea Power can reuse the same view. Keep only a view-local reattach
            // handler; the loader, profile store and collection must not root it.
            DetachMenu();
            _view.Loaded += OnMenuReloaded;
            _view.Reloaded += OnMenuReloaded;
        }

        private void OnMenuReloaded(object sender, RoutedEventArgs args)
        {
            _view.Loaded -= OnMenuReloaded;
            _view.Reloaded -= OnMenuReloaded;
            if (_attached) return;
            AttachMenu();
            _catalog.Rebuild();
            _controls.Attach(_thumbnails);
            _downloads.Attach(_thumbnails);
            _presets.Attach(_thumbnails, _menuRequests);
            RefreshCards();
        }

        internal void Shutdown()
        {
            _view.Loaded -= OnMenuReloaded;
            _view.Reloaded -= OnMenuReloaded;
            DetachMenu();
            if (_toggleButton?.Parent is Grid panel) panel.Children.Remove(_toggleButton);
            if (_customPane != null && ReferenceEquals(_view.Content, _customPane)) _view.Content = _originalContent;
        }

        private void DetachMenu()
        {
            if (!_attached) return;
            _attached = false;
            _menuRequests.Cancel();
            _menuGeneration++;
            _view.Unloaded -= OnMenuUnloaded;
            _vm.Directories.CollectionChanged -= OnDirectoriesChanged;
            if (PresetManager.CurrentDirectories == CurrentDirectories) PresetManager.CurrentDirectories = null;
            if (PresetManager.ProfilesChanged == RefreshProfileNames) PresetManager.ProfilesChanged = null;
            _controls?.Detach();
            _downloads?.Detach();
            _repopulatePending = _filterRefreshPending = _orderCheckPending = false;
            try
            {
                _drag?.CleanupModDragVisuals();
                _activeModInfo?.Close();
                // Clear every borrower before releasing the Unity textures.
                _grid?.Clear();
                _list?.Clear();
                _presets?.Detach();
            }
            finally
            {
                _catalog.Clear();
                _thumbnails?.Dispose();
            }
        }

        private void OnDirectoriesChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            if (!_attached) return;
            // TrulyObservableCollection also raises Replace(item, item) for
            // every property notification, including dependency warnings.
            if (args.Action == NotifyCollectionChangedAction.Replace &&
                args.OldItems?.Count == 1 && args.NewItems?.Count == 1 &&
                ReferenceEquals(args.OldItems[0], args.NewItems[0]))
            {
                if (!_applyingActivation) ScheduleRepopulate();
                return;
            }

            if (args.OldItems != null)
                foreach (SearchDirectory removed in args.OldItems)
                {
                    _grid?.Forget(removed);
                    _list?.Forget(removed);
                }

            _catalog.Rebuild();
            if (!_orderCheckPending)
            {
                _orderCheckPending = true;
                WorkshopThumbLoader.Instance.StartCoroutine(CheckSettledOrder(_menuGeneration));
            }
            ScheduleRepopulate();
        }

        private void ResetLoadOrderBaseline()
        {
            _orderCheckPending = false;
            _orderChanges.Reset(_order.Entries());
        }

        private IEnumerator CheckSettledOrder(int generation)
        {
            yield return null;
            if (generation == _menuGeneration) FlushPendingOrder();
        }

        private void FlushPendingOrder()
        {
            if (!_attached || !_orderCheckPending) return;
            _orderCheckPending = false;
            if (_orderChanges.Record(_order.Entries()) && ReferenceEquals(_view.Content, _customPane))
                _presets.UpdateActivePresetLoadOrders();
        }
    }
}
