namespace MeetingAssist.Core.Segmentation;

/// <summary>Turns per-window speech probabilities into speech ranges, with hysteresis against flickering.</summary>
public static class SpeechRangeBuilder
{
    public const int WindowSamples = 512;
    private const float StartThreshold = 0.5f;
    private const float EndThreshold = StartThreshold - 0.15f;

    // A drop below the end threshold must last this long before the range ends (100 ms).
    private const int MinDropSamples = PcmWav.SampleRate / 10;

    public static IReadOnlyList<SpeechRange> Build(IEnumerable<float> probabilities, long lengthMs)
    {
        var ranges = new List<SpeechRange>();
        long? start = null;
        long? dropStart = null;
        long windowStart = 0;
        foreach (var probability in probabilities)
        {
            if (start is null)
            {
                if (probability >= StartThreshold)
                {
                    start = windowStart;
                }
            }
            else if (probability >= EndThreshold)
            {
                dropStart = null;
            }
            else
            {
                dropStart ??= windowStart;
                if (windowStart + WindowSamples - dropStart >= MinDropSamples)
                {
                    ranges.Add(new SpeechRange(ToMs(start.Value), ToMs(dropStart.Value)));
                    start = null;
                    dropStart = null;
                }
            }

            windowStart += WindowSamples;
        }

        if (start is { } open)
        {
            ranges.Add(new SpeechRange(ToMs(open), Math.Min(ToMs(dropStart ?? windowStart), lengthMs)));
        }

        return ranges;
    }

    private static long ToMs(long samples) => samples * 1000 / PcmWav.SampleRate;
}
