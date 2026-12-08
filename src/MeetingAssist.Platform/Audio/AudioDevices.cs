#pragma warning disable CS9113 // Red-Stub
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Platform.Audio;

public sealed class AudioDevices : IAudioDevices
{
    public IReadOnlyList<AudioDevice> GetMicrophones() => throw new NotImplementedException();

    public AudioDevice? GetDefaultCommunicationMicrophone() => throw new NotImplementedException();
}
