using MeetingNotes.Core.Meetings;
using MeetingNotes.Tests.Data;

namespace MeetingNotes.Tests.Meetings;

[TestClass]
public sealed class ParticipantsViewModelTests : DataTestBase
{
    private long _meeting;
    private ParticipantsViewModel _viewModel = null!;

    [TestInitialize]
    public void CreateViewModel()
    {
        _meeting = Meetings.Create("Eins", Day1);
        _viewModel = new ParticipantsViewModel(_meeting, Participants, Persons, ResxStrings.Instance);
    }

    [TestMethod]
    public void NameIsTrimmedAddedAndTheInputIsCleared()
    {
        _viewModel.NewName = " Anna ";

        _viewModel.AddCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { "Anna" }, _viewModel.Items.ToArray());
        CollectionAssert.AreEqual(new[] { "Anna" }, Participants.GetByMeeting(_meeting).ToArray());
        Assert.AreEqual(string.Empty, _viewModel.NewName);
        Assert.IsNull(_viewModel.Error);
    }

    [TestMethod]
    public void NameAlreadyInTheListIgnoringCaseIsRejected()
    {
        _viewModel.NewName = "Anna";
        _viewModel.AddCommand.Execute(null);

        _viewModel.NewName = "anna";
        _viewModel.AddCommand.Execute(null);

        Assert.AreEqual("Steht schon in der Liste.", _viewModel.Error);
        Assert.HasCount(1, _viewModel.Items);
    }

    [TestMethod]
    public void BlankNameIsRejectedAndTheErrorGoesWithTheNextGoodName()
    {
        _viewModel.NewName = "  ";
        _viewModel.AddCommand.Execute(null);

        Assert.AreEqual("Bitte einen Namen eingeben.", _viewModel.Error);

        _viewModel.NewName = "Ben";
        _viewModel.AddCommand.Execute(null);

        Assert.IsNull(_viewModel.Error);
    }

    [TestMethod]
    public void RemoveTakesTheNameOutOfTheListAndTheMeeting()
    {
        _viewModel.NewName = "Anna";
        _viewModel.AddCommand.Execute(null);

        _viewModel.RemoveCommand.Execute("Anna");

        Assert.IsEmpty(_viewModel.Items);
        Assert.IsEmpty(Participants.GetByMeeting(_meeting));
    }

    [TestMethod]
    public void SuggestionsAreThePersonsWhoAreNoParticipantsYetFilteredByTheInput()
    {
        Persons.Create("Anna Beispiel");
        Persons.Create("Ben Test");
        Persons.Create("Clara Test");
        _viewModel.NewName = "Ben Test";
        _viewModel.AddCommand.Execute(null);

        CollectionAssert.AreEquivalent(new[] { "Anna Beispiel", "Clara Test" }, _viewModel.Suggestions.ToArray());

        _viewModel.NewName = "cla";

        CollectionAssert.AreEqual(new[] { "Clara Test" }, _viewModel.Suggestions.ToArray());
    }

    [TestMethod]
    public void SuggestionsIgnoreTheCaseOfNonAsciiLetters()
    {
        Persons.Create("Özlem Test");
        Persons.Create("Ben Test");
        _viewModel.NewName = "özlem test";
        _viewModel.AddCommand.Execute(null);

        _viewModel.NewName = "ÖZ";
        CollectionAssert.AreEqual(Array.Empty<string>(), _viewModel.Suggestions.ToArray());

        _viewModel.NewName = "";
        _viewModel.NewName = "be";
        CollectionAssert.AreEqual(new[] { "Ben Test" }, _viewModel.Suggestions.ToArray());
    }

    [TestMethod]
    public void RefreshShowsNamesStoredBehindTheBack()
    {
        Participants.Add(_meeting, "Anna");

        _viewModel.Refresh();

        CollectionAssert.AreEqual(new[] { "Anna" }, _viewModel.Items.ToArray());
    }
}
