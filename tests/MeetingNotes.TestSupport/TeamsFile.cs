using System.Text.Json;

namespace MeetingNotes.TestSupport;

/// <summary>The file that stands in for Teams when MEETINGNOTES_TEAMS_FILE points to it.</summary>
public static class TeamsFile
{
    public static string PathOf(TestProfile profile) => Path.Combine(profile.Folder, "teams.json");

    public static void Write(TestProfile profile, bool inMeeting, IReadOnlyList<string>? participants = null, string? activeSpeaker = null, bool? microphoneMuted = null)
    {
        var path = PathOf(profile);
        var json = JsonSerializer.Serialize(new { inMeeting, participants = participants ?? [], activeSpeaker, microphoneMuted });
        // Replaced in one step, so the app never reads half a file.
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, json);
        File.Move(temporary, path, overwrite: true);
    }
}
