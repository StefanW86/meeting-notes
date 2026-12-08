using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.OpenAi;

/// <summary>An OpenAI call failed; <see cref="IsRetryable"/> tells the processing whether trying again can help.</summary>
public sealed class OpenAiException(ProcessingError error, bool isRetryable, string message, TimeSpan? retryAfter = null, Exception? inner = null)
    : Exception(message, inner)
{
    public ProcessingError Error { get; } = error;

    public bool IsRetryable { get; } = isRetryable;

    public TimeSpan? RetryAfter { get; } = retryAfter;
}
