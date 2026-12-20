namespace LoRA_Gallery.Models;

/// <summary>
/// Represents one item processed as part of an import job.
/// Maps to the ImportItems SQLite table.
/// </summary>
public sealed class ImportItemRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string JobId { get; set; } = string.Empty;

    public string? SourcePath { get; set; }

    public string? PlannedBaseName { get; set; }

    public string? PlannedFullPath { get; set; }

    public string? PlannedMetadataPath { get; set; }

    public string? PlannedThumbnailPath { get; set; }

    public string Status { get; set; } = "Pending";

    public string? IssueType { get; set; }

    public string? IssueDetails { get; set; }

    public string? Resolution { get; set; }

    public string? ResolvedBaseName { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
