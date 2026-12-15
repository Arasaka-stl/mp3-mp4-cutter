using System.Windows;
using MediaEditor.App.ViewModels;
using MediaEditor.Core;

namespace MediaEditor.App;

public partial class MainWindow : Window
{
    public MainWindow(FfmpegPaths paths)
    {
        InitializeComponent();
        Cut.DataContext = new CutViewModel(paths);
        Join.DataContext = new JoinViewModel(paths);
        Extract.DataContext = new ExtractViewModel(paths);
    }
}
