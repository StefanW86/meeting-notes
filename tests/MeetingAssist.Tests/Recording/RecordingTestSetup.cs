using MeetingAssist.Core.Data;
using MeetingAssist.Core.Recording;
using MeetingAssist.Tests.Data;
using Microsoft.Extensions.Time.Testing;

namespace MeetingAssist.Tests.Recording;

/// <summary>A recording service on a real profile database with faked devices, windows and clock (08.12.2026, 10:00).</summary>
public abstract class RecordingServiceTestBase : DataTestBase
{
    internal FakeRecorder Recorder { get; private set; } = null!;

    internal FakeLocator Locator { get; private set; } = null!;

    internal FakeWindowTitle WindowTitle { get; private set; } = null!;

    internal FakeTimeProvider Time { get; private set; } = null!;

    internal SettingsStore Settings { get; private set; } = null!;

    internal RecordingService Service { get; private set; } = null!;

    internal FakeSession Session => Recorder.Session;

    [TestInitialize]
    public void CreateService()
    {
        Recorder = new FakeRecorder();
        Locator = new FakeLocator();
        WindowTitle = new FakeWindowTitle();
        Time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero));
        Time.SetLocalTimeZone(TimeZoneInfo.Utc);
        Settings = new SettingsStore(Db);
        Service = new RecordingService(Meetings, Settings, Recorder, Locator, WindowTitle, new FakeDevices(), Time, ProfileFolder);
    }
}
