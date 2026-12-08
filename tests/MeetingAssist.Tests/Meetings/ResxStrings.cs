using System.Xml.Linq;
using MeetingAssist.Core.Abstractions;

namespace MeetingAssist.Tests.Meetings;

/// <summary>The texts of the app, read from the real Resources.resw.</summary>
internal sealed class ResxStrings : IStrings
{
    public static readonly ResxStrings Instance = new();

    private readonly Dictionary<string, string> _texts;

    private ResxStrings()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "MeetingAssist.slnx")))
        {
            root = root.Parent ?? throw new InvalidOperationException("Repository root not found.");
        }

        var resw = XDocument.Load(Path.Combine(root.FullName, "src", "MeetingAssist.App", "Strings", "de-DE", "Resources.resw"));
        _texts = resw.Root!.Elements("data").ToDictionary(data => (string)data.Attribute("name")!, data => data.Element("value")!.Value);
    }

    public string Get(string key) => _texts[key];
}
