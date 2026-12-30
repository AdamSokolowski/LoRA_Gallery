using LoRA_Gallery.Models;
using LoRA_Gallery.Repositories;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LoRA_Gallery.Services;

/// <summary>Persists conflict decisions for import items.</summary>
public sealed class ImportConflictResolutionService
{
    private readonly ImportRepository _imports;

    public ImportConflictResolutionService(ImportRepository imports)
    {
        _imports = imports ?? throw new ArgumentNullException(nameof(imports));
    }

    public IReadOnlyList<ImportConflictRequest> GetConflicts(string jobId)
    {
        if (string.IsNullOrWhiteSpace(jobId))
            throw new ArgumentException("JobId nie może być pusty.", nameof(jobId));

        List<ImportItemRecord> items = _imports.GetItems(jobId).ToList();

        return items
            .Where(IsConflict)
            .Select(item =>
            {
                string? existingFull = ExistingPath(item.PlannedFullPath);
                string? existingMetadata = ExistingPath(item.PlannedMetadataPath);
                string? existingThumbnail = ExistingPath(item.PlannedThumbnailPath);

                // A DuplicateInBatch conflict has no destination file yet. Show the
                // earlier source image that reserved the same destination instead.
                if (string.Equals(item.IssueType, "DuplicateInBatch", StringComparison.OrdinalIgnoreCase))
                {
                    ImportItemRecord? earlierItem = FindEarlierBatchItem(items, item);
                    if (earlierItem is not null)
                    {
                        existingFull = earlierItem.SourcePath;
                        existingMetadata = null;
                        existingThumbnail = null;
                    }
                }

                return new ImportConflictRequest
                {
                    ItemId = item.Id,
                    SourcePath = item.SourcePath,
                    CurrentBaseName = item.ResolvedBaseName ?? item.PlannedBaseName,
                    ExistingFullPath = existingFull,
                    ExistingMetadataPath = existingMetadata,
                    ExistingThumbnailPath = existingThumbnail,
                    ProposedBaseName = item.ResolvedBaseName
                };
            })
            .ToList();
    }

    public void ResolveSkip(string jobId, string itemId)
    {
        ImportItemRecord item = GetItem(jobId, itemId);
        EnsureConflict(item);
        item.Status = "Skipped";
        item.Resolution = ImportConflictResolution.Skip;
        item.UpdatedAtUtc = DateTime.UtcNow;
        _imports.UpdateItem(item);
    }

    public void ResolveReplace(string jobId, string itemId)
    {
        ImportItemRecord item = GetItem(jobId, itemId);
        EnsureConflict(item);
        item.Resolution = ImportConflictResolution.Replace;
        item.Status = "Planned";
        item.UpdatedAtUtc = DateTime.UtcNow;
        _imports.UpdateItem(item);
    }

    public void ResolveManualRename(string jobId, string itemId, string newBaseName)
    {
        string safeName = ValidateBaseName(newBaseName);
        ImportItemRecord item = GetItem(jobId, itemId);
        EnsureConflict(item);

        List<ImportItemRecord> allItems = _imports.GetItems(jobId).ToList();
        bool civitai = IsCivitaiJob(jobId);
        if (DestinationSetReservedByAnotherItem(item, safeName, allItems, civitai))
            throw new IOException($"Nazwa „{safeName}” jest już zarezerwowana przez inny element tego importu lub istnieje w katalogu docelowym.");

        ApplyResolvedBaseName(item, safeName, civitai);
        item.Resolution = ImportConflictResolution.ManualRename;
        item.Status = "Planned";
        item.UpdatedAtUtc = DateTime.UtcNow;
        _imports.UpdateItem(item);
    }

    public void ResolveAddIndex(string jobId, string itemId)
    {
        ImportItemRecord item = GetItem(jobId, itemId);
        EnsureConflict(item);

        List<ImportItemRecord> allItems = _imports.GetItems(jobId).ToList();
        bool civitai = IsCivitaiJob(jobId);
        string original = item.ResolvedBaseName ?? item.PlannedBaseName;
        string stem = Path.GetFileNameWithoutExtension(original);
        string candidate;
        int index = 1;

        do
        {
            candidate = $"{stem} ({index++})";
        }
        while (DestinationSetReservedByAnotherItem(item, candidate, allItems, civitai));

        ApplyResolvedBaseName(item, candidate, civitai);
        item.Resolution = ImportConflictResolution.AddIndex;
        item.Status = "Planned";
        item.UpdatedAtUtc = DateTime.UtcNow;
        _imports.UpdateItem(item);
    }

    private ImportItemRecord GetItem(string jobId, string itemId)
    {
        if (string.IsNullOrWhiteSpace(jobId) || string.IsNullOrWhiteSpace(itemId))
            throw new ArgumentException("JobId i ItemId są wymagane.");

        return _imports.GetItems(jobId).FirstOrDefault(x => x.Id == itemId)
            ?? throw new InvalidOperationException($"Nie znaleziono elementu importu: {itemId}");
    }

    private static ImportItemRecord? FindEarlierBatchItem(
        IReadOnlyList<ImportItemRecord> items,
        ImportItemRecord current)
    {
        int currentIndex = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i].Id, current.Id, StringComparison.Ordinal))
            {
                currentIndex = i;
                break;
            }
        }

        if (currentIndex <= 0)
            return null;

        string[] currentPaths = GetPlannedSetPaths(current);
        for (int i = currentIndex - 1; i >= 0; i--)
        {
            ImportItemRecord candidate = items[i];
            if (string.Equals(candidate.Status, "Skipped", StringComparison.OrdinalIgnoreCase))
                continue;

            if (GetPlannedSetPaths(candidate).Intersect(currentPaths, StringComparer.OrdinalIgnoreCase).Any())
                return candidate;
        }

        return null;
    }

    private static bool IsConflict(ImportItemRecord item) =>
        string.Equals(item.Status, "Conflict", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(item.Status, "NeedsResolution", StringComparison.OrdinalIgnoreCase);

    private static void EnsureConflict(ImportItemRecord item)
    {
        if (!IsConflict(item))
            throw new InvalidOperationException("Ten element nie ma nierozwiązanego konfliktu.");
    }

    private static string? ExistingPath(string? path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(path) ? path : null;

    private static string ValidateBaseName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Nowa nazwa nie może być pusta.", nameof(value));

        string name = value.Trim();
        if (name != Path.GetFileName(name) || name is "." or ".." ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("Nazwa zawiera niedozwolone znaki lub fragment ścieżki.", nameof(value));

        return name;
    }

    private bool IsCivitaiJob(string jobId)
    {
        ImportJobRecord job = _imports.GetJob(jobId)
            ?? throw new InvalidOperationException($"Nie znaleziono zadania importu: {jobId}");
        return string.Equals(job.SourceType, "Civitai", StringComparison.OrdinalIgnoreCase);
    }

    private static void ApplyResolvedBaseName(ImportItemRecord item, string baseName, bool civitai)
    {
        string fullDirectory = Path.GetDirectoryName(item.PlannedFullPath)
            ?? throw new InvalidOperationException("Brak katalogu Full.");
        string metadataDirectory = Path.GetDirectoryName(item.PlannedMetadataPath)
            ?? throw new InvalidOperationException("Brak katalogu Metadata.");
        string thumbnailDirectory = Path.GetDirectoryName(item.PlannedThumbnailPath)
            ?? throw new InvalidOperationException("Brak katalogu Thumbnails.");

        string thumbnailExtension = Path.GetExtension(item.PlannedThumbnailPath);
        string metadataFileName = civitai
            ? baseName + thumbnailExtension + ".json"
            : baseName + ".json";

        item.ResolvedBaseName = baseName;
        item.PlannedFullPath = Path.Combine(fullDirectory, baseName + Path.GetExtension(item.PlannedFullPath));
        item.PlannedMetadataPath = Path.Combine(metadataDirectory, metadataFileName);
        item.PlannedThumbnailPath = Path.Combine(thumbnailDirectory, baseName + thumbnailExtension);
    }

    private static bool DestinationSetReservedByAnotherItem(
        ImportItemRecord current,
        string baseName,
        IReadOnlyList<ImportItemRecord> allItems,
        bool civitai)
    {
        string fullDirectory = Path.GetDirectoryName(current.PlannedFullPath)
            ?? throw new InvalidOperationException("Brak katalogu Full.");
        string metadataDirectory = Path.GetDirectoryName(current.PlannedMetadataPath)
            ?? throw new InvalidOperationException("Brak katalogu Metadata.");
        string thumbnailDirectory = Path.GetDirectoryName(current.PlannedThumbnailPath)
            ?? throw new InvalidOperationException("Brak katalogu Thumbnails.");

        string full = Path.GetFullPath(Path.Combine(fullDirectory, baseName + Path.GetExtension(current.PlannedFullPath)));
        string metadataFileName = civitai
            ? baseName + Path.GetExtension(current.PlannedThumbnailPath) + ".json"
            : baseName + ".json";
        string metadata = Path.GetFullPath(Path.Combine(metadataDirectory, metadataFileName));
        string thumbnail = Path.GetFullPath(Path.Combine(thumbnailDirectory, baseName + Path.GetExtension(current.PlannedThumbnailPath)));

        // In Link mode the Full entry is a .lnk file. Check both forms so the
        // reservation remains valid regardless of the target behavior.
        string shortcut = full + ".lnk";
        if (File.Exists(full) || File.Exists(shortcut) || File.Exists(metadata) || File.Exists(thumbnail))
            return true;

        string[] candidatePaths = { full, shortcut, metadata, thumbnail };

        foreach (ImportItemRecord other in allItems)
        {
            if (string.Equals(other.Id, current.Id, StringComparison.Ordinal))
                continue;
            if (string.Equals(other.Status, "Skipped", StringComparison.OrdinalIgnoreCase))
                continue;

            string[] otherPaths = GetPlannedSetPaths(other);
            if (candidatePaths.Intersect(otherPaths, StringComparer.OrdinalIgnoreCase).Any())
                return true;
        }

        return false;
    }

    private static string[] GetPlannedSetPaths(ImportItemRecord item)
    {
        var paths = new List<string>(4);

        if (!string.IsNullOrWhiteSpace(item.PlannedFullPath))
        {
            string full = Path.GetFullPath(item.PlannedFullPath);
            paths.Add(full);
            paths.Add(full + ".lnk");
        }

        if (!string.IsNullOrWhiteSpace(item.PlannedMetadataPath))
            paths.Add(Path.GetFullPath(item.PlannedMetadataPath));

        if (!string.IsNullOrWhiteSpace(item.PlannedThumbnailPath))
            paths.Add(Path.GetFullPath(item.PlannedThumbnailPath));

        return paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
