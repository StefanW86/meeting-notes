namespace MeetingAssist.Core.Processing;

public static class RetryPolicy
{
    private static readonly TimeSpan[] Waits =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)];

    /// <returns>The wait before the next automatic attempt, or null when no attempt follows.</returns>
    public static TimeSpan? Delay(int failedAttempts, TimeSpan? retryAfter)
    {
        if (failedAttempts > Waits.Length)
        {
            return null;
        }

        var wait = Waits[failedAttempts - 1];
        return retryAfter > wait ? retryAfter : wait;
    }
}
