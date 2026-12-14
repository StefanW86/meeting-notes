using MeetingNotes.Core.Model;
using MeetingNotes.Core.Processing;
using MeetingNotes.Tests.Meetings;

namespace MeetingNotes.Tests.Processing;

[TestClass]
public sealed class TranscriptFormatterTests
{
    [TestMethod]
    public void LinesCarryThePersonNameOrTheSpeakerNumber()
    {
        MeetingSpeaker[] speakers = [new(1, 1, 1, 7, null, null, 1), new(2, 1, 2, null, null, null, 1)];

        var transcript = TranscriptFormatter.Format(
            [
                new Segment(1, 1, Track.Others, 5000, 6000, "Hallo", 1),
                new Segment(2, 1, Track.Others, 9000, 10_000, "Guten Tag", 2),
                new Segment(3, 1, Track.Me, 12_000, 13_000, "Moin"),
            ],
            ResxStrings.Instance,
            speakers,
            [new Person(7, "Anna")]);

        Assert.AreEqual("[00:00:05] Anna: Hallo\n[00:00:09] Sprecher 2: Guten Tag\n[00:00:12] Ich: Moin", transcript);
    }
}
