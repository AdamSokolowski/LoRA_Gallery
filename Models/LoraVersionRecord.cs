namespace LoRA_Gallery.Models;

public sealed class LoraVersionRecord
{
    public long Id { get; set; }
    public long ModelId { get; set; }
    public long CivitaiVersionId { get; set; }
    public string? VersionName { get; set; }
    public string? BaseModel { get; set; }
    public string? BaseModelType { get; set; }
    public string? SafetensorsFileName { get; set; }
    public string? SafetensorsPath { get; set; }
    /// <summary>JSON-serialized trained words, as stored in SQLite.</summary>
    public string? TrainedWordsJson { get; set; }
}
