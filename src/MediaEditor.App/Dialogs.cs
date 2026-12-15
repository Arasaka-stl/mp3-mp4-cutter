using System.IO;
using System.Windows;
using MediaEditor.App.Views;
using MediaEditor.Core;
using Microsoft.Win32;

namespace MediaEditor.App;

/// <summary>Thin wrappers over the Windows dialogs, so view models stay readable.</summary>
public static class Dialogs
{
    public const string Title = "MP3/MP4 Düzenleyici";
    public const string MediaFilter = "MP3/MP4 dosyaları|*.mp3;*.mp4";
    public const string Mp4Filter = "MP4 dosyaları|*.mp4";

    public static string[] OpenFiles(string filter, bool multiple)
    {
        var d = new OpenFileDialog { Filter = filter, Multiselect = multiple };
        return d.ShowDialog(Application.Current.MainWindow) == true ? d.FileNames : [];
    }

    public static string? SaveFile(string defaultPath)
    {
        var ext = Path.GetExtension(defaultPath);
        var d = new SaveFileDialog
        {
            InitialDirectory = Path.GetDirectoryName(defaultPath),
            FileName = Path.GetFileName(defaultPath),
            DefaultExt = ext,
            AddExtension = true,
            OverwritePrompt = true,
            Filter = ext.Equals(".mp3", StringComparison.OrdinalIgnoreCase) ? "MP3 dosyası|*.mp3" : "MP4 dosyası|*.mp4",
        };
        return d.ShowDialog(Application.Current.MainWindow) == true ? d.FileName : null;
    }

    public static void Warn(string message) =>
        MessageBox.Show(Application.Current.MainWindow, message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public static bool Confirm(string message) =>
        MessageBox.Show(Application.Current.MainWindow, message, Title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public static void Error(string message, string? details) =>
        new ErrorDialog(message, details) { Owner = Application.Current.MainWindow }.ShowDialog();

    public static async Task<MediaInfo?> ProbeAsync(FfmpegPaths paths, string path)
    {
        try
        {
            return await new MediaProbe(paths).ProbeAsync(path);
        }
        catch (MediaProbeException e)
        {
            Warn(e.Message);
            return null;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Error(MediaProbe.UnreadableMessage, e.ToString());
            return null;
        }
    }
}
