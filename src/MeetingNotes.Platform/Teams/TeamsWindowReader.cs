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
/// Per item, Teams puts the display name first and comma-separated states after it; group headers count their members.
/// Seen 2026-12-16 in the German roster: "Name, Stummschaltung aufgehoben", "Name, Außer Haus, Angenommen",
/// "Name - Firma Ungeprüft, Stummschaltung aufgehoben", "In dieser Besprechung, 4 insgesamt Alle stummschalten".
/// The tile list name, the speaking marker and the label of the microphone button are still guesses.
/// </remarks>
internal static partial class TeamsWindowReader
{
    private static readonly string[] ListTypes = ["List", "Tree"];
    private static readonly string[] ItemTypes = ["ListItem", "TreeItem"];

    // The participant list; if it is closed, the tiles of the gallery.
    private static readonly Regex Roster = new("Teilnehmer|Participants|People|Personen", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Tiles = new("Galerie|Gallery|Kacheln|Tiles", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // The states after the name change with every Teams version, so the name is all before the first comma; a name
    // in the form "Nachname, Vorname" keeps only the last name.
    private static readonly Regex Speaking = new(@"^(spricht|speaking|is speaking)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex GroupHeader = new(@",\s*\d+\s+(insgesamt|total)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // The own microphone button of the meeting controls, e.g. "Stummschalten (Strg+Umschalt+M)"; it names what a click
    // does, so "aufheben"/"Unmute" means muted. Not "Alle stummschalten" of the roster.
    private static readonly Regex MicrophoneButton = new(@"^(stummschalten|stummschaltung aufheben|mute|unmute)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Unmute = new(@"^(stummschaltung aufheben|unmute)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static TeamsMeetingSnapshot Read(IEnumerable<UiNode> windows)
    {
        var trees = windows.Select(window => Descendants(window).ToList()).ToList();
        // The main window may show a chat with a list of people too; with a meeting window open, only it counts.
        var meetingWindows = trees.Where(tree => tree.Any(IsMicrophoneButton)).ToList();
        var all = (meetingWindows.Count > 0 ? meetingWindows : trees).SelectMany(tree => tree).ToList();
        var roster = ItemsOf(all, Roster);
        var tiles = ItemsOf(all, Tiles);

        var participants = (roster.Count > 0 ? roster : tiles).Select(NameOf).Where(name => name.Length > 0).Distinct().ToList();
        var speaker = roster.Concat(tiles).FirstOrDefault(IsSpeaking);
        var microphone = all.FirstOrDefault(IsMicrophoneButton);
        return new TeamsMeetingSnapshot(participants, speaker is null ? null : NameOf(speaker), microphone is null ? null : Unmute.IsMatch(microphone.Name));
    }

    private static bool IsMicrophoneButton(UiNode node) => node.ControlType == "Button" && MicrophoneButton.IsMatch(node.Name);

    // Leaf items only: group headers such as "Im Meeting (2)" contain items themselves.
    private static List<string> ItemsOf(List<UiNode> nodes, Regex listName) => nodes
        .Where(node => ListTypes.Contains(node.ControlType) && listName.IsMatch(node.Name))
        .SelectMany(Descendants)
        .Where(node => ItemTypes.Contains(node.ControlType) && !node.Children.SelectMany(Descendants).Any(child => ItemTypes.Contains(child.ControlType)))
        .Select(node => node.Name)
        .Where(name => !GroupHeader.IsMatch(name))
        .ToList();

    private static IEnumerable<UiNode> Descendants(UiNode node) => node.Children.SelectMany(Descendants).Prepend(node);

    private static string NameOf(string label) => TrailingAdditions().Replace(label.Split(',')[0], string.Empty).Trim();

    private static bool IsSpeaking(string label) => label.Split(',').Skip(1).Any(part => Speaking.IsMatch(part.Trim()));

    // "(Gast)", "(extern)" and the unverified mark of external accounts.
    [GeneratedRegex(@"(\s*\([^)]*\)|\s+(ungeprüft|unverified))+\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingAdditions();
}
