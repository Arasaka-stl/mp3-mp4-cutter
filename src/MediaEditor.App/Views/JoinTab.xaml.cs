using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using MediaEditor.App.ViewModels;

namespace MediaEditor.App.Views;

public partial class JoinTab : UserControl
{
    private const string ReorderFormat = "MediaEditor.JoinItem";
    private Point? _dragStart;

    public JoinTab() => InitializeComponent();

    private JoinViewModel Vm => (JoinViewModel)DataContext;

    private void OnMouseDown(object sender, MouseButtonEventArgs e) => _dragStart = e.GetPosition(List);

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragStart is not { } start) return;
        var delta = e.GetPosition(List) - start;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        if (ItemAt(e.OriginalSource) is not { } item) return;
        _dragStart = null;
        DragDrop.DoDragDrop(List, new DataObject(ReorderFormat, item), DragDropEffects.Move);
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(ReorderFormat) ? DragDropEffects.Move
            : e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(ReorderFormat) is JoinItem dragged)
        {
            var target = ItemAt(e.OriginalSource);
            var to = target is null ? Vm.Items.Count - 1 : Vm.Items.IndexOf(target);
            Vm.MoveItem(Vm.Items.IndexOf(dragged), to);
        }
        else if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            await Vm.AddFilesAsync(files);
        }
    }

    private static JoinItem? ItemAt(object source)
    {
        for (var d = source as DependencyObject; d is not null; d = VisualTreeHelper.GetParent(d))
            if (d is ListViewItem lvi) return lvi.DataContext as JoinItem;
        return null;
    }
}

/// <summary>Shows a ListViewItem's 1-based position.</summary>
public sealed class IndexConverter : IValueConverter
{
    public static readonly IndexConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is ListViewItem item && ItemsControl.ItemsControlFromItemContainer(item) is { } owner
            ? (owner.ItemContainerGenerator.IndexFromContainer(item) + 1).ToString(culture)
            : "";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
