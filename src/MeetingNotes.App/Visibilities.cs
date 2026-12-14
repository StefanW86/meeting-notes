using Microsoft.UI.Xaml;

namespace MeetingNotes.App;

/// <summary>Functions for x:Bind.</summary>
public static class Visibilities
{
    public static Visibility Invert(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

    public static Visibility WhenEmpty(int count) => count == 0 ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility IsNotNull(string? value) => value is null ? Visibility.Collapsed : Visibility.Visible;
}
