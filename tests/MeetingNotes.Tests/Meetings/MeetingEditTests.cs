using System.Text.Json;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;

namespace MeetingNotes.Tests.Meetings;

[TestClass]
public sealed class MeetingEditTests : MeetingsTestBase
{
    private const string Summary = "## Entscheidungen\n- A";

    private long AddDone()
    {
        var id = Add("Sprint-Planung", Now.AddHours(-2));
        Segments.Replace(id, [Seg(Track.Me, 1000, "Guten Tag"), Seg(Track.Others, 5000, "Hallo"), Seg(Track.Me, 9000, "Drittens")]);
        Meetings.SetSummary(id, Summary);
        return id;
    }

    private void EnqueueSummary(string text) => Stub.Enqueue(
        "/v1/responses", 200, JsonSerializer.Serialize(new { output = new[] { new { type = "message", content = new[] { new { type = "output_text", text } } } } }));

    private IReadOnlyList<string?> StoredTexts(long id) => [.. Segments.GetByMeeting(id).Select(segment => segment.Text)];

    [TestMethod]
    public void SavingTheTranscriptWritesAllSectionsAndDropsEmptiedOnesFromTheView()
    {
        var id = AddDone();
        var viewModel = Open(id);

        viewModel.TranscriptEdit.BeginCommand.Execute(null);
        viewModel.TranscriptEdit.Entries[0].Text = "Guten Tag zusammen";
        viewModel.TranscriptEdit.Entries[1].Text = "Hallo zusammen";
        viewModel.TranscriptEdit.Entries[2].Text = string.Empty;
        viewModel.TranscriptEdit.SaveCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { "Guten Tag zusammen", "Hallo zusammen", string.Empty }, StoredTexts(id).ToArray());
        CollectionAssert.AreEqual(new[] { "Guten Tag zusammen", "Hallo zusammen" }, viewModel.Lines.Select(line => line.Text).ToArray());
        Assert.IsFalse(viewModel.TranscriptEdit.IsEditing);
    }

    [TestMethod]
    public void CancellingTheTranscriptEditDiscardsEverything()
    {
        var id = AddDone();
        var viewModel = Open(id);
        viewModel.TranscriptEdit.BeginCommand.Execute(null);
        viewModel.TranscriptEdit.Entries[0].Text = "anders";
        Assert.IsTrue(viewModel.HasUnsavedChanges);

        viewModel.TranscriptEdit.CancelCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { "Guten Tag", "Hallo", "Drittens" }, StoredTexts(id).ToArray());
        CollectionAssert.AreEqual(new[] { "Guten Tag", "Hallo", "Drittens" }, viewModel.Lines.Select(line => line.Text).ToArray());
        viewModel.TranscriptEdit.BeginCommand.Execute(null);
        Assert.AreEqual("Guten Tag", viewModel.TranscriptEdit.Entries[0].Text);
    }

    [TestMethod]
    public async Task EditedSummaryAsksBeforeItIsReplacedAndRegeneratingClearsTheEditedFlag()
    {
        var id = AddDone();
        var viewModel = Open(id);
        viewModel.SummaryEdit.BeginCommand.Execute(null);
        Assert.AreEqual(Summary, viewModel.SummaryEdit.Text);
        viewModel.SummaryEdit.Text = "## Von Hand";
        viewModel.SummaryEdit.SaveCommand.Execute(null);
        Assert.AreEqual("## Von Hand", viewModel.Summary);
        Assert.IsTrue(Meetings.Get(id)!.SummaryEdited);
        EnqueueSummary("## Kurzfassung\nNeu");
        Dialogs.ConfirmRegenerate = true;

        await viewModel.RegenerateSummaryCommand.ExecuteAsync(null);

        Assert.AreEqual(1, Dialogs.RegeneratePrompts);
        Assert.AreEqual("## Kurzfassung\nNeu", viewModel.Summary);
        Assert.AreEqual("## Kurzfassung\nNeu", Meetings.Get(id)!.Summary);
        Assert.IsFalse(Meetings.Get(id)!.SummaryEdited);
        Assert.IsFalse(viewModel.IsRegenerating);
    }

    [TestMethod]
    public async Task DecliningTheQuestionKeepsTheEditedSummary()
    {
        var id = AddDone();
        Meetings.SetSummary(id, "## Von Hand", edited: true);
        var viewModel = Open(id);
        Dialogs.ConfirmRegenerate = false;

        await viewModel.RegenerateSummaryCommand.ExecuteAsync(null);

        Assert.AreEqual(1, Dialogs.RegeneratePrompts);
        Assert.IsEmpty(Stub.Requests);
        Assert.AreEqual("## Von Hand", viewModel.Summary);
    }

    [TestMethod]
    public async Task RegeneratingSendsTheCorrectedTranscriptAndTheCurrentInstructionWithoutAsking()
    {
        var id = AddDone();
        var viewModel = Open(id);
        viewModel.TranscriptEdit.BeginCommand.Execute(null);
        viewModel.TranscriptEdit.Entries[1].Text = "Korrigierter Satz";
        viewModel.TranscriptEdit.SaveCommand.Execute(null);
        EnqueueSummary("## Neu");

        await viewModel.RegenerateSummaryCommand.ExecuteAsync(null);

        Assert.AreEqual(0, Dialogs.RegeneratePrompts);
        var request = Assert.ContainsSingle(Stub.Requests);
        using var body = JsonDocument.Parse(request.Body);
        Assert.AreEqual(SettingsDefaults.SummaryPrompt, body.RootElement.GetProperty("instructions").GetString());
        Assert.AreEqual(
            "[00:00:01] Ich: Guten Tag\n[00:00:05] Andere: Korrigierter Satz\n[00:00:09] Ich: Drittens",
            body.RootElement.GetProperty("input").GetString());
    }

    [TestMethod]
    public async Task FailedRegeneratingKeepsTheSummaryAndNamesTheCause()
    {
        var id = AddDone();
        var viewModel = Open(id);
        Stub.Enqueue("/v1/responses", 500);

        await viewModel.RegenerateSummaryCommand.ExecuteAsync(null);

        Assert.AreEqual(Summary, viewModel.Summary);
        Assert.AreEqual(Summary, Meetings.Get(id)!.Summary);
        Assert.AreEqual("OpenAI hat einen Fehler gemeldet.", viewModel.SummaryError);
        Assert.IsFalse(viewModel.IsRegenerating);
    }

    [TestMethod]
    public void RegeneratingCopyingAndExportingAreOffWhileEditing()
    {
        var viewModel = Open(AddDone());
        Assert.IsTrue(viewModel.RegenerateSummaryCommand.CanExecute(null));
        Assert.IsTrue(viewModel.CopyBothCommand.CanExecute(null));
        Assert.IsTrue(viewModel.ExportCommand.CanExecute(null));

        viewModel.SummaryEdit.BeginCommand.Execute(null);

        Assert.IsFalse(viewModel.RegenerateSummaryCommand.CanExecute(null));
        Assert.IsFalse(viewModel.CopyBothCommand.CanExecute(null));
        Assert.IsFalse(viewModel.ExportCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task CopyingBothPutsMarkdownAndHtmlOnTheClipboardAndShowsCopiedForTwoSeconds()
    {
        var viewModel = Open(AddDone());

        var copying = viewModel.CopyBothCommand.ExecuteAsync(null);

        Assert.AreEqual(
            "# Sprint-Planung\n\nDienstag, 8. Dezember 2026 · 10:00–10:52\n\n## Zusammenfassung\n\n### Entscheidungen\n- A\n\n## Transkript\n\n"
            + "**[00:00:01] Ich:** Guten Tag\n\n**[00:00:05] Andere:** Hallo\n\n**[00:00:09] Ich:** Drittens",
            Clipboard.Text);
        StringAssert.Contains(Clipboard.Html, "<h2>");
        StringAssert.Contains(Clipboard.Html, "<strong>");
        Assert.IsTrue(viewModel.IsCopied);
        Time.Advance(TimeSpan.FromSeconds(2));
        await copying;
        Assert.IsFalse(viewModel.IsCopied);
    }

    [TestMethod]
    public async Task CopyingTheSummaryPutsItsMarkdownOnTheClipboard()
    {
        var viewModel = Open(AddDone());

        var copying = viewModel.CopySummaryCommand.ExecuteAsync(null);
        Time.Advance(TimeSpan.FromSeconds(2));
        await copying;

        Assert.AreEqual(Summary, Clipboard.Text);
    }

    [TestMethod]
    public async Task ExportWritesUtf8WithTheSuggestedName()
    {
        var viewModel = Open(AddDone());
        var path = Path.Combine(ProfileFolder, "export.md");
        SaveDialog.Path = path;

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.AreEqual("2026-12-08 Sprint-Planung.md", SaveDialog.SuggestedName);
        StringAssert.StartsWith(File.ReadAllText(path, System.Text.Encoding.UTF8), "# Sprint-Planung\n\nDienstag, 8. Dezember 2026 · 10:00–10:52");
        Assert.IsNull(viewModel.ExportError);
    }

    [TestMethod]
    public async Task CancelledExportDialogWritesNothing()
    {
        var viewModel = Open(AddDone());
        SaveDialog.Path = null;

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.IsNull(viewModel.ExportError);
        Assert.IsEmpty(Directory.GetFiles(ProfileFolder, "*.md"));
    }

    [TestMethod]
    public async Task UnwritablePathShowsAnErrorWithThePath()
    {
        var viewModel = Open(AddDone());
        var path = Path.Combine(ProfileFolder, "gibt-es-nicht", "export.md");
        SaveDialog.Path = path;

        await viewModel.ExportCommand.ExecuteAsync(null);

        StringAssert.Contains(viewModel.ExportError, path);
    }

    [TestMethod]
    public async Task LeavingAsksOnlyWithUnsavedChanges()
    {
        var viewModel = Open(AddDone());
        Assert.IsTrue(await viewModel.ConfirmLeaveAsync());
        Assert.AreEqual(0, Dialogs.DiscardPrompts);

        viewModel.SummaryEdit.BeginCommand.Execute(null);
        viewModel.SummaryEdit.Text = "geändert";
        Dialogs.ConfirmDiscard = false;
        Assert.IsFalse(await viewModel.ConfirmLeaveAsync());
        Assert.IsTrue(viewModel.SummaryEdit.IsEditing);

        Dialogs.ConfirmDiscard = true;
        Assert.IsTrue(await viewModel.ConfirmLeaveAsync());
        Assert.AreEqual(2, Dialogs.DiscardPrompts);
        Assert.IsFalse(viewModel.HasUnsavedChanges);
    }

    [TestMethod]
    public async Task CopyingTheTranscriptNamesThePersonAndTheNumberedSpeaker()
    {
        var id = Add("Mit Sprechern", Now.AddHours(-2));
        var anna = Persons.Create("Anna");
        var first = Speakers.Create(id, anna, null);
        var second = Speakers.Create(id, null, null);
        Segments.Replace(id, [new Segment(0, id, Track.Others, 5000, 6000, "Hallo", first.Id), new Segment(0, id, Track.Others, 9000, 10_000, "Guten Tag", second.Id), Seg(Track.Others, 12_000, "Wer?")]);
        var viewModel = Open(id);

        var copying = viewModel.CopyTranscriptCommand.ExecuteAsync(null);
        Time.Advance(TimeSpan.FromSeconds(2));
        await copying;

        Assert.AreEqual("**[00:00:05] Anna:** Hallo\n\n**[00:00:09] Sprecher 2:** Guten Tag\n\n**[00:00:12] Andere:** Wer?", Clipboard.Text);
    }

    [TestMethod]
    public async Task CopyingTheTranscriptPutsOnlyTheTranscriptOnTheClipboard()
    {
        var viewModel = Open(AddDone());

        var copying = viewModel.CopyTranscriptCommand.ExecuteAsync(null);
        Time.Advance(TimeSpan.FromSeconds(2));
        await copying;

        Assert.AreEqual("**[00:00:01] Ich:** Guten Tag\n\n**[00:00:05] Andere:** Hallo\n\n**[00:00:09] Ich:** Drittens", Clipboard.Text);
    }

    [TestMethod]
    public void CopyingTheSummaryIsOffWithoutSummaryAndTheTranscriptOffWithoutText()
    {
        var id = AddDone();
        Meetings.SetSummary(id, string.Empty);
        var withoutSummary = Open(id);
        Assert.IsFalse(withoutSummary.CopySummaryCommand.CanExecute(null));
        Assert.IsTrue(withoutSummary.CopyTranscriptCommand.CanExecute(null));
        Assert.IsTrue(withoutSummary.CopyBothCommand.CanExecute(null));

        Segments.Replace(id, [Seg(Track.Me, 1000, string.Empty)]);
        Meetings.SetSummary(id, Summary);
        var withoutText = Open(id);
        Assert.IsTrue(withoutText.CopySummaryCommand.CanExecute(null));
        Assert.IsFalse(withoutText.CopyTranscriptCommand.CanExecute(null));
        Assert.IsTrue(withoutText.CopyBothCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task EverythingButDeletingIsOffWhileTheSummaryIsRegenerated()
    {
        var viewModel = Open(AddDone());
        Stub.Enqueue("/v1/responses", 200, JsonSerializer.Serialize(new { output = new[] { new { type = "message", content = new[] { new { type = "output_text", text = "## Neu" } } } } }), delay: TimeSpan.FromMilliseconds(300));

        var regenerating = viewModel.RegenerateSummaryCommand.ExecuteAsync(null);

        Assert.IsTrue(viewModel.IsRegenerating);
        Assert.IsFalse(viewModel.CanEdit);
        Assert.IsFalse(viewModel.CanShare);
        Assert.IsFalse(viewModel.CopyBothCommand.CanExecute(null));
        Assert.IsFalse(viewModel.CopySummaryCommand.CanExecute(null));
        Assert.IsFalse(viewModel.CopyTranscriptCommand.CanExecute(null));
        Assert.IsFalse(viewModel.ExportCommand.CanExecute(null));
        Assert.IsFalse(viewModel.RegenerateSummaryCommand.CanExecute(null));
        await regenerating;
        Assert.IsTrue(viewModel.CanEdit);
        Assert.IsTrue(viewModel.CanShare);
        Assert.IsTrue(viewModel.CopyBothCommand.CanExecute(null));
        Assert.IsTrue(viewModel.ExportCommand.CanExecute(null));
        Assert.IsTrue(viewModel.RegenerateSummaryCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task DeletingDiscardsOpenEditsWithoutAskingAgain()
    {
        var id = AddDone();
        var viewModel = Open(id);
        viewModel.SummaryEdit.BeginCommand.Execute(null);
        viewModel.SummaryEdit.Text = "geändert";
        Dialogs.ConfirmDelete = true;
        Dialogs.ConfirmDiscard = false;

        await viewModel.DeleteCommand.ExecuteAsync(null);

        Assert.IsNull(Meetings.Get(id));
        Assert.IsFalse(viewModel.HasUnsavedChanges);
        Assert.IsFalse(viewModel.SummaryEdit.IsEditing);
        Assert.IsTrue(await viewModel.ConfirmLeaveAsync());
        Assert.AreEqual(0, Dialogs.DiscardPrompts);
    }
}
