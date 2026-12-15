using MediaEditor.Core;

namespace MediaEditor.Core.Tests;

internal static class Fakes
{
    public static MediaInfo Mp4(string path = "/v/a.mp4", double seconds = 10, bool audio = true) =>
        new(path, MediaKind.Mp4, TimeSpan.FromSeconds(seconds), true, audio, "h264", 640, 360, 25,
            audio ? "aac" : null, audio ? 48000 : null, audio ? 2 : null, audio ? 128 : null);

    public static MediaInfo Mp3(string path = "/v/a.mp3", double seconds = 10, int kbps = 128) =>
        new(path, MediaKind.Mp3, TimeSpan.FromSeconds(seconds), false, true, null, null, null, null, "mp3", 44100, 2, kbps);

    public static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);
}
