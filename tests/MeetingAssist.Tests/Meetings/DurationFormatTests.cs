using MeetingAssist.Core.Meetings;

namespace MeetingAssist.Tests.Meetings;

[TestClass]
public sealed class DurationFormatTests
{
    [TestMethod]
    [DataRow(52 * 60_000L, "52 Min")]
    [DataRow(72 * 60_000L, "1 Std 12 Min")]
    [DataRow(125 * 60_000L, "2 Std 05 Min")]
    [DataRow(40_000L, "1 Min")]
    public void FormatsMinutesAndHours(long durationMs, string expected) =>
        Assert.AreEqual(expected, DurationFormat.Format(ResxStrings.Instance, durationMs));
}
