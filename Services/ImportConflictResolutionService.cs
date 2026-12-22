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

        return _imports.GetItems(jobId)
            .Where(IsConflict)
            .Select(item => new ImportConflictRequest
            {
                ItemId = item.Id,
                SourcePath = item.SourcePath,
                CurrentBaseName = item.ResolvedBaseName ?? item.PlannedBaseName,
                ExistingFullPath = ExistingPath(item.PlannedFullPath),
                ExistingMetadataPath = ExistingPath(item.PlannedMetadataPath),
                ExistingThumbnailPath = ExistingPath(item.PlannedThumbnailPath),
                ProposedBaseName = item.ResolvedBaseName
            }).ToList();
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
        ApplyResolvedBaseName(item, safeName);
        item.Resolution = ImportConflictResolution.ManualRename;
        item.Status = "Planned";
        item.UpdatedAtUtc = DateTime.UtcNow;
        _imports.UpdateItem(item);
    }

    public void ResolveAddIndex(string jobId, string itemId)
    {
        ImportItemRecord item = GetItem(jobId, itemId);
        EnsureConflict(item);

        string original = item.ResolvedBaseName ?? item.PlannedBaseName;
        string stem = Path.GetFileNameWithoutExtension(original);
        string directory = Path.GetDirectoryName(item.PlannedFullPath)
            ?? throw new InvalidOperationException("Brak katalogu docelowego.");
        string fullExtension = Path.GetExtension(item.PlannedFullPath);
        string candidate;
        int index = 1;

        do
        {
            candidate = $"{stem} ({index++})";
        }
        while (DestinationSetExists(item, candidate, directory, fullExtension));

        ApplyResolvedBaseName(item, candidate);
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

    private static void ApplyResolvedBaseName(ImportItemRecord item, string baseName)
    {
        string fullDirectory = Path.GetDirectoryName(item.PlannedFullPath)
            ?? throw new InvalidOperationException("Brak katalogu Full.");
        string metadataDirectory = Path.GetDirectoryName(item.PlannedMetadataPath)
            ?? throw new InvalidOperationException("Brak katalogu Metadata.");
        string thumbnailDirectory = Path.GetDirectoryName(item.PlannedThumbnailPath)
            ?? throw new InvalidOperationException("Brak katalogu Thumbnails.");

        item.ResolvedBaseName = baseName;
        item.PlannedFullPath = Path.Combine(fullDirectory, baseName + Path.GetExtension(item.PlannedFullPath));
        item.PlannedMetadataPath = Path.Combine(metadataDirectory, baseName + ".json");
        item.PlannedThumbnailPath = Path.Combine(thumbnailDirectory, baseName + Path.GetExtension(item.PlannedThumbnailPath));
    }

    private static bool DestinationSetExists(ImportItemRecord item, string baseName, string fullDirectory, string fullExtension)
    {
        string metadataDirectory = Path.GetDirectoryName(item.PlannedMetadataPath)!;
        string thumbnailDirectory = Path.GetDirectoryName(item.PlannedThumbnailPath)!;
        return File.Exists(Path.Combine(fullDirectory, baseName + fullExtension)) ||
               File.Exists(Path.Combine(metadataDirectory, baseName + ".json")) ||
               File.Exists(Path.Combine(thumbnailDirectory, baseName + Path.GetExtension(item.PlannedThumbnailPath)));
    }
}
