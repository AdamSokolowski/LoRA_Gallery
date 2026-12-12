using System.IO;
using System.Windows;
using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using Microsoft.Win32;
namespace LoRA_Gallery.Views;
public partial class SetupWindow : Window
{
    private readonly SettingsService _settingsService = new();
    public AppSettings? CreatedSettings { get; private set; }
    public SetupWindow(AppSettings? existing = null)
    {
        InitializeComponent();
        if (existing is not null) { GalleryPathTextBox.Text = existing.GalleryPath; LoraPathTextBox.Text = existing.ComfyUiLoraPath; Title = "LoRA_Gallery – Configuration"; }
    }
    private void BrowseGallery_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select Gallery_Path", Multiselect = false, FolderName = GalleryPathTextBox.Text };
        if (dialog.ShowDialog(this) == true) GalleryPathTextBox.Text = dialog.FolderName;
    }
    private void BrowseLora_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select ComfyUI_LoRA_Path", Multiselect = false, FolderName = LoraPathTextBox.Text };
        if (dialog.ShowDialog(this) == true) LoraPathTextBox.Text = dialog.FolderName;
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var gallery = Normalize(GalleryPathTextBox.Text); var lora = Normalize(LoraPathTextBox.Text);
            if (gallery.Length == 0 || lora.Length == 0) { StatusText.Text = "Please select both directories."; return; }
            if (SameOrNested(gallery, lora)) { StatusText.Text = "Gallery_Path and ComfyUI_LoRA_Path must be separate directories."; return; }
            bool repairing = File.Exists(_settingsService.SettingsPath);
            if (repairing && (!Directory.Exists(gallery) || !Directory.Exists(lora))) { StatusText.Text = "When repairing settings, select existing directories."; return; }
            Directory.CreateDirectory(gallery); Directory.CreateDirectory(lora);
            VerifyWrite(gallery); VerifyWrite(lora);
            new LibraryInitializer().Initialize(gallery);
            var settings = new AppSettings { GalleryPath = gallery, ComfyUiLoraPath = lora };
            if (repairing)
            {
                try
                {
                    var previous = _settingsService.TryLoad();
                    if (previous?.LoraSubfolders is { Count: > 0 })
                        settings.LoraSubfolders = new Dictionary<string, string>(previous.LoraSubfolders, StringComparer.OrdinalIgnoreCase);
                }
                catch (InvalidDataException)
                {
                    // Keep the defaults if the previous settings file cannot be read.
                }
            }
            _settingsService.Save(settings); CreatedSettings = settings; DialogResult = true;
        }
        catch (Exception ex) { StatusText.Text = $"Configuration could not be saved: {ex.Message}"; }
    }
    private static string Normalize(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : Path.GetFullPath(Environment.ExpandEnvironmentVariables(value.Trim()));
    private static void VerifyWrite(string folder) { var p = Path.Combine(folder, $".lora_gallery_test_{Guid.NewGuid():N}.tmp"); File.WriteAllText(p, "test"); File.Delete(p); }
    private static bool SameOrNested(string x, string y)
    {
        var a = Path.TrimEndingDirectorySeparator(Path.GetFullPath(x)); var b = Path.TrimEndingDirectorySeparator(Path.GetFullPath(y));
        return a.Equals(b, StringComparison.OrdinalIgnoreCase) || a.StartsWith(b + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || b.StartsWith(a + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
