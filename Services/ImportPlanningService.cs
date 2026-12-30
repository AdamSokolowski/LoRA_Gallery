using LoRA_Gallery.Models;
using LoRA_Gallery.Repositories;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LoRA_Gallery.Services;

/// <summary>
/// Builds import plans. Local images and Civitai Archive image sets are planned
/// by separate code paths so their source requirements cannot leak into each other.
/// </summary>
public sealed class ImportPlanningService
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".tif", ".tiff", ".avif"
    };

    private sealed record SourceImage(
        string FilePath,
        string RelativePath,
        string LoraRoot,
        string? FullPath,
        string? MetadataPath);

    private readonly ImportRepository _imports;

    public ImportPlanningService(ImportRepository imports)
        => _imports = imports ?? throw new ArgumentNullException(nameof(imports));

    public ImportPlanResult CreatePlan(ImportPlanOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptions(options);

        string galleryRoot = Path.GetFullPath(options.GalleryPath);
        string sourceRoot = Path.GetFullPath(options.SourcePath);

        List<SourceImage> sourceImages = IsCivitai(options)
            ? EnumerateCivitaiArchiveImages(sourceRoot)
            : EnumerateLocalImages(options, sourceRoot);

        if (sourceImages.Count == 0)
        {
            string message = IsCivitai(options)
                ? "Nie znaleziono obsługiwanych plików w Images/Thumbnails. W archiwum Civitai katalog Thumbnails jest wymagany."
                : "Nie znaleziono obsługiwanych plików graficznych w wybranym źródle Local.";
            throw new InvalidOperationException(message);
        }

        var job = new ImportJobRecord
        {
            SourceType = options.SourceType,
            ImportMode = options.ImportMode,
            TargetBehavior = options.TargetBehavior,
            Status = "Planned"
        };

        var items = new List<ImportItemRecord>();
        var reservedDestinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (SourceImage source in sourceImages)
        {
            string baseName = Path.GetFileNameWithoutExtension(source.FilePath);
            string destinationRoot;
            string fullRelativePath;
            string metadataRelativePath;
            string thumbnailRelativePath;

            if (IsCivitai(options))
            {
                string relativeLoraPath = GetRelativeLoraPath(sourceRoot, source.LoraRoot);
                destinationRoot = Path.Combine(galleryRoot, "Civitai Archive", relativeLoraPath, "Images");

                // Keep subfolder structure so equal filenames in different source
                // subfolders do not collapse into the same destination filename.
                string relativeWithoutExtension = Path.ChangeExtension(source.RelativePath, null)
                    ?? source.RelativePath;
                string fullExtension = source.FullPath is null
                    ? Path.GetExtension(source.FilePath)
                    : Path.GetExtension(source.FullPath);

                fullRelativePath = Path.ChangeExtension(relativeWithoutExtension, fullExtension)
                    ?? relativeWithoutExtension + fullExtension;
                // Preserve the complete thumbnail filename before the metadata suffix:
                // image_001.jpeg -> image_001.jpeg.json.
                metadataRelativePath = source.RelativePath + ".json";
                thumbnailRelativePath = source.RelativePath;
            }
            else
            {
                string relative = string.IsNullOrWhiteSpace(options.DestinationRelativeRoot)
                    ? Path.Combine("Local", "IMAGES_DB")
                    : options.DestinationRelativeRoot;

                destinationRoot = Path.GetFullPath(Path.Combine(galleryRoot, relative));
                EnsureInsideRoot(galleryRoot, destinationRoot);

                // Preserve the established Local layout and naming behavior.
                fullRelativePath = baseName + Path.GetExtension(source.FilePath);
                metadataRelativePath = baseName + ".json";
                thumbnailRelativePath = baseName + ".jpg";
            }

            string fullPath = Path.Combine(destinationRoot, "Full", fullRelativePath);
            string metadataPath = Path.Combine(destinationRoot, "Metadata", metadataRelativePath);
            string thumbnailPath = Path.Combine(destinationRoot, "Thumbnails", thumbnailRelativePath);

            string[] destinations = { fullPath, metadataPath, thumbnailPath };
            string? duplicatePath = destinations
                .Select(Path.GetFullPath)
                .FirstOrDefault(reservedDestinations.Contains);

            foreach (string destination in destinations)
                reservedDestinations.Add(Path.GetFullPath(destination));

            string? existingPath = destinations.FirstOrDefault(File.Exists);

            var item = new ImportItemRecord
            {
                // For Civitai this is the primary Thumbnail file. Full is an
                // optional companion discovered from the same Images folder.
                // For Local this remains the selected source image.
                SourcePath = Path.GetFullPath(source.FilePath),
                PlannedBaseName = baseName,
                PlannedFullPath = fullPath,
                PlannedMetadataPath = metadataPath,
                PlannedThumbnailPath = thumbnailPath,
                Status = "Planned"
            };

            if (duplicatePath is not null)
            {
                item.Status = "Conflict";
                item.IssueType = "DuplicateInBatch";
                item.IssueDetails = $"Inny element zadania rezerwuje tę samą ścieżkę docelową: {duplicatePath}";
            }
            else if (existingPath is not null)
            {
                item.Status = "Conflict";
                item.IssueType = "DestinationExists";
                item.IssueDetails = $"Plik docelowy już istnieje: {existingPath}";
            }

            items.Add(item);
        }

        _imports.CreateJob(job, items);
        return new ImportPlanResult { Job = job, Items = items };
    }

    private static void ValidateOptions(ImportPlanOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.GalleryPath) || !Directory.Exists(options.GalleryPath))
            throw new DirectoryNotFoundException("GalleryPath musi wskazywać istniejący katalog galerii.");

        if (!string.Equals(options.SourceType, "Local", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(options.SourceType, "Civitai", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("SourceType musi mieć wartość Local albo Civitai.");

        if (IsCivitai(options))
        {
            if (string.IsNullOrWhiteSpace(options.SourcePath) || !Directory.Exists(options.SourcePath))
                throw new DirectoryNotFoundException("Wskaż istniejący katalog archiwum Civitai lub pojedynczej LoRA.");
            if (!string.Equals(options.ImportMode, "Archive", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Dla Civitai ImportMode musi mieć wartość Archive.");
            return;
        }

        if (!string.Equals(options.ImportMode, "Files", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(options.ImportMode, "Directory", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Dla Local ImportMode musi mieć wartość Files albo Directory.");

        if (!string.Equals(options.TargetBehavior, "Move", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(options.TargetBehavior, "Link", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Dla Local TargetBehavior musi mieć wartość Move albo Link.");

        if (string.Equals(options.ImportMode, "Files", StringComparison.OrdinalIgnoreCase))
        {
            var files = options.SourceFiles?.Where(p => !string.IsNullOrWhiteSpace(p)).ToList()
                ?? new List<string>();

            if (files.Count == 0 && !string.IsNullOrWhiteSpace(options.SourcePath))
                files.Add(options.SourcePath);

            if (files.Count == 0)
                throw new ArgumentException("Wybierz co najmniej jeden plik do importu.");

            foreach (string file in files)
                if (!File.Exists(file))
                    throw new FileNotFoundException("Nie znaleziono wybranego pliku.", file);
        }
        else if (string.IsNullOrWhiteSpace(options.SourcePath) || !Directory.Exists(options.SourcePath))
        {
            throw new DirectoryNotFoundException("Dla importu katalogu Local SourcePath musi wskazywać istniejący katalog.");
        }

        if (!string.IsNullOrWhiteSpace(options.DestinationRelativeRoot))
        {
            string relative = options.DestinationRelativeRoot;
            if (Path.IsPathRooted(relative) ||
                relative.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries).Any(p => p == ".."))
                throw new ArgumentException("DestinationRelativeRoot musi być bezpieczną ścieżką względną.");
        }
    }

    private static List<SourceImage> EnumerateLocalImages(ImportPlanOptions options, string sourceRoot)
    {
        IEnumerable<string> files;

        if (string.Equals(options.ImportMode, "Files", StringComparison.OrdinalIgnoreCase))
        {
            files = options.SourceFiles?.Where(File.Exists) ?? Enumerable.Empty<string>();
            if (!files.Any() && File.Exists(options.SourcePath))
                files = new[] { options.SourcePath };
        }
        else
        {
            files = Directory.EnumerateFiles(
                sourceRoot,
                "*",
                options.IncludeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
        }

        return files
            .Where(IsSupportedImage)
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .Select(p => new SourceImage(
                p,
                Path.GetFileName(p),
                string.Empty,
                null,
                null))
            .ToList();
    }

    private static List<SourceImage> EnumerateCivitaiArchiveImages(string selectedRoot)
    {
        var thumbnailDirectories = new List<(string ThumbnailDirectory, string ImagesDirectory, string LoraRoot)>();

        if (Path.GetFileName(selectedRoot).Equals("Thumbnails", StringComparison.OrdinalIgnoreCase))
            TryAddThumbnailDirectory(selectedRoot, thumbnailDirectories);

        foreach (string directory in Directory.EnumerateDirectories(
                     selectedRoot, "Thumbnails", SearchOption.AllDirectories))
        {
            TryAddThumbnailDirectory(directory, thumbnailDirectories);
        }

        var distinctDirectories = thumbnailDirectories
            .GroupBy(x => x.ThumbnailDirectory, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        var results = new List<SourceImage>();
        var missingMetadata = new List<string>();

        foreach (var entry in distinctDirectories)
        {
            foreach (string thumbnailFile in Directory.EnumerateFiles(
                         entry.ThumbnailDirectory, "*", SearchOption.AllDirectories)
                     .Where(IsSupportedImage)
                     .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                string relativePath = Path.GetRelativePath(entry.ThumbnailDirectory, thumbnailFile);
                string? metadataPath = FindMetadataCompanion(entry.ImagesDirectory, relativePath);

                if (metadataPath is null)
                {
                    missingMetadata.Add(thumbnailFile);
                    continue;
                }

                string? fullPath = FindFullCompanion(entry.ImagesDirectory, relativePath);

                results.Add(new SourceImage(
                    Path.GetFullPath(thumbnailFile),
                    relativePath,
                    entry.LoraRoot,
                    fullPath,
                    metadataPath));
            }
        }

        if (missingMetadata.Count > 0)
        {
            string details = string.Join(
                Environment.NewLine,
                missingMetadata.Take(20).Select(p => "• " + p));

            if (missingMetadata.Count > 20)
                details += Environment.NewLine + $"…oraz {missingMetadata.Count - 20} kolejnych plików.";

            throw new InvalidOperationException(
                "Import Civitai Archive wymaga pliku JSON w Images/Metadata dla każdego obrazu w Images/Thumbnails. " +
                "Nie znaleziono metadanych dla:" + Environment.NewLine + details);
        }

        return results
            .GroupBy(x => x.FilePath, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(x => x.FilePath, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void TryAddThumbnailDirectory(
        string thumbnailDirectory,
        List<(string ThumbnailDirectory, string ImagesDirectory, string LoraRoot)> output)
    {
        string? imagesDirectory = Directory.GetParent(thumbnailDirectory)?.FullName;
        if (imagesDirectory is null)
            return;

        string imagesName = Path.GetFileName(imagesDirectory);
        if (!imagesName.Equals("Images", StringComparison.OrdinalIgnoreCase) &&
            !imagesName.Equals("IMAGES_DB", StringComparison.OrdinalIgnoreCase))
            return;

        string loraRoot = Directory.GetParent(imagesDirectory)?.FullName ?? imagesDirectory;
        output.Add((
            Path.GetFullPath(thumbnailDirectory),
            Path.GetFullPath(imagesDirectory),
            Path.GetFullPath(loraRoot)));
    }

    private static string? FindMetadataCompanion(string imagesDirectory, string relativeThumbnailPath)
    {
        // Preferred Civitai convention: image_001.jpeg.json.
        string appended = Path.Combine(imagesDirectory, "Metadata", relativeThumbnailPath + ".json");
        if (File.Exists(appended))
            return appended;

        // Backward compatibility: image_001.json.
        string replaced = Path.Combine(
            imagesDirectory, "Metadata",
            Path.ChangeExtension(relativeThumbnailPath, ".json") ?? relativeThumbnailPath + ".json");
        if (File.Exists(replaced))
            return replaced;

        string flatAppended = Path.Combine(
            imagesDirectory, "Metadata", Path.GetFileName(relativeThumbnailPath) + ".json");
        if (File.Exists(flatAppended))
            return flatAppended;

        string flatReplaced = Path.Combine(
            imagesDirectory, "Metadata", Path.GetFileNameWithoutExtension(relativeThumbnailPath) + ".json");
        return File.Exists(flatReplaced) ? flatReplaced : null;
    }

    private static string? FindFullCompanion(string imagesDirectory, string relativeThumbnailPath)
    {
        string fullDirectory = Path.Combine(imagesDirectory, "Full");
        if (!Directory.Exists(fullDirectory))
            return null;

        string relativeWithoutExtension = Path.ChangeExtension(relativeThumbnailPath, null)
            ?? relativeThumbnailPath;

        foreach (string extension in ImageExtensions)
        {
            string candidate = Path.Combine(fullDirectory, relativeWithoutExtension + extension);
            if (File.Exists(candidate))
                return candidate;
        }

        // Compatibility with older archives where Full files are stored flat.
        string baseName = Path.GetFileNameWithoutExtension(relativeThumbnailPath);
        foreach (string extension in ImageExtensions)
        {
            string candidate = Path.Combine(fullDirectory, baseName + extension);
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    private static string GetRelativeLoraPath(string selectedRoot, string loraRoot)
    {
        string relative = Path.GetRelativePath(selectedRoot, loraRoot);

        if (relative == "." || Path.IsPathRooted(relative) ||
            relative.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries).Any(p => p == ".."))
        {
            relative = SanitizeFolderName(new DirectoryInfo(loraRoot).Name);
        }

        return relative;
    }

    private static string SanitizeFolderName(string name)
    {
        string safe = string.Concat(name.Select(ch =>
            Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));

        return string.IsNullOrWhiteSpace(safe) ? "LoRA" : safe;
    }

    private static void EnsureInsideRoot(string root, string destination)
    {
        string normalizedRoot = Path.GetFullPath(root).TrimEnd(
            Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string normalizedDestination = Path.GetFullPath(destination);

        if (!normalizedDestination.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Ścieżka docelowa musi znajdować się wewnątrz GalleryPath.");
    }

    private static bool IsCivitai(ImportPlanOptions options)
        => string.Equals(options.SourceType, "Civitai", StringComparison.OrdinalIgnoreCase);

    private static bool IsSupportedImage(string path)
        => ImageExtensions.Contains(Path.GetExtension(path));
}
