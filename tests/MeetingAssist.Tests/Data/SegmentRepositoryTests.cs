using MeetingAssist.Core.Model;

namespace MeetingAssist.Tests.Data;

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
}
