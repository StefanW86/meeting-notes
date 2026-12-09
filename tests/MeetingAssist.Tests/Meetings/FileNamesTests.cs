using MeetingAssist.Core.Meetings;

namespace MeetingAssist.Tests.Meetings;

[TestClass]
public sealed class FileNamesTests
{
    [TestMethod]
    public void ReplacesCharactersThatAreNotAllowedInFileNames()
    {
        Assert.AreEqual("2026-12-04 Kunde- A-B-.md", FileNames.MarkdownExport("Kunde: A/B?", new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero)));
    }

    [TestMethod]
    public void LongTitlesKeepTheNameWithinOneHundredCharactersAndTheExtension()
    {
        var name = FileNames.MarkdownExport(new string('x', 150), new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero));

        Assert.AreEqual(100, name.Length);
        Assert.EndsWith(".md", name);
        Assert.StartsWith("2026-12-04 xxx", name);
    }
}
