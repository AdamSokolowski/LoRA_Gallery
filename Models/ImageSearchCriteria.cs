namespace LoRA_Gallery.Models;

/// <summary>Composable filters for the gallery's indexed image search.</summary>
public sealed class ImageSearchCriteria
{
    public string? Text { get; set; }
    public string? SourceType { get; set; } // Local or Civitai
    public bool? IsAvailable { get; set; }
    public IReadOnlyCollection<long> LoraVersionIds { get; set; } = Array.Empty<long>(); // local LoraVersions.Id values
    public IReadOnlyCollection<long> TagIds { get; set; } = Array.Empty<long>();
    public bool MatchAllTags { get; set; } = false;
    public string OrderBy { get; set; } = "ImportedAtUtc";
    public bool Descending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 60;
}
