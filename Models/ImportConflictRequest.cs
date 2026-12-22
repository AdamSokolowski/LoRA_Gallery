namespace LoRA_Gallery.Models;

public sealed class ImportConflictRequest
{
    public string ItemId { get; set; } = string.Empty;
    public string SourcePath { get; set; } = string.Empty;
    public string CurrentBaseName { get; set; } = string.Empty;
    public string? ExistingFullPath { get; set; }
    public string? ExistingMetadataPath { get; set; }
    public string? ExistingThumbnailPath { get; set; }
    public string? ProposedBaseName { get; set; }
}
