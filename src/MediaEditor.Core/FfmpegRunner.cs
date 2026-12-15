using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace MediaEditor.Core;

public sealed class FfmpegException(string message, string log) : Exception(message)
{
    public const string FailedMessage = "İşlem başarısız oldu.";
    public string Log { get; } = log;
}

/// <summary>Runs an <see cref="FfmpegJob"/>: writes to a temp file next to the output, moves it into place on
/// success, and removes the temp file and intermediates on failure or cancel.</summary>
public sealed class FfmpegRunner(FfmpegPaths paths)
{
    /// <summary>A work file next to the output with a random part, so it can never be an input or another
    /// file of the user's (e.g. "tatil.a1b2c3d4.tmp.mp4").</summary>
    public static string WorkPath(string outputPath, string extension, string? label = null)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(outputPath))!;
        var stem = Path.GetFileNameWithoutExtension(outputPath);
        while (true)
        {
            var name = $"{stem}.{(label is null ? "" : label + ".")}{Guid.NewGuid().ToString("N")[..8]}.tmp{extension}";
            var path = Path.Combine(dir, name);
            if (!File.Exists(path)) return path;
        }
    }

    public async Task RunAsync(FfmpegJob job, IProgress<double>? progress, CancellationToken ct)
    {
        var temp = WorkPath(job.OutputPath, Path.GetExtension(job.OutputPath));
        double total = Math.Max(job.Steps.Sum(s => s.ExpectedDuration.TotalSeconds), 0.001);
        double done = 0;
        try
        {
            foreach (var (path, text) in job.FilesToWrite ?? new Dictionary<string, string>())
                await File.WriteAllTextAsync(path, text, new UTF8Encoding(false), ct);
            foreach (var step in job.Steps)
            {
                ct.ThrowIfCancellationRequested();
                double stepSeconds = step.ExpectedDuration.TotalSeconds;
                double offset = done;
                await RunStepAsync(step, step.WritesFinalOutput ? temp : null,
                    seconds => progress?.Report(Math.Clamp((offset + Math.Min(seconds, stepSeconds)) / total, 0, 1)), ct);
                done += stepSeconds;
            }
            File.Move(temp, job.OutputPath, overwrite: true);
            progress?.Report(1.0);
        }
        catch
        {
            TryDelete(temp);
            throw;
        }
        finally
        {
            foreach (var f in job.IntermediateFiles) TryDelete(f);
        }
    }

    private async Task RunStepAsync(FfmpegStep step, string? output, Action<double> onSeconds, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(paths.Ffmpeg)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardErrorEncoding = Encoding.UTF8,
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var a in new[] { "-hide_banner", "-nostdin", "-y", "-progress", "pipe:1", "-nostats" })
            psi.ArgumentList.Add(a);
        foreach (var a in step.Args) psi.ArgumentList.Add(a);
        if (output is not null) psi.ArgumentList.Add(output);

        var log = new StringBuilder();
        using var p = new Process { StartInfo = psi };
        p.OutputDataReceived += (_, e) =>
        {
            if (e.Data is { } line && line.StartsWith("out_time_us=", StringComparison.Ordinal)
                && long.TryParse(line.AsSpan(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out var us) && us >= 0)
                onSeconds(us / 1_000_000.0);
        };
        p.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.AppendLine(e.Data); };
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();

        try
        {
            await p.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            await p.WaitForExitAsync(CancellationToken.None);
            throw;
        }
        p.WaitForExit(); // flush async readers

        if (p.ExitCode != 0)
        {
            string text;
            lock (log) text = log.ToString();
            throw new FfmpegException(FfmpegException.FailedMessage, text);
        }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
