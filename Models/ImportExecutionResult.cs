using System.Collections.Generic;

namespace LoRA_Gallery.Models;

public sealed class ImportExecutionResult
{
    public int ImportedCount { get; init; }
    public int FailedCount { get; init; }
    public int SkippedCount { get; init; }
    public string FinalStatus { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public IReadOnlyList<string> Errors { get; init; } = new List<string>();
}
