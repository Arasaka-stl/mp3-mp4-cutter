using MediaEditor.Core;
using static MediaEditor.Core.Tests.Fakes;

namespace MediaEditor.Core.Tests;

[Collection("media")]
public class ReviewFixTests(TestMedia media)
{
    private Task Run(FfmpegJob job) => new FfmpegRunner(media.Paths).RunAsync(job, null, default);

    [Theory]
    [InlineData("x.tmp.mp3", CutMode.Keep)]
    [InlineData("x.partB.tmp.mp3", CutMode.Delete)]
    public async Task Input_named_like_a_work_file_is_never_touched(string inputName, CutMode mode)
    {
        var outDir = media.NewOutDir();
        var input = Path.Combine(outDir, inputName);
        File.Copy(media.Mp3_128k, input);
        var r = new CutRequest(await media.Probe(input), Path.Combine(outDir, "x.mp3"), S(2), S(5), mode, false, new());
        Assert.Null(RequestValidator.Validate(r));
        await Run(CutJobBuilder.Build(r));
        Assert.True(File.Exists(input));
        Assert.Equal((await media.Probe(media.Mp3_128k)).Duration, (await media.Probe(input)).Duration);
        Assert.True(File.Exists(r.OutputPath));
        Assert.Equal(2, Directory.GetFiles(outDir).Length);
    }

    [Fact]
    public async Task Delete_mode_keeps_mp3_tags_and_cover()
    {
        var output = Path.Combine(media.NewOutDir(), "sil.mp3");
        await Run(CutJobBuilder.Build(new CutRequest(await media.Probe(media.Mp3_Tagged), output, S(2), S(5), CutMode.Delete, false, new())));
        Assert.Equal("Şarkı", media.Tag(output, "title"));
        Assert.True(media.HasCover(output));
    }

    [Fact]
    public async Task Join_copy_keeps_tags_of_first_file()
    {
        var output = Path.Combine(media.NewOutDir(), "b.mp3");
        var t = await media.Probe(media.Mp3_Tagged);
        await Run(JoinJobBuilder.Build(new JoinRequest([t, t], output, new())));
        Assert.Equal("Şarkı", media.Tag(output, "title"));
        Assert.True(media.HasCover(output));
    }

    [Fact]
    public async Task Join_reencode_mp3_keeps_tags_and_cover_of_first_file()
    {
        var output = Path.Combine(media.NewOutDir(), "b.mp3");
        await Run(JoinJobBuilder.Build(new JoinRequest(
            [await media.Probe(media.Mp3_Tagged), await media.Probe(media.Mp3_256k_48k)], output, new())));
        Assert.Equal("Sanatçı", media.Tag(output, "artist"));
        Assert.True(media.HasCover(output));
    }

    [Fact]
    public async Task Join_copy_mp4_keeps_title()
    {
        var output = Path.Combine(media.NewOutDir(), "b.mp4");
        var v = await media.Probe(media.Mp4_640x360);
        await Run(JoinJobBuilder.Build(new JoinRequest([v, v], output, new())));
        Assert.Equal("Deneme", media.Tag(output, "title"));
    }

    [Fact]
    public async Task Probe_reads_rotation() => Assert.Equal(90, (await media.Probe(media.Mp4_Rotated)).Rotation);

    [Fact]
    public async Task Rotated_and_unrotated_clips_are_incompatible() =>
        Assert.False(JoinJobBuilder.AreCompatible([await media.Probe(media.Mp4_640x360), await media.Probe(media.Mp4_Rotated)]));

    [Fact]
    public void Different_pixel_format_or_profile_is_incompatible()
    {
        var a = Mp4();
        Assert.False(JoinJobBuilder.AreCompatible([a with { PixelFormat = "yuv420p" }, a with { PixelFormat = "yuv444p" }]));
        Assert.False(JoinJobBuilder.AreCompatible([a with { Profile = "High" }, a with { Profile = "Main" }]));
    }

    [Fact]
    public async Task Reencode_join_uses_display_size_of_rotated_first_clip()
    {
        var output = Path.Combine(media.NewOutDir(), "b.mp4");
        await Run(JoinJobBuilder.Build(new JoinRequest(
            [await media.Probe(media.Mp4_Rotated), await media.Probe(media.Mp4_640x360)], output, new())));
        var o = await media.Probe(output);
        Assert.Equal(360, o.Width);
        Assert.Equal(640, o.Height);
    }
}

public class NumberTextTests
{
    [Theory]
    [InlineData("1,5", 1.5)]
    [InlineData("1.5", 1.5)]
    [InlineData("-6", -6)]
    [InlineData(" 2 ", 2)]
    [InlineData("", 0)]
    public void TryParse_accepts_comma_and_dot(string text, double expected)
    {
        Assert.True(NumberText.TryParse(text, out var v));
        Assert.Equal(expected, v, 6);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.000,5")]
    [InlineData("NaN")]
    [InlineData("∞")]
    [InlineData("1e400")]
    public void TryParse_rejects_bad_input(string text) => Assert.False(NumberText.TryParse(text, out _));
}
