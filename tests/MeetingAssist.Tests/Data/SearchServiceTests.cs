using MeetingAssist.Core.Model;

namespace MeetingAssist.Tests.Data;

[TestClass]
public sealed class SearchServiceTests : DataTestBase
{
    private long _segmentMeeting;
    private long _summaryMeeting;
    private long _titleMeeting;

    [TestInitialize]
    public void Seed()
    {
        _segmentMeeting = MeetingWithSegments("Planung", Day1, Seg(Track.Me, 1000, "Die Lizenzabteilung prüft das über Nacht"));
        _summaryMeeting = Meetings.Create("Review", Day1.AddDays(1));
        Meetings.SetSummary(_summaryMeeting, "Offene Lizenzfrage zu Kunde X");
        _titleMeeting = Meetings.Create("Lizenzen 2027", Day1.AddDays(2));
    }

    [TestMethod]
    [DataRow("lizenz")]
    [DataRow("LIZENZ")]
    public void FindsSegmentSummaryAndTitleByWordStartIgnoringCase(string query)
    {
        var hits = Search.Search(query);

        CollectionAssert.AreEquivalent(
            new[]
            {
                (_titleMeeting, SearchHitKind.Title),
                (_summaryMeeting, SearchHitKind.Summary),
                (_segmentMeeting, SearchHitKind.Segment),
            },
            hits.Select(h => (h.MeetingId, h.Kind)).ToArray());
    }

    [TestMethod]
    public void UmlautSpellingDoesNotMatter()
    {
        var hits = Search.Search("uber");

        Assert.AreEqual(_segmentMeeting, hits.Single().MeetingId);
    }

    [TestMethod]
    public void AllWordsMustOccur()
    {
        var both = MeetingWithSegments("Klärung", Day1.AddDays(3), Seg(Track.Me, 0, "Frage zur Lizenz offen"));

        var hits = Search.Search("lizenz frage");

        Assert.AreEqual(both, hits.Single().MeetingId);
    }

    [TestMethod]
    [DataRow("\"")]
    [DataRow("a*")]
    [DataRow("-x")]
    [DataRow("a:b")]
    [DataRow("\"lizenz")]
    [DataRow("   ")]
    [DataRow("")]
    public void SpecialCharactersNeverFail(string query)
    {
        _ = Search.Search(query);
    }

    [TestMethod]
    public void EmptyQueryFindsNothing()
    {
        Assert.AreEqual(0, Search.Search("").Count);
        Assert.AreEqual(0, Search.Search("  ").Count);
    }

    [TestMethod]
    public void HitCarriesSegmentAndShortSnippetWithMatchPosition()
    {
        var longText = string.Concat(Enumerable.Repeat("fuellwort ", 30)) + "Quartalsplanung " + string.Concat(Enumerable.Repeat("ende ", 30));
        var id = MeetingWithSegments("Lang", Day1.AddDays(5), Seg(Track.Others, 7000, longText));

        var hit = Search.Search("quartals").Single();

        Assert.AreEqual(id, hit.MeetingId);
        Assert.AreEqual(Segments.GetByMeeting(id).Single().Id, hit.SegmentId);
        Assert.IsLessThanOrEqualTo(90, hit.Snippet.Length);
        Assert.AreEqual("Quartals", hit.Snippet.Substring(hit.MatchStart, 8));
        Assert.IsGreaterThanOrEqualTo(8, hit.MatchLength);
    }

    [TestMethod]
    public void SnippetStartsAtAWordStart()
    {
        var longText = string.Concat(Enumerable.Repeat("fuellwort ", 30)) + "Quartalsplanung " + string.Concat(Enumerable.Repeat("ende ", 30));
        MeetingWithSegments("Lang", Day1.AddDays(5), Seg(Track.Others, 7000, longText));

        var hit = Search.Search("quartals").Single();

        Assert.StartsWith("fuellwort", hit.Snippet);
        Assert.AreEqual("Quartals", hit.Snippet.Substring(hit.MatchStart, 8));
    }

    [TestMethod]
    public void ChangedSegmentTextReplacesOldHit()
    {
        var segment = Segments.GetByMeeting(_segmentMeeting).Single();

        Segments.SetText(segment.Id, "Budgetrunde");

        Assert.AreEqual(0, Search.Search("abteilung").Count(h => h.MeetingId == _segmentMeeting));
        Assert.AreEqual(_segmentMeeting, Search.Search("budget").Single().MeetingId);

        Segments.SetText(segment.Id, "");

        Assert.AreEqual(0, Search.Search("budget").Count);
    }

    [TestMethod]
    public void DeletingMeetingRemovesItsSegmentsAndHitsOnly()
    {
        Meetings.Delete(_segmentMeeting);

        Assert.AreEqual(0, Segments.GetByMeeting(_segmentMeeting).Count);
        Assert.IsNull(Meetings.Get(_segmentMeeting));
        CollectionAssert.AreEquivalent(
            new[] { _titleMeeting, _summaryMeeting },
            Search.Search("lizenz").Select(h => h.MeetingId).ToArray());
        Assert.AreEqual(0, Search.Search("uber").Count);
    }

    [TestMethod]
    public void NewerMeetingComesFirstThenSegmentTime()
    {
        var older = MeetingWithSegments("Alt", Day1.AddDays(-5), Seg(Track.Me, 100, "Termin eins"));
        var newer = MeetingWithSegments(
            "Neu",
            Day1.AddDays(9),
            Seg(Track.Others, 9000, "Termin drei"),
            Seg(Track.Me, 2000, "Termin zwei"));

        var hits = Search.Search("termin");

        CollectionAssert.AreEqual(
            new[] { newer, newer, older },
            hits.Select(h => h.MeetingId).ToArray());
        Assert.StartsWith("Termin zwei", hits[0].Snippet);
        Assert.StartsWith("Termin drei", hits[1].Snippet);
    }
}
