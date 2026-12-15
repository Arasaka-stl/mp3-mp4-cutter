using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaEditor.Core;

namespace MediaEditor.App.ViewModels;

public sealed partial class ExtractViewModel : ObservableObject
{
    private readonly FfmpegPaths _paths;

    public ExtractViewModel(FfmpegPaths paths)
    {
        _paths = paths;
        Job = new JobProgressViewModel(paths);
        Job.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(JobProgressViewModel.IsRunning)) OnPropertyChanged(nameof(CanEdit));
        };
    }

    public JobProgressViewModel Job { get; }
    public bool CanEdit => !Job.IsRunning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FileName), nameof(DurationText))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private MediaInfo? _info;

    /// <summary>Empty means the start of the file.</summary>
    [ObservableProperty] private string _startText = "";

    /// <summary>Empty means the end of the file.</summary>
    [ObservableProperty] private string _endText = "";

    public string FileName => Info is null ? "Dosya seçilmedi" : System.IO.Path.GetFileName(Info.Path);
    public string DurationText => Info is null ? "" : $"Süre: {TimeCode.Format(Info.Duration)}";

    [RelayCommand]
    private async Task OpenAsync()
    {
        var files = Dialogs.OpenFiles(Dialogs.Mp4Filter, multiple: false);
        if (files.Length == 1) await LoadAsync(files[0]);
    }

    public async Task LoadAsync(string path)
    {
        if (Job.IsRunning) return;
        var info = await Dialogs.ProbeAsync(_paths, path);
        if (info is null) return;
        var check = RequestValidator.Validate(new ExtractRequest(info, path + ".x.mp3", null, null));
        if (check is RequestValidator.ExtractNeedsMp4 or RequestValidator.NoAudio)
        {
            Dialogs.Warn(check);
            return;
        }
        Info = info;
        StartText = EndText = "";
        Job.Status = "";
        Job.Progress = 0;
    }

    private bool HasFile() => Info is not null;

    [RelayCommand(CanExecute = nameof(HasFile))]
    private async Task SaveAsync()
    {
        if (Info is null) return;
        if (!TryParseOptional(StartText, out var start) || !TryParseOptional(EndText, out var end))
        {
            Dialogs.Warn(CutViewModel.BadTimeMessage);
            return;
        }
        var draft = new ExtractRequest(Info, OutputNaming.DefaultOutputPath(Info.Path, OperationKind.Extract), start, end);
        if (RequestValidator.Validate(draft) is { } error)
        {
            Dialogs.Warn(error);
            return;
        }
        var output = Dialogs.SaveFile(draft.OutputPath);
        if (output is null) return;
        var request = draft with { OutputPath = output };
        if (RequestValidator.Validate(request) is { } error2)
        {
            Dialogs.Warn(error2);
            return;
        }
        await Job.RunAsync(ExtractJobBuilder.Build(request));
    }

    private static bool TryParseOptional(string text, out TimeSpan? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!TimeCode.TryParse(text, out var v)) return false;
        value = v;
        return true;
    }
}
