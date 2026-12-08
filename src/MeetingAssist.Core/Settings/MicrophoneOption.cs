namespace MeetingAssist.Core.Settings;

/// <param name="Id">The device id; empty for the default communication device.</param>
public sealed record MicrophoneOption(string Id, string Name);
