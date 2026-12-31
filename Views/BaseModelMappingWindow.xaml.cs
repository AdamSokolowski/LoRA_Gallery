using LoRA_Gallery.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace LoRA_Gallery.Views;

public partial class BaseModelMappingWindow : Window
{
    public string? SelectedFolder { get; private set; }

    public BaseModelMappingWindow(
        string baseModel,
        IReadOnlyDictionary<string, string> mappings,
        Window? owner = null)
    {
        InitializeComponent();
        Owner = owner;
        BaseModelText.Text = $"The archive reports baseModel: {baseModel}. Choose where this model should be stored under ComfyUiLoraPath. The selected mapping will be saved in settings.json.";

        var options = new List<FolderOption>
        {
            new("ComfyUI root (no subfolder)", string.Empty)
        };
        options.AddRange(mappings
            .OrderBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase)
            .Select(entry => new FolderOption(
                $"{entry.Key} → {(string.IsNullOrWhiteSpace(entry.Value) ? "ComfyUI root" : entry.Value)}",
                entry.Value)));

        ExistingFolderCombo.ItemsSource = options;
        ExistingFolderCombo.SelectedIndex = 0;
    }

    private void UseSelected_Click(object sender, RoutedEventArgs e)
    {
        if (ExistingFolderCombo.SelectedValue is not string value)
        {
            StatusText.Text = "Select an existing folder or the ComfyUI root.";
            return;
        }

        SelectedFolder = value;
        DialogResult = true;
    }

    private void UseNew_Click(object sender, RoutedEventArgs e)
    {
        string value = NewFolderText.Text.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            StatusText.Text = "Enter a new relative subfolder name.";
            return;
        }

        if (Path.IsPathRooted(value) ||
            value.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)
                .Any(part => part is "." or ".."))
        {
            StatusText.Text = "Absolute paths and '.' or '..' path segments are not allowed.";
            return;
        }

        SelectedFolder = value;
        DialogResult = true;
    }

    private void Skip_Click(object sender, RoutedEventArgs e)
    {
        SelectedFolder = null;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        SelectedFolder = null;
        DialogResult = false;
    }

    private sealed record FolderOption(string Label, string Value);
}