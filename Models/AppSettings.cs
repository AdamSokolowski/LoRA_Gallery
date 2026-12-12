using System.IO;

namespace LoRA_Gallery.Models;

public sealed class AppSettings
{
    public string GalleryPath { get; set; } = string.Empty;
    public string ComfyUiLoraPath { get; set; } = string.Empty;

    // Empty folder values mean that the LoRA is stored directly in ComfyUiLoraPath.
    public Dictionary<string, string> LoraSubfolders { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SDXL 1.0"] = "xl",
        ["Illustrious"] = "il",
        ["Anima"] = "anima",
        ["SD 1.5"] = string.Empty
    };

    public string DatabasePath => string.IsNullOrWhiteSpace(GalleryPath)
        ? string.Empty
        : Path.Combine(GalleryPath, "gallery.db");
}
