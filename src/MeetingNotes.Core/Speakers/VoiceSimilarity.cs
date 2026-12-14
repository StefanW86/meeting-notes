namespace MeetingNotes.Core.Speakers;

/// <summary>Compares two voice prints.</summary>
public static class VoiceSimilarity
{
    /// <summary>From this similarity on, two voice prints count as the same voice.</summary>
    public const double Threshold = 0.5;

    public static double Cosine(float[] a, float[] b)
    {
        double dot = 0, normA = 0, normB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += (double)a[i] * b[i];
            normA += (double)a[i] * a[i];
            normB += (double)b[i] * b[i];
        }

        return dot / Math.Sqrt(normA * normB);
    }
}
