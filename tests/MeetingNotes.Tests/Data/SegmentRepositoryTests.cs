using MeetingNotes.Core.Model;

namespace MeetingNotes.Tests.Data;

[TestClass]
public sealed class SegmentRepositoryTests : DataTestBase
{
    [TestMethod]
    public void SegmentsComeSortedByStartRegardlessOfTrackAndInsertOrder()
    {
        var id = MeetingWithSegments(
            "Planung",
            Day1,
            Seg(Track.Others, 5000, "c"),
            Seg(Track.Me, 1000, "a"),
            Seg(Track.Others, 3000, "b"));

        var segments = Segments.GetByMeeting(id);

        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, segments.Select(s => s.Text).ToArray());
        CollectionAssert.AreEqual(new[] { Track.Me, Track.Others, Track.Others }, segments.Select(s => s.Track).ToArray());
        Assert.IsTrue(segments.All(s => s.MeetingId == id));
    }

    [TestMethod]
    public void ReplaceDropsPreviousSegments()
    {
        var id = MeetingWithSegments("Planung", Day1, Seg(Track.Me, 0, "alt"));

        Segments.Replace(id, [Seg(Track.Me, 0, "neu")]);

        CollectionAssert.AreEqual(new[] { "neu" }, Segments.GetByMeeting(id).Select(s => s.Text).ToArray());
    }

    [TestMethod]
    public void FirstWithoutTextIsEarliestSegmentWithNullText()
    {
        var id = MeetingWithSegments(
            "Planung",
            Day1,
            Seg(Track.Me, 0, "fertig"),
            Seg(Track.Others, 4000, null),
            Seg(Track.Me, 2000, null),
            Seg(Track.Me, 6000, ""));

        Assert.AreEqual(2000, Segments.FirstWithoutText(id)!.StartMs);

        foreach (var segment in Segments.GetByMeeting(id).Where(s => s.Text is null))
        {
            Segments.SetText(segment.Id, "");
        }

        Assert.IsNull(Segments.FirstWithoutText(id));
    }

    [TestMethod]
    public void AddAppendsToExistingSegmentsAndReturnsIds()
    {
        var id = MeetingWithSegments("Planung", Day1, Seg(Track.Me, 0, "a"));

        var added = Segments.Add(id, [Seg(Track.Others, 2000, "b"), Seg(Track.Me, 4000, "c")]);

        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, Segments.GetByMeeting(id).Select(s => s.Text).ToArray());
        CollectionAssert.AreEqual(new[] { "b", "c" }, added.Select(s => s.Text).ToArray());
        Assert.IsTrue(added.All(s => s.Id > 0 && s.MeetingId == id));
        CollectionAssert.AreEqual(
            added.Select(s => s.Id).ToArray(),
            Segments.GetByMeeting(id).Skip(1).Select(s => s.Id).ToArray());
    }

    [TestMethod]
    public void SetSpeakerIsReturnedAndReplaceKeepsGivenSpeaker()
    {
        var id = MeetingWithSegments("Planung", Day1, Seg(Track.Others, 0, "a"));
        var speaker = Speakers.Create(id, null, null);
        var segmentId = Segments.GetByMeeting(id).Single().Id;

        Segments.SetSpeaker(segmentId, speaker.Id);

        Assert.AreEqual(speaker.Id, Segments.GetByMeeting(id).Single().SpeakerId);

        Segments.Replace(id, [Seg(Track.Others, 0, "b") with { SpeakerId = speaker.Id }]);

        Assert.AreEqual(speaker.Id, Segments.GetByMeeting(id).Single().SpeakerId);
    }
}
