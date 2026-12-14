using MeetingNotes.Core.People;
using MeetingNotes.Tests.Meetings;

namespace MeetingNotes.Tests.People;

[TestClass]
public sealed class PeopleViewModelTests : MeetingsTestBase
{
    [TestMethod]
    public void ItemsAreAlphabeticalWithTheirNumberOfMeetings()
    {
        var ben = Persons.Create("Ben");
        Persons.Create("anna");
        var clara = Persons.Create("Clara");
        SaysIn(ben, Add("M1", Now), Add("M2", Now));
        SaysIn(clara, Add("M3", Now));

        var people = Open();

        CollectionAssert.AreEqual(new[] { "anna", "Ben", "Clara" }, people.Items.Select(item => item.Name).ToArray());
        CollectionAssert.AreEqual(new[] { "Kein Meeting", "2 Meetings", "1 Meeting" }, people.Items.Select(item => item.MeetingsText).ToArray());
        Assert.IsTrue(people.Items.All(item => item.CanMerge));
    }

    [TestMethod]
    public void AloneAPersonCannotBeMerged()
    {
        Persons.Create("Anna");

        Assert.IsFalse(Open().Items.Single().CanMerge);
    }

    [TestMethod]
    public async Task RenameShowsTheNewName()
    {
        Persons.Create("Anna");
        var people = Open();
        Dialogs.PersonNameAnswer = "Bernd";

        await people.RenameCommand.ExecuteAsync(people.Items.Single());

        Assert.IsNull(Dialogs.PersonNameError);
        Assert.AreEqual("Bernd", people.Items.Single().Name);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("  ")]
    public async Task RenameToABlankNameIsRefusedWithAMessage(string name)
    {
        Persons.Create("Anna");
        var people = Open();
        Dialogs.PersonNameAnswer = name;

        await people.RenameCommand.ExecuteAsync(people.Items.Single());

        Assert.AreEqual("Bitte einen Namen eingeben.", Dialogs.PersonNameError);
        Assert.AreEqual("Anna", Persons.GetAll().Single().Name);
    }

    [TestMethod]
    [DataRow("Ben")]
    [DataRow("BEN")]
    public async Task RenameToATakenNameIsRefusedWithAMessage(string name)
    {
        Persons.Create("Anna");
        Persons.Create("Ben");
        var people = Open();
        Dialogs.PersonNameAnswer = name;

        await people.RenameCommand.ExecuteAsync(people.Items[0]);

        Assert.AreEqual("Diesen Namen gibt es schon.", Dialogs.PersonNameError);
        CollectionAssert.AreEqual(new[] { "Anna", "Ben" }, Persons.GetAll().Select(person => person.Name).ToArray());
    }

    [TestMethod]
    public async Task RenameMayChangeOnlyTheCaseOfTheOwnName()
    {
        Persons.Create("Anna");
        var people = Open();
        Dialogs.PersonNameAnswer = "ANNA";

        await people.RenameCommand.ExecuteAsync(people.Items.Single());

        Assert.IsNull(Dialogs.PersonNameError);
        Assert.AreEqual("ANNA", people.Items.Single().Name);
    }

    [TestMethod]
    public async Task MergeMovesTheMeetingsOfTheSourceToTheTargetCountingSharedOnesOnce()
    {
        var anna = Persons.Create("Anna");
        var ben = Persons.Create("Ben");
        var shared = Add("Geteilt", Now);
        SaysIn(anna, shared, Add("Nur Anna", Now));
        SaysIn(ben, shared, Add("Nur Ben", Now));
        var people = Open();
        Dialogs.MergeTargetId = ben;

        await people.MergeCommand.ExecuteAsync(people.Items.Single(item => item.Id == anna));

        CollectionAssert.AreEqual(new[] { ben }, Dialogs.MergeCandidates!.Select(person => person.Id).ToArray());
        Assert.AreEqual("Ben", people.Items.Single().Name);
        Assert.AreEqual("3 Meetings", people.Items.Single().MeetingsText);
    }

    [TestMethod]
    public async Task MergeWithoutATargetChangesNothing()
    {
        Persons.Create("Anna");
        Persons.Create("Ben");
        var people = Open();
        Dialogs.MergeTargetId = null;

        await people.MergeCommand.ExecuteAsync(people.Items[0]);

        Assert.HasCount(2, people.Items);
    }

    [TestMethod]
    public async Task DeleteAfterCancelChangesNothingAndAfterConfirmRemovesThePerson()
    {
        Persons.Create("Anna");
        var people = Open();

        Dialogs.ConfirmDeletePerson = false;
        await people.DeleteCommand.ExecuteAsync(people.Items.Single());
        Assert.HasCount(1, people.Items);

        Dialogs.ConfirmDeletePerson = true;
        await people.DeleteCommand.ExecuteAsync(people.Items.Single());
        Assert.IsEmpty(people.Items);
        Assert.IsEmpty(Persons.GetAll());
    }

    private void SaysIn(long personId, params long[] meetings)
    {
        foreach (var meeting in meetings)
        {
            Speakers.Create(meeting, personId, null);
        }
    }

    private PeopleViewModel Open() => new(Persons, ResxStrings.Instance, Dialogs);
}
