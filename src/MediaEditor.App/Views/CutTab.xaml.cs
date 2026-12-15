using System.Windows;
using System.Windows.Controls;
using MediaEditor.App.ViewModels;
using MediaEditor.Core;

namespace MediaEditor.App.Views;

public partial class CutTab : UserControl
{
    public CutTab()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is CutViewModel old) old.FileLoaded -= OnFileLoaded;
            if (e.NewValue is CutViewModel vm) vm.FileLoaded += OnFileLoaded;
        };
    }

    private CutViewModel Vm => (CutViewModel)DataContext;

    private void OnFileLoaded(object? sender, string path) => Player.Load(path);

    private void SetStartHere(object sender, RoutedEventArgs e) => Vm.StartText = TimeCode.Format(Player.Position);

    private void SetEndHere(object sender, RoutedEventArgs e) => Vm.EndText = TimeCode.Format(Player.Position);

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
            await Vm.LoadAsync(files[0]);
    }
}
