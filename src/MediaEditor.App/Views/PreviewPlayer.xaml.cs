using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace MediaEditor.App.Views;

/// <summary>Play/pause, seek slider and position label around a MediaElement. Playback failure only
/// disables the preview; editing by typed times keeps working.</summary>
public partial class PreviewPlayer : UserControl
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private bool _playing;
    private bool _updatingSlider;

    public PreviewPlayer()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => UpdatePosition();
        // Unloaded also fires when switching tabs, so only pause and keep the media open.
        Unloaded += (_, _) => Stop();
    }

    public TimeSpan Position => Media.Source is null ? TimeSpan.Zero : Media.Position;

    public void Load(string path)
    {
        Stop();
        Placeholder.Text = "Yükleniyor...";
        Placeholder.Visibility = Visibility.Visible;
        Media.Source = new Uri(path);
        Media.Pause(); // opens the media and shows the first frame
    }

    private void Media_Opened(object sender, RoutedEventArgs e)
    {
        Placeholder.Visibility = Media.HasVideo ? Visibility.Collapsed : Visibility.Visible;
        Placeholder.Text = Media.HasVideo ? "" : "♪ Ses dosyası";
        var duration = Media.NaturalDuration.HasTimeSpan ? Media.NaturalDuration.TimeSpan : TimeSpan.Zero;
        Seek.Maximum = duration.TotalSeconds;
        Seek.IsEnabled = PlayButton.IsEnabled = true;
        UpdatePosition();
    }

    private void Media_Failed(object? sender, ExceptionRoutedEventArgs e)
    {
        Stop();
        Media.Source = null;
        Seek.IsEnabled = PlayButton.IsEnabled = false;
        Placeholder.Text = "Önizleme yok";
        Placeholder.Visibility = Visibility.Visible;
        TimeText.Text = "--:-- / --:--";
    }

    private void Media_Ended(object sender, RoutedEventArgs e)
    {
        Stop();
        Media.Position = TimeSpan.Zero;
        UpdatePosition();
    }

    private void PlayPause(object sender, RoutedEventArgs e)
    {
        if (_playing) Stop();
        else
        {
            Media.Play();
            _playing = true;
            PlayButton.Content = "❚❚";
            _timer.Start();
        }
    }

    private void Stop()
    {
        if (Media.Source is not null) Media.Pause();
        _playing = false;
        PlayButton.Content = "▶";
        _timer.Stop();
    }

    private void Seek_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingSlider || Media.Source is null) return;
        Media.Position = TimeSpan.FromSeconds(e.NewValue);
        UpdateLabel();
    }

    private void UpdatePosition()
    {
        _updatingSlider = true;
        Seek.Value = Media.Position.TotalSeconds;
        _updatingSlider = false;
        UpdateLabel();
    }

    private void UpdateLabel()
    {
        var total = TimeSpan.FromSeconds(Seek.Maximum);
        TimeText.Text = $"{Fmt(Media.Position)} / {Fmt(total)}";
    }

    private static string Fmt(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"mm\:ss");
}
