using MeetingAssist.Core.Meetings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace MeetingAssist.App.Controls;

/// <summary>The hint that no OpenAI key is saved, with the way to the settings.</summary>
public sealed partial class MissingKeyInfoBar : UserControl
{
    public MissingKeyInfoBar()
    {
        ViewModel = App.Services.GetRequiredService<MissingKeyViewModel>();
        InitializeComponent();
    }

    public MissingKeyViewModel ViewModel { get; }
}
