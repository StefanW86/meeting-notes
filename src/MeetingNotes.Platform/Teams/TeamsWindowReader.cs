using System.Text.RegularExpressions;
using MeetingNotes.Core.Teams;

namespace MeetingNotes.Platform.Teams;

/// <summary>
/// Picks participants and the active speaker out of the UI Automation trees of the Teams windows.
/// </summary>
/// <remarks>
/// ASSUMPTIONS, NOT YET CHECKED AGAINST A RUNNING MEETING (no Teams meeting was available when this was written).
/// Check with the Live test TeamsWindowProbe, then adjust only the selectors below.
/// Basis: the new Teams is a WebView2 page, so Chromium maps HTML roles and aria-labels to UI Automation:
/// role="list"/"tree" to List/Tree, role="listitem"/"treeitem" to ListItem/TreeItem, aria-label to Name.
/// Per item, Teams is assumed to put the display name first and comma-separated additions after it
/// ("Name, Organisator, stummgeschaltet", "Name (Gast)"). Names of lists and the speaking marker are guesses.
/// Verified: nothing yet (date and Teams version to be entered after the Live check).
/// </remarks>
internal static partial class TeamsWindowReader
{
    private static readonly string[] ListTypes = ["List", "Tree"];
    private static readonly string[] ItemTypes = ["ListItem", "TreeItem"];

    // The participant list; if it is closed, the tiles of the gallery.
    private static readonly Regex Roster = new("Teilnehmer|Participants|People|Personen", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Tiles = new("Galerie|Gallery|Kacheln|Tiles", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // Comma-separated additions after the name; only these, as whole words, are cut off, so a comma in the name itself stays.
    private const string SpeakingPattern = "spricht|speaking|is speaking";
    private static readonly Regex Speaking = new($@"^({SpeakingPattern})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Addition = new(
        $@"^({SpeakingPattern}|organisator|organizer|präsentator|presenter|referent|gast|guest|extern|external|stumm|stummgeschaltet|muted|unmuted)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static TeamsMeetingSnapshot Read(IEnumerable<UiNode> windows)
    {
        var all = windows.SelectMany(Descendants).ToList();
        var roster = ItemsOf(all, Roster);
        var tiles = ItemsOf(all, Tiles);

        var participants = (roster.Count > 0 ? roster : tiles).Select(NameOf).Where(name => name.Length > 0).Distinct().ToList();
        var speaker = roster.Concat(tiles).FirstOrDefault(IsSpeaking);
        return new TeamsMeetingSnapshot(participants, speaker is null ? null : NameOf(speaker));
    }

    // Leaf items only: group headers such as "Im Meeting (2)" contain items themselves.
    private static List<string> ItemsOf(List<UiNode> nodes, Regex listName) => nodes
        .Where(node => ListTypes.Contains(node.ControlType) && listName.IsMatch(node.Name))
        .SelectMany(Descendants)
        .Where(node => ItemTypes.Contains(node.ControlType) && !node.Children.SelectMany(Descendants).Any(child => ItemTypes.Contains(child.ControlType)))
        .Select(node => node.Name)
        .ToList();

    private static IEnumerable<UiNode> Descendants(UiNode node) => node.Children.SelectMany(Descendants).Prepend(node);

    private static string NameOf(string label)
    {
        var parts = label.Split(',').Select(part => part.Trim()).ToList();
        var name = parts.Take(1).Concat(parts.Skip(1).Where(part => !Addition.IsMatch(part)));
        return TrailingGroups().Replace(string.Join(", ", name), string.Empty).Trim();
    }

    private static bool IsSpeaking(string label) => label.Split(',').Skip(1).Any(part => Speaking.IsMatch(part.Trim()));

    [GeneratedRegex(@"(\s*\([^)]*\))+\s*$")]
    private static partial Regex TrailingGroups();
}
