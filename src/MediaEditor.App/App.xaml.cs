using System.Globalization;
using System.Windows;
using System.Windows.Markup;

namespace MediaEditor.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            Dialogs.Error("Beklenmeyen bir hata oluştu.", args.Exception.ToString());
        };
        // Bindings parse and show numbers with the user's culture (Turkish uses a decimal comma).
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        var paths = FfmpegLocator.Locate();
        if (paths is null)
        {
            MessageBox.Show(FfmpegLocator.MissingMessage, "MP3/MP4 Düzenleyici", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        new MainWindow(paths).Show();
    }
}
