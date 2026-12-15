using System.Diagnostics;
using MediaEditor.Core;

namespace MediaEditor.Core.Tests;

/// <summary>Generates small sample files once per test run with real ffmpeg.</summary>
public sealed class TestMedia : IDisposable
{
    public FfmpegPaths Paths { get; }
    public string Root { get; }
    public string Dir { get; }
    public string Mp4_640x360 { get; }
    public string Mp4_1280x720 { get; }
    public string Mp4_NoAudio { get; }
    public string Mp3_128k { get; }
    public string Mp3_256k_48k { get; }
    public string Corrupt_Mp4 { get; }
    public string Mp3_Tagged { get; }
    public string Mp4_Rotated { get; }

    public TestMedia()
    {
        var dir = Environment.GetEnvironmentVariable("FFMPEG_DIR");
        string exe = OperatingSystem.IsWindows() ? ".exe" : "";
        Paths = dir is null
            ? new FfmpegPaths("ffmpeg" + exe, "ffprobe" + exe)
            : new FfmpegPaths(System.IO.Path.Combine(dir, "ffmpeg" + exe), System.IO.Path.Combine(dir, "ffprobe" + exe));

        Root = Directory.CreateTempSubdirectory("mediaeditor-tests-").FullName;
        Dir = Directory.CreateDirectory(System.IO.Path.Combine(Root, "Türkçe 'klasör'")).FullName;

        Mp4_640x360 = Make("v640.mp4",
            "-f lavfi -i testsrc=size=640x360:rate=25:duration=10 -f lavfi -i sine=frequency=440:duration=10 " +
            "-c:v libx264 -g 50 -keyint_min 50 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 128k -shortest -metadata title=Deneme");
        Mp4_1280x720 = Make("v1280.mp4",
            "-f lavfi -i testsrc=size=1280x720:rate=30:duration=6 -f lavfi -i sine=frequency=660:duration=6 " +
            "-c:v libx264 -g 60 -pix_fmt yuv420p -c:a aac -b:a 128k -shortest");
        Mp4_NoAudio = Make("noaudio.mp4",
            "-f lavfi -i testsrc=size=640x360:rate=25:duration=6 -c:v libx264 -g 50 -pix_fmt yuv420p");
        Mp3_128k = Make("a128.mp3",
            "-f lavfi -i sine=frequency=440:sample_rate=44100:duration=10 -c:a libmp3lame -b:a 128k");
        Mp3_256k_48k = Make("a256.mp3",
            "-f lavfi -i sine=frequency=880:sample_rate=48000:duration=5 -c:a libmp3lame -b:a 256k");

        Mp3_Tagged = Make("tagged.mp3",
            "-f lavfi -i sine=frequency=440:sample_rate=44100:duration=10 -f lavfi -i color=red:s=64x64 -map 0 -map 1 -frames:v 1 " +
            "-c:a libmp3lame -b:a 128k -c:v mjpeg -disposition:v attached_pic -id3v2_version 3 -metadata title=Şarkı -metadata artist=Sanatçı");
        Mp4_Rotated = Make("rotated.mp4", "-display_rotation:v:0 90 -i " + Mp4_640x360 + " -c copy");

        Corrupt_Mp4 = System.IO.Path.Combine(Root, "bozuk.mp4");
        var bytes = new byte[50_000];
        new Random(42).NextBytes(bytes);
        File.WriteAllBytes(Corrupt_Mp4, bytes);

        foreach (var f in new[] { Mp4_640x360, Mp4_1280x720, Mp3_128k })
            File.Copy(f, System.IO.Path.Combine(Dir, "Ali'nin ş" + System.IO.Path.GetFileName(f)));
    }

    public string InDir(string name) => System.IO.Path.Combine(Dir, "Ali'nin ş" + name);

    public Task<MediaInfo> Probe(string path) => new MediaProbe(Paths).ProbeAsync(path);

    /// <summary>A fresh empty folder for outputs.</summary>
    public string NewOutDir() => Directory.CreateDirectory(System.IO.Path.Combine(Root, "out-" + Guid.NewGuid().ToString("N")[..8])).FullName;

    private string Make(string name, string args)
    {
        var path = System.IO.Path.Combine(Root, name);
        var psi = new ProcessStartInfo(Paths.Ffmpeg) { RedirectStandardError = true, UseShellExecute = false };
        foreach (var a in ("-hide_banner -y -loglevel error " + args).Split(' ')) psi.ArgumentList.Add(a);
        psi.ArgumentList.Add(path);
        using var p = Process.Start(psi)!;
        var err = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException($"ffmpeg failed for {name}: {err}");
        return path;
    }

    /// <summary>A format-level tag (e.g. title) of a file, or "" when missing.</summary>
    public string Tag(string path, string tag) =>
        FfprobeText(path, "-show_entries", $"format_tags={tag}", "-of", "default=nw=1:nk=1");

    /// <summary>True when the file carries an attached picture (MP3 cover art).</summary>
    public bool HasCover(string path) =>
        FfprobeText(path, "-show_entries", "stream_disposition=attached_pic", "-of", "default=nw=1:nk=1").Contains('1');

    private string FfprobeText(string path, params string[] args)
    {
        var psi = new ProcessStartInfo(Paths.Ffprobe) { RedirectStandardOutput = true, UseShellExecute = false };
        psi.ArgumentList.Add("-v"); psi.ArgumentList.Add("error");
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.ArgumentList.Add(path);
        using var p = Process.Start(psi)!;
        var text = p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();
        return text;
    }

    public void Dispose()
    {
        try { Directory.Delete(Root, true); } catch { /* best effort */ }
    }
}

[CollectionDefinition("media")]
public sealed class MediaCollection : ICollectionFixture<TestMedia>;

/// <summary>Reports synchronously, unlike Progress&lt;T&gt;.</summary>
public sealed class SyncProgress<T>(Action<T> action) : IProgress<T>
{
    public void Report(T value) => action(value);
}
