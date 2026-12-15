using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace MediaEditor.Core;

public sealed class MediaProbeException(string message) : Exception(message);

public sealed class MediaProbe(FfmpegPaths paths)
{
    public const string UnreadableMessage = "Dosya okunamadı. Bozuk ya da desteklenmeyen bir dosya olabilir.";
    public const string UnsupportedMessage = "Yalnızca MP3 ve MP4 dosyaları destekleniyor.";

    public static MediaKind? KindFromExtension(string path) =>
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".mp3" => MediaKind.Mp3,
            ".mp4" => MediaKind.Mp4,
            _ => null,
        };

    public async Task<MediaInfo> ProbeAsync(string path, CancellationToken ct = default)
    {
        var kind = KindFromExtension(path) ?? throw new MediaProbeException(UnsupportedMessage);

        var psi = new ProcessStartInfo(paths.Ffprobe)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var a in new[] { "-v", "error", "-print_format", "json", "-show_format", "-show_streams", path })
            psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new MediaProbeException(UnreadableMessage);
        var stdoutTask = p.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = p.StandardError.ReadToEndAsync(ct);
        await p.WaitForExitAsync(ct);
        var json = await stdoutTask;
        await stderrTask;
        if (p.ExitCode != 0) throw new MediaProbeException(UnreadableMessage);

        try
        {
            return Parse(path, kind, json);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or FormatException or InvalidOperationException)
        {
            throw new MediaProbeException(UnreadableMessage);
        }
    }

    private static MediaInfo Parse(string path, MediaKind kind, string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        JsonElement? video = null, audio = null;
        if (root.TryGetProperty("streams", out var streams))
        {
            foreach (var s in streams.EnumerateArray())
            {
                var type = s.GetProperty("codec_type").GetString();
                bool attachedPic = s.TryGetProperty("disposition", out var d)
                    && d.TryGetProperty("attached_pic", out var ap) && ap.GetInt32() == 1;
                if (type == "video" && !attachedPic && video is null) video = s;
                else if (type == "audio" && audio is null) audio = s;
            }
        }
        if (video is null && audio is null) throw new MediaProbeException(UnreadableMessage);

        var format = root.GetProperty("format");
        var durationText = Str(format, "duration") ?? Str(audio, "duration") ?? Str(video, "duration")
            ?? throw new FormatException();
        var duration = TimeSpan.FromSeconds(double.Parse(durationText, CultureInfo.InvariantCulture));

        int? bitrate = Int(audio, "bit_rate") ?? (video is null ? Int(format, "bit_rate") : null);

        return new MediaInfo(
            path, kind, duration,
            HasVideo: video is not null,
            HasAudio: audio is not null,
            VideoCodec: Str(video, "codec_name"),
            Width: Int(video, "width"),
            Height: Int(video, "height"),
            FrameRate: Rate(Str(video, "avg_frame_rate")) ?? Rate(Str(video, "r_frame_rate")),
            AudioCodec: Str(audio, "codec_name"),
            SampleRate: Int(audio, "sample_rate"),
            Channels: Int(audio, "channels"),
            AudioBitrateKbps: bitrate is null ? null : (int)Math.Round(bitrate.Value / 1000.0),
            Rotation: RotationOf(video),
            PixelFormat: Str(video, "pix_fmt"),
            Profile: Str(video, "profile"));
    }

    /// <summary>Display rotation in degrees, 0/90/180/270, from the display matrix or the legacy rotate tag.</summary>
    private static int RotationOf(JsonElement? video)
    {
        if (video is not { } v) return 0;
        double? r = null;
        if (v.TryGetProperty("side_data_list", out var sd))
            foreach (var item in sd.EnumerateArray())
                if (item.TryGetProperty("rotation", out var rot) && rot.TryGetDouble(out var d)) r = d;
        if (r is null && v.TryGetProperty("tags", out var tags) && Str(tags, "rotate") is { } t
            && double.TryParse(t, CultureInfo.InvariantCulture, out var td)) r = td;
        if (r is null) return 0;
        var n = (int)Math.Round(r.Value / 90.0) * 90;
        return ((n % 360) + 360) % 360;
    }

    private static string? Str(JsonElement? e, string name) =>
        e is { } el && el.TryGetProperty(name, out var v)
            ? v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetRawText()
            : null;

    private static int? Int(JsonElement? e, string name) =>
        Str(e, name) is { } s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? (int)n : null;

    private static double? Rate(string? text)
    {
        if (text is null) return null;
        var parts = text.Split('/');
        if (parts.Length != 2) return null;
        if (!double.TryParse(parts[0], CultureInfo.InvariantCulture, out var num) ||
            !double.TryParse(parts[1], CultureInfo.InvariantCulture, out var den) || den == 0 || num == 0) return null;
        return num / den;
    }
}
