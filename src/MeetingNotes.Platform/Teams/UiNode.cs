namespace MeetingNotes.Platform.Teams;

/// <summary>A node of a UI Automation tree, detached from the automation library.</summary>
public sealed record UiNode(string ControlType, string AutomationId, string Name, IReadOnlyList<UiNode> Children);
