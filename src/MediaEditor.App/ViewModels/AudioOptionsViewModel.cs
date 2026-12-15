using CommunityToolkit.Mvvm.ComponentModel;
using MediaEditor.Core;

namespace MediaEditor.App.ViewModels;

/// <summary>Volume and fade fields kept as text, so "1,5" and "1.5" both mean one and a half
/// whatever the Windows language is.</summary>
public sealed partial class AudioOptionsViewModel : ObservableObject
{
    public const string BadNumberMessage = "Ses ve fade değerlerini sayı olarak yazın, örneğin 1,5.";

    [ObservableProperty] private string _volumeText = "0";
    [ObservableProperty] private string _fadeInText = "0";
    [ObservableProperty] private string _fadeOutText = "0";

    /// <summary>False (after warning the user) when a field is not a number.</summary>
    public bool TryGetOptions(out AudioOptions options)
    {
        options = new();
        if (!NumberText.TryParse(VolumeText, out var v) || !NumberText.TryParse(FadeInText, out var fi) ||
            !NumberText.TryParse(FadeOutText, out var fo))
        {
            Dialogs.Warn(BadNumberMessage);
            return false;
        }
        options = new AudioOptions(v, fi, fo);
        return true;
    }
}
