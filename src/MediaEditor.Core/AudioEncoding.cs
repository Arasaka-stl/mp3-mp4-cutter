using System.Globalization;

namespace MediaEditor.Core;

public static class AudioEncoding
{
    public const int MinMp3Kbps = 192;
    public const string Mp4AudioBitrate = "192k";

    /// <summary>ffmpeg -af filter for the options, or null when nothing changes.</summary>
    public static string? FilterFor(AudioOptions a, TimeSpan outputDuration)
    {
        var parts = new List<string>();
        if (a.VolumeDb != 0) parts.Add($"volume={N(a.VolumeDb)}dB");
        if (a.FadeInSeconds > 0) parts.Add($"afade=t=in:st=0:d={N(a.FadeInSeconds)}");
        if (a.FadeOutSeconds > 0)
        {
            var st = Math.Max(0, outputDuration.TotalSeconds - a.FadeOutSeconds);
            parts.Add($"afade=t=out:st={N(st)}:d={N(a.FadeOutSeconds)}");
        }
        return parts.Count == 0 ? null : string.Join(',', parts);
    }

    public static IReadOnlyList<string> CodecArgs(MediaKind kind, int? sourceKbps, bool reencode) =>
        !reencode ? ["-c:a", "copy"]
        : kind == MediaKind.Mp4 ? ["-c:a", "aac", "-b:a", Mp4AudioBitrate]
        : ["-c:a", "libmp3lame", "-b:a", $"{Mp3Bitrate(sourceKbps)}k"];

    public static int Mp3Bitrate(int? sourceKbps) => Math.Max(sourceKbps ?? 0, MinMp3Kbps);

    internal static string N(double v) => Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);
}
