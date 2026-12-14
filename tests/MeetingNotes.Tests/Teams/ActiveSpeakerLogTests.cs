using MeetingNotes.Core.Teams;

namespace MeetingNotes.Tests.Teams;

[TestClass]
public sealed class ActiveSpeakerLogTests
{
    private const long Meeting = 7;

    private readonly ActiveSpeakerLog _log = new();

    [TestMethod]
    public void NameInSixtyPercentOfTheProbesIsTheMajority()
    {
        AddProbes("Anna", "Anna", "Anna", "Ben", null);

        Assert.AreEqual("Anna", _log.Majority(Meeting, 0, 10_000));
    }

    [TestMethod]
    public void NameBelowSixtyPercentIsNoMajority()
    {
        AddProbes("Anna", "Anna", "Ben", "Ben", null);

        Assert.IsNull(_log.Majority(Meeting, 0, 10_000));
    }

    [TestMethod]
    public void OnlyProbesInsideTheRangeCount()
    {
        _log.Start(Meeting);
        _log.Add(TimeSpan.FromSeconds(1), "Ben");
        _log.Add(TimeSpan.FromSeconds(11), "Anna");
        _log.Add(TimeSpan.FromSeconds(13), "Anna");
        _log.Add(TimeSpan.FromSeconds(25), "Ben");

        Assert.AreEqual("Anna", _log.Majority(Meeting, 10_000, 20_000));
    }

    [TestMethod]
    public void NoProbesGiveNull()
    {
        _log.Start(Meeting);

        Assert.IsNull(_log.Majority(Meeting, 0, 10_000));
    }

    [TestMethod]
    public void AnotherMeetingAndTheTimeAfterTheStopHaveNoMajority()
    {
        AddProbes("Anna", "Anna", "Anna");

        Assert.IsNull(_log.Majority(Meeting + 1, 0, 10_000));

        _log.Stop();

        Assert.IsNull(_log.Majority(Meeting, 0, 10_000));
    }

    [TestMethod]
    public void NextRecordingStartsWithAnEmptyLog()
    {
        AddProbes("Anna", "Anna", "Anna");

        _log.Start(Meeting + 1);

        Assert.IsNull(_log.Majority(Meeting + 1, 0, 10_000));
    }

    [TestMethod]
    public void ProbesWithoutARecordingAreIgnored()
    {
        _log.Add(TimeSpan.FromSeconds(1), "Anna");
        _log.Start(Meeting);

        Assert.IsNull(_log.Majority(Meeting, 0, 10_000));
    }

    private void AddProbes(params string?[] names)
    {
        _log.Start(Meeting);
        for (var i = 0; i < names.Length; i++)
        {
            _log.Add(TimeSpan.FromSeconds(i + 1), names[i]);
        }
    }
}
