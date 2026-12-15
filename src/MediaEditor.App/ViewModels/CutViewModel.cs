using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaEditor.Core;

namespace MediaEditor.App.ViewModels;

public sealed partial class CutViewModel : ObservableObject
{
    public const string BadTimeMessage = "Zamanı ss:dd:sn biçiminde yazın, örneğin 00:01:30,5.";
    public const string KeyframeNote = "Hızlı modda kesim en yakın anahtar kareye denk gelir; silinen kısım biraz kısa olabilir.";

    private readonly FfmpegPaths _paths;

    public CutViewModel(FfmpegPaths paths)
    {
        _paths = paths;
        Job = new JobProgressViewModel(paths);
        Job.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(JobProgressViewModel.IsRunning)) OnPropertyChanged(nameof(CanEdit));
        };
    }

    public JobProgressViewModel Job { get; }
    public AudioOptionsViewModel Audio { get; } = new();
    public bool CanEdit => !Job.IsRunning;

    /// <summary>Raised after a file is opened, so the view can load it into the preview.</summary>
    public event EventHandler<string>? FileLoaded;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FileName), nameof(HasFile), nameof(ShowKeyframeNote), nameof(HasAudio))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private MediaInfo? _info;

    [ObservableProperty] private string _startText = "";
    [ObservableProperty] private string _endText = "";
    [ObservableProperty] private bool _isDeleteMode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowKeyframeNote))]
    private bool _precise;

    public string FileName => Info is null ? "Dosya seçilmedi" : System.IO.Path.GetFileName(Info.Path);
    public bool HasFile => Info is not null;
    public bool HasAudio => Info?.HasAudio == true;
    public bool ShowKeyframeNote => Info?.Kind == MediaKind.Mp4 && !Precise;

    [RelayCommand]
    private async Task OpenAsync()
    {
        var files = Dialogs.OpenFiles(Dialogs.MediaFilter, multiple: false);
        if (files.Length == 1) await LoadAsync(files[0]);
    }

    public async Task LoadAsync(string path)
    {
        if (Job.IsRunning) return;
        var info = await Dialogs.ProbeAsync(_paths, path);
        if (info is null) return;
        Info = info;
        StartText = TimeCode.Format(TimeSpan.Zero);
        EndText = TimeCode.Format(info.Duration);
        Job.Status = "";
        Job.Progress = 0;
        FileLoaded?.Invoke(this, path);
    }

    [RelayCommand(CanExecute = nameof(HasFile))]
    private async Task SaveAsync()
    {
        if (Info is null) return;
        if (!TimeCode.TryParse(StartText, out var start) || !TimeCode.TryParse(EndText, out var end))
        {
            Dialogs.Warn(BadTimeMessage);
            return;
        }

        if (!Audio.TryGetOptions(out var audio)) return;
        var draft = new CutRequest(Info, OutputNaming.DefaultOutputPath(Info.Path, OperationKind.Cut), start, end,
            IsDeleteMode ? CutMode.Delete : CutMode.Keep, Precise, audio);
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
        await Job.RunAsync(CutJobBuilder.Build(request));
    }
}
