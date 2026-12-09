namespace MeetingAssist.Core.Settings;

/// <summary>What the settings show of a stored key: dots, and the last four characters of a longer key.</summary>
public static class ApiKeyMask
{
    private const int Dots = 8;

    public static string Of(string key) => new string('•', Dots) + (key.Length >= Dots ? key[^4..] : string.Empty);
}
