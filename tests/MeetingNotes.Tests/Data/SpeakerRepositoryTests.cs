namespace MeetingNotes.Tests.Data;

[TestClass]
public sealed class SpeakerRepositoryTests : DataTestBase
{
    [TestMethod]
    public void SpeakersGetConsecutiveNumbersPerMeeting()
    {
        var m1 = Meetings.Create("Eins", Day1);
        var m2 = Meetings.Create("Zwei", Day1);

        Speakers.Create(m1, null, [1f, 0f]);
        Speakers.Create(m1, null, [0f, 1f]);
        Speakers.Create(m2, null, [1f, 0f]);

        CollectionAssert.AreEqual(new[] { 1, 2 }, Speakers.GetByMeeting(m1).Select(s => s.Number).ToArray());
        CollectionAssert.AreEqual(new[] { 1 }, Speakers.GetByMeeting(m2).Select(s => s.Number).ToArray());
    }

    [TestMethod]
    public void AddSampleStoresNormalisedWeightedMean()
    {
        var meeting = Meetings.Create("Eins", Day1);
        var speaker = Speakers.Create(meeting, null, [1f, 0f]);

        Speakers.AddSample(speaker.Id, [0f, 1f]);

        var stored = Speakers.GetByMeeting(meeting).Single();
        Assert.AreEqual(2, stored.SampleCount);
        Assert.AreEqual(0.70710678f, stored.Embedding![0], 1e-6f);
        Assert.AreEqual(0.70710678f, stored.Embedding![1], 1e-6f);
    }

    [TestMethod]
    public void AddSampleWeightsTheCentroidByTheNumberOfSamples()
    {
        var meeting = Meetings.Create("Eins", Day1);
        var speaker = Speakers.Create(meeting, null, [1f, 0f]);
        Speakers.AddSample(speaker.Id, [1f, 0f]);

        Speakers.AddSample(speaker.Id, [0f, 1f]);

        var stored = Speakers.GetByMeeting(meeting).Single();
        Assert.AreEqual(3, stored.SampleCount);
        Assert.AreEqual(0.8944272f, stored.Embedding![0], 1e-6f);
        Assert.AreEqual(0.4472136f, stored.Embedding![1], 1e-6f);
    }

    [TestMethod]
    public void DeletingAMeetingWithASpeakerWithoutEmbeddingRemovesTheSpeaker()
    {
        var meeting = Meetings.Create("Eins", Day1);
        Speakers.Create(meeting, null, null);

        Meetings.Delete(meeting);

        Assert.AreEqual(0L, Count("SELECT COUNT(*) FROM meeting_speakers"));
    }

    [TestMethod]
    public void AssignMovesTheVoiceprintAndUnassignRemovesIt()
    {
        var anna = Persons.Create("Anna");
        var ben = Persons.Create("Ben");
        var meeting = Meetings.Create("Eins", Day1);
        var speaker = Speakers.Create(meeting, null, [1f, 0f]);
        Speakers.SetSuggestion(speaker.Id, "Anna");

        Speakers.Assign(speaker.Id, anna);
        CollectionAssert.AreEqual(new[] { anna }, Persons.GetVoiceprints().Select(v => v.PersonId).ToArray());
        Assert.IsNull(Speakers.GetByMeeting(meeting).Single().SuggestedName);

        Speakers.Assign(speaker.Id, ben);
        CollectionAssert.AreEqual(new[] { ben }, Persons.GetVoiceprints().Select(v => v.PersonId).ToArray());

        Speakers.Unassign(speaker.Id);
        Assert.AreEqual(0, Persons.GetVoiceprints().Count);
        Assert.IsNull(Speakers.GetByMeeting(meeting).Single().PersonId);
    }

    [TestMethod]
    public void AddSampleAfterAssignUpdatesTheVoiceprintToo()
    {
        var anna = Persons.Create("Anna");
        var meeting = Meetings.Create("Eins", Day1);
        var speaker = Speakers.Create(meeting, null, [1f, 0f]);
        Speakers.Assign(speaker.Id, anna);

        Speakers.AddSample(speaker.Id, [0f, 1f]);

        var print = Persons.GetVoiceprints().Single();
        CollectionAssert.AreEqual(Speakers.GetByMeeting(meeting).Single().Embedding, print.Embedding);
        Assert.AreEqual(0.70710678f, print.Embedding[0], 1e-6f);
    }

    [TestMethod]
    public void AssignWithoutEmbeddingCreatesNoVoiceprint()
    {
        var anna = Persons.Create("Anna");
        var speaker = Speakers.Create(Meetings.Create("Eins", Day1), null, null);

        Speakers.Assign(speaker.Id, anna);

        Assert.AreEqual(0, Persons.GetVoiceprints().Count);
    }
}
