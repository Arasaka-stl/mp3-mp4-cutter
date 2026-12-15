using System.Globalization;

namespace MediaEditor.Core;

/// <summary>Parses and formats times as [[hh:]mm:]ss[.fff]. A comma is accepted as decimal separator.</summary>
public static class TimeCode
{
    public static bool TryParse(string text, out TimeSpan value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Trim().Replace(',', '.').Split(':');
        if (parts.Length > 3) return false;

        if (!double.TryParse(parts[^1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds))
            return false;
        if (parts.Length > 1 && seconds >= 60) return false;

        double total = seconds;
        int multiplier = 60;
        for (int i = parts.Length - 2; i >= 0; i--)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out var n)) return false;
            if (i == parts.Length - 2 && parts.Length == 3 && n >= 60) return false;
            total += n * multiplier;
            multiplier *= 60;
        }
        value = TimeSpan.FromMilliseconds(Math.Round(total * 1000));
        return true;
    }

    public static string Format(TimeSpan value) =>
        value.ToString(@"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture);

    /// <summary>Seconds with three decimals for ffmpeg arguments.</summary>
    public static string ToFfmpeg(TimeSpan value) =>
        value.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);
}
