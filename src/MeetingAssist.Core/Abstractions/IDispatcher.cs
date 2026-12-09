namespace MeetingAssist.Core.Abstractions;

/// <summary>Brings work from a background thread onto the UI thread.</summary>
public interface IDispatcher
{
    void Post(Action action);
}
