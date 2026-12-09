using MeetingAssist.Core.Processing;

namespace MeetingAssist.Tests.Processing;

[TestClass]
public sealed class RetryPolicyTests
{
    [TestMethod]
    [DataRow(1, 1)]
    [DataRow(2, 2)]
    [DataRow(3, 5)]
    [DataRow(4, 15)]
    public void WaitGrowsWithFailedAttempts(int failedAttempts, int minutes) =>
        Assert.AreEqual(TimeSpan.FromMinutes(minutes), RetryPolicy.Delay(failedAttempts, retryAfter: null));

    [TestMethod]
    public void NoAttemptFollowsTheFifthFailure() => Assert.IsNull(RetryPolicy.Delay(5, retryAfter: null));

    [TestMethod]
    public void LongerRetryAfterWins() =>
        Assert.AreEqual(TimeSpan.FromMinutes(10), RetryPolicy.Delay(1, TimeSpan.FromMinutes(10)));

    [TestMethod]
    public void ShorterRetryAfterIsIgnored() =>
        Assert.AreEqual(TimeSpan.FromMinutes(1), RetryPolicy.Delay(1, TimeSpan.FromSeconds(5)));
}
