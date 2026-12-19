using SeaPower;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed partial class ModMenuController
    {
        private bool _applyingActivation;

        private bool SetModsEnabled(IEnumerable<SearchDirectory> targets, bool enabled,
            IReadOnlyList<SearchDirectory>? discovered = null)
        {
            if (!_attached || _applyingActivation) return false;
            _applyingActivation = true;
            try
            {
                if (!ModActivationService.TryApply(_vm.Directories, _presets.Active, targets, enabled, discovered))
                {
                    _presets.SetPresetFooterStatus(PresetManager.LastError);
                    return false;
                }
                _presets.RefreshActiveDetails();
                return true;
            }
            finally
            {
                _applyingActivation = false;
                ScheduleRepopulate();
            }
        }

        private void ActivateDownloadedDependencies(DependencyDownloadJob job)
        {
            if (job == null || _vm == null || job.Items.Count == 0)
                return;

            job.ActivationAttempted = true;
            try
            {
                var installedIds = new HashSet<ulong>(job.Items
                    .Where(item =>
                        item.State == DependencyDownloadItemState.Installed ||
                        item.State == DependencyDownloadItemState.AlreadyInstalled)
                    .Select(item => item.WorkshopId));
                if (installedIds.Count == 0)
                {
                    job.Summary = UiText.Text("NoInstalledDependenciesAreAvailableToActivate");
                    job.NotifyChanged();
                    return;
                }

                TrulyObservableCollection<SearchDirectory> refreshed =
                    Singleton<FileManager>.Instance.GetSearchDirectories();
                var current = new List<SearchDirectory>();
                var discovered = new List<SearchDirectory>();
                foreach (ulong workshopId in installedIds)
                {
                    bool MatchesId(SearchDirectory dir) => dir.IsSteam && (ulong)dir.steamId == workshopId && IsLoadOrderEntry(dir);
                    var existing = _vm.Directories.FirstOrDefault(MatchesId);
                    if (existing != null) current.Add(existing);
                    else if (refreshed.FirstOrDefault(MatchesId) is SearchDirectory added) discovered.Add(added);
                }

                int activated = current.Count + discovered.Count;
                int newlyEnabled = current.Count(dir => !dir.IsChecked) + discovered.Count;
                if (!SetModsEnabled(current, true, discovered))
                {
                    job.ActivationAttempted = false;
                    job.Summary = UiText.Format("CouldNotActivateDownloadedDependencies", PresetManager.LastError);
                    job.NotifyChanged();
                    return;
                }
                var activeIds = new HashSet<ulong>(current.Concat(discovered).Select(dir => (ulong)dir.steamId));
                foreach (var item in job.Items)
                    if (activeIds.Contains(item.WorkshopId)) item.StatusText = UiText.Text("Active");
                job.ActivatedDependencyCount = activated;
                int unresolved = installedIds.Count - activated;
                if (activated == 0)
                {
                    job.Summary = UiText.Text("TheInstalledDependenciesCouldNotBeAddedToSea");
                }
                else
                {
                    job.Summary = UiText.Format(activated == 1 ? "ActivatedDependencySummary" : "ActivatedDependenciesSummary", activated, newlyEnabled);
                    if (unresolved > 0)
                        job.Summary += UiText.Format("CouldNotBeAdded", unresolved);
                    job.Summary += UiText.Text("PressAcceptToApplyTheLoadOrder");
                    ScheduleRepopulate();
                }
            }
            catch (Exception ex)
            {
                job.Summary = UiText.Format("CouldNotActivateDownloadedDependencies", ex.Message);
                UnityEngine.Debug.LogWarning(
                    "[ModManagerPlus] Could not activate downloaded dependencies: " + ex.Message);
            }

            job.NotifyChanged();
        }
    }
}
