namespace LoRA_Gallery.Models;

public sealed class LoraModelRecord
{
    public long Id { get; set; }
    public long CivitaiModelId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Creator { get; set; }
    public string? ModelJsonPath { get; set; }
    public DateTime? CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}
