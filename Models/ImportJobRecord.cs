namespace LoRA_Gallery.Models;

/// <summary>
/// Represents one import operation.
/// Maps to the ImportJobs SQLite table.
/// </summary>
public sealed class ImportJobRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string SourceType { get; set; } = "Local";

    public string? ImportMode { get; set; }

    public string? TargetBehavior { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? FinishedAtUtc { get; set; }

    public string? Summary { get; set; }
}
