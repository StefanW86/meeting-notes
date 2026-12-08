namespace MeetingAssist.Core.Processing;

public static class RetryPolicy
{
    /// <returns>The wait before the next automatic attempt, or null when no attempt follows.</returns>
    public static TimeSpan? Delay(int failedAttempts, TimeSpan? retryAfter) => throw new NotImplementedException();
}
