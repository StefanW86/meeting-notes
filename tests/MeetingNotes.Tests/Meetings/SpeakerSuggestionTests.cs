using MeetingNotes.Core.Model;
using MeetingNotes.Core.Processing;

namespace MeetingNotes.Tests.Meetings;

[TestClass]
public sealed class SpeakerSuggestionTests : MeetingsTestBase
{
    private static readonly float[] Voice = [1f, 0f];

    private long _meeting;
    private long _speaker;
    private long _segment;

    [TestInitialize]
    public void CreateMeetingWithSuggestion()
    {
        _meeting = Add("Planung", Now.AddHours(-1));
        Segments.Replace(_meeting, [Seg(Track.Others, 5000, "Hallo"), Seg(Track.Others, 9000, "Guten Tag")]);
        _speaker = Speakers.Create(_meeting, null, Voice).Id;
        foreach (var segment in Segments.GetByMeeting(_meeting))
        {
            Segments.SetSpeaker(segment.Id, _speaker);
        }

        _segment = Segments.GetByMeeting(_meeting)[0].Id;
        Speakers.SetSuggestion(_speaker, "Anna");
    }

    [TestMethod]
    public void LineShowsTheSuggestionWithAQuestionMark()
    {
        var line = Open(_meeting).Lines[0];

        Assert.AreEqual("Anna?", line.SpeakerLabel);
        Assert.AreEqual("Anna", line.SuggestedName);
        Assert.IsTrue(line.HasSuggestion);
        Assert.AreEqual("Sprecher 1", line.Speaker);
    }

    [TestMethod]
    public async Task ExportCopyAndSummaryKeepTheNumberedSpeaker()
    {
        var viewModel = Open(_meeting);

        var copying = viewModel.CopyTranscriptCommand.ExecuteAsync(null);
        Time.Advance(TimeSpan.FromSeconds(2));
        await copying;

        Assert.AreEqual("**[00:00:05] Sprecher 1:** Hallo\n\n**[00:00:09] Sprecher 1:** Guten Tag", Clipboard.Text);
        var formatted = TranscriptFormatter.Format(Segments.GetByMeeting(_meeting), ResxStrings.Instance, Speakers.GetByMeeting(_meeting), Persons.GetAll());
        Assert.AreEqual("[00:00:05] Sprecher 1: Hallo\n[00:00:09] Sprecher 1: Guten Tag", formatted);
    }

    [TestMethod]
    public void NothingIsCreatedBeforeTheConfirmation()
    {
        Open(_meeting);

        Assert.IsEmpty(Persons.GetAll());
        Assert.IsEmpty(Persons.GetVoiceprints());
    }

    [TestMethod]
    public void ConfirmingAssignsThePersonToAllSectionsOfTheSpeakerWithItsVoiceprint()
    {
        var viewModel = Open(_meeting);

        viewModel.ConfirmSpeaker(_segment);

        CollectionAssert.AreEqual(new[] { "Anna", "Anna" }, viewModel.Lines.Select(line => line.SpeakerLabel).ToArray());
        Assert.IsFalse(viewModel.Lines[0].HasSuggestion);
        Assert.IsNull(Speakers.GetByMeeting(_meeting).Single().SuggestedName);
        Assert.AreEqual(Persons.FindByName("Anna")!.Id, Persons.GetVoiceprints().Single().PersonId);
    }

    [TestMethod]
    public void PickerOfASpeakerWithASuggestionStartsWithItsName()
    {
        Assert.AreEqual("Anna", Open(_meeting).OpenSpeakerPicker(_segment).Name);
    }
}
