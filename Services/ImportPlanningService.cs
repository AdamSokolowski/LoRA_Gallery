using LoRA_Gallery.Models;
using LoRA_Gallery.Repositories;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LoRA_Gallery.Services;

/// <summary>Builds and persists import plans without modifying source files.</summary>
public sealed class ImportPlanningService
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".tif", ".tiff", ".avif"
    };

    private sealed record SourceImage(string FilePath, string FullDirectory, string LoraRoot);
    private readonly ImportRepository _imports;

    public ImportPlanningService(ImportRepository imports)
        => _imports = imports ?? throw new ArgumentNullException(nameof(imports));

    public ImportPlanResult CreatePlan(ImportPlanOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptions(options);

        string galleryRoot = Path.GetFullPath(options.GalleryPath);
        string sourceRoot = Path.GetFullPath(options.SourcePath);
        List<SourceImage> sourceImages = EnumerateSourceImages(options, sourceRoot);

        if (sourceImages.Count == 0)
        {
            string message = IsCivitai(options)
                ? "Nie znaleziono obsługiwanych obrazów w archiwum Civitai. Wskaż katalog LoRA lub katalog archiwum zawierający podkatalogi Images/Full."
                : "Nie znaleziono obsługiwanych plików graficznych w wybranym katalogu Local. Skanowane są pliki graficzne bezpośrednio w katalogu oraz w jego podkatalogach. Nie jest wymagany układ Images/Full.";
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
            string extension = Path.GetExtension(source.FilePath);
            string destinationRoot;

            if (IsCivitai(options))
            {
                string relativeLoraPath = GetRelativeLoraPath(sourceRoot, source.LoraRoot);
                destinationRoot = Path.Combine(galleryRoot, "Civitai Archive", relativeLoraPath, "Images");
            }
            else
            {
                string relative = string.IsNullOrWhiteSpace(options.DestinationRelativeRoot)
                    ? Path.Combine("Local", "IMAGES_DB")
                    : options.DestinationRelativeRoot;
                destinationRoot = Path.GetFullPath(Path.Combine(galleryRoot, relative));
                EnsureInsideRoot(galleryRoot, destinationRoot);
            }

            string fullPath = Path.Combine(destinationRoot, "Full", baseName + extension);
            string metadataPath = Path.Combine(destinationRoot, "Metadata", baseName + ".json");
            string thumbnailExtension = FindThumbnailExtension(source.FullDirectory, source.FilePath);
            string thumbnailPath = Path.Combine(destinationRoot, "Thumbnails", baseName + thumbnailExtension);

            string[] destinations = { fullPath, metadataPath, thumbnailPath };
            string? duplicatePath = destinations
                .Select(Path.GetFullPath)
                .FirstOrDefault(reservedDestinations.Contains);

            foreach (string destination in destinations)
                reservedDestinations.Add(Path.GetFullPath(destination));

            string? existingPath = destinations.FirstOrDefault(File.Exists);
            var item = new ImportItemRecord
            {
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

    private static List<SourceImage> EnumerateSourceImages(ImportPlanOptions options, string sourceRoot)
    {
        if (!IsCivitai(options))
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
                files = Directory.EnumerateFiles(sourceRoot, "*",
                    options.IncludeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
            }

            return files.Where(IsSupportedImage)
                .Select(Path.GetFullPath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .Select(p => new SourceImage(p, string.Empty, string.Empty))
                .ToList();
        }

        var fullDirectories = new List<(string FullDirectory, string LoraRoot)>();

        // The user may select the Full folder itself, a single LoRA folder,
        // or the archive root containing many LoRA folders.
        if (Path.GetFileName(sourceRoot).Equals("Full", StringComparison.OrdinalIgnoreCase))
            AddFullDirectory(sourceRoot, sourceRoot, fullDirectories);

        foreach (string fullDirectory in Directory.EnumerateDirectories(sourceRoot, "Full", SearchOption.AllDirectories))
            AddFullDirectory(fullDirectory, sourceRoot, fullDirectories);

        var distinctDirectories = fullDirectories
            .GroupBy(x => x.FullDirectory, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        var results = new List<SourceImage>();
        foreach (var entry in distinctDirectories)
        {
            foreach (string file in Directory.EnumerateFiles(entry.FullDirectory, "*", SearchOption.AllDirectories)
                         .Where(IsSupportedImage)
                         .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                results.Add(new SourceImage(Path.GetFullPath(file), entry.FullDirectory, entry.LoraRoot));
            }
        }

        return results
            .GroupBy(x => x.FilePath, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(x => x.FilePath, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void AddFullDirectory(
        string fullDirectory,
        string selectedRoot,
        List<(string FullDirectory, string LoraRoot)> output)
    {
        string? parent = Directory.GetParent(fullDirectory)?.FullName;
        if (parent is null)
            return;

        string parentName = Path.GetFileName(parent);
        bool standardLayout =
            parentName.Equals("Images", StringComparison.OrdinalIgnoreCase) ||
            parentName.Equals("IMAGES_DB", StringComparison.OrdinalIgnoreCase);

        // Also support legacy layout where Full is directly inside the selected folder.
        bool legacyLayout = parent.Equals(selectedRoot, StringComparison.OrdinalIgnoreCase);
        if (!standardLayout && !legacyLayout)
            return;

        string loraRoot = standardLayout
            ? Directory.GetParent(parent)?.FullName ?? parent
            : parent;

        output.Add((Path.GetFullPath(fullDirectory), Path.GetFullPath(loraRoot)));
    }

    private static string GetRelativeLoraPath(string selectedRoot, string loraRoot)
    {
        string relative = Path.GetRelativePath(selectedRoot, loraRoot);

        // When the user selected the individual LoRA directory, keep its folder name.
        if (relative == "." || Path.IsPathRooted(relative) ||
            relative.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries).Any(p => p == ".."))
            relative = SanitizeFolderName(new DirectoryInfo(loraRoot).Name);

        return relative;
    }

    private static string SanitizeFolderName(string name)
    {
        string safe = string.Concat(name.Select(ch =>
            Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
        return string.IsNullOrWhiteSpace(safe) ? "LoRA" : safe;
    }

    private static string FindThumbnailExtension(string fullDirectory, string sourceFile)
    {
        if (string.IsNullOrWhiteSpace(fullDirectory))
            return ".jpg";

        string relative = Path.GetRelativePath(fullDirectory, sourceFile);
        string imagesDirectory = Directory.GetParent(fullDirectory)?.FullName ?? fullDirectory;
        string thumbnailRoot = Path.Combine(imagesDirectory, "Thumbnails");

        foreach (string extension in new[] { ".jpg", ".jpeg", ".png", ".webp", ".bmp" })
        {
            string candidate = Path.Combine(thumbnailRoot, Path.ChangeExtension(relative, extension));
            if (File.Exists(candidate))
                return extension;
        }

        // CreateThumbnail always writes JPEG data. Use a matching extension when
        // no archive thumbnail exists, rather than labeling JPEG bytes as PNG/WebP.
        return ".jpg";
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

    private static bool IsSupportedImage(string path) => ImageExtensions.Contains(Path.GetExtension(path));
}
