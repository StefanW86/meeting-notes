using System.Globalization;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Segmentation;

namespace MeetingAssist.Core.Recording;

/// <summary>The audio files of a meeting in &lt;profile&gt;\audio\&lt;id&gt;.</summary>
public sealed class MeetingAudio(string profileFolder, long meetingId)
{
    public string Folder { get; } = Path.Combine(profileFolder, "audio", meetingId.ToString(CultureInfo.InvariantCulture));

    public string Compressed => Path.Combine(Folder, "audio.m4a");

    public string Wav(Track track) => Path.Combine(Folder, RecordingFiles.For(track));

    /// <summary>Repairs the WAVs a broken recording left behind.</summary>
    /// <returns>The length of the longer WAV; 0 when none is usable.</returns>
    public long RepairWavs() => Enum.GetValues<Track>().Max(track =>
    {
        var path = Wav(track);
        if (!File.Exists(path))
        {
            return 0;
        }

        try
        {
            WavRepair.Repair(path);
            return PcmWav.LengthMs(path);
        }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException)
        {
            return 0;
        }
    });

    public void DeleteWavs()
    {
        foreach (var track in Enum.GetValues<Track>())
        {
            File.Delete(Wav(track));
        }
    }
}
