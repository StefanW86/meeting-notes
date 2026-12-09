using MeetingNotes.Core.Abstractions;
using Microsoft.UI.Dispatching;

namespace MeetingNotes.App;

public sealed class DispatcherQueueDispatcher(DispatcherQueue queue) : IDispatcher
{
    public void Post(Action action) => queue.TryEnqueue(() => action());
}
