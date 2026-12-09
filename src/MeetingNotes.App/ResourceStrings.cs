using MeetingNotes.Core.Abstractions;
using Microsoft.Windows.ApplicationModel.Resources;

namespace MeetingNotes.App;

public sealed class ResourceStrings : IStrings
{
    private readonly ResourceLoader _resources = new();

    public string Get(string key) => _resources.GetString(key);
}
