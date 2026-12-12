using System.IO;
namespace LoRA_Gallery.Services;
public sealed class LibraryInitializer
{
    public void Initialize(string root)
    {
        string[] paths =
        {
            Path.Combine(root, "Local", "IMAGES_DB", "Full"),
            Path.Combine(root, "Local", "IMAGES_DB", "Metadata"),
            Path.Combine(root, "Local", "IMAGES_DB", "Thumbnails"),
            Path.Combine(root, "Civitai Archive", "IMAGES_DB", "Full"),
            Path.Combine(root, "Civitai Archive", "IMAGES_DB", "Metadata"),
            Path.Combine(root, "Civitai Archive", "IMAGES_DB", "Thumbnails"),
            Path.Combine(root, "Civitai Archive", "EXPORTED_DB")
        };
        foreach (var path in paths) Directory.CreateDirectory(path);
    }
}
