using MediaEditor.Core;

namespace MediaEditor.Core.Tests;

[Collection("media")]
public class JoinTests(TestMedia media)
{
    private async Task<(MediaInfo Out, FfmpegJob Job)> Run(string[] inputs, string ext, AudioOptions? audio = null, string? outDir = null)
    {
        outDir ??= media.NewOutDir();
        var infos = new List<MediaInfo>();
        foreach (var i in inputs) infos.Add(await media.Probe(i));
        var r = new JoinRequest(infos, Path.Combine(outDir, "birlesik" + ext), audio ?? new());
        Assert.Null(RequestValidator.Validate(r));
        var job = JoinJobBuilder.Build(r);
        await new FfmpegRunner(media.Paths).RunAsync(job, null, default);
        Assert.Equal([r.OutputPath], Directory.GetFiles(outDir));
        return (await media.Probe(r.OutputPath), job);
    }

    [Fact]
    public async Task Same_format_mp4s_are_compatible_and_copied()
    {
        Assert.True(JoinJobBuilder.AreCompatible([await media.Probe(media.Mp4_640x360), await media.Probe(media.InDir("v640.mp4"))]));
        var (o, job) = await Run([media.Mp4_640x360, media.InDir("v640.mp4")], ".mp4");
        Assert.Single(job.Steps);
        Assert.Contains("copy", job.Steps[0].Args);
        Assert.InRange(o.Duration.TotalSeconds, 19.8, 20.2);
    }

    [Fact]
    public async Task Different_resolutions_are_incompatible_and_reencoded_to_first()
    {
        Assert.False(JoinJobBuilder.AreCompatible([await media.Probe(media.Mp4_640x360), await media.Probe(media.Mp4_1280x720)]));
        var (o, _) = await Run([media.Mp4_640x360, media.Mp4_1280x720], ".mp4");
        Assert.InRange(o.Duration.TotalSeconds, 15.7, 16.3);
        Assert.Equal(640, o.Width);
        Assert.Equal(360, o.Height);
        Assert.True(o.HasAudio);
    }

    [Fact]
    public async Task Mp4_without_audio_joined_with_audio_gets_silence()
    {
        var (o, _) = await Run([media.Mp4_640x360, media.Mp4_NoAudio], ".mp4");
        Assert.True(o.HasAudio);
        Assert.InRange(o.Duration.TotalSeconds, 15.7, 16.3);
    }

    [Fact]
    public async Task Mp4s_without_any_audio_join_without_audio()
    {
        var (o, _) = await Run([media.Mp4_NoAudio, media.Mp4_640x360], ".mp4");
        Assert.True(o.HasAudio);
        var (o2, _) = await Run([media.Mp4_NoAudio, media.Mp4_NoAudio], ".mp4");
        Assert.False(o2.HasAudio);
        Assert.InRange(o2.Duration.TotalSeconds, 11.8, 12.2);
    }

    [Fact]
    public async Task Mismatched_mp3s_reencode_at_max_bitrate()
    {
        var (o, _) = await Run([media.Mp3_128k, media.Mp3_256k_48k], ".mp3");
        Assert.InRange(o.AudioBitrateKbps!.Value, 245, 265);
        Assert.InRange(o.Duration.TotalSeconds, 14.8, 15.2);
    }

    [Fact]
    public async Task Same_mp3s_with_fade_reencode_audio_with_filter()
    {
        var (o, job) = await Run([media.Mp3_128k, media.InDir("a128.mp3")], ".mp3", new(0, 1, 2));
        Assert.Contains(job.Steps[0].Args, a => a.Contains("afade=t=out"));
        Assert.InRange(o.Duration.TotalSeconds, 19.8, 20.2);
        Assert.InRange(o.AudioBitrateKbps!.Value, 185, 200);
    }

    [Fact]
    public async Task Join_in_turkish_apostrophe_folder()
    {
        var outDir = Directory.CreateDirectory(Path.Combine(media.Dir, "birleş'tir " + Guid.NewGuid().ToString("N")[..6])).FullName;
        var (o, _) = await Run([media.InDir("v640.mp4"), media.InDir("v1280.mp4")], ".mp4", outDir: outDir);
        Assert.InRange(o.Duration.TotalSeconds, 15.7, 16.3);
        var (o2, _) = await Run([media.InDir("v640.mp4"), media.InDir("v640.mp4")], ".mp4", outDir: Directory.CreateDirectory(outDir + "2").FullName);
        Assert.InRange(o2.Duration.TotalSeconds, 19.8, 20.2);
    }
}
