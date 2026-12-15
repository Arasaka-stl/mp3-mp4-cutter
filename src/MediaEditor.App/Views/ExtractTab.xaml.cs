using System.Windows;
using System.Windows.Controls;
using MediaEditor.App.ViewModels;

namespace MediaEditor.App.Views;

public partial class ExtractTab : UserControl
{
    public ExtractTab() => InitializeComponent();

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
            await ((ExtractViewModel)DataContext).LoadAsync(files[0]);
    }
}
