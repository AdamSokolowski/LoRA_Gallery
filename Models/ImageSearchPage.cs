namespace LoRA_Gallery.Models;

public sealed class ImageSearchPage
{
    public IReadOnlyList<ImageRecord> Items { get; init; } = Array.Empty<ImageRecord>();
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
