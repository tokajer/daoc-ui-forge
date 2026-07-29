using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;

namespace DaocUiWerkstatt.App;

public partial class MainWindow : Window
{
    private Package? _package;

    public MainWindow()
    {
        InitializeComponent();

        OpenFolderButton.Click += OnOpenFolder;
        OpenZipButton.Click += OnOpenZip;
    }

    private async void OnOpenFolder(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "UI-Paket-Ordner wählen",
            AllowMultiple = false,
        });
        var folder = folders.FirstOrDefault();
        if (folder?.TryGetLocalPath() is not string path) return;

        LoadPackage(() => PackageLoader.LoadFromDirectory(path), path);
    }

    private async void OnOpenZip(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "UI-Paket (ZIP) wählen",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("ZIP-Archiv") { Patterns = new[] { "*.zip" } },
            },
        });
        var file = files.FirstOrDefault();
        if (file?.TryGetLocalPath() is not string path) return;

        LoadPackage(() => PackageLoader.LoadFromZip(path), path);
    }

    private void LoadPackage(Func<Package> loader, string source)
    {
        try
        {
            _package = loader();
            WindowList.ItemsSource = _package.Windows.Select(w => w.Id).ToList();
            StatusText.Text =
                $"{_package.Windows.Count} Fenster · {_package.Textures.Count} Texturen · " +
                $"{_package.Fonts.Count} Schriften — {System.IO.Path.GetFileName(source)}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Fehler beim Laden: " + ex.Message;
        }
    }
}
