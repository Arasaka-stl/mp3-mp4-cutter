using MediaEditor.Core;

namespace MediaEditor.Core.Tests;

public class OutputNamingTests
{
    private static readonly string Dir = Path.Combine(Path.GetTempPath(), "v");

    [Theory]
    [InlineData("tatil.mp4", OperationKind.Cut, "tatil_kesit.mp4")]
    [InlineData("şarkı.mp3", OperationKind.Join, "şarkı_birlesik.mp3")]
    [InlineData("Ali'nin video.mp4", OperationKind.Extract, "Ali'nin video_ses.mp3")]
    public void DefaultOutputPath_adds_suffix(string src, OperationKind op, string expected) =>
        Assert.Equal(Path.Combine(Dir, expected), OutputNaming.DefaultOutputPath(Path.Combine(Dir, src), op));

    [Fact]
    public void IsSameFile_ignores_case_and_relative_segments() =>
        Assert.True(OutputNaming.IsSameFile(Path.Combine(Dir, "Tatil.MP4"), Path.Combine(Dir, "x", "..", "tatil.mp4")));

    [Fact]
    public void IsSameFile_false_for_different_files() =>
        Assert.False(OutputNaming.IsSameFile(Path.Combine(Dir, "a.mp4"), Path.Combine(Dir, "b.mp4")));
}
