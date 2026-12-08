using Microsoft.UI.Xaml;

namespace MeetingAssist.App;

/// <summary>Functions for x:Bind.</summary>
public static class Visibilities
{
    public static Visibility Invert(bool value) => value ? Visibility.Collapsed : Visibility.Visible;
}
