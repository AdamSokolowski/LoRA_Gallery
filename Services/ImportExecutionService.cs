using LoRA_Gallery.Models;
using LoRA_Gallery.Repositories;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LoRA_Gallery.Services;

/// <summary>
/// Executes persisted import plans. Local and Civitai Archive use separate
/// preparation paths while sharing the same staged commit/rollback mechanism.
/// </summary>
public sealed class ImportExecutionService
{
    private readonly ImportRepository _imports;
    private readonly AppSettings _settings;

    public ImportExecutionService(ImportRepository imports, AppSettings settings)
    {
        _imports = imports ?? throw new ArgumentNullException(nameof(imports));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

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

        // A LoRA model is an archive-level asset. Process each LoRA folder once,
        // independently of the number of image ImportItems in that folder.
        if (string.Equals(job.SourceType, "Civitai", StringComparison.OrdinalIgnoreCase))
        {
            (int modelFailures, List<string> modelErrors) = CopyCivitaiModels(items);
            failed += modelFailures;
            errors.AddRange(modelErrors);
        }

        string finalStatus = failed > 0
            ? "CompletedWithErrors"
            : skipped > 0 ? "CompletedWithWarnings" : "Completed";

        string summary =
            $"Zakończono: {succeeded}; błędy: {failed}; pominięte (konflikty lub wcześniejszy status): {skipped}.";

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
        bool replace = string.Equals(
            item.Resolution, ImportConflictResolution.Replace, StringComparison.OrdinalIgnoreCase);

        string fullOutput = linkMode ? full + ".lnk" : full;
        string fullDirectory = Path.GetDirectoryName(full)
            ?? throw new InvalidOperationException("Brak katalogu Full.");
        string metadataDirectory = Path.GetDirectoryName(metadata)
            ?? throw new InvalidOperationException("Brak katalogu Metadata.");
        string thumbnailDirectory = Path.GetDirectoryName(thumbnail)
            ?? throw new InvalidOperationException("Brak katalogu Thumbnails.");

        string stagingParent = Directory.GetParent(fullDirectory)?.FullName ?? fullDirectory;
        string staging = Path.Combine(stagingParent, ".import-staging-" + Guid.NewGuid().ToString("N"));
        string backup = Path.Combine(staging, "backup");

        // Separate staging folders are essential: source Full and generated
        // Thumbnail may have identical filenames and extensions.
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
            if (local)
            {
                PrepareLocalItem(source, stagedFull, stagedShortcut, stagedMetadata, stagedThumbnail, linkMode);
            }
            else
            {
                PrepareCivitaiArchiveItem(source, stagedFull, stagedMetadata, stagedThumbnail);
            }

            Directory.CreateDirectory(fullDirectory);
            Directory.CreateDirectory(metadataDirectory);
            Directory.CreateDirectory(thumbnailDirectory);

            // Include the planned Full path in the replacement set even when
            // this Civitai item has no Full source. Replace then removes a stale
            // previous Full file, allowing the Thumbnail fallback to take effect.
            string[] destinations = { fullOutput, metadata, thumbnail };

            if (!replace)
                EnsureNoCollisions(destinations);

            if (replace)
            {
                Directory.CreateDirectory(backup);
                foreach (string destination in destinations)
                {
                    if (!File.Exists(destination))
                        continue;

                    string backupPath = Path.Combine(
                        backup,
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
            else if (File.Exists(stagedFull))
            {
                File.Move(stagedFull, full);
                committed.Add(full);
            }

            File.Move(stagedMetadata, metadata);
            committed.Add(metadata);

            File.Move(stagedThumbnail, thumbnail);
            committed.Add(thumbnail);

            // Move mode is Local-only. Civitai Archive source files are never modified.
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
                    {
                        Directory.Delete(staging, recursive: true);
                    }
                }
            }
            catch
            {
                // Cleanup failure must not mask the import result.
            }
        }
    }

    private (int FailedCount, List<string> Errors) CopyCivitaiModels(
        IReadOnlyList<ImportItemRecord> items)
    {
        int failed = 0;
        var errors = new List<string>();
        var loraFolders = items
            .Select(item => new
            {
                SourceRoot = new FileInfo(item.SourcePath).Directory?.Parent?.Parent?.FullName,
                DestinationRoot = new FileInfo(item.PlannedThumbnailPath).Directory?.Parent?.Parent?.FullName
            })
            .Where(entry => !string.IsNullOrWhiteSpace(entry.SourceRoot) &&
                            !string.IsNullOrWhiteSpace(entry.DestinationRoot))
            .Select(entry => (SourceRoot: entry.SourceRoot!, DestinationRoot: entry.DestinationRoot!))
            .GroupBy(entry => entry.SourceRoot, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(entry => entry.SourceRoot, StringComparer.OrdinalIgnoreCase);

        foreach (var folder in loraFolders)
        {
            try
            {
                CopyCivitaiModelPair(folder.SourceRoot!, folder.DestinationRoot!);
            }
            catch (Exception ex)
            {
                failed++;
                errors.Add($"LoRA {Path.GetFileName(folder.SourceRoot)}: {ex.Message}");
            }
        }

        return (failed, errors);
    }

    private void CopyCivitaiModelPair(string loraRoot, string archiveDestinationRoot)
    {
        var loraDirectory = new DirectoryInfo(loraRoot);
        string modelName = loraDirectory.Name;
        string modelFileName = modelName + ".safetensors";
        string sidecarFileName = modelFileName + ".json";

        string sourceModel = Path.Combine(loraDirectory.Parent?.FullName
            ?? throw new DirectoryNotFoundException("Nie można ustalić katalogu nadrzędnego archiwum."), modelFileName);
        string sourceSidecar = Path.Combine(loraDirectory.FullName, sidecarFileName);

        if (!File.Exists(sourceModel))
            throw new FileNotFoundException("Nie znaleziono pliku modelu .safetensors.", sourceModel);
        if (!File.Exists(sourceSidecar))
            throw new FileNotFoundException("Nie znaleziono wymaganego sidecara .safetensors.json.", sourceSidecar);

        string baseModel = ReadBaseModel(sourceSidecar);
        KeyValuePair<string, string>? mapping = _settings.LoraSubfolders
            .FirstOrDefault(entry => string.Equals(entry.Key, baseModel, StringComparison.OrdinalIgnoreCase));
        if (mapping is null || mapping.Value.Key is null)
            throw new InvalidOperationException($"Base Model '{baseModel}' nie ma wpisu w LoraSubfolders.");
        string? mappedFolder = mapping.Value.Value;

        string comfyRoot = Path.GetFullPath(_settings.ComfyUiLoraPath);
        string modelDestinationDirectory = string.IsNullOrWhiteSpace(mappedFolder)
            ? comfyRoot
            : Path.GetFullPath(Path.Combine(comfyRoot, mappedFolder));

        EnsureInsideRoot(comfyRoot, modelDestinationDirectory);
        string modelDestination = Path.Combine(modelDestinationDirectory, modelFileName);

        // The sidecar belongs to the Civitai Archive LoRA folder, not ComfyUI.
        string archiveSidecarDestination = Path.Combine(archiveDestinationRoot, sidecarFileName);

        CopyPairWithoutOverwrite(
            sourceSidecar, archiveSidecarDestination,
            sourceModel, modelDestination);
    }

    private static string ReadBaseModel(string sidecarPath)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(sidecarPath));
        foreach (JsonProperty property in document.RootElement.EnumerateObject())
        {
            if (string.Equals(property.Name, "baseModel", StringComparison.OrdinalIgnoreCase) &&
                property.Value.ValueKind == JsonValueKind.String)
            {
                string? value = property.Value.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value.Trim();
            }
        }

        throw new InvalidDataException("Sidecar nie zawiera niepustej właściwości 'baseModel'.");
    }

    private static void CopyPairWithoutOverwrite(
        string sourceSidecar,
        string destinationSidecar,
        string sourceModel,
        string destinationModel)
    {
        EnsureDestinationCompatible(sourceSidecar, destinationSidecar);
        EnsureDestinationCompatible(sourceModel, destinationModel);

        string sidecarDirectory = Path.GetDirectoryName(destinationSidecar)
            ?? throw new InvalidOperationException("Brak katalogu docelowego sidecara.");
        string modelDirectory = Path.GetDirectoryName(destinationModel)
            ?? throw new InvalidOperationException("Brak katalogu docelowego modelu.");

        Directory.CreateDirectory(sidecarDirectory);
        Directory.CreateDirectory(modelDirectory);

        string token = Guid.NewGuid().ToString("N");
        string stagedSidecar = Path.Combine(sidecarDirectory, ".stage6-13-" + token + ".sidecar");
        string stagedModel = Path.Combine(modelDirectory, ".stage6-13-" + token + ".model");
        bool sidecarCommitted = false;
        bool modelCommitted = false;

        try
        {
            if (!File.Exists(destinationSidecar))
                File.Copy(sourceSidecar, stagedSidecar, overwrite: false);
            if (!File.Exists(destinationModel))
                File.Copy(sourceModel, stagedModel, overwrite: false);

            if (File.Exists(stagedSidecar))
            {
                File.Move(stagedSidecar, destinationSidecar);
                sidecarCommitted = true;
            }

            if (File.Exists(stagedModel))
            {
                File.Move(stagedModel, destinationModel);
                modelCommitted = true;
            }
        }
        catch
        {
            if (sidecarCommitted)
                TryDelete(destinationSidecar);
            if (modelCommitted)
                TryDelete(destinationModel);
            throw;
        }
        finally
        {
            TryDelete(stagedSidecar);
            TryDelete(stagedModel);
        }
    }

    private static void EnsureDestinationCompatible(string source, string destination)
    {
        if (!File.Exists(destination))
            return;

        if (!FilesHaveSameHash(source, destination))
            throw new IOException($"Plik docelowy istnieje i ma inną zawartość: {destination}");
    }

    private static bool FilesHaveSameHash(string first, string second)
    {
        using FileStream firstStream = File.OpenRead(first);
        using FileStream secondStream = File.OpenRead(second);
        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(firstStream),
            SHA256.HashData(secondStream));
    }

    private static void EnsureInsideRoot(string root, string destination)
    {
        string normalizedRoot = Path.GetFullPath(root).TrimEnd(
            Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string normalizedDestination = Path.GetFullPath(destination);

        if (!normalizedDestination.Equals(normalizedRoot.TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase) &&
            !normalizedDestination.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Ścieżka docelowa musi znajdować się wewnątrz ComfyUiLoraPath.");
    }

    private static void PrepareLocalItem(
        string source,
        string stagedFull,
        string stagedShortcut,
        string stagedMetadata,
        string stagedThumbnail,
        bool linkMode)
    {
        if (linkMode)
            CreateWindowsShortcut(source, stagedShortcut);
        else
            File.Copy(source, stagedFull, overwrite: false);

        File.WriteAllText(stagedMetadata, "{}");
        CreateThumbnail(source, stagedThumbnail);
    }

    private static void PrepareCivitaiArchiveItem(
        string thumbnailSource,
        string stagedFull,
        string stagedMetadata,
        string stagedThumbnail)
    {
        // Thumbnail is the primary source and is mandatory.
        File.Copy(thumbnailSource, stagedThumbnail, overwrite: false);

        // Metadata JSON is mandatory for every imported Civitai image.
        string metadataSource = FindCivitaiMetadataCompanion(thumbnailSource)
            ?? throw new FileNotFoundException(
                "Brak wymaganego pliku JSON w Images/Metadata. Oczekiwany format nazwy to np. image_001.jpeg.json.",
                thumbnailSource);

        File.Copy(metadataSource, stagedMetadata, overwrite: false);

        // Full is optional. When absent, no file is created in the destination
        // Full folder; the gallery must use the corresponding Thumbnail instead.
        string? fullSource = FindCivitaiFullCompanion(thumbnailSource);
        if (fullSource is not null)
            File.Copy(fullSource, stagedFull, overwrite: false);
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

    private static string? FindCivitaiMetadataCompanion(string thumbnailSource)
    {
        string? imagesDirectory = GetCivitaiImagesDirectory(thumbnailSource, out string? relativePath);
        if (imagesDirectory is null || relativePath is null)
            return null;

        // Preferred Civitai convention: image_001.jpeg.json.
        string appended = Path.Combine(imagesDirectory, "Metadata", relativePath + ".json");
        if (File.Exists(appended))
            return appended;

        // Backward compatibility: image_001.json.
        string replaced = Path.Combine(
            imagesDirectory, "Metadata",
            Path.ChangeExtension(relativePath, ".json") ?? relativePath + ".json");
        if (File.Exists(replaced))
            return replaced;

        string flatAppended = Path.Combine(
            imagesDirectory, "Metadata", Path.GetFileName(relativePath) + ".json");
        if (File.Exists(flatAppended))
            return flatAppended;

        string flatReplaced = Path.Combine(
            imagesDirectory, "Metadata", Path.GetFileNameWithoutExtension(relativePath) + ".json");
        return File.Exists(flatReplaced) ? flatReplaced : null;
    }

    private static string? FindCivitaiFullCompanion(string thumbnailSource)
    {
        string? imagesDirectory = GetCivitaiImagesDirectory(thumbnailSource, out string? relativePath);
        if (imagesDirectory is null || relativePath is null)
            return null;

        string fullDirectory = Path.Combine(imagesDirectory, "Full");
        if (!Directory.Exists(fullDirectory))
            return null;

        string relativeWithoutExtension = Path.ChangeExtension(relativePath, null) ?? relativePath;
        string[] extensions = { ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".tif", ".tiff", ".avif" };

        foreach (string extension in extensions)
        {
            string candidate = Path.Combine(fullDirectory, relativeWithoutExtension + extension);
            if (File.Exists(candidate))
                return candidate;
        }

        string baseName = Path.GetFileNameWithoutExtension(relativePath);
        foreach (string extension in extensions)
        {
            string candidate = Path.Combine(fullDirectory, baseName + extension);
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    private static string? GetCivitaiImagesDirectory(string thumbnailSource, out string? relativePath)
    {
        relativePath = null;
        string? thumbnailDirectory = Directory.GetParent(thumbnailSource)?.FullName;
        if (thumbnailDirectory is null ||
            !Path.GetFileName(thumbnailDirectory).Equals("Thumbnails", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string? imagesDirectory = Directory.GetParent(thumbnailDirectory)?.FullName;
        if (imagesDirectory is null)
            return null;

        relativePath = Path.GetRelativePath(thumbnailDirectory, thumbnailSource);
        return imagesDirectory;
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
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Best-effort rollback cleanup.
        }
    }
}
