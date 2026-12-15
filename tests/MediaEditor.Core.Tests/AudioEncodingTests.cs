using MediaEditor.Core;

namespace MediaEditor.Core.Tests;

public class AudioEncodingTests
{
    [Fact]
    public void Filter_identity_is_null() => Assert.Null(AudioEncoding.FilterFor(new(), TimeSpan.FromSeconds(10)));

    [Fact]
    public void Filter_combines_volume_and_fades() => Assert.Equal(
        "volume=3dB,afade=t=in:st=0:d=1.5,afade=t=out:st=8:d=2",
        AudioEncoding.FilterFor(new(3, 1.5, 2), TimeSpan.FromSeconds(10)));

    [Fact]
    public void Filter_negative_volume_only() =>
        Assert.Equal("volume=-6.5dB", AudioEncoding.FilterFor(new(-6.5), TimeSpan.FromSeconds(10)));

    [Theory]
    [InlineData(128, 192)]
    [InlineData(256, 256)]
    [InlineData(null, 192)]
    public void Mp3Bitrate_is_max_of_source_and_192(int? src, int exp) => Assert.Equal(exp, AudioEncoding.Mp3Bitrate(src));

    [Fact]
    public void CodecArgs_copy_when_not_reencoding() =>
        Assert.Equal(["-c:a", "copy"], AudioEncoding.CodecArgs(MediaKind.Mp4, 128, reencode: false));

    [Fact]
    public void CodecArgs_mp4_is_aac_192() =>
        Assert.Equal(["-c:a", "aac", "-b:a", "192k"], AudioEncoding.CodecArgs(MediaKind.Mp4, 320, reencode: true));

    [Fact]
    public void CodecArgs_mp3_uses_max_bitrate() =>
        Assert.Equal(["-c:a", "libmp3lame", "-b:a", "256k"], AudioEncoding.CodecArgs(MediaKind.Mp3, 256, reencode: true));
}
