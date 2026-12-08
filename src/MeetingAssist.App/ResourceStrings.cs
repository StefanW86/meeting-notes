using MeetingAssist.Core.Abstractions;
using Microsoft.Windows.ApplicationModel.Resources;

namespace MeetingAssist.App;

public sealed class ResourceStrings : IStrings
{
    private readonly ResourceLoader _resources = new();

    public string Get(string key) => _resources.GetString(key);
}
