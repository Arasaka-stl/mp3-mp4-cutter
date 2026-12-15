using System.IO;
using MediaEditor.Core;

namespace MediaEditor.App;

public static class FfmpegLocator
{
    public const string MissingMessage = "FFmpeg bulunamadı. Uygulama klasöründeki ffmpeg klasörü eksik.";

    /// <summary>ffmpeg\ffmpeg.exe and ffmpeg\ffprobe.exe next to the app, or null when either is missing.</summary>
    public static FfmpegPaths? Locate()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "ffmpeg");
        var ffmpeg = Path.Combine(dir, "ffmpeg.exe");
        var ffprobe = Path.Combine(dir, "ffprobe.exe");
        return File.Exists(ffmpeg) && File.Exists(ffprobe) ? new FfmpegPaths(ffmpeg, ffprobe) : null;
    }
}
