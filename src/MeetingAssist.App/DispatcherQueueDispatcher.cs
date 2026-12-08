using MeetingAssist.Core.Abstractions;
using Microsoft.UI.Dispatching;

namespace MeetingAssist.App;

public sealed class DispatcherQueueDispatcher(DispatcherQueue queue) : IDispatcher
{
    public void Post(Action action) => queue.TryEnqueue(() => action());
}
