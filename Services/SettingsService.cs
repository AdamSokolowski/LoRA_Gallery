using System.IO;
using System.Text.Json;
using LoRA_Gallery.Models;
namespace LoRA_Gallery.Services;
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    public string SettingsPath => Path.Combine(AppContext.BaseDirectory, "settings.json");
    public AppSettings? TryLoad()
    {
        if (!File.Exists(SettingsPath)) return null;
        var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath), Options)
            ?? throw new InvalidDataException("settings.json is empty or invalid.");
        if (string.IsNullOrWhiteSpace(settings.GalleryPath) || string.IsNullOrWhiteSpace(settings.ComfyUiLoraPath))
            throw new InvalidDataException("settings.json is missing GalleryPath or ComfyUiLoraPath.");
        settings.GalleryPath = Path.GetFullPath(settings.GalleryPath);
        settings.ComfyUiLoraPath = Path.GetFullPath(settings.ComfyUiLoraPath);
        settings.LoraSubfolders ??= new AppSettings().LoraSubfolders;
        return settings;
    }
    public (bool IsValid, string Message) ValidateExistingSettings(AppSettings s)
    {
        if (!Directory.Exists(s.GalleryPath)) return (false, $"Gallery_Path is unavailable:\n{s.GalleryPath}\n\nSelect the correct existing library folder. A replacement library will not be created automatically.");
        if (!Directory.Exists(s.ComfyUiLoraPath)) return (false, $"ComfyUI_LoRA_Path is unavailable:\n{s.ComfyUiLoraPath}\n\nSelect the correct existing folder.");
        try { _ = Directory.EnumerateFileSystemEntries(s.GalleryPath).Take(1).ToArray(); _ = Directory.EnumerateFileSystemEntries(s.ComfyUiLoraPath).Take(1).ToArray(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return (false, ex.Message); }
        return (true, string.Empty);
    }
    public void Save(AppSettings settings)
    {
        var temp = SettingsPath + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
        File.Move(temp, SettingsPath, true);
    }
}
