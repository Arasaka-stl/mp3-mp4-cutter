using MediaEditor.Core;
using static MediaEditor.Core.Tests.Fakes;

namespace MediaEditor.Core.Tests;

[Collection("media")]
public class CutDeleteTests(TestMedia media)
{
    [Fact]
    public void ConcatList_escapes_apostrophes() =>
        Assert.Equal(@"file 'C:\v\Ali'\''nin.mp4'", ConcatList.Line(@"C:\v\Ali'nin.mp4"));

    private async Task<(MediaInfo Info, FfmpegJob Job, string OutDir)> Run(string input, double start, double end, bool precise, AudioOptions? audio = null, string? outDir = null)
    {
        outDir ??= media.NewOutDir();
        var info = await media.Probe(input);
        var r = new CutRequest(info, Path.Combine(outDir, "sil" + Path.GetExtension(input)), S(start), S(end), CutMode.Delete, precise, audio ?? new());
        Assert.Null(RequestValidator.Validate(r));
        var job = CutJobBuilder.Build(r);
        await new FfmpegRunner(media.Paths).RunAsync(job, null, default);
        Assert.Equal([r.OutputPath], Directory.GetFiles(outDir));
        return (await media.Probe(r.OutputPath), job, outDir);
    }

    [Fact]
    public async Task Delete_middle_precise_mp4()
    {
        var (o, job, _) = await Run(media.Mp4_640x360, 3, 6, true);
        Assert.Equal(3, job.Steps.Count);
        Assert.InRange(o.Duration.TotalSeconds, 6.85, 7.15);
        Assert.True(o.HasAudio && o.HasVideo);
    }

    [Fact]
    public async Task Delete_middle_fast_mp4_keeps_at_least_requested()
    {
        var (o, _, _) = await Run(media.Mp4_640x360, 3, 6, false);
        Assert.InRange(o.Duration.TotalSeconds, 6.9, 10.0);
    }

    [Fact]
    public async Task Delete_from_start_is_single_segment()
    {
        var (o, job, _) = await Run(media.Mp4_640x360, 0, 4, true);
        Assert.Single(job.Steps);
        Assert.InRange(o.Duration.TotalSeconds, 5.85, 6.15);
    }

    [Fact]
    public async Task Delete_to_end_is_single_segment()
    {
        var (o, job, _) = await Run(media.Mp4_640x360, 7, 10, true);
        Assert.Single(job.Steps);
        Assert.InRange(o.Duration.TotalSeconds, 6.85, 7.15);
    }

    [Fact]
    public async Task Delete_mp3_with_fade_out_applies_to_final_length()
    {
        var (o, job, _) = await Run(media.Mp3_128k, 2, 5, false, new(0, 0, 1));
        Assert.DoesNotContain(job.Steps[0].Args, a => a.StartsWith("afade"));
        Assert.DoesNotContain(job.Steps[1].Args, a => a.StartsWith("afade"));
        Assert.Contains(job.Steps[2].Args, a => a.StartsWith("afade=t=out:st=6") && a.EndsWith(":d=1"));
        Assert.InRange(o.Duration.TotalSeconds, 6.9, 7.1);
    }

    [Fact]
    public async Task Delete_in_turkish_apostrophe_folder()
    {
        var outDir = Directory.CreateDirectory(Path.Combine(media.Dir, "sil'me " + Guid.NewGuid().ToString("N")[..6])).FullName;
        var (o, _, _) = await Run(media.InDir("v640.mp4"), 3, 6, true, outDir: outDir);
        Assert.InRange(o.Duration.TotalSeconds, 6.85, 7.15);
    }
}
