using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace MeetingNotes.Platform.Teams;

/// <summary>Translates the visible Teams windows into <see cref="UiNode"/> trees. Only reads; no clicks, no focus change.</summary>
public sealed class TeamsWindowSource : ITeamsWindowSource, IDisposable
{
    private const int MaxDepth = 30;

    private readonly UIA3Automation automation = new();

    public IReadOnlyList<UiNode> ReadWindows(HashSet<int> processes) => automation.GetDesktop().FindAllChildren()
        .Where(window => processes.Contains(window.Properties.ProcessId.ValueOrDefault) && !window.Properties.IsOffscreen.ValueOrDefault)
        .Select(window => Translate(window, 0))
        .ToList();

    public void Dispose() => automation.Dispose();

    private static UiNode Translate(AutomationElement element, int depth) => new(
        element.Properties.ControlType.ValueOrDefault.ToString(),
        element.Properties.AutomationId.ValueOrDefault ?? string.Empty,
        element.Properties.Name.ValueOrDefault ?? string.Empty,
        depth < MaxDepth ? element.FindAllChildren().Select(child => Translate(child, depth + 1)).ToList() : []);
}
