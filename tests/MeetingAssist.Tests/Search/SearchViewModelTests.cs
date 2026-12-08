using MeetingAssist.Core.Model;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Core.Recording;
using MeetingAssist.Core.Search;
using MeetingAssist.Tests.Meetings;

namespace MeetingAssist.Tests.Search;

[TestClass]
public sealed class SearchViewModelTests : MeetingsTestBase
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(300);

    private void Type(string query)
    {
        Search.Query = query;
        Time.Advance(Pause);
    }

    private long AddWithSegments(string title, DateTimeOffset startedAt, params Segment[] segments)
    {
        var id = Add(title, startedAt);
        Segments.Replace(id, segments);
        return id;
    }

    [TestMethod]
    public void SearchesOnlyFromTwoCharactersAfter300Milliseconds()
    {
        AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));

        Search.Query = "l";
        Time.Advance(TimeSpan.FromSeconds(1));
        Assert.IsEmpty(SearchCalls.Queries);
        Assert.IsFalse(Search.IsActive);

        Search.Query = "li";
        Time.Advance(TimeSpan.FromMilliseconds(299));
        Assert.IsEmpty(SearchCalls.Queries);
        Time.Advance(TimeSpan.FromMilliseconds(1));
        CollectionAssert.AreEqual(new[] { "li" }, SearchCalls.Queries);
        Assert.IsTrue(Search.IsActive);
    }

    [TestMethod]
    public void AFurtherCharacterRestartsTheWait()
    {
        AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));

        Search.Query = "li";
        Time.Advance(TimeSpan.FromMilliseconds(100));
        Search.Query = "liz";
        Time.Advance(TimeSpan.FromMilliseconds(299));
        Assert.IsEmpty(SearchCalls.Queries);
        Time.Advance(TimeSpan.FromMilliseconds(1));

        CollectionAssert.AreEqual(new[] { "liz" }, SearchCalls.Queries);
    }

    [TestMethod]
    public void CountsHitsAndMeetings()
    {
        AddWithSegments("Planung", Now.AddHours(-3), Seg(Track.Me, 0, "Lizenz offen"), Seg(Track.Others, 5000, "Lizenz geklärt"));
        var review = Add("Review", Now.AddHours(-2));
        Meetings.SetSummary(review, "Lizenzfrage offen");

        Type("lizenz");

        Assert.AreEqual("3 Treffer in 2 Meetings", Search.SummaryText);
        Assert.IsFalse(Search.ShowNoResults);
        Assert.IsFalse(Search.ShowMore);
    }

    [TestMethod]
    public void UsesTheSingularForOneHitInOneMeeting()
    {
        AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));

        Type("lizenz");

        Assert.AreEqual("1 Treffer in 1 Meeting", Search.SummaryText);
    }

    [TestMethod]
    public void NamesTheQueryWithoutHits()
    {
        AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));

        Type("xyz");

        Assert.IsTrue(Search.ShowNoResults);
        Assert.AreEqual("Keine Treffer für ‚xyz‘.", Search.NoResultsText);
        Assert.IsEmpty(Search.Hits);
    }

    [TestMethod]
    public void ShowsAtMost200HitsAndAnInstructionToRefine()
    {
        var id = Add("Planung", Now);
        SearchCalls.Override = Enumerable.Range(0, 250).Select(_ => new SearchHit(id, SearchHitKind.Title, null, "Planung", 0, 3)).ToList();

        Type("pl");

        Assert.HasCount(200, Search.Hits);
        Assert.IsTrue(Search.ShowMore);
        Assert.AreEqual("Weitere Treffer vorhanden. Verfeinere die Suche.", Search.MoreText);
        Assert.AreEqual("200 Treffer in 1 Meeting", Search.SummaryText);
    }

    [TestMethod]
    public void DescribesWhereAndWhatWasFound()
    {
        var today = AddWithSegments("Heute", Now.AddHours(-2), Seg(Track.Others, 64_000, "Die Lizenzabteilung prüft"));
        var yesterday = Add("Review", new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
        Meetings.SetSummary(yesterday, "Offene Lizenzfrage");
        Add("Lizenzen 2027", new DateTimeOffset(2026, 12, 5, 9, 0, 0, TimeSpan.Zero));

        Type("lizenz");

        var hits = Search.Hits.ToDictionary(hit => hit.Location);
        CollectionAssert.AreEquivalent(new[] { "Heute · 00:01:04 · Andere", "Mo., 7. Dez. · Zusammenfassung", "Sa., 5. Dez. · Titel" }, hits.Keys.ToArray());
        var segment = hits["Heute · 00:01:04 · Andere"];
        Assert.AreEqual("Heute", segment.Title);
        Assert.AreEqual(today, segment.Meeting.Id);
        Assert.AreEqual("Die Lizenzabteilung prüft", segment.Snippet);
        CollectionAssert.AreEqual(new[] { new TextRange(4, 6) }, segment.Highlights.ToArray());
        Assert.AreEqual("SearchHit_" + Search.Hits.IndexOf(segment), segment.AutomationId);
    }

    [TestMethod]
    public void ClickingASegmentHitOpensTheMeetingAtTheSectionAndMarksTheQuery()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Guten Morgen"), Seg(Track.Others, 5000, "Die Freigabe liegt bei der Lizenzabteilung."));
        Meetings.MarkDone(id, Now);
        var late = Segments.GetByMeeting(id)[1];
        var audio = new MeetingAudio(ProfileFolder, id);
        Directory.CreateDirectory(audio.Folder);
        File.WriteAllText(audio.Compressed, "x");
        Type("lizenz");

        Search.OpenCommand.Execute(Search.Hits.Single());

        var (target, parameter) = Navigation.Visited.Last();
        Assert.AreEqual(NavigationTarget.Meeting, target);
        Assert.AreEqual(id, ((Meeting)parameter!).Id);
        var viewModel = Open(id);
        Assert.AreEqual(late.Id, viewModel.JumpSegmentId);
        Assert.IsTrue(viewModel.Lines.Single(line => line.Id == late.Id).IsSelected);
        CollectionAssert.AreEqual(new[] { new TextRange(27, 6) }, viewModel.Lines.Single(line => line.Id == late.Id).Highlights.ToArray());
        Assert.IsEmpty(viewModel.Lines.Single(line => line.Id != late.Id).Highlights);
    }

    [TestMethod]
    public void ClickingASummaryHitJumpsToNoSection()
    {
        var id = Add("Review", Now);
        Meetings.SetSummary(id, "Offene Lizenzfrage");
        Type("lizenz");

        Search.OpenCommand.Execute(Search.Hits.Single());

        Assert.IsNull(Open(id).JumpSegmentId);
    }

    [TestMethod]
    public void TheJumpIsUsedOnlyOnce()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        Type("lizenz");
        Search.OpenCommand.Execute(Search.Hits.Single());

        Assert.IsNotNull(Open(id).JumpSegmentId);
        Assert.IsNull(Open(id).JumpSegmentId);
    }

    [TestMethod]
    public void MarksTheQueryInTheTitleAndInTheOpenMeeting()
    {
        var id = AddWithSegments("Lizenzen 2027", Now, Seg(Track.Me, 0, "Wir klären die Lizenz"));
        var viewModel = Open(id);

        Type("lizenz");

        CollectionAssert.AreEqual(new[] { new TextRange(0, 6) }, viewModel.TitleHighlights.ToArray());
        CollectionAssert.AreEqual(new[] { new TextRange(15, 6) }, viewModel.Lines.Single().Highlights.ToArray());
    }

    [TestMethod]
    public void ClearingTheFieldShowsTheListAgainAndRemovesTheMarksButStaysInTheMeeting()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        var viewModel = Open(id);
        Type("lizenz");
        var visited = Navigation.Visited.Count;

        Search.Query = string.Empty;

        Assert.IsFalse(Search.IsActive);
        Assert.IsEmpty(Search.Hits);
        Assert.IsEmpty(viewModel.Lines.Single().Highlights);
        Assert.IsEmpty(viewModel.TitleHighlights);
        Assert.HasCount(visited, Navigation.Visited);
    }

    [TestMethod]
    public void ClearCommandEmptiesTheField()
    {
        AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        Type("lizenz");

        Search.ClearCommand.Execute(null);

        Assert.AreEqual(string.Empty, Search.Query);
        Assert.IsFalse(Search.IsActive);
    }

    [TestMethod]
    public void KeepsTheHitListWhenAMeetingChangesWithoutChangingTheResult()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"), Seg(Track.Others, 5000, "Lizenz geklärt"));
        Type("lizenz");
        var before = Search.Hits.ToList();
        var changes = 0;
        Search.Hits.CollectionChanged += (_, _) => changes++;

        Queue.Raise(id);

        Assert.AreEqual(0, changes);
        CollectionAssert.AreEqual(before, Search.Hits.ToList());
        Assert.IsTrue(before.Zip(Search.Hits).All(pair => ReferenceEquals(pair.First, pair.Second)));
    }

    [TestMethod]
    public void RefreshReplacesTheHitsWhenTheResultChanged()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        Type("lizenz");

        Segments.Replace(id, [Seg(Track.Me, 0, "Lizenz offen"), Seg(Track.Others, 5000, "Lizenz geklärt")]);
        Queue.Raise(id);

        Assert.HasCount(2, Search.Hits);
    }

    [TestMethod]
    public void RefreshSearchesOnceEvenWhileTheWaitIsRunning()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        Type("lizenz");
        SearchCalls.Queries.Clear();

        Search.Query = "lizenz offen";
        Queue.Raise(id);
        Time.Advance(Pause);

        CollectionAssert.AreEqual(new[] { "lizenz offen" }, SearchCalls.Queries);
    }

    [TestMethod]
    public void ReloadsTheHitsWhenAMeetingChangesDuringTheSearch()
    {
        AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        Type("lizenz");
        var other = AddWithSegments("Review", Now, Seg(Track.Me, 0, "Lizenz geklärt"));

        Queue.Raise(other);

        Assert.AreEqual("2 Treffer in 2 Meetings", Search.SummaryText);
    }

    [TestMethod]
    public void DoesNotSearchOnMeetingChangedWithoutASearch()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));

        Queue.Raise(id);

        Assert.IsEmpty(SearchCalls.Queries);
    }

    [TestMethod]
    public void ReloadsTheHitsAfterTheTitleIsEdited()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        var viewModel = Open(id);
        Type("lizenz");

        viewModel.BeginEditTitleCommand.Execute(null);
        viewModel.TitleEdit = "Lizenzplanung";
        viewModel.CommitTitleCommand.Execute(null);

        Assert.AreEqual("2 Treffer in 1 Meeting", Search.SummaryText);
    }

    [TestMethod]
    public void ReloadsTheHitsAfterTheSummaryIsEdited()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        var viewModel = Open(id);
        Type("lizenz");

        viewModel.SummaryEdit.BeginCommand.Execute(null);
        viewModel.SummaryEdit.Text = "Lizenzfrage";
        viewModel.SummaryEdit.SaveCommand.Execute(null);

        Assert.AreEqual("2 Treffer in 1 Meeting", Search.SummaryText);
    }

    [TestMethod]
    public void ReloadsTheHitsAfterTheTranscriptIsEdited()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        var viewModel = Open(id);
        Type("lizenz");

        viewModel.TranscriptEdit.BeginCommand.Execute(null);
        viewModel.TranscriptEdit.Entries.Single().Text = "Nichts";
        viewModel.TranscriptEdit.SaveCommand.Execute(null);

        Assert.AreEqual("Keine Treffer für ‚lizenz‘.", Search.NoResultsText);
    }

    [TestMethod]
    public async Task ReloadsTheHitsAfterTheMeetingIsDeleted()
    {
        var id = AddWithSegments("Planung", Now, Seg(Track.Me, 0, "Lizenz offen"));
        var viewModel = Open(id);
        Type("lizenz");
        Dialogs.ConfirmDelete = true;

        await viewModel.DeleteCommand.ExecuteAsync(null);

        Assert.IsTrue(Search.ShowNoResults);
    }

    [TestMethod]
    public void IgnoresMeetingsThatAreStillRecording()
    {
        Add("Lizenz-Call", Now, MeetingStatus.Recording);

        Type("lizenz");

        Assert.IsTrue(Search.ShowNoResults);
    }
}
