namespace LoRA_Gallery.Models;

/// <summary>Indexed image data. The accompanying metadata JSON remains the source of truth.</summary>
public sealed class ImageRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string SourceType { get; set; } = "Local";
    public string StorageMode { get; set; } = "Move";
    public string FullRelativePath { get; set; } = string.Empty;
    public string? MetadataRelativePath { get; set; }
    public string? ThumbnailRelativePath { get; set; }
    public string? OriginalPath { get; set; }
    public bool IsAvailable { get; set; } = true;
    public long? FileSizeBytes { get; set; }
    public DateTime? LastModifiedUtc { get; set; }
    public string? Sha256 { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public string? Prompt { get; set; }
    public string? NegativePrompt { get; set; }
    public string? Seed { get; set; }
    public string? Sampler { get; set; }
    public double? Steps { get; set; }
    public double? Cfg { get; set; }
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
    public long? SourceImageId { get; set; }
    public string? SourceUrl { get; set; }
}
