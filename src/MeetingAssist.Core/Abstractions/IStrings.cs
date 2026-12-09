using System.Globalization;

namespace MeetingAssist.Core.Abstractions;

/// <summary>The texts of the app (Resources.resw), for texts that view models assemble.</summary>
public interface IStrings
{
    static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("de-DE");

    string Get(string key);

    string Format(string key, params object[] args) => string.Format(Culture, Get(key), args);
}
