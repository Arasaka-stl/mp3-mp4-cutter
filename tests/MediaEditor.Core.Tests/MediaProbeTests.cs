using MediaEditor.Core;

namespace MediaEditor.Core.Tests;

[Collection("media")]
public class MediaProbeTests(TestMedia media)
{
    [Fact]
    public async Task Probe_mp4()
    {
        var i = await media.Probe(media.Mp4_640x360);
        Assert.Equal(MediaKind.Mp4, i.Kind);
        Assert.InRange(i.Duration.TotalSeconds, 9.9, 10.1);
        Assert.True(i.HasVideo && i.HasAudio);
        Assert.Equal(640, i.Width);
        Assert.Equal(360, i.Height);
        Assert.Equal(25, i.FrameRate!.Value, 1);
        Assert.Equal("h264", i.VideoCodec);
        Assert.Equal("aac", i.AudioCodec);
    }

    [Fact]
    public async Task Probe_mp3_reads_bitrate()
    {
        var i = await media.Probe(media.Mp3_128k);
        Assert.Equal(MediaKind.Mp3, i.Kind);
        Assert.False(i.HasVideo);
        Assert.InRange(i.AudioBitrateKbps!.Value, 120, 136);
        Assert.Equal(44100, i.SampleRate);
    }

    [Fact]
    public async Task Probe_no_audio_mp4() => Assert.False((await media.Probe(media.Mp4_NoAudio)).HasAudio);

    [Fact]
    public async Task Probe_corrupt_throws()
    {
        var ex = await Assert.ThrowsAsync<MediaProbeException>(() => media.Probe(media.Corrupt_Mp4));
        Assert.Equal("Dosya okunamadı. Bozuk ya da desteklenmeyen bir dosya olabilir.", ex.Message);
    }

    [Fact]
    public async Task Probe_rejects_other_extensions()
    {
        var wav = Path.Combine(media.NewOutDir(), "x.wav");
        File.Copy(media.Mp3_128k, wav);
        var ex = await Assert.ThrowsAsync<MediaProbeException>(() => media.Probe(wav));
        Assert.Equal("Yalnızca MP3 ve MP4 dosyaları destekleniyor.", ex.Message);
    }

    [Fact]
    public async Task Probe_works_in_turkish_apostrophe_folder() =>
        Assert.True((await media.Probe(media.InDir("v640.mp4"))).HasVideo);
}
