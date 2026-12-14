using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;

namespace MeetingNotes.Tests.Meetings;

[TestClass]
public sealed class SpeakerNamesTests
{
    private static readonly MeetingSpeaker[] Speakers =
    [
        new(1, 1, 1, 7, null, null, 1),
        new(2, 1, 2, null, null, null, 1),
    ];

    private static readonly Person[] Persons = [new(7, "Anna")];

    [TestMethod]
    public void NameIsMeTheirPersonTheirNumberOrOthers()
    {
        Assert.AreEqual("Ich", Name(Track.Me, null));
        Assert.AreEqual("Anna", Name(Track.Others, 1));
        Assert.AreEqual("Sprecher 2", Name(Track.Others, 2));
        Assert.AreEqual("Andere", Name(Track.Others, null));
    }

    private static string Name(Track track, long? speakerId) =>
        SpeakerNames.Get(ResxStrings.Instance, new Segment(1, 1, track, 0, 1000, "x", speakerId), Speakers, Persons);
}
