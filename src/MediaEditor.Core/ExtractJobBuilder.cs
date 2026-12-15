namespace MediaEditor.Core;

public static class ExtractJobBuilder
{
    public const string Bitrate = "192k";

    public static FfmpegJob Build(ExtractRequest r)
    {
        var start = r.Start ?? TimeSpan.Zero;
        var end = r.End ?? r.Input.Duration;
        var args = new List<string>();
        if (start > TimeSpan.Zero) args.AddRange(["-ss", TimeCode.ToFfmpeg(start)]);
        args.AddRange(["-i", r.Input.Path]);
        if (r.End is not null) args.AddRange(["-t", TimeCode.ToFfmpeg(end - start)]);
        args.AddRange(["-vn", "-map", "0:a:0", "-map_metadata", "0", "-id3v2_version", "3", "-c:a", "libmp3lame", "-b:a", Bitrate]);
        return new FfmpegJob([new FfmpegStep(args, end - start)], [], r.OutputPath);
    }
}
