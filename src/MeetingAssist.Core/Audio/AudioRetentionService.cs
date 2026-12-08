using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Core.Audio;

/// <summary>Deletes the audio of finished meetings once the retention is over: at the start and then every hour.</summary>
public sealed class AudioRetentionService(
    IMeetingRepository meetings, ISettingsStore settings, IAudioPlayer player, TimeProvider time, string profileFolder) : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private ITimer? _timer;

    public void Start()
    {
        Check();
        _timer = time.CreateTimer(_ => Check(), null, Interval, Interval);
    }

    public void Dispose() => _timer?.Dispose();

    public void Check()
    {
        var days = settings.AudioRetentionDays;
        var now = time.GetUtcNow();
        foreach (var meeting in meetings.List().Where(meeting => IsDue(meeting, days, now)))
        {
            var audio = new MeetingAudio(profileFolder, meeting.Id);
            // Open, playing or not: the bar would offer a deleted file. The player does not lock it, so only this check protects it.
            if (player.Source is { } source && string.Equals(Path.GetDirectoryName(source), audio.Folder, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                if (Directory.Exists(audio.Folder))
                {
                    Directory.Delete(audio.Folder, recursive: true);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Held by another program (a virus scanner): the next check tries again.
                continue;
            }

            meetings.MarkAudioDeleted(meeting.Id, now);
        }
    }

    private static bool IsDue(Meeting meeting, int days, DateTimeOffset now) =>
        meeting is { Status: MeetingStatus.Done, AudioDeletedAt: null } && AudioRetention.DeleteOn(meeting, days) <= now;
}
