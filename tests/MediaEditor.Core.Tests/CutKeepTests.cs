using MediaEditor.Core;
using static MediaEditor.Core.Tests.Fakes;

namespace MediaEditor.Core.Tests;

[Collection("media")]
public class CutKeepTests(TestMedia media)
{
    private async Task<MediaInfo> Run(CutRequest r)
    {
        Assert.Null(RequestValidator.Validate(r));
        await new FfmpegRunner(media.Paths).RunAsync(CutJobBuilder.Build(r), null, default);
        return await media.Probe(r.OutputPath);
    }

    private string Out(string name) => Path.Combine(media.NewOutDir(), name);

    [Fact]
    public async Task Keep_fast_mp4_copies_and_lands_near_range()
    {
        var input = await media.Probe(media.Mp4_640x360);
        var r = new CutRequest(input, Out("k.mp4"), S(3), S(7), CutMode.Keep, false, new());
        Assert.Contains("copy", CutJobBuilder.Build(r).Steps[0].Args);
        var o = await Run(r);
        Assert.InRange(o.Duration.TotalSeconds, 3.9, 6.1);
        Assert.Equal("h264", o.VideoCodec);
        Assert.True(o.HasAudio);
    }

    [Fact]
    public async Task Keep_precise_mp4_is_exact()
    {
        var input = await media.Probe(media.Mp4_640x360);
        var o = await Run(new CutRequest(input, Out("p.mp4"), S(3.2), S(7.7), CutMode.Keep, true, new()));
        Assert.InRange(o.Duration.TotalSeconds, 4.4, 4.6);
    }

    [Fact]
    public async Task Keep_mp3_with_volume_and_fade()
    {
        var input = await media.Probe(media.Mp3_128k);
        var o = await Run(new CutRequest(input, Out("a.mp3"), S(2), S(6), CutMode.Keep, false, new(-3, 1, 1)));
        Assert.InRange(o.Duration.TotalSeconds, 3.9, 4.1);
        Assert.InRange(o.AudioBitrateKbps!.Value, 185, 200);
    }

    [Fact]
    public async Task Keep_mp3_without_options_is_copied()
    {
        var input = await media.Probe(media.Mp3_128k);
        var r = new CutRequest(input, Out("c.mp3"), S(2), S(6), CutMode.Keep, false, new());
        Assert.Contains("copy", CutJobBuilder.Build(r).Steps[0].Args);
        var o = await Run(r);
        Assert.InRange(o.AudioBitrateKbps!.Value, 120, 136);
    }

    [Fact]
    public async Task Keep_mp4_with_volume_copies_video_and_reencodes_audio()
    {
        var input = await media.Probe(media.Mp4_640x360);
        var args = CutJobBuilder.Build(new CutRequest(input, Out("v.mp4"), S(2), S(6), CutMode.Keep, false, new(5))).Steps[0].Args;
        Assert.Equal("copy", args[args.ToList().IndexOf("-c:v") + 1]);
        Assert.Equal("aac", args[args.ToList().IndexOf("-c:a") + 1]);
        Assert.Contains("volume=5dB", args);
    }

    [Fact]
    public async Task Keep_mp4_without_audio_ignores_audio_options()
    {
        var input = await media.Probe(media.Mp4_NoAudio);
        var o = await Run(new CutRequest(input, Out("n.mp4"), S(1), S(4), CutMode.Keep, true, new(3, 1, 1)));
        Assert.False(o.HasAudio);
        Assert.InRange(o.Duration.TotalSeconds, 2.9, 3.1);
    }

    [Fact]
    public async Task Keep_works_in_turkish_apostrophe_folder()
    {
        var input = await media.Probe(media.InDir("v640.mp4"));
        var output = Path.Combine(media.Dir, "Ali'nin ş kesit.mp4");
        var o = await Run(new CutRequest(input, output, S(2), S(6), CutMode.Keep, true, new(0, 1, 0)));
        Assert.InRange(o.Duration.TotalSeconds, 3.9, 4.1);
    }

    [Fact]
    public async Task Build_args_do_not_contain_output_path()
    {
        var input = await media.Probe(media.Mp4_640x360);
        var r = new CutRequest(input, Out("x.mp4"), S(1), S(2), CutMode.Keep, false, new());
        Assert.DoesNotContain(r.OutputPath, CutJobBuilder.Build(r).Steps[0].Args);
    }
}
