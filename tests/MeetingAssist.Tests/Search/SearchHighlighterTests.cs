using MeetingAssist.Core.Search;

namespace MeetingAssist.Tests.Search;

[TestClass]
public sealed class SearchHighlighterTests
{
    private const string Text = "Die Freigabe liegt bei der Lizenzabteilung.";

    [TestMethod]
    public void MarksTheWordStartIgnoringCase()
    {
        CollectionAssert.AreEqual(new[] { new TextRange(27, 6) }, SearchHighlighter.FindRanges(Text, "lizenz").ToArray());
    }

    [TestMethod]
    public void MarksEveryWordOfTheQuery()
    {
        CollectionAssert.AreEqual(new[] { new TextRange(4, 4), new TextRange(27, 3) }, SearchHighlighter.FindRanges(Text, "LIZ frei").OrderBy(range => range.Start).ToArray());
    }

    [TestMethod]
    public void DoesNotMarkInsideAWord()
    {
        Assert.IsEmpty(SearchHighlighter.FindRanges(Text, "abteilung"));
    }

    [TestMethod]
    public void UmlautSpellingDoesNotMatter()
    {
        CollectionAssert.AreEqual(new[] { new TextRange(0, 4) }, SearchHighlighter.FindRanges("Über uns", "uber").ToArray());
    }

    [TestMethod]
    public void MergesOverlappingRanges()
    {
        CollectionAssert.AreEqual(new[] { new TextRange(27, 6) }, SearchHighlighter.FindRanges(Text, "liz lizenz").ToArray());
    }
}
