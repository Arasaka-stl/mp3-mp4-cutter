namespace MediaEditor.Core;

public enum MediaKind { Mp3, Mp4 }

public enum CutMode { Keep, Delete }

public enum OperationKind { Cut, Join, Extract }

public sealed record MediaInfo(
    string Path,
    MediaKind Kind,
    TimeSpan Duration,
    bool HasVideo,
    bool HasAudio,
    string? VideoCodec,
    int? Width,
    int? Height,
    double? FrameRate,
    string? AudioCodec,
    int? SampleRate,
    int? Channels,
    int? AudioBitrateKbps,
    int Rotation = 0,
    string? PixelFormat = null,
    string? Profile = null);

public sealed record AudioOptions(double VolumeDb = 0, double FadeInSeconds = 0, double FadeOutSeconds = 0)
{
    public bool IsIdentity => VolumeDb == 0 && FadeInSeconds == 0 && FadeOutSeconds == 0;
}

public sealed record CutRequest(
    MediaInfo Input, string OutputPath, TimeSpan Start, TimeSpan End, CutMode Mode, bool Precise, AudioOptions Audio);

public sealed record JoinRequest(IReadOnlyList<MediaInfo> Inputs, string OutputPath, AudioOptions Audio);

public sealed record ExtractRequest(MediaInfo Input, string OutputPath, TimeSpan? Start, TimeSpan? End);
