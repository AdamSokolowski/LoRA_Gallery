using System.Collections.Generic;

namespace LoRA_Gallery.Models;

public sealed class ImportPlanResult
{
    public ImportJobRecord Job { get; init; } = new();
    public IReadOnlyList<ImportItemRecord> Items { get; init; } = new List<ImportItemRecord>();
    public int PlannedCount => Items.Count;
    public int ConflictCount => CountConflicts();
    public int ReadyCount => PlannedCount - ConflictCount;

    private int CountConflicts()
    {
        int count = 0;
        foreach (var item in Items)
        {
            if (!string.IsNullOrWhiteSpace(item.IssueType)) count++;
        }
        return count;
    }
}
