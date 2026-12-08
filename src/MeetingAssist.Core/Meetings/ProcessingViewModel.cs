using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Core.Meetings;

/// <summary>What the view of an unfinished meeting shows: the three steps, and for a failed one cause and retry.</summary>
public sealed class ProcessingViewModel
{
    private ProcessingViewModel()
    {
    }

    public required string SavedDetail { get; init; }

    public required TranscriptionState Transcription { get; init; }

    public required string TranscriptionDetail { get; init; }

    public required int SegmentsDone { get; init; }

    public required int SegmentsTotal { get; init; }

    public required bool IsSummarizing { get; init; }

    public required string SummaryDetail { get; init; }

    public required bool IsFailed { get; init; }

    public required string ErrorText { get; init; }

    /// <summary>Null when no automatic attempt is planned.</summary>
    public required string? NextAttemptText { get; init; }

    public required bool ShowSettingsButton { get; init; }

    public required string RetentionText { get; init; }

    public bool IsTranscribing => Transcription == TranscriptionState.Running;

    public bool IsTranscriptionWaiting => Transcription == TranscriptionState.Waiting;

    public bool IsTranscriptionDone => Transcription == TranscriptionState.Done;

    public bool IsTranscriptionInterrupted => Transcription == TranscriptionState.Interrupted;

    public static ProcessingViewModel Create(
        Meeting meeting, IReadOnlyList<Segment> segments, string profileFolder, int retentionDays, IStrings strings, TimeProvider time)
    {
        var total = segments.Count;
        var done = segments.Count(segment => segment.Text is not null);
        var state = meeting.Status switch
        {
            MeetingStatus.Transcribing => TranscriptionState.Running,
            MeetingStatus.Summarizing => TranscriptionState.Done,
            _ when total > 0 && done == total => TranscriptionState.Done,
            MeetingStatus.Failed when total > 0 => TranscriptionState.Interrupted,
            _ => TranscriptionState.Waiting,
        };
        var detail = state switch
        {
            TranscriptionState.Interrupted => strings.Format("Transcription_Interrupted", done, total, done + 1),
            _ when total > 0 => strings.Format("Transcription_Progress", done, total),
            TranscriptionState.Running => strings.Get("Transcription_Preparing"),
            _ => strings.Get("Transcription_Waiting"),
        };
        var failed = meeting.Status == MeetingStatus.Failed;
        var error = meeting.Error ?? ProcessingError.Unknown;
        return new ProcessingViewModel
        {
            SavedDetail = strings.Format("Saved_Detail", DurationFormat.Format(strings, meeting.DurationMs), Size(profileFolder, meeting.Id, strings)),
            Transcription = state,
            TranscriptionDetail = detail,
            SegmentsDone = done,
            SegmentsTotal = total,
            IsSummarizing = meeting.Status == MeetingStatus.Summarizing,
            SummaryDetail = strings.Get(meeting.Status == MeetingStatus.Summarizing ? "Summary_Running" : "Summary_Waiting"),
            IsFailed = failed,
            ErrorText = strings.Get($"Error_{error}"),
            NextAttemptText = failed ? NextAttempt(meeting, strings, time) : null,
            ShowSettingsButton = failed && error is ProcessingError.InvalidKey or ProcessingError.MissingKey,
            RetentionText = strings.Format("Processing_Retention", retentionDays),
        };
    }

    private static string? NextAttempt(Meeting meeting, IStrings strings, TimeProvider time)
    {
        if (meeting.NextAttemptAt is not { } next)
        {
            return null;
        }

        var minutes = Math.Max(1, (int)Math.Ceiling((next - time.GetUtcNow()).TotalMinutes));
        return strings.Format(minutes == 1 ? "Processing_NextAttemptOne" : "Processing_NextAttempt", minutes, meeting.Attempt + 1);
    }

    private static string Size(string profileFolder, long meetingId, IStrings strings)
    {
        var audio = new MeetingAudio(profileFolder, meetingId);
        var bytes = new[] { audio.Wav(Track.Me), audio.Wav(Track.Others), audio.Compressed }
            .Where(File.Exists)
            .Sum(path => new FileInfo(path).Length);
        return bytes < 1_000_000
            ? strings.Format("Size_Kilobytes", bytes / 1000.0)
            : strings.Format("Size_Megabytes", bytes / 1_000_000.0);
    }
}
