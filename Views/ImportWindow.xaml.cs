using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace LoRA_Gallery.Views;

public partial class ImportWindow : Window
{
    private readonly ImportPlanningService _planning;
    private readonly ImportConflictResolutionService _conflicts;
    private readonly ImportExecutionService _execution;
    private readonly string _galleryPath;
    private readonly List<string> _selectedFiles = new();

    public ImportWindow(ImportPlanningService planning, ImportConflictResolutionService conflicts,
        ImportExecutionService execution, string galleryPath, Window? owner = null)
    {
        InitializeComponent();
        _planning = planning ?? throw new ArgumentNullException(nameof(planning));
        _conflicts = conflicts ?? throw new ArgumentNullException(nameof(conflicts));
        _execution = execution ?? throw new ArgumentNullException(nameof(execution));
        _galleryPath = string.IsNullOrWhiteSpace(galleryPath)
            ? throw new ArgumentException("Gallery path is required.", nameof(galleryPath))
            : galleryPath;
        Owner = owner;
        DestinationText.Text = _galleryPath;
        UpdateModeControls();
    }

    private string SourceType => SourceTypeCombo.SelectedIndex == 1 ? "Civitai" : "Local";
    private string ImportMode => SourceType == "Civitai"
        ? "Archive"
        : ImportModeCombo.SelectedIndex == 0 ? "Files" : "Directory";

    private void SourceTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized) return;
        _selectedFiles.Clear();
        SourcePathText.Text = "";
        SelectionSummaryText.Text = "No source selected.";
        UpdateModeControls();
    }

    private void UpdateModeControls()
    {
        bool civitai = SourceType == "Civitai";
        ImportModeCombo.IsEnabled = !civitai;
        TargetBehaviorCombo.Visibility = civitai ? Visibility.Collapsed : Visibility.Visible;
        TargetBehaviorLabel.Visibility = civitai ? Visibility.Collapsed : Visibility.Visible;
        if (civitai) ImportModeCombo.SelectedIndex = 2;
        else if (ImportModeCombo.SelectedIndex == 2) ImportModeCombo.SelectedIndex = 1;
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        if (SourceType == "Civitai" || ImportMode == "Directory")
        {
            var dialog = new OpenFolderDialog
            {
                Title = SourceType == "Civitai"
                    ? "Select Civitai archive root or a single LoRA folder"
                    : "Select image folder"
            };
            if (dialog.ShowDialog(this) != true) return;
            _selectedFiles.Clear();
            SourcePathText.Text = dialog.FolderName;
            SelectionSummaryText.Text = dialog.FolderName;
            return;
        }

        var picker = new OpenFileDialog
        {
            Title = "Select images to import",
            Filter = "Image files|*.png;*.jpg;*.jpeg;*.webp;*.gif;*.bmp;*.tif;*.tiff;*.avif|All files|*.*",
            Multiselect = true,
            CheckFileExists = true
        };
        if (picker.ShowDialog(this) != true) return;
        _selectedFiles.Clear();
        _selectedFiles.AddRange(picker.FileNames);
        SourcePathText.Text = _selectedFiles.Count == 1 ? _selectedFiles[0] : $"{_selectedFiles.Count} selected files";
        SelectionSummaryText.Text = string.Join(Environment.NewLine, _selectedFiles.Take(5));
        if (_selectedFiles.Count > 5)
            SelectionSummaryText.Text += Environment.NewLine + $"…and {_selectedFiles.Count - 5} more";
    }

    private async void StartImportButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SourcePathText.Text))
        {
            MessageBox.Show(this, "Select a source first.", "Import", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        StartImportButton.IsEnabled = false;
        BrowseButton.IsEnabled = false;

        try
        {
            var options = new ImportPlanOptions
            {
                SourceType = SourceType,
                ImportMode = ImportMode,
                SourcePath = SourceType == "Local" && ImportMode == "Files"
                    ? _selectedFiles.FirstOrDefault() ?? ""
                    : SourcePathText.Text,
                SourceFiles = _selectedFiles.ToArray(),
                GalleryPath = _galleryPath,
                TargetBehavior = SourceType == "Local"
                    ? (TargetBehaviorCombo.SelectedIndex == 0 ? "Move" : "Link")
                    : null,
                IncludeSubdirectories = true
            };

            ImportPlanResult plan = _planning.CreatePlan(options);
            StatusText.Text = $"Plan created: {plan.Items.Count} images; conflicts: {plan.ConflictCount}; ready: {plan.ReadyCount}.";

            if (plan.ConflictCount > 0)
            {
                var dialog = new ResolveConflictsWindow(_conflicts, plan.Job.Id, this);
                dialog.ShowDialog();
                int unresolved = _conflicts.GetConflicts(plan.Job.Id).Count;
                if (unresolved > 0 && MessageBox.Show(this,
                    $"{unresolved} conflicts remain unresolved and will be skipped. Continue with the remaining items?",
                    "Unresolved conflicts", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                {
                    StatusText.Text = "Execution cancelled. The plan remains saved.";
                    return;
                }
            }

            StatusText.Text = "Import in progress…";
            ImportExecutionResult result = await Task.Run(() =>
                _execution.ExecuteJobDetailed(plan.Job.Id, ResolveUnknownBaseModel));
            StatusText.Text = result.Summary;

            var report = new StringBuilder()
                .AppendLine($"Imported: {result.ImportedCount}")
                .AppendLine($"Failed: {result.FailedCount}")
                .AppendLine($"Skipped: {result.SkippedCount}")
                .AppendLine($"Status: {result.FinalStatus}")
                .AppendLine()
                .AppendLine($"Job ID: {plan.Job.Id}");

            if (result.Errors.Count > 0)
            {
                report.AppendLine().AppendLine("Issues (errors/warnings):");
                foreach (string error in result.Errors.Take(20))
                    report.AppendLine("• " + error);
                if (result.Errors.Count > 20)
                    report.AppendLine($"…and {result.Errors.Count - 20} more errors.");
            }

            MessageBox.Show(this, report.ToString(),
                result.FailedCount > 0 ? "Import completed with errors" :
                result.SkippedCount > 0 ? "Import completed with warnings" : "Import completed",
                MessageBoxButton.OK,
                result.FailedCount > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Import could not be completed.";
            MessageBox.Show(this, ex.Message, "Import error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            StartImportButton.IsEnabled = true;
            BrowseButton.IsEnabled = true;
        }
    }

    private string? ResolveUnknownBaseModel(string baseModel)
    {
        var dialog = new BaseModelMappingWindow(baseModel, App.CurrentSettings.LoraSubfolders, this);
        return dialog.ShowDialog() == true ? dialog.SelectedFolder : null;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
