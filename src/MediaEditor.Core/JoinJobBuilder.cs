using System.Globalization;
using System.Text;

namespace MediaEditor.Core;

public static class JoinJobBuilder
{
    /// <summary>True when the files can be joined by stream copy (same codecs, size, frame rate and audio layout).</summary>
    public static bool AreCompatible(IReadOnlyList<MediaInfo> inputs)
    {
        if (inputs.Count == 0) return true;
        var f = inputs[0];
        return inputs.All(i =>
            i.Kind == f.Kind &&
            i.Rotation == f.Rotation && i.PixelFormat == f.PixelFormat && i.Profile == f.Profile &&
            i.VideoCodec == f.VideoCodec && i.Width == f.Width && i.Height == f.Height &&
            Math.Abs((i.FrameRate ?? 0) - (f.FrameRate ?? 0)) < 0.01 &&
            i.HasAudio == f.HasAudio && i.AudioCodec == f.AudioCodec &&
            i.SampleRate == f.SampleRate && i.Channels == f.Channels);
    }

    public static FfmpegJob Build(JoinRequest r)
    {
        var total = TimeSpan.FromTicks(r.Inputs.Sum(i => i.Duration.Ticks));
        bool anyAudio = r.Inputs.Any(i => i.HasAudio);
        var filter = anyAudio ? AudioEncoding.FilterFor(r.Audio, total) : null;

        if (AreCompatible(r.Inputs)) return BuildConcatCopy(r, total, filter);
        return r.Inputs[0].Kind == MediaKind.Mp4 ? BuildMp4Reencode(r, total, anyAudio, filter) : BuildMp3Reencode(r, total, filter);
    }

    private static FfmpegJob BuildConcatCopy(JoinRequest r, TimeSpan total, string? filter)
    {
        var list = FfmpegRunner.WorkPath(r.OutputPath, ".txt", "list");
        var first = r.Inputs[0];
        // The first file is a second input only to copy its tags (and MP3 cover art).
        var args = new List<string> { "-f", "concat", "-safe", "0", "-i", list, "-i", first.Path };
        args.AddRange(CutJobBuilder.StreamArgs(first with { Path = list }, precise: false, filter, metadataInput: 1));
        return new FfmpegJob([new FfmpegStep(args, total)], [list], r.OutputPath,
            new Dictionary<string, string> { [list] = ConcatList.Content(r.Inputs.Select(i => Path.GetFullPath(i.Path))) });
    }

    private static FfmpegJob BuildMp4Reencode(JoinRequest r, TimeSpan total, bool anyAudio, string? filter)
    {
        var first = r.Inputs[0];
        // Decoding applies rotation, so the canvas uses the first clip's displayed size.
        bool sideways = first.Rotation is 90 or 270;
        int w = Even((sideways ? first.Height : first.Width) ?? 1280), h = Even((sideways ? first.Width : first.Height) ?? 720);
        string fps = N(first.FrameRate ?? 30);
        var args = new List<string>();
        foreach (var i in r.Inputs) args.AddRange(["-i", i.Path]);

        var g = new StringBuilder();
        var concatInputs = new StringBuilder();
        for (int k = 0; k < r.Inputs.Count; k++)
        {
            var i = r.Inputs[k];
            g.Append($"[{k}:v:0]scale={w}:{h}:force_original_aspect_ratio=decrease,pad={w}:{h}:(ow-iw)/2:(oh-ih)/2:black,setsar=1,fps={fps},format=yuv420p[v{k}];");
            concatInputs.Append($"[v{k}]");
            if (anyAudio)
            {
                g.Append(i.HasAudio
                    ? $"[{k}:a:0]aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo[a{k}];"
                    : $"anullsrc=r=48000:cl=stereo,atrim=duration={N(i.Duration.TotalSeconds)},aformat=sample_fmts=fltp:channel_layouts=stereo[a{k}];");
                concatInputs.Append($"[a{k}]");
            }
        }
        g.Append(concatInputs).Append($"concat=n={r.Inputs.Count}:v=1:a={(anyAudio ? 1 : 0)}[v]");
        if (anyAudio) g.Append(filter is null ? "[a]" : $"[ac];[ac]{filter}[a]");

        args.AddRange(["-filter_complex", g.ToString(), "-map", "[v]"]);
        if (anyAudio) args.AddRange(["-map", "[a]"]);
        args.AddRange(["-map_metadata", "0"]);
        args.AddRange(CutJobBuilder.VideoReencodeArgs);
        if (anyAudio) args.AddRange(AudioEncoding.CodecArgs(MediaKind.Mp4, null, reencode: true));
        args.AddRange(["-movflags", "+faststart"]);
        return new FfmpegJob([new FfmpegStep(args, total)], [], r.OutputPath);
    }

    private static FfmpegJob BuildMp3Reencode(JoinRequest r, TimeSpan total, string? filter)
    {
        int rate = r.Inputs.Max(i => i.SampleRate ?? 44100);
        int? kbps = r.Inputs.Max(i => i.AudioBitrateKbps);
        var args = new List<string>();
        foreach (var i in r.Inputs) args.AddRange(["-i", i.Path]);
        var g = new StringBuilder();
        for (int k = 0; k < r.Inputs.Count; k++)
            g.Append($"[{k}:a:0]aresample={rate},aformat=sample_fmts=fltp:channel_layouts=stereo[a{k}];");
        for (int k = 0; k < r.Inputs.Count; k++) g.Append($"[a{k}]");
        g.Append($"concat=n={r.Inputs.Count}:v=0:a=1");
        g.Append(filter is null ? "[a]" : $"[ac];[ac]{filter}[a]");
        args.AddRange(["-filter_complex", g.ToString(), "-map", "[a]", "-map", "0:v?", "-c:v", "copy", "-map_metadata", "0", "-id3v2_version", "3"]);
        args.AddRange(AudioEncoding.CodecArgs(MediaKind.Mp3, kbps, reencode: true));
        return new FfmpegJob([new FfmpegStep(args, total)], [], r.OutputPath);
    }

    private static int Even(int v) => v % 2 == 0 ? v : v + 1;

    private static string N(double v) => Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);
}
