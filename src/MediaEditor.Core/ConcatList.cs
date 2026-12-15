namespace MediaEditor.Core;

/// <summary>Lines for ffmpeg's concat demuxer list file. Inside single quotes everything is literal
/// except the quote itself, which is written as '\''.</summary>
public static class ConcatList
{
    public static string Line(string absolutePath) => $"file '{absolutePath.Replace("'", @"'\''")}'";

    public static string Content(IEnumerable<string> absolutePaths) =>
        string.Join('\n', absolutePaths.Select(Line)) + "\n";
}
