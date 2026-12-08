#pragma warning disable CS9113 // Red-Stub
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Platform.Audio;

public sealed class TargetProcessLocator(string processName) : ITargetProcessLocator
{
    public int? Find() => throw new NotImplementedException();
}
