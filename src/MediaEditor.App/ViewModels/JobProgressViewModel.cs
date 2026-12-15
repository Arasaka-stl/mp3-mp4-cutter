using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaEditor.Core;

namespace MediaEditor.App.ViewModels;

/// <summary>Runs one job at a time and exposes its progress, status text and cancel command.</summary>
public sealed partial class JobProgressViewModel(FfmpegPaths paths) : ObservableObject
{
    private CancellationTokenSource? _cts;

    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _status = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    private bool _isRunning;

    /// <summary>Returns true when the output was written.</summary>
    public async Task<bool> RunAsync(FfmpegJob job)
    {
        _cts = new CancellationTokenSource();
        IsRunning = true;
        Progress = 0;
        Status = "İşleniyor...";
        try
        {
            await new FfmpegRunner(paths).RunAsync(job, new Progress<double>(p => Progress = p * 100), _cts.Token);
            Progress = 100;
            Status = $"Kaydedildi: {Path.GetFileName(job.OutputPath)}";
            return true;
        }
        catch (OperationCanceledException)
        {
            Progress = 0;
            Status = "İptal edildi.";
        }
        catch (FfmpegException e)
        {
            Progress = 0;
            Status = e.Message;
            Dialogs.Error(e.Message, e.Log);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Progress = 0;
            Status = FfmpegException.FailedMessage;
            Dialogs.Error("Dosya kaydedilemedi. Klasöre yazma izniniz olduğundan ve dosyanın başka bir programda açık olmadığından emin olun.", e.Message);
        }
        catch (Exception e)
        {
            Progress = 0;
            Status = FfmpegException.FailedMessage;
            Dialogs.Error(FfmpegException.FailedMessage, e.ToString());
        }
        finally
        {
            IsRunning = false;
            _cts.Dispose();
            _cts = null;
        }
        return false;
    }

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Cancel() => _cts?.Cancel();
}
