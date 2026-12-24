using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace LoRA_Gallery.Views;

public partial class ResolveConflictsWindow : Window
{
    private readonly ImportConflictResolutionService _resolutionService;
    private readonly string _jobId;
    private readonly List<ImportConflictRequest> _conflicts;
    private int _currentIndex;

    public ResolveConflictsWindow(ImportConflictResolutionService resolutionService, string jobId, Window? owner = null)
    {
        InitializeComponent();
        _resolutionService = resolutionService ?? throw new ArgumentNullException(nameof(resolutionService));
        _jobId = string.IsNullOrWhiteSpace(jobId) ? throw new ArgumentException("JobId is required.", nameof(jobId)) : jobId;
        Owner = owner;
        _conflicts = _resolutionService.GetConflicts(_jobId).ToList();

        if (_conflicts.Count == 0)
        {
            StatusText.Text = "There are no unresolved conflicts.";
            ProgressText.Text = "0 / 0";
            SetDecisionControlsEnabled(false);
            return;
        }
        ShowCurrentConflict();
    }

    private ImportConflictRequest CurrentConflict => _conflicts[_currentIndex];

    private void ShowCurrentConflict()
    {
        if (_currentIndex >= _conflicts.Count)
        {
            StatusText.Text = "All conflicts in this list have been resolved.";
            ProgressText.Text = $"{_conflicts.Count} / {_conflicts.Count}";
            ExistingPreview.Source = null;
            ImportedPreview.Source = null;
            ExistingNameText.Text = "No unresolved conflict";
            ImportedNameText.Text = string.Empty;
            ExistingPathText.Text = string.Empty;
            ImportedPathText.Text = string.Empty;
            ManualNameTextBox.Text = string.Empty;
            SetDecisionControlsEnabled(false);
            return;
        }

        ImportConflictRequest conflict = CurrentConflict;
        ProgressText.Text = $"{_currentIndex + 1} / {_conflicts.Count}";
        StatusText.Text = "Choose what should happen to this imported file set.";

        string existingPath = conflict.ExistingThumbnailPath ?? conflict.ExistingFullPath ?? conflict.ExistingMetadataPath ?? string.Empty;
        ExistingNameText.Text = Path.GetFileNameWithoutExtension(conflict.ExistingFullPath ?? existingPath);
        ExistingPathText.Text = existingPath;
        ImportedNameText.Text = conflict.CurrentBaseName;
        ImportedPathText.Text = conflict.SourcePath;
        ManualNameTextBox.Text = conflict.ProposedBaseName ?? conflict.CurrentBaseName;

        SetImage(ExistingPreview, conflict.ExistingThumbnailPath ?? conflict.ExistingFullPath);
        SetImage(ImportedPreview, conflict.SourcePath);
        SetDecisionControlsEnabled(true);
    }

    private static void SetImage(System.Windows.Controls.Image image, string? path)
    {
        image.Source = null;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(Path.GetFullPath(path), UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            image.Source = bitmap;
        }
        catch { image.Source = null; }
    }

    private void SetDecisionControlsEnabled(bool enabled)
    {
        ManualNameTextBox.IsEnabled = enabled;
        ManualRenameButton.IsEnabled = enabled;
        SkipButton.IsEnabled = enabled;
        ReplaceButton.IsEnabled = enabled;
        AddIndexButton.IsEnabled = enabled;
    }

    private void ApplyDecision(Action<string, string> action)
    {
        if (_currentIndex >= _conflicts.Count) return;
        try
        {
            action(_jobId, CurrentConflict.ItemId);
            _currentIndex++;
            ShowCurrentConflict();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not resolve conflict", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SkipButton_Click(object sender, RoutedEventArgs e) => ApplyDecision(_resolutionService.ResolveSkip);
    private void ReplaceButton_Click(object sender, RoutedEventArgs e) => ApplyDecision(_resolutionService.ResolveReplace);
    private void AddIndexButton_Click(object sender, RoutedEventArgs e) => ApplyDecision(_resolutionService.ResolveAddIndex);

    private void ManualRenameButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentIndex >= _conflicts.Count) return;
        try
        {
            _resolutionService.ResolveManualRename(_jobId, CurrentConflict.ItemId, ManualNameTextBox.Text);
            _currentIndex++;
            ShowCurrentConflict();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Invalid name", MessageBoxButton.OK, MessageBoxImage.Warning);
            ManualNameTextBox.Focus();
            ManualNameTextBox.SelectAll();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
