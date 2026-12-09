using MeetingAssist.Core.Meetings;

namespace MeetingAssist.Tests.Meetings;

[TestClass]
public sealed class MeetingExportTests
{
    private const string Date = "Dienstag, 8. Dezember 2026 · 10:00–10:52";

    private static readonly TranscriptLine[] Lines =
    [
        new(1, "00:00:01", "Ich", true, "Guten Tag", 0, 0),
        new(2, "00:00:03", "Andere", false, string.Empty, 0, 0),
        new(3, "00:00:05", "Andere", false, "Hallo", 0, 0),
    ];

    [TestMethod]
    public void BothPartsGiveTheFullDocumentWithDemotedSummaryHeadings()
    {
        var markdown = MeetingExport.ToMarkdown(ExportParts.Both, "Sprint-Planung", Date, "## Entscheidungen\n- A", Lines);

        Assert.AreEqual(
            "# Sprint-Planung\n\nDienstag, 8. Dezember 2026 · 10:00–10:52\n\n## Zusammenfassung\n\n### Entscheidungen\n- A\n\n## Transkript\n\n"
            + "**[00:00:01] Ich:** Guten Tag\n\n**[00:00:05] Andere:** Hallo",
            markdown);
    }

    [TestMethod]
    public void WithoutSummaryTheSummarySectionIsLeftOut()
    {
        var markdown = MeetingExport.ToMarkdown(ExportParts.Both, "Sprint-Planung", Date, null, Lines);

        Assert.AreEqual(
            "# Sprint-Planung\n\nDienstag, 8. Dezember 2026 · 10:00–10:52\n\n## Transkript\n\n**[00:00:01] Ich:** Guten Tag\n\n**[00:00:05] Andere:** Hallo",
            markdown);
    }

    [TestMethod]
    public void SinglePartsHaveNoDocumentFrame()
    {
        Assert.AreEqual("## Entscheidungen\n- A", MeetingExport.ToMarkdown(ExportParts.Summary, "Sprint-Planung", Date, "## Entscheidungen\n- A", Lines));
        Assert.AreEqual(
            "**[00:00:01] Ich:** Guten Tag\n\n**[00:00:05] Andere:** Hallo",
            MeetingExport.ToMarkdown(ExportParts.Transcript, "Sprint-Planung", Date, "## Entscheidungen\n- A", Lines));
    }

    [TestMethod]
    public void HtmlShowsHeadingsAndBold()
    {
        var html = MeetingExport.ToHtml("## Titel\n\n**fett**");

        StringAssert.Contains(html, "<h2>Titel</h2>");
        StringAssert.Contains(html, "<strong>fett</strong>");
    }

    [TestMethod]
    public void HtmlShowsRawHtmlFromTheTextsAsVisibleTextAndKeepsTheFormatting()
    {
        var lines = new TranscriptLine[] { new(1, "00:00:01", "Ich", true, "<script>alert(1)</script> <img src=\"http://x/y.png\">", 0, 0) };
        var markdown = MeetingExport.ToMarkdown(ExportParts.Both, "Titel", Date, "## Plan\n- <b>fett</b>", lines);

        var html = MeetingExport.ToHtml(markdown);

        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<img", html);
        Assert.DoesNotContain("<b>", html);
        StringAssert.Contains(html, "&lt;script&gt;");
        StringAssert.Contains(html, "&lt;b&gt;fett&lt;/b&gt;");
        StringAssert.Contains(html, "<h3>Plan</h3>");
        StringAssert.Contains(html, "<li>");
        StringAssert.Contains(html, "<strong>[00:00:01] Ich:</strong>");
    }
}
