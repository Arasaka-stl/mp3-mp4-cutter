namespace MediaEditor.Core;

public static class CutJobBuilder
{
    public static FfmpegJob Build(CutRequest r)
    {
        if (r.Mode == CutMode.Delete) return BuildDelete(r);
        var duration = r.End - r.Start;
        var filter = r.Input.HasAudio ? AudioEncoding.FilterFor(r.Audio, duration) : null;
        var args = SegmentArgs(r.Input, r.Start, duration, r.Precise, filter);
        return new FfmpegJob([new FfmpegStep(args, duration)], [], r.OutputPath);
    }

    private static readonly TimeSpan MinSegment = TimeSpan.FromMilliseconds(50);

    private static FfmpegJob BuildDelete(CutRequest r)
    {
        var total = r.Input.Duration;
        var end = r.End < total ? r.End : total;
        bool hasA = r.Start >= MinSegment;
        bool hasB = total - end >= MinSegment;

        // One remaining segment: the same as keeping it.
        if (!(hasA && hasB))
        {
            var (s, e) = hasA ? (TimeSpan.Zero, r.Start) : (end, total);
            return Build(r with { Start = s, End = e, Mode = CutMode.Keep });
        }

        var ext = Path.GetExtension(r.OutputPath);
        var partA = FfmpegRunner.WorkPath(r.OutputPath, ext, "partA");
        var partB = FfmpegRunner.WorkPath(r.OutputPath, ext, "partB");
        var list = FfmpegRunner.WorkPath(r.OutputPath, ".txt", "list");

        var durA = r.Start;
        var durB = total - end;
        var outputDuration = durA + durB;
        var filter = r.Input.HasAudio ? AudioEncoding.FilterFor(r.Audio, outputDuration) : null;

        var stepA = SegmentArgs(r.Input, TimeSpan.Zero, durA, r.Precise, null);
        stepA.Add(partA);
        // In fast mode, input seeking with stream copy starts at the keyframe before `end`, so slightly
        // more than requested is kept, never less.
        var stepB = SegmentArgs(r.Input, end, durB, r.Precise, null);
        stepB.Add(partB);

        var joined = r.Input with { Path = list };
        // The original is a second input only to copy its tags (and MP3 cover art) into the result.
        var stepC = new List<string> { "-f", "concat", "-safe", "0", "-i", list, "-i", r.Input.Path };
        stepC.AddRange(StreamArgs(joined, precise: false, filter, metadataInput: 1));

        return new FfmpegJob(
            [
                new FfmpegStep(stepA, durA, WritesFinalOutput: false),
                new FfmpegStep(stepB, durB, WritesFinalOutput: false),
                new FfmpegStep(stepC, outputDuration),
            ],
            [partA, partB, list],
            r.OutputPath,
            new Dictionary<string, string> { [list] = ConcatList.Content([partA, partB]) });
    }

    /// <summary>Arguments (without output path) that write [start, start+duration) of the input.</summary>
    internal static List<string> SegmentArgs(MediaInfo input, TimeSpan start, TimeSpan duration, bool precise, string? audioFilter)
    {
        var a = new List<string>();
        if (start > TimeSpan.Zero) a.AddRange(["-ss", TimeCode.ToFfmpeg(start)]);
        a.AddRange(["-i", input.Path, "-t", TimeCode.ToFfmpeg(duration)]);
        a.AddRange(StreamArgs(input, precise, audioFilter));
        return a;
    }

    /// <summary>Stream mapping, codecs and container flags shared by cut, delete and join steps.</summary>
    internal static List<string> StreamArgs(MediaInfo input, bool precise, string? audioFilter, int metadataInput = 0)
    {
        var a = new List<string>();
        if (input.Kind == MediaKind.Mp4)
        {
            a.AddRange(["-map", "0:v:0?", "-map", "0:a:0?", "-map_metadata", $"{metadataInput}"]);
            a.AddRange(precise ? VideoReencodeArgs : ["-c:v", "copy"]);
            if (input.HasAudio)
            {
                bool reencodeAudio = precise || audioFilter is not null;
                if (audioFilter is not null) a.AddRange(["-af", audioFilter]);
                a.AddRange(AudioEncoding.CodecArgs(MediaKind.Mp4, input.AudioBitrateKbps, reencodeAudio));
            }
            if (!precise) a.AddRange(["-avoid_negative_ts", "make_zero"]);
            a.AddRange(["-movflags", "+faststart"]);
        }
        else
        {
            // MP3: keep cover art (attached picture) and tags. Stream copy is already frame-accurate (~26 ms).
            a.AddRange(["-map", "0:a:0", "-map", $"{metadataInput}:v?", "-c:v", "copy", "-map_metadata", $"{metadataInput}", "-id3v2_version", "3"]);
            if (audioFilter is not null) a.AddRange(["-af", audioFilter]);
            a.AddRange(AudioEncoding.CodecArgs(MediaKind.Mp3, input.AudioBitrateKbps, audioFilter is not null));
        }
        return a;
    }

    internal static readonly string[] VideoReencodeArgs =
        ["-c:v", "libx264", "-crf", "18", "-preset", "medium", "-pix_fmt", "yuv420p"];
}
