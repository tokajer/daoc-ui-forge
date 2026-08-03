using DaocUiWerkstatt.Core.Settings;
using Xunit;

namespace DaocUiWerkstatt.Tests;

/// <summary>
/// What the editor remembers between runs (DAoCEd's <c>Settings</c>). The
/// point of these is the failure cases: a settings file is a convenience, and
/// nothing about it may keep the program from starting.
/// </summary>
public class AppSettingsTests : IDisposable
{
    private readonly string _dir = Path.Combine(
        Path.GetTempPath(), "daoc-ui-forge-tests-" + Guid.NewGuid().ToString("N"));

    private string File_ => Path.Combine(_dir, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Defaults_are_what_the_preview_starts_with()
    {
        var s = new AppSettings();

        Assert.True(s.ReopenLastPackage);
        Assert.True(s.ShowGrid);
        Assert.True(s.ShowSampleData);
        Assert.True(s.MarkMissing);
        Assert.False(s.ShowZones);
        Assert.False(s.ShowBackdrop);
        Assert.Equal(100, s.Zoom);
        Assert.True(s.WarnBeforeDeleting);
        Assert.Null(s.StageColor);       // null keeps the gradient of the original
        Assert.Equal(270, s.ListPaneWidth);
        Assert.Equal(280, s.InspectorPaneWidth);
    }

    [Fact]
    public void A_round_trip_keeps_every_value()
    {
        var s = new AppSettings
        {
            PackageFolder = "/games/daoc/ui/custom",
            ReopenLastPackage = false,
            LastPackage = "/games/daoc/ui/custom",
            StageColor = "#112233",
            BackdropImage = "/pictures/camelot.png",
            SelectionColor = "#00ff00",
            Zoom = 200,
            ShowGrid = false,
            ShowBackdrop = true,
            ShowSampleData = false,
            MarkMissing = false,
            ShowZones = true,
            ListPaneWidth = 340,
            InspectorPaneWidth = 420,
            TagLine = "Edited with DAoC UI Forge",
            WarnBeforeDeleting = false,
        };

        Assert.True(s.Save(File_));
        var back = AppSettings.Load(File_);

        Assert.Equal(s.PackageFolder, back.PackageFolder);
        Assert.Equal(s.ReopenLastPackage, back.ReopenLastPackage);
        Assert.Equal(s.LastPackage, back.LastPackage);
        Assert.Equal(s.StageColor, back.StageColor);
        Assert.Equal(s.BackdropImage, back.BackdropImage);
        Assert.Equal(s.SelectionColor, back.SelectionColor);
        Assert.Equal(s.Zoom, back.Zoom);
        Assert.Equal(s.ShowGrid, back.ShowGrid);
        Assert.Equal(s.ShowBackdrop, back.ShowBackdrop);
        Assert.Equal(s.ShowSampleData, back.ShowSampleData);
        Assert.Equal(s.MarkMissing, back.MarkMissing);
        Assert.Equal(s.ShowZones, back.ShowZones);
        Assert.Equal(s.ListPaneWidth, back.ListPaneWidth);
        Assert.Equal(s.InspectorPaneWidth, back.InspectorPaneWidth);
        Assert.Equal(s.TagLine, back.TagLine);
        Assert.Equal(s.WarnBeforeDeleting, back.WarnBeforeDeleting);
    }

    [Fact]
    public void Saving_creates_the_folder_it_needs()
    {
        Assert.False(Directory.Exists(_dir));
        Assert.True(new AppSettings().Save(File_));
        Assert.True(System.IO.File.Exists(File_));
    }

    [Fact]
    public void A_missing_file_gives_the_defaults()
    {
        Assert.True(AppSettings.Load(File_).ShowGrid);
    }

    /// <summary>
    /// Refusing to start over a damaged settings file would be out of all
    /// proportion — and the file stays where it is, so it can be looked at.
    /// </summary>
    [Fact]
    public void A_damaged_file_gives_the_defaults_and_is_left_alone()
    {
        Directory.CreateDirectory(_dir);
        System.IO.File.WriteAllText(File_, "{ this is not json");

        Assert.Equal(100, AppSettings.Load(File_).Zoom);
        Assert.Equal("{ this is not json", System.IO.File.ReadAllText(File_));
    }

    /// <summary>A file written by a later version must not stop an earlier one.</summary>
    [Fact]
    public void Keys_it_does_not_know_are_ignored()
    {
        Directory.CreateDirectory(_dir);
        System.IO.File.WriteAllText(File_, """{ "Zoom": 150, "SomethingFromLater": 3 }""");

        Assert.Equal(150, AppSettings.Load(File_).Zoom);
    }

    [Fact]
    public void Copy_lets_a_dialog_be_cancelled()
    {
        var s = new AppSettings { Zoom = 100 };
        var edited = s.Copy();
        edited.Zoom = 250;

        Assert.Equal(100, s.Zoom);
        Assert.Equal(250, edited.Zoom);
    }

    [Fact]
    public void The_settings_file_lives_under_the_users_application_data()
    {
        string path = AppSettings.DefaultPath;

        Assert.EndsWith(Path.Combine("daoc-ui-forge", "settings.json"), path);
        Assert.StartsWith(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData,
                Environment.SpecialFolderOption.DoNotVerify),
            path);
    }
}
