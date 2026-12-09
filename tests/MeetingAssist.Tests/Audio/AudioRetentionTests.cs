using MeetingAssist.Core.Audio;
using MeetingAssist.Core.Model;

namespace MeetingAssist.Tests.Audio;

[TestClass]
public sealed class AudioRetentionTests
{
    private static readonly Meeting Processed = new(
        1, "Sprint", new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero), 0, MeetingStatus.Done, null, 0, null, null, false,
        new DateTimeOffset(2026, 12, 8, 10, 52, 0, TimeSpan.Zero), null);

    [TestMethod]
    public void DeletionIsTheProcessingTimePlusTheRetentionDays()
    {
        Assert.AreEqual(new DateTimeOffset(2027, 1, 7, 10, 52, 0, TimeSpan.Zero), AudioRetention.DeleteOn(Processed, 30));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 15, 10, 52, 0, TimeSpan.Zero), AudioRetention.DeleteOn(Processed, 7));
    }

    [TestMethod]
    public void MeetingNotProcessedHasNoDeletionDate() =>
        Assert.IsNull(AudioRetention.DeleteOn(Processed with { Status = MeetingStatus.Failed, ProcessedAt = null }, 30));
}
