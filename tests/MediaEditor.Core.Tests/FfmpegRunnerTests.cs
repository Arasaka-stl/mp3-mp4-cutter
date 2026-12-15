using MediaEditor.Core;

namespace MediaEditor.Core.Tests;

[Collection("media")]
public class FfmpegRunnerTests(TestMedia media)
{
    private FfmpegRunner Runner => new(media.Paths);

    private static FfmpegJob Reencode(string input, string output, TimeSpan duration, string preset = "ultrafast") =>
        new([new FfmpegStep(["-i", input, "-c:v", "libx264", "-preset", preset, "-c:a", "aac"], duration)], [], output);

    [Fact]
    public async Task Success_moves_temp_to_output_and_reports_progress()
    {
        var outDir = media.NewOutDir();
        var output = Path.Combine(outDir, "çıktı.mp4");
        var values = new List<double>();
        await Runner.RunAsync(Reencode(media.Mp4_640x360, output, TimeSpan.FromSeconds(10)), new SyncProgress<double>(values.Add), default);
        Assert.True(File.Exists(output));
        Assert.Equal(1.0, values.Last(), 2);
        Assert.Single(Directory.GetFiles(outDir));
        Assert.InRange((await media.Probe(output)).Duration.TotalSeconds, 9.9, 10.1);
    }

    [Fact]
    public async Task Cancel_leaves_no_files()
    {
        var outDir = media.NewOutDir();
        using var cts = new CancellationTokenSource();
        var job = Reencode(media.Mp4_1280x720, Path.Combine(outDir, "x.mp4"), TimeSpan.FromSeconds(6), "veryslow");
        var task = Runner.RunAsync(job, new SyncProgress<double>(p => { if (p > 0.05) cts.Cancel(); }), cts.Token);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Empty(Directory.GetFiles(outDir));
    }

    [Fact]
    public async Task Failure_throws_with_log_and_leaves_no_files()
    {
        var outDir = media.NewOutDir();
        var job = Reencode(media.Corrupt_Mp4, Path.Combine(outDir, "x.mp4"), TimeSpan.FromSeconds(1));
        var ex = await Assert.ThrowsAsync<FfmpegException>(() => Runner.RunAsync(job, null, default));
        Assert.Equal("İşlem başarısız oldu.", ex.Message);
        Assert.False(string.IsNullOrWhiteSpace(ex.Log));
        Assert.Empty(Directory.GetFiles(outDir));
    }

    [Fact]
    public async Task Intermediate_files_are_deleted_after_success()
    {
        var outDir = media.NewOutDir();
        var part = Path.Combine(outDir, "part.tmp.mp3");
        var output = Path.Combine(outDir, "son.mp3");
        var job = new FfmpegJob(
        [
            new FfmpegStep(["-i", media.Mp3_128k, "-t", "2", "-c", "copy", part], TimeSpan.FromSeconds(2), WritesFinalOutput: false),
            new FfmpegStep(["-i", part, "-c", "copy"], TimeSpan.FromSeconds(2)),
        ], [part], output);
        await Runner.RunAsync(job, null, default);
        Assert.Equal([output], Directory.GetFiles(outDir));
    }

    [Fact]
    public async Task Intermediate_files_are_deleted_after_failure()
    {
        var outDir = media.NewOutDir();
        var part = Path.Combine(outDir, "part.tmp.mp3");
        var job = new FfmpegJob(
        [
            new FfmpegStep(["-i", media.Mp3_128k, "-t", "2", "-c", "copy", part], TimeSpan.FromSeconds(2), WritesFinalOutput: false),
            new FfmpegStep(["-i", media.Corrupt_Mp4, "-c", "copy"], TimeSpan.FromSeconds(2)),
        ], [part], Path.Combine(outDir, "son.mp3"));
        await Assert.ThrowsAsync<FfmpegException>(() => Runner.RunAsync(job, null, default));
        Assert.Empty(Directory.GetFiles(outDir));
    }
}
