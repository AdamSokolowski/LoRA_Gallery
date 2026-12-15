namespace LoRA_Gallery.Models;
public sealed class CollectionRecord
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public int ImageCount { get; set; }
}
