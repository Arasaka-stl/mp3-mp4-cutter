using MediaEditor.Core;
using static MediaEditor.Core.Tests.Fakes;

namespace MediaEditor.Core.Tests;

[Collection("media")]
public class ExtractTests(TestMedia media)
{
    private async Task<MediaInfo> Run(TimeSpan? start, TimeSpan? end)
    {
        var outDir = media.NewOutDir();
        var r = new ExtractRequest(await media.Probe(media.Mp4_640x360), Path.Combine(outDir, "ses.mp3"), start, end);
        Assert.Null(RequestValidator.Validate(r));
        await new FfmpegRunner(media.Paths).RunAsync(ExtractJobBuilder.Build(r), null, default);
        Assert.Equal([r.OutputPath], Directory.GetFiles(outDir));
        return await media.Probe(r.OutputPath);
    }

    [Fact]
    public async Task Whole_file_to_mp3_192k()
    {
        var o = await Run(null, null);
        Assert.Equal(MediaKind.Mp3, o.Kind);
        Assert.False(o.HasVideo);
        Assert.InRange(o.AudioBitrateKbps!.Value, 185, 200);
        Assert.InRange(o.Duration.TotalSeconds, 9.9, 10.1);
    }

    [Fact]
    public async Task Range_is_respected() =>
        Assert.InRange((await Run(S(2), S(5))).Duration.TotalSeconds, 2.9, 3.1);

    [Fact]
    public async Task Title_metadata_is_copied()
    {
        var outDir = media.NewOutDir();
        var output = Path.Combine(outDir, "ses.mp3");
        await new FfmpegRunner(media.Paths).RunAsync(
            ExtractJobBuilder.Build(new ExtractRequest(await media.Probe(media.Mp4_640x360), output, null, null)), null, default);
        var psi = new System.Diagnostics.ProcessStartInfo(media.Paths.Ffprobe) { RedirectStandardOutput = true };
        foreach (var a in new[] { "-v", "error", "-show_entries", "format_tags=title", "-of", "default=nw=1:nk=1", output }) psi.ArgumentList.Add(a);
        using var p = System.Diagnostics.Process.Start(psi)!;
        Assert.Equal("Deneme", (await p.StandardOutput.ReadToEndAsync()).Trim());
    }
}
