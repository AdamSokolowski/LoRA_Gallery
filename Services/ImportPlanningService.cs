using LoRA_Gallery.Models;
using LoRA_Gallery.Repositories;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LoRA_Gallery.Services;

/// <summary>Builds and persists an import plan. This service does not copy, move, or delete files.</summary>
public sealed class ImportPlanningService
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".tif", ".tiff", ".avif"
    };

    private readonly ImportRepository _imports;

    public ImportPlanningService(ImportRepository imports)
    {
        _imports = imports ?? throw new ArgumentNullException(nameof(imports));
    }

    public ImportPlanResult CreatePlan(ImportPlanOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptions(options);

        string galleryRoot = Path.GetFullPath(options.GalleryPath);
        string sourcePath = ResolvePrimarySourcePath(options);
        string destinationRoot = ResolveDestinationRoot(options, galleryRoot);
        string fullDirectory = Path.Combine(destinationRoot, "Full");
        string metadataDirectory = Path.Combine(destinationRoot, "Metadata");
        string thumbnailDirectory = Path.Combine(destinationRoot, "Thumbnails");

        List<string> sourceFiles = EnumerateSourceFiles(options, sourcePath);
        if (sourceFiles.Count == 0)
            throw new InvalidOperationException("Nie znaleziono obsługiwanych plików graficznych w wybranym źródle.");

        var job = new ImportJobRecord
        {
            SourceType = options.SourceType,
            ImportMode = options.ImportMode,
            TargetBehavior = options.TargetBehavior,
            Status = "Planned"
        };

        var items = new List<ImportItemRecord>();
        var reservedDestinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string sourceFile in sourceFiles)
        {
            string baseName = Path.GetFileNameWithoutExtension(sourceFile);
            string extension = Path.GetExtension(sourceFile);
            string fullPath = Path.Combine(fullDirectory, baseName + extension);
            string metadataPath = Path.Combine(metadataDirectory, baseName + ".json");
            string thumbnailExtension = ResolveThumbnailExtension(options, sourcePath, sourceFile);
            string thumbnailPath = Path.Combine(thumbnailDirectory, baseName + thumbnailExtension);

            string[] destinations = { fullPath, metadataPath, thumbnailPath };
            string? duplicatePath = destinations.FirstOrDefault(reservedDestinations.Contains);
            foreach (string destination in destinations) reservedDestinations.Add(destination);

            string? existingPath = destinations.FirstOrDefault(File.Exists);
            var item = new ImportItemRecord
            {
                SourcePath = Path.GetFullPath(sourceFile),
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
                item.IssueDetails = $"Inny plik w tym zadaniu wskazuje tę samą ścieżkę docelową: {duplicatePath}";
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

        if (string.Equals(options.SourceType, "Local", StringComparison.OrdinalIgnoreCase))
        {
            if (!string.Equals(options.ImportMode, "Files", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(options.ImportMode, "Directory", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Dla Local ImportMode musi mieć wartość Files albo Directory.");

            if (!string.Equals(options.TargetBehavior, "Move", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(options.TargetBehavior, "Link", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Dla Local TargetBehavior musi mieć wartość Move albo Link.");

            if (string.Equals(options.ImportMode, "Files", StringComparison.OrdinalIgnoreCase))
            {
                var files = options.SourceFiles?.Where(p => !string.IsNullOrWhiteSpace(p)).ToList() ?? new List<string>();
                if (files.Count == 0 && !string.IsNullOrWhiteSpace(options.SourcePath)) files.Add(options.SourcePath);
                if (files.Count == 0) throw new ArgumentException("Wybierz co najmniej jeden plik do importu.");
                foreach (string file in files)
                    if (!File.Exists(file)) throw new FileNotFoundException("Nie znaleziono wybranego pliku.", file);
            }
            else if (string.IsNullOrWhiteSpace(options.SourcePath) || !Directory.Exists(options.SourcePath))
            {
                throw new DirectoryNotFoundException("Dla importu katalogu SourcePath musi wskazywać istniejący katalog.");
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(options.SourcePath) || !Directory.Exists(options.SourcePath))
                throw new DirectoryNotFoundException("Dla Civitai SourcePath musi wskazywać istniejący katalog archiwum lub LoRA.");
            if (!string.Equals(options.ImportMode, "Archive", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Dla Civitai ImportMode musi mieć wartość Archive.");
        }

        if (!string.IsNullOrWhiteSpace(options.DestinationRelativeRoot))
        {
            string relative = options.DestinationRelativeRoot;
            if (Path.IsPathRooted(relative) || relative.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries).Any(p => p == ".."))
                throw new ArgumentException("DestinationRelativeRoot musi być bezpieczną ścieżką względną.");
        }
    }

    private static string ResolvePrimarySourcePath(ImportPlanOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.SourcePath)) return Path.GetFullPath(options.SourcePath);
        return Path.GetFullPath(options.SourceFiles.First());
    }

    private static string ResolveDestinationRoot(ImportPlanOptions options, string galleryRoot)
    {
        string relative = options.DestinationRelativeRoot ??
            (string.Equals(options.SourceType, "Local", StringComparison.OrdinalIgnoreCase)
                ? Path.Combine("Local", "IMAGES_DB")
                : Path.Combine("Civitai Archive", "IMAGES_DB"));
        string destination = Path.GetFullPath(Path.Combine(galleryRoot, relative));
        string prefix = galleryRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!destination.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Ścieżka docelowa musi znajdować się wewnątrz GalleryPath.");
        return destination;
    }

    private static List<string> EnumerateSourceFiles(ImportPlanOptions options, string sourcePath)
    {
        if (string.Equals(options.SourceType, "Local", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(options.ImportMode, "Files", StringComparison.OrdinalIgnoreCase))
        {
            IEnumerable<string> selected = options.SourceFiles?.Where(File.Exists) ?? Enumerable.Empty<string>();
            if (!selected.Any() && File.Exists(sourcePath)) selected = new[] { sourcePath };
            return selected.Where(IsSupportedImage).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        string scanRoot = sourcePath;
        if (string.Equals(options.SourceType, "Civitai", StringComparison.OrdinalIgnoreCase))
            scanRoot = ResolveCivitaiFullDirectory(sourcePath);

        SearchOption search = options.IncludeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        return Directory.EnumerateFiles(scanRoot, "*", search)
            .Where(IsSupportedImage).Select(Path.GetFullPath).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string ResolveCivitaiFullDirectory(string sourcePath)
    {
        string[] candidates =
        {
            Path.Combine(sourcePath, "IMAGES_DB", "Full"),
            Path.Combine(sourcePath, "Images", "Full"),
            Path.Combine(sourcePath, "Full")
        };
        string? match = candidates.FirstOrDefault(Directory.Exists);
        if (match is null)
            throw new DirectoryNotFoundException("Nie znaleziono katalogu Full. Wskaż katalog pojedynczej LoRA albo IMAGES_DB zawierający Full.");
        return match;
    }

    private static string ResolveThumbnailExtension(ImportPlanOptions options, string sourcePath, string sourceFile)
    {
        if (!string.Equals(options.SourceType, "Civitai", StringComparison.OrdinalIgnoreCase)) return ".jpg";
        string fullDirectory = ResolveCivitaiFullDirectory(sourcePath);
        string relative = Path.GetRelativePath(fullDirectory, sourceFile);
        string baseName = Path.GetFileNameWithoutExtension(relative);
        string thumbnailRoot = Path.Combine(Directory.GetParent(fullDirectory)?.FullName ?? fullDirectory, "Thumbnails");
        if (Directory.Exists(thumbnailRoot))
        {
            foreach (string ext in new[] { ".jpg", ".jpeg", ".png", ".webp" })
            {
                string candidate = Path.Combine(thumbnailRoot, Path.ChangeExtension(relative, ext));
                if (File.Exists(candidate)) return ext;
                candidate = Path.Combine(thumbnailRoot, baseName + ext);
                if (File.Exists(candidate)) return ext;
            }
        }
        return Path.GetExtension(sourceFile);
    }

    private static bool IsSupportedImage(string path) => ImageExtensions.Contains(Path.GetExtension(path));
}
