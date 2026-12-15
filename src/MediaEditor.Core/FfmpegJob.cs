namespace MediaEditor.Core;

/// <summary>One ffmpeg invocation. When <see cref="WritesFinalOutput"/> is true the runner appends
/// the (temporary) output path; otherwise <see cref="Args"/> already names its own output.</summary>
public sealed record FfmpegStep(IReadOnlyList<string> Args, TimeSpan ExpectedDuration, bool WritesFinalOutput = true);

/// <summary>Files listed in <see cref="IntermediateFiles"/> are written by steps or from <see cref="FilesToWrite"/>
/// (path → UTF-8 text, written by the runner before the first step) and are always deleted when the job ends.</summary>
public sealed record FfmpegJob(
    IReadOnlyList<FfmpegStep> Steps,
    IReadOnlyList<string> IntermediateFiles,
    string OutputPath,
    IReadOnlyDictionary<string, string>? FilesToWrite = null);

public sealed record FfmpegPaths(string Ffmpeg, string Ffprobe);
