using System.Text.Json;
using MeetingNotes.Core.Teams;

namespace MeetingNotes.Platform.Teams;

/// <summary>Reads the meeting state from a JSON file instead of Teams (test switch).</summary>
public sealed class FileTeamsMeeting(string path) : ITeamsMeeting
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public TeamsMeetingSnapshot? Read(bool withWindow)
    {
        try
        {
            var state = JsonSerializer.Deserialize<State>(File.ReadAllText(path), Options);
            return state is { InMeeting: true } ? new TeamsMeetingSnapshot(state.Participants ?? [], state.ActiveSpeaker, state.MicrophoneMuted) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed record State(bool InMeeting, IReadOnlyList<string>? Participants, string? ActiveSpeaker, bool? MicrophoneMuted);
}
