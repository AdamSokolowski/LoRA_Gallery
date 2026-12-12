using System.Windows;
using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using LoRA_Gallery.Views;
namespace LoRA_Gallery;
public partial class App : Application
{
    public static AppSettings CurrentSettings { get; private set; } = new();
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var service = new SettingsService();
            var settings = service.TryLoad();
            if (settings is null)
            {
                var setup = new SetupWindow();
                if (setup.ShowDialog() != true) { Shutdown(); return; }
                settings = setup.CreatedSettings!;
            }
            else
            {
                var check = service.ValidateExistingSettings(settings);
                if (!check.IsValid)
                {
                    MessageBox.Show(check.Message, "Configuration problem", MessageBoxButton.OK, MessageBoxImage.Warning);
                    var setup = new SetupWindow(settings);
                    if (setup.ShowDialog() != true) { Shutdown(); return; }
                    settings = setup.CreatedSettings!;
                }
            }
            CurrentSettings = settings;
            new DatabaseService().Initialize(settings.DatabasePath);
            MainWindow = new MainWindow();
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "LoRA_Gallery startup error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}
