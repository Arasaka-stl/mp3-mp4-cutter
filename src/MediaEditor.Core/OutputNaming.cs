namespace MediaEditor.Core;

public static class OutputNaming
{
    public static string DefaultOutputPath(string sourcePath, OperationKind op)
    {
        var dir = Path.GetDirectoryName(sourcePath) ?? "";
        var name = Path.GetFileNameWithoutExtension(sourcePath);
        var (suffix, ext) = op switch
        {
            OperationKind.Cut => ("_kesit", Path.GetExtension(sourcePath)),
            OperationKind.Join => ("_birlesik", Path.GetExtension(sourcePath)),
            OperationKind.Extract => ("_ses", ".mp3"),
            _ => throw new ArgumentOutOfRangeException(nameof(op)),
        };
        return Path.Combine(dir, name + suffix + ext);
    }

    public static bool IsSameFile(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
}
