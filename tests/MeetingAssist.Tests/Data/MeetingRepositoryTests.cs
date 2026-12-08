using MeetingAssist.Core.Model;

namespace MeetingAssist.Tests.Data;

[TestClass]
public sealed class MeetingRepositoryTests : DataTestBase
{
    [TestMethod]
    public void CreatedMeetingStartsAsRecordingWithDefaults()
    {
        var id = Meetings.Create("Planung", Day1);

        var meeting = Meetings.Get(id)!;
        Assert.AreEqual("Planung", meeting.Title);
        Assert.AreEqual(Day1, meeting.StartedAt);
        Assert.AreEqual(MeetingStatus.Recording, meeting.Status);
        Assert.IsNull(meeting.Error);
        Assert.IsNull(meeting.Summary);
    }

    [TestMethod]
    public void ListReturnsNewestFirst()
    {
        Meetings.Create("alt", Day1);
        Meetings.Create("neu", Day1.AddDays(2));
        Meetings.Create("mittel", Day1.AddDays(1));

        CollectionAssert.AreEqual(
            new[] { "neu", "mittel", "alt" },
            Meetings.List().Select(m => m.Title).ToArray());
    }

    [TestMethod]
    [DataRow(" ")]
    [DataRow("")]
    public void BlankTitleIsRejectedAndOldTitleStays(string title)
    {
        var id = Meetings.Create("Alt", Day1);

        Assert.IsFalse(Meetings.SetTitle(id, title));

        Assert.AreEqual("Alt", Meetings.Get(id)!.Title);
    }

    [TestMethod]
    public void NewTitleIsStored()
    {
        var id = Meetings.Create("Alt", Day1);

        Assert.IsTrue(Meetings.SetTitle(id, "Neu"));

        Assert.AreEqual("Neu", Meetings.Get(id)!.Title);
    }

    [TestMethod]
    public void StatusErrorAndSummaryAreStored()
    {
        var id = Meetings.Create("Planung", Day1);

        Meetings.SetStatus(id, MeetingStatus.Failed, ProcessingError.RateLimit);
        Meetings.SetSummary(id, "## Kurzfassung");

        var meeting = Meetings.Get(id)!;
        Assert.AreEqual(MeetingStatus.Failed, meeting.Status);
        Assert.AreEqual(ProcessingError.RateLimit, meeting.Error);
        Assert.AreEqual("## Kurzfassung", meeting.Summary);
    }

    [TestMethod]
    public void DurationIsStored()
    {
        var id = Meetings.Create("Planung", Day1);

        Meetings.SetDuration(id, 65_000);

        Assert.AreEqual(65_000, Meetings.Get(id)!.DurationMs);
    }

    [TestMethod]
    public void SettingStatusWithoutErrorClearsError()
    {
        var id = Meetings.Create("Planung", Day1);
        Meetings.SetStatus(id, MeetingStatus.Failed, ProcessingError.Network);

        Meetings.SetStatus(id, MeetingStatus.Queued);

        Assert.IsNull(Meetings.Get(id)!.Error);
    }
}
