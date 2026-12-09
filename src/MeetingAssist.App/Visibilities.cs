using Microsoft.UI.Xaml;

namespace MeetingAssist.App;

/// <summary>Functions for x:Bind.</summary>
public static class Visibilities
{
    public static Visibility Invert(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

    public static Visibility IsNotNull(string? value) => value is null ? Visibility.Collapsed : Visibility.Visible;
}
