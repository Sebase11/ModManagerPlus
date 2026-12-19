using System;
using System.IO;
using UnityEngine;

namespace ModManagerPlus
{
    internal sealed partial class PresetWindow
    {
        private void ExportSelectedPreset()
        {
            if (_selectedPresetInOverlay == null)
                return;

            try
            {
                ModPreset preset = _selectedPresetInOverlay;
                string? destinationPath = PresetSaveDialog.ChooseFile(
                    PresetManager.GetExportFileName(preset), GetPresetDialogDirectory());
                if (string.IsNullOrEmpty(destinationPath))
                    SetPresetFooterStatus(UiText.Text("ExportCancelled"));
                else
                    ExportPresetToPath(preset, destinationPath);
            }
            catch (Exception ex)
            {
                Debug.LogError("[ModManagerPlus] Export dialog failed: " + ex);
                SetPresetFooterStatus(UiText.Text("CouldNotOpenTheExportDialogSeeTheLog"));
            }
        }

        private void ExportPresetToPath(ModPreset preset, string destinationPath)
        {
            try
            {
                string? exportedPath = PresetManager.Export(preset, destinationPath);
                if (string.IsNullOrEmpty(exportedPath))
                {
                    SetPresetFooterStatus(UiText.Format("ExportFailed", PresetManager.LastError));
                    return;
                }

                SetPresetFooterStatus(UiText.Format("Exported", Path.GetFileName(exportedPath)));
                _presetFooterStatus.ToolTip = exportedPath;
            }
            catch (Exception ex)
            {
                Debug.LogError("[ModManagerPlus] Export preset failed: " + ex);
                SetPresetFooterStatus(UiText.Text("ExportFailedSeeTheLogForDetails"));
            }
        }

        private void ImportPresetFiles()
        {
            try
            {
                string? sourcePath = PresetSaveDialog.ChooseImportFile(GetPresetDialogDirectory());
                if (string.IsNullOrEmpty(sourcePath))
                    SetPresetFooterStatus(UiText.Text("ImportCancelled"));
                else
                    ImportPresetFromPath(sourcePath);
            }
            catch (Exception ex)
            {
                Debug.LogError("[ModManagerPlus] Import preset failed: " + ex);
                SetPresetFooterStatus(UiText.Text("ImportFailedSeeTheLogForDetails"));
            }
        }

        private static string GetPresetDialogDirectory()
        {
            return Directory.Exists(PresetManager.ExchangeFolder)
                ? PresetManager.ExchangeFolder
                : System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments);
        }

        private void ImportPresetFromPath(string sourcePath)
        {
            PresetImportResult result = PresetManager.ImportFiles(new[] { sourcePath });
            if (result.ImportedPresets.Count > 0)
            {
                _selectedPresetInOverlay = result.ImportedPresets[0];
                RefreshPresetOverlay();
            }

            if (result.FailedCount > 0)
            {
                SetPresetFooterStatus(UiText.Format("ImportFailed", PresetManager.LastError));
                return;
            }

            string message = UiText.Format("Imported", result.ImportedPresets.Count);
            if (result.SkippedCount > 0)
                message += UiText.Format("SkippedUnchanged", result.SkippedCount);
            if (result.FailedCount > 0)
                message += UiText.Format("Failed", result.FailedCount);
            SetPresetFooterStatus(message + ".");
        }

        private void OpenPresetExchangeFolder()
        {
            if (!PresetManager.EnsureExchangeFolder())
            {
                SetPresetFooterStatus(UiText.Text("CouldNotOpenThePresetFolder"));
                return;
            }

            Application.OpenURL(PresetManager.ExchangeFolder);
            SetPresetFooterStatus(UiText.Text("PresetFolderOpened"));
        }

        internal void SetPresetFooterStatus(string message)
        {
            if (_presetFooterStatus != null)
                _presetFooterStatus.Text = message ?? string.Empty;
        }
    }
}
