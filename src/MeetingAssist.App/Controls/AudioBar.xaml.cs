using MeetingAssist.Core.Audio;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace MeetingAssist.App.Controls;

/// <summary>Play and pause, position and a slider; the right side tells when the audio is deleted.</summary>
public sealed partial class AudioBar : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel), typeof(AudioBarViewModel), typeof(AudioBar), new PropertyMetadata(null, (d, _) => ((AudioBar)d).Bindings.Update()));

    public AudioBar() => InitializeComponent();

    public AudioBarViewModel ViewModel
    {
        get => (AudioBarViewModel)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private void OnSliderChanged(object sender, RangeBaseValueChangedEventArgs e) => ViewModel?.SeekTo(e.NewValue);
}
