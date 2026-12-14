using System.Text;
using MeetingNotes.Core;
using MeetingNotes.Platform;
using MeetingNotes.Platform.Audio;
using MeetingNotes.Platform.Teams;

namespace MeetingNotes.Tests.Teams;

/// <summary>Writes the UI Automation tree of the visible Teams windows to a text file, to check the assumptions in <c>TeamsWindowReader</c>. The file contains real names: never commit it.</summary>
[TestClass]
[TestCategory("Live")]
[ExplicitCategory("Live")]
public sealed class TeamsWindowProbe
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void WritesTheWindowTree()
    {
        var root = new TargetProcessLocator(AppEnvironment.DefaultTargetProcess).Find();
        Assert.IsNotNull(root, "Teams läuft nicht.");
        using var source = new TeamsWindowSource();

        // The first access can be empty while Teams builds its accessibility tree.
        IReadOnlyList<UiNode> windows = [];
        for (var attempt = 0; attempt < 5 && !windows.Any(window => window.Children.Count > 0); attempt++)
        {
            windows = source.ReadWindows(ProcessTree.Of(root.Value));
            Thread.Sleep(1000);
        }

        var text = new StringBuilder();
        foreach (var window in windows)
        {
            Write(text, window, 0);
        }

        var path = Path.Combine(Path.GetTempPath(), "TeamsWindowProbe.txt");
        File.WriteAllText(path, text.ToString());
        TestContext.WriteLine($"{windows.Count} Fenster, Baum in {path}");
        Assert.IsGreaterThan(0, windows.Count, "Kein sichtbares Teams-Fenster.");
    }

    private static void Write(StringBuilder text, UiNode node, int depth)
    {
        text.AppendLine($"{new string(' ', depth * 2)}{node.ControlType} id=\"{node.AutomationId}\" name=\"{node.Name}\"");
        foreach (var child in node.Children)
        {
            Write(text, child, depth + 1);
        }
    }
}
