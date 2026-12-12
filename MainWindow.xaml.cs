using System;
using System.Windows;
namespace LoRA_Gallery;
public partial class MainWindow : Window
{
    public MainWindow() { InitializeComponent(); LibraryPathText.Text = $"Library: {App.CurrentSettings.GalleryPath}"; Loaded += MainWindow_Loaded; }
    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await GalleryWebView.EnsureCoreWebView2Async();
            GalleryWebView.NavigateToString("<!doctype html><html><head><meta charset='utf-8'><style>body{margin:0;padding:32px;background:#17191e;color:#eef0f4;font:15px Segoe UI,sans-serif}h1{font-size:24px}.panel{margin-top:24px;padding:20px;border:1px solid #383d48;border-radius:8px;background:#20232a}p{color:#aab0bc;line-height:1.6}</style></head><body><h1>Welcome to LoRA_Gallery</h1><p>Application configuration has been loaded successfully.</p><div class='panel'><strong>SQLite database ready</strong><p>The SQLite database has been created or upgraded. The next stage will add library indexing and import workflows.</p></div></body></html>");
        }
        catch (Exception ex) { MessageBox.Show("WebView2 initialization failed:\n\n" + ex.Message, "LoRA_Gallery", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}
