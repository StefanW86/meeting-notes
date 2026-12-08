using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;

using SearchRange = MeetingAssist.Core.Search.TextRange;

namespace MeetingAssist.App.Controls;

/// <summary>Marks stretches of a <see cref="TextBlock"/>, e.g. where the search query occurs.</summary>
public static class HighlightText
{
    public static readonly DependencyProperty RangesProperty = DependencyProperty.RegisterAttached(
        "Ranges", typeof(IReadOnlyList<SearchRange>), typeof(HighlightText), new PropertyMetadata(null, OnRangesChanged));

    public static IReadOnlyList<SearchRange>? GetRanges(DependencyObject element) => (IReadOnlyList<SearchRange>?)element.GetValue(RangesProperty);

    public static void SetRanges(DependencyObject element, IReadOnlyList<SearchRange>? value) => element.SetValue(RangesProperty, value);

    private static void OnRangesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var block = (TextBlock)d;
        block.TextHighlighters.Clear();
        if (e.NewValue is not IReadOnlyList<SearchRange> { Count: > 0 } ranges)
        {
            return;
        }

        var resources = Application.Current.Resources;
        var highlighter = new TextHighlighter
        {
            Background = (Brush)resources["AccentFillColorDefaultBrush"],
            Foreground = (Brush)resources["TextOnAccentFillColorPrimaryBrush"],
        };
        foreach (var range in ranges)
        {
            highlighter.Ranges.Add(new Microsoft.UI.Xaml.Documents.TextRange { StartIndex = range.Start, Length = range.Length });
        }

        block.TextHighlighters.Add(highlighter);
    }
}
