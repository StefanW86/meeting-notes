namespace MeetingAssist.Core.Recording;

public interface IAudioDevices
{
    /// <summary>The active microphones.</summary>
    IReadOnlyList<AudioDevice> GetMicrophones();

    AudioDevice? GetDefaultCommunicationMicrophone();
}
