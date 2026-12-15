using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaEditor.Core;

namespace MediaEditor.App.ViewModels;

public sealed partial class JoinViewModel : ObservableObject
{
    public const string ReencodeQuestion =
        "Dosyaların ayarları farklı. Yeniden kodlanacak, bu daha uzun sürer ve kalite biraz düşebilir. Devam edilsin mi?";

    private readonly FfmpegPaths _paths;

    public JoinViewModel(FfmpegPaths paths)
    {
        _paths = paths;
        Job = new JobProgressViewModel(paths);
        Job.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(JobProgressViewModel.IsRunning)) OnPropertyChanged(nameof(CanEdit));
        };
        Items.CollectionChanged += (_, _) =>
        {
            SaveCommand.NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(TotalText));
        };
    }

    public JobProgressViewModel Job { get; }
    public AudioOptionsViewModel Audio { get; } = new();
    public ObservableCollection<JoinItem> Items { get; } = [];
    public bool CanEdit => !Job.IsRunning;
    public string TotalText => Items.Count == 0 ? "" :
        $"{Items.Count} dosya, toplam {TimeCode.Format(TimeSpan.FromTicks(Items.Sum(i => i.Info.Duration.Ticks)))}";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand), nameof(MoveUpCommand), nameof(MoveDownCommand))]
    private JoinItem? _selected;

    [RelayCommand]
    private async Task AddAsync() => await AddFilesAsync(Dialogs.OpenFiles(Dialogs.MediaFilter, multiple: true));

    public async Task AddFilesAsync(IEnumerable<string> paths)
    {
        if (Job.IsRunning) return;
        foreach (var path in paths)
        {
            var info = await Dialogs.ProbeAsync(_paths, path);
            if (info is null) continue;
            if (Items.Count > 0 && Items[0].Info.Kind != info.Kind)
            {
                Dialogs.Warn(RequestValidator.JoinMixedKinds);
                continue;
            }
            Items.Add(new JoinItem(info));
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Remove()
    {
        if (Selected is null) return;
        var index = Items.IndexOf(Selected);
        Items.Remove(Selected);
        Selected = Items.Count == 0 ? null : Items[Math.Min(index, Items.Count - 1)];
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void MoveUp() => Move(-1);

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void MoveDown() => Move(+1);

    private bool HasSelection() => Selected is not null;

    private void Move(int delta)
    {
        if (Selected is null) return;
        var from = Items.IndexOf(Selected);
        MoveItem(from, from + delta);
    }

    /// <summary>Moves an item, used by the buttons and by drag-and-drop reordering.</summary>
    public void MoveItem(int from, int to)
    {
        if (from < 0 || to < 0 || from >= Items.Count || to >= Items.Count || from == to) return;
        var item = Items[from];
        Items.Move(from, to);
        Selected = item;
    }

    private bool CanSave() => Items.Count >= 2;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (!Audio.TryGetOptions(out var audio)) return;
        var inputs = Items.Select(i => i.Info).ToList();
        var draft = new JoinRequest(inputs, OutputNaming.DefaultOutputPath(inputs[0].Path, OperationKind.Join), audio);
        if (RequestValidator.Validate(draft) is { } error)
        {
            Dialogs.Warn(error);
            return;
        }
        if (!JoinJobBuilder.AreCompatible(inputs) && !Dialogs.Confirm(ReencodeQuestion)) return;

        var output = Dialogs.SaveFile(draft.OutputPath);
        if (output is null) return;
        var request = draft with { OutputPath = output };
        if (RequestValidator.Validate(request) is { } error2)
        {
            Dialogs.Warn(error2);
            return;
        }
        await Job.RunAsync(JoinJobBuilder.Build(request));
    }
}

/// <summary>A class, not a record: the same file can be in the list twice and each row must stay distinct.</summary>
public sealed class JoinItem(MediaInfo Info)
{
    public MediaInfo Info { get; } = Info;
    public string Name => System.IO.Path.GetFileName(Info.Path);
    public string DurationText => TimeCode.Format(Info.Duration);
}
