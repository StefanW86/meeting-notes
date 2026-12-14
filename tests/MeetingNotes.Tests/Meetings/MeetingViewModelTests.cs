using MeetingNotes.Core.Model;
using MeetingNotes.Core.Navigation;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Tests.Meetings;

[TestClass]
public sealed class MeetingViewModelTests : MeetingsTestBase
{
    private long AddFailedWithFiveSegments()
    {
        var id = Add("Fehler", Now.AddHours(-2), MeetingStatus.Failed);
        Meetings.SetStatus(id, MeetingStatus.Failed, ProcessingError.Network);
        Meetings.SetRetry(id, 2, Now.AddMinutes(2));
        Segments.Replace(id, [Seg(Track.Me, 0, "a"), Seg(Track.Others, 2000, "b"), Seg(Track.Me, 4000, "c"), Seg(Track.Others, 6000, null), Seg(Track.Me, 8000, null)]);
        return id;
    }

    [TestMethod]
    public void FailedMeetingShowsCauseNextAttemptAndResumePoint()
    {
        var viewModel = Open(AddFailedWithFiveSegments());

        Assert.IsTrue(viewModel.ShowProcessing);
        var processing = viewModel.Processing!;
        Assert.AreEqual("OpenAI war nicht erreichbar.", processing.ErrorText);
        Assert.AreEqual("Nächster automatischer Versuch in 2 Minuten (Versuch 3 von 5).", processing.NextAttemptText);
        Assert.AreEqual("3 von 5 Abschnitten fertig; beim nächsten Versuch geht es mit Abschnitt 4 weiter.", processing.TranscriptionDetail);
        Assert.IsFalse(processing.ShowSettingsButton);
    }

    [TestMethod]
    public void FailedMeetingWithoutNextAttemptHasNoSentence()
    {
        var id = AddFailedWithFiveSegments();
        Meetings.SetRetry(id, 5, null);

        Assert.IsNull(Open(id).Processing!.NextAttemptText);
    }

    [TestMethod]
    [DataRow(ProcessingError.InvalidKey, true)]
    [DataRow(ProcessingError.MissingKey, true)]
    [DataRow(ProcessingError.Quota, false)]
    public void KeyProblemsOfferSettings(ProcessingError error, bool offered)
    {
        var id = Add("M", Now.AddHours(-1), MeetingStatus.Failed);
        Meetings.SetStatus(id, MeetingStatus.Failed, error);

        Assert.AreEqual(offered, Open(id).Processing!.ShowSettingsButton);
    }

    [TestMethod]
    public void RetryNowCallsTheQueue()
    {
        var id = AddFailedWithFiveSegments();
        var viewModel = Open(id);

        viewModel.RetryNowCommand.Execute(null);

        Assert.AreEqual(id, Assert.ContainsSingle(Queue.Retried));
    }

    [TestMethod]
    public void NextAttemptCountsDownWithTheClock()
    {
        var viewModel = Open(AddFailedWithFiveSegments());

        Time.Advance(TimeSpan.FromMinutes(1));

        StringAssert.Contains(viewModel.Processing!.NextAttemptText, "in 1 Minute ");
    }

    [TestMethod]
    public void SwitchesToResultWhenDone()
    {
        var id = Add("Fertig", Now.AddHours(-2), MeetingStatus.Summarizing);
        Segments.Replace(id, [Seg(Track.Others, 5000, "Hallo"), Seg(Track.Me, 1000, "Guten Tag"), Seg(Track.Me, 3000, "")]);
        var viewModel = Open(id);
        Assert.IsTrue(viewModel.ShowProcessing);

        Meetings.SetSummary(id, "## Kurzfassung");
        Meetings.MarkDone(id, Now);
        Queue.Raise(id);

        Assert.IsFalse(viewModel.ShowProcessing);
        Assert.IsTrue(viewModel.ShowResult);
        Assert.AreEqual("## Kurzfassung", viewModel.Summary);
        Assert.AreEqual("Dienstag, 8. Dezember 2026 · 10:00–10:52", viewModel.DateText);
        CollectionAssert.AreEqual(new[] { "00:00:01", "00:00:05" }, viewModel.Lines.Select(line => line.Time).ToArray());
        CollectionAssert.AreEqual(new[] { "Ich", "Andere" }, viewModel.Lines.Select(line => line.Speaker).ToArray());
        CollectionAssert.AreEqual(new[] { "Guten Tag", "Hallo" }, viewModel.Lines.Select(line => line.Text).ToArray());
    }

    [TestMethod]
    public void DoneWithoutSegmentsShowsNoSpeech()
    {
        var viewModel = Open(Add("Stille", Now.AddHours(-2)));

        Assert.IsTrue(viewModel.ShowNoSpeech);
        Assert.IsFalse(viewModel.ShowResult);
        Assert.IsFalse(viewModel.ShowProcessing);
    }

    [TestMethod]
    public void ConfirmedDeleteCancelsRemovesDataAndOpensTheNextMeeting()
    {
        var newer = Add("Neu", Now.AddHours(-1));
        var older = Add("Alt", Now.AddHours(-3));
        var audioFolder = new MeetingAudio(ProfileFolder, newer).Folder;
        Directory.CreateDirectory(audioFolder);
        File.WriteAllText(Path.Combine(audioFolder, "me.wav"), "x");
        List.Select(newer);
        Dialogs.ConfirmDelete = true;

        Open(newer).DeleteCommand.Execute(null);

        Assert.AreEqual("Neu", Dialogs.DeletePrompted);
        Assert.AreEqual(newer, Assert.ContainsSingle(Queue.Cancelled));
        Assert.IsNull(Meetings.Get(newer));
        Assert.IsFalse(Directory.Exists(audioFolder));
        var (target, parameter) = Assert.ContainsSingle(Navigation.Visited);
        Assert.AreEqual(NavigationTarget.Meeting, target);
        Assert.AreEqual(older, ((Meeting)parameter!).Id);
        Assert.AreEqual(older, List.Selected?.Id);
    }

    [TestMethod]
    public async Task DeleteWaitsForTheRunningProcessingBeforeItRemovesTheFolder()
    {
        var id = Add("M", Now.AddHours(-1), MeetingStatus.Transcribing);
        var audioFolder = new MeetingAudio(ProfileFolder, id).Folder;
        Directory.CreateDirectory(audioFolder);
        var processing = new TaskCompletionSource();
        Queue.Running = processing.Task;
        Dialogs.ConfirmDelete = true;
        var held = new FileStream(Path.Combine(audioFolder, "me.wav"), FileMode.Create, FileAccess.Write, FileShare.None);

        var delete = Open(id).DeleteCommand.ExecuteAsync(null);

        Assert.IsFalse(delete.IsCompleted);
        Assert.IsNotNull(Meetings.Get(id));
        Assert.IsTrue(Directory.Exists(audioFolder));
        await held.DisposeAsync();
        processing.SetResult();
        await delete;
        Assert.IsNull(Meetings.Get(id));
        Assert.IsFalse(Directory.Exists(audioFolder));
    }

    [TestMethod]
    public async Task DeleteDoesNotSwitchTheViewWhenAnotherMeetingIsShownByNow()
    {
        var deleted = Add("Weg", Now.AddHours(-1));
        var shown = Add("Offen", Now.AddHours(-3));
        List.Select(deleted);
        Dialogs.ConfirmDelete = true;
        var processing = new TaskCompletionSource();
        Queue.Running = processing.Task;
        var delete = Open(deleted).DeleteCommand.ExecuteAsync(null);
        List.Select(shown);

        processing.SetResult();
        await delete;

        Assert.IsEmpty(Navigation.Visited);
        Assert.AreEqual(shown, List.Selected?.Id);
        Assert.AreEqual(shown, Assert.ContainsSingle(List.Groups.SelectMany(group => group)).Id);
    }

    [TestMethod]
    public async Task DeleteThatCannotRemoveTheFolderStillSwitchesTheView()
    {
        var id = Add("M", Now.AddHours(-1));
        var audioFolder = new MeetingAudio(ProfileFolder, id).Folder;
        Directory.CreateDirectory(audioFolder);
        await using var locked = new FileStream(Path.Combine(audioFolder, "me.wav"), FileMode.Create, FileAccess.Write, FileShare.None);
        List.Select(id);
        Dialogs.ConfirmDelete = true;

        await Open(id).DeleteCommand.ExecuteAsync(null);

        Assert.IsNull(Meetings.Get(id));
        Assert.IsTrue(Directory.Exists(audioFolder));
        Assert.AreEqual((NavigationTarget.Empty, (object?)null), Assert.ContainsSingle(Navigation.Visited));
    }

    [TestMethod]
    public void DeletingTheLastMeetingShowsTheEmptyState()
    {
        var id = Add("Einzig", Now.AddHours(-1));
        List.Select(id);
        Dialogs.ConfirmDelete = true;

        Open(id).DeleteCommand.Execute(null);

        Assert.AreEqual((NavigationTarget.Empty, (object?)null), Assert.ContainsSingle(Navigation.Visited));
        Assert.IsTrue(List.IsEmpty);
    }

    [TestMethod]
    public void DeclinedDeleteChangesNothing()
    {
        var id = Add("Bleibt", Now.AddHours(-1));
        Dialogs.ConfirmDelete = false;

        Open(id).DeleteCommand.Execute(null);

        Assert.IsNotNull(Meetings.Get(id));
        Assert.IsEmpty(Queue.Cancelled);
        Assert.IsEmpty(Navigation.Visited);
    }

    [TestMethod]
    public void RenamingUpdatesViewAndList()
    {
        var id = Add("Alt", Now.AddHours(-1));
        List.Refresh();
        var viewModel = Open(id);

        viewModel.BeginEditTitleCommand.Execute(null);
        viewModel.TitleEdit = "Neu";
        viewModel.CommitTitleCommand.Execute(null);

        Assert.AreEqual("Neu", viewModel.Title);
        Assert.AreEqual("Neu", List.Groups.Single().Single().Title);
    }

    [TestMethod]
    public void BlankTitleIsRejected()
    {
        var id = Add("Alt", Now.AddHours(-1));
        var viewModel = Open(id);

        viewModel.BeginEditTitleCommand.Execute(null);
        viewModel.TitleEdit = "  ";
        viewModel.CommitTitleCommand.Execute(null);

        Assert.AreEqual("Alt", viewModel.Title);
        Assert.IsTrue(viewModel.IsEditingTitle);
    }

    [TestMethod]
    public void ParticipantsSummaryFollowsTheListFromNoneToTheNames()
    {
        var viewModel = Open(Add("Planung", Now.AddHours(-1)));
        Assert.AreEqual("Teilnehmer: keine", viewModel.ParticipantsSummary);

        viewModel.Participants.NewName = "Clara";
        viewModel.Participants.AddCommand.Execute(null);
        viewModel.Participants.NewName = "Anna";
        viewModel.Participants.AddCommand.Execute(null);

        Assert.AreEqual("Teilnehmer: Anna, Clara", viewModel.ParticipantsSummary);

        viewModel.Participants.RemoveCommand.Execute("Anna");
        viewModel.Participants.RemoveCommand.Execute("Clara");

        Assert.AreEqual("Teilnehmer: keine", viewModel.ParticipantsSummary);
    }
}
