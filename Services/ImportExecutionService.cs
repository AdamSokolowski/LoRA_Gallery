using LoRA_Gallery.Models;
using LoRA_Gallery.Repositories;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LoRA_Gallery.Services;

/// <summary>Executes persisted import plans and returns a detailed outcome.</summary>
public sealed class ImportExecutionService
{
    private readonly ImportRepository _imports;

    public ImportExecutionService(ImportRepository imports)
        => _imports = imports ?? throw new ArgumentNullException(nameof(imports));

    // Keep the original API for any existing callers.
    public int ExecuteJob(string jobId) => ExecuteJobDetailed(jobId).ImportedCount;

    public ImportExecutionResult ExecuteJobDetailed(string jobId)
    {
        if (string.IsNullOrWhiteSpace(jobId))
            throw new ArgumentException("JobId nie może być pusty.", nameof(jobId));

        ImportJobRecord job = _imports.GetJob(jobId)
            ?? throw new InvalidOperationException($"Nie znaleziono zadania importu: {jobId}");
        IReadOnlyList<ImportItemRecord> items = _imports.GetItems(jobId);

        int succeeded = 0, failed = 0, skipped = 0;
        var errors = new List<string>();

        job.Status = "Running";
        job.Summary = "Import w toku.";
        _imports.UpdateJob(job);

        foreach (ImportItemRecord item in items)
        {
            if (!string.Equals(item.Status, "Planned", StringComparison.OrdinalIgnoreCase))
            {
                skipped++;
                continue;
            }

            try
            {
                ExecuteItem(job, item);
                item.Status = "Completed";
                item.IssueType = null;
                item.IssueDetails = null;
                item.UpdatedAtUtc = DateTime.UtcNow;
                _imports.UpdateItem(item);
                succeeded++;
            }
            catch (Exception ex)
            {
                item.Status = "Failed";
                item.IssueType = "ExecutionFailed";
                item.IssueDetails = ex.ToString();
                item.UpdatedAtUtc = DateTime.UtcNow;
                _imports.UpdateItem(item);
                failed++;
                errors.Add($"{Path.GetFileName(item.SourcePath)}: {ex.Message}");
            }
        }

        string finalStatus = failed > 0
            ? "CompletedWithErrors"
            : skipped > 0 ? "CompletedWithWarnings" : "Completed";
        string summary = $"Zakończono: {succeeded}; błędy: {failed}; pominięte (konflikty lub wcześniejszy status): {skipped}.";
        _imports.FinishJob(jobId, finalStatus, summary);

        return new ImportExecutionResult
        {
            ImportedCount = succeeded,
            FailedCount = failed,
            SkippedCount = skipped,
            FinalStatus = finalStatus,
            Summary = summary,
            Errors = errors
        };
    }

    private static void ExecuteItem(ImportJobRecord job, ImportItemRecord item)
    {
        string source = Path.GetFullPath(RequirePath(item.SourcePath, nameof(item.SourcePath)));
        if (!File.Exists(source))
            throw new FileNotFoundException("Plik źródłowy nie istnieje.", source);

        string full = Path.GetFullPath(RequirePath(item.PlannedFullPath, nameof(item.PlannedFullPath)));
        string metadata = Path.GetFullPath(RequirePath(item.PlannedMetadataPath, nameof(item.PlannedMetadataPath)));
        string thumbnail = Path.GetFullPath(RequirePath(item.PlannedThumbnailPath, nameof(item.PlannedThumbnailPath)));

        bool local = string.Equals(job.SourceType, "Local", StringComparison.OrdinalIgnoreCase);
        bool moveSource = local && string.Equals(job.TargetBehavior, "Move", StringComparison.OrdinalIgnoreCase);
        bool linkMode = local && string.Equals(job.TargetBehavior, "Link", StringComparison.OrdinalIgnoreCase);
        bool replace = string.Equals(item.Resolution, ImportConflictResolution.Replace, StringComparison.OrdinalIgnoreCase);

        string fullOutput = linkMode ? full + ".lnk" : full;
        string[] destinations = { fullOutput, metadata, thumbnail };
        if (!replace)
            EnsureNoCollisions(destinations);

        string fullDirectory = Path.GetDirectoryName(full) ?? throw new InvalidOperationException("Brak katalogu Full.");
        string metadataDirectory = Path.GetDirectoryName(metadata) ?? throw new InvalidOperationException("Brak katalogu Metadata.");
        string thumbnailDirectory = Path.GetDirectoryName(thumbnail) ?? throw new InvalidOperationException("Brak katalogu Thumbnails.");

        string staging = Path.Combine(Directory.GetParent(fullDirectory)?.FullName ?? fullDirectory,
            ".import-staging-" + Guid.NewGuid().ToString("N"));
        string backup = Path.Combine(staging, "backup");

        // Keep the three members of an image set in separate staging folders.
        // Full and generated thumbnails can have the same base name AND extension
        // (for example image_023.jpeg), so a flat staging directory causes a
        // CreateNew collision before anything is committed to the destination.
        string stagedFullDirectory = Path.Combine(staging, "Full");
        string stagedMetadataDirectory = Path.Combine(staging, "Metadata");
        string stagedThumbnailDirectory = Path.Combine(staging, "Thumbnails");
        Directory.CreateDirectory(stagedFullDirectory);
        Directory.CreateDirectory(stagedMetadataDirectory);
        Directory.CreateDirectory(stagedThumbnailDirectory);

        string stagedFull = Path.Combine(stagedFullDirectory, Path.GetFileName(full));
        string stagedMetadata = Path.Combine(stagedMetadataDirectory, Path.GetFileName(metadata));
        string stagedThumbnail = Path.Combine(stagedThumbnailDirectory, Path.GetFileName(thumbnail));
        string stagedShortcut = stagedFull + ".lnk";

        var backedUp = new List<(string Original, string Backup)>();
        var committed = new List<string>();
        bool succeeded = false;

        try
        {
            if (linkMode)
                CreateWindowsShortcut(source, stagedShortcut);
            else
                File.Copy(source, stagedFull, overwrite: false);

            if (local)
            {
                File.WriteAllText(stagedMetadata, "{}");
                CreateThumbnail(source, stagedThumbnail);
            }
            else
            {
                CopyCivitaiMetadata(source, stagedMetadata);
                if (!TryCopyCivitaiThumbnail(source, stagedThumbnail))
                    CreateThumbnail(source, stagedThumbnail);
            }

            Directory.CreateDirectory(fullDirectory);
            Directory.CreateDirectory(metadataDirectory);
            Directory.CreateDirectory(thumbnailDirectory);

            if (replace)
            {
                Directory.CreateDirectory(backup);
                foreach (string destination in destinations)
                {
                    if (!File.Exists(destination))
                        continue;

                    string backupPath = Path.Combine(backup,
                        backedUp.Count.ToString("D2") + "_" + Path.GetFileName(destination));
                    File.Move(destination, backupPath);
                    backedUp.Add((destination, backupPath));
                }
            }
            else
            {
                EnsureNoCollisions(destinations);
            }

            if (linkMode)
            {
                File.Move(stagedShortcut, fullOutput);
                committed.Add(fullOutput);
            }
            else
            {
                File.Move(stagedFull, full);
                committed.Add(full);
            }

            File.Move(stagedMetadata, metadata);
            committed.Add(metadata);
            File.Move(stagedThumbnail, thumbnail);
            committed.Add(thumbnail);

            // Move mode is Local-only. Civitai source files are never modified.
            if (moveSource)
                File.Delete(source);

            succeeded = true;
        }
        catch
        {
            foreach (string path in committed)
                TryDelete(path);

            foreach ((string original, string backupPath) in backedUp.AsEnumerable().Reverse())
            {
                try
                {
                    if (File.Exists(original))
                        File.Delete(original);
                    if (File.Exists(backupPath))
                        File.Move(backupPath, original);
                }
                catch
                {
                    // Preserve any remaining backup for manual recovery.
                }
            }

            throw;
        }
        finally
        {
            try
            {
                if (Directory.Exists(staging))
                {
                    if (succeeded || !Directory.Exists(backup) ||
                        !Directory.EnumerateFiles(backup, "*", SearchOption.AllDirectories).Any())
                        Directory.Delete(staging, recursive: true);
                }
            }
            catch { }
        }
    }

    private static string RequirePath(string? path, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException($"Brak wymaganej ścieżki: {propertyName}.");
        return path;
    }

    private static void EnsureNoCollisions(IEnumerable<string> paths)
    {
        string? existing = paths.FirstOrDefault(File.Exists);
        if (existing is not null)
            throw new IOException($"Plik docelowy już istnieje: {existing}");
    }

    private static string GetCivitaiCompanionPath(string source, string companionDirectory, string extension)
    {
        string? fullDirectory = Directory.GetParent(source)?.FullName;
        if (fullDirectory is null)
            return string.Empty;

        string? imagesDirectory = Directory.GetParent(fullDirectory)?.FullName;
        if (imagesDirectory is null)
            return string.Empty;

        string relative = Path.GetRelativePath(fullDirectory, source);
        string relativeCompanion = Path.ChangeExtension(relative, extension);
        return Path.Combine(imagesDirectory, companionDirectory, relativeCompanion);
    }

    private static void CopyCivitaiMetadata(string source, string destination)
    {
        string candidate = GetCivitaiCompanionPath(source, "Metadata", ".json");
        if (!string.IsNullOrEmpty(candidate) && File.Exists(candidate))
        {
            File.Copy(candidate, destination, overwrite: false);
            return;
        }

        // Compatibility fallback for older archives where companion files are flat.
        string? fullDirectory = Directory.GetParent(source)?.FullName;
        string? imagesDirectory = fullDirectory is null ? null : Directory.GetParent(fullDirectory)?.FullName;
        string fallback = Path.Combine(imagesDirectory ?? string.Empty, "Metadata",
            Path.GetFileNameWithoutExtension(source) + ".json");

        if (File.Exists(fallback))
            File.Copy(fallback, destination, overwrite: false);
        else
            File.WriteAllText(destination, "{}");
    }

    private static bool TryCopyCivitaiThumbnail(string source, string destination)
    {
        string? fullDirectory = Directory.GetParent(source)?.FullName;
        string? imagesDirectory = fullDirectory is null ? null : Directory.GetParent(fullDirectory)?.FullName;
        if (imagesDirectory is null)
            return false;

        string relative = Path.GetRelativePath(fullDirectory!, source);
        string relativeWithoutExtension = Path.ChangeExtension(relative, null) ?? relative;

        foreach (string extension in new[] { ".jpg", ".jpeg", ".png", ".webp", ".bmp" })
        {
            string candidate = Path.Combine(imagesDirectory, "Thumbnails",
                Path.ChangeExtension(relativeWithoutExtension, extension));
            if (File.Exists(candidate))
            {
                File.Copy(candidate, destination, overwrite: false);
                return true;
            }
        }

        // Compatibility fallback for flat thumbnail directories.
        string baseName = Path.GetFileNameWithoutExtension(source);
        foreach (string extension in new[] { ".jpg", ".jpeg", ".png", ".webp", ".bmp" })
        {
            string candidate = Path.Combine(imagesDirectory, "Thumbnails", baseName + extension);
            if (!File.Exists(candidate))
                continue;

            File.Copy(candidate, destination, overwrite: false);
            return true;
        }

        return false;
    }

    private static void CreateThumbnail(string source, string destination)
    {
        using FileStream input = new(source, FileMode.Open, FileAccess.Read, FileShare.Read);
        BitmapImage bitmap = new();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = input;
        bitmap.EndInit();
        bitmap.Freeze();

        double scale = Math.Min(1.0, Math.Min(300.0 / bitmap.PixelWidth, 300.0 / bitmap.PixelHeight));
        BitmapSource output = bitmap;
        if (scale < 1.0)
        {
            var transformed = new TransformedBitmap(bitmap, new ScaleTransform(scale, scale));
            transformed.Freeze();
            output = transformed;
        }

        BitmapEncoder encoder = new JpegBitmapEncoder { QualityLevel = 85 };
        encoder.Frames.Add(BitmapFrame.Create(output));
        using FileStream result = new(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        encoder.Save(result);
    }

    private static void CreateWindowsShortcut(string target, string shortcutPath)
    {
        Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
            throw new PlatformNotSupportedException("Windows Script Host jest niedostępny.");

        object? shell = null;
        object? shortcut = null;
        try
        {
            shell = Activator.CreateInstance(shellType)
                ?? throw new InvalidOperationException("Nie udało się utworzyć WScript.Shell.");
            dynamic dynamicShell = shell;
            shortcut = dynamicShell.CreateShortcut(shortcutPath);
            dynamic dynamicShortcut = shortcut;
            dynamicShortcut.TargetPath = target;
            dynamicShortcut.WorkingDirectory = Path.GetDirectoryName(target) ?? string.Empty;
            dynamicShortcut.Description = "LoRA_Gallery – odwołanie do oryginalnego obrazu";
            dynamicShortcut.Save();
        }
        finally
        {
            if (shortcut is not null && Marshal.IsComObject(shortcut))
                Marshal.FinalReleaseComObject(shortcut);
            if (shell is not null && Marshal.IsComObject(shell))
                Marshal.FinalReleaseComObject(shell);
        }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch { }
    }
}
