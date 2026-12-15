namespace MediaEditor.Core;

/// <summary>Checks requests before any ffmpeg runs. Returns a Turkish message, or null when valid.</summary>
public static class RequestValidator
{
    public const string StartBeforeEnd = "Başlangıç, bitişten önce olmalı.";
    public const string EndPastDuration = "Bitiş, dosyanın süresini aşıyor.";
    public const string VolumeRange = "Ses seviyesi -20 ile +20 dB arasında olmalı.";
    public const string FadesTooLong = "Fade süreleri, çıkacak dosyadan uzun olamaz.";
    public const string SameAsSource = "Çıktı dosyası kaynak dosyayla aynı olamaz.";
    public const string JoinNeedsTwo = "Birleştirmek için en az iki dosya ekleyin.";
    public const string JoinMixedKinds = "MP3 ve MP4 dosyaları birlikte birleştirilemez.";
    public const string NoAudio = "Bu dosyada ses yok.";
    public const string ExtractNeedsMp4 = "Ses çıkarmak için bir MP4 dosyası seçin.";
    public const string DeleteEverything = "Dosyanın tamamı silinemez.";

    private static readonly TimeSpan Tolerance = TimeSpan.FromMilliseconds(50);

    public static string? Validate(CutRequest r)
    {
        if (OutputNaming.IsSameFile(r.Input.Path, r.OutputPath)) return SameAsSource;
        if (Range(r.Start, r.End, r.Input.Duration) is { } e) return e;

        var outputDuration = r.Mode == CutMode.Keep
            ? r.End - r.Start
            : r.Input.Duration - (Min(r.End, r.Input.Duration) - r.Start);
        if (r.Mode == CutMode.Delete && outputDuration < Tolerance) return DeleteEverything;

        return r.Input.HasAudio ? Audio(r.Audio, outputDuration) : null;
    }

    public static string? Validate(JoinRequest r)
    {
        if (r.Inputs.Count < 2) return JoinNeedsTwo;
        if (r.Inputs.Select(i => i.Kind).Distinct().Count() > 1) return JoinMixedKinds;
        if (r.Inputs.Any(i => OutputNaming.IsSameFile(i.Path, r.OutputPath))) return SameAsSource;
        if (!r.Inputs.Any(i => i.HasAudio)) return null;
        var total = TimeSpan.FromTicks(r.Inputs.Sum(i => i.Duration.Ticks));
        return Audio(r.Audio, total);
    }

    public static string? Validate(ExtractRequest r)
    {
        if (r.Input.Kind != MediaKind.Mp4) return ExtractNeedsMp4;
        if (!r.Input.HasAudio) return NoAudio;
        if (OutputNaming.IsSameFile(r.Input.Path, r.OutputPath)) return SameAsSource;
        return Range(r.Start ?? TimeSpan.Zero, r.End ?? r.Input.Duration, r.Input.Duration);
    }

    private static string? Range(TimeSpan start, TimeSpan end, TimeSpan duration)
    {
        if (start < TimeSpan.Zero || start >= end) return StartBeforeEnd;
        if (end > duration + Tolerance) return EndPastDuration;
        return null;
    }

    private static string? Audio(AudioOptions a, TimeSpan outputDuration)
    {
        if (a.VolumeDb < -20 || a.VolumeDb > 20) return VolumeRange;
        if (a.FadeInSeconds < 0 || a.FadeOutSeconds < 0) return FadesTooLong;
        if (TimeSpan.FromSeconds(a.FadeInSeconds + a.FadeOutSeconds) > outputDuration) return FadesTooLong;
        return null;
    }

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
}
