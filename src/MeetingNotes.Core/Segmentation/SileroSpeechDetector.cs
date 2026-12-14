using Microsoft.ML.OnnxRuntime;

namespace MeetingNotes.Core.Segmentation;

/// <summary>Finds speech with the Silero VAD model (ONNX, CPU).</summary>
public sealed class SileroSpeechDetector : ISpeechDetector
{
    private const int WindowSamples = SpeechRangeBuilder.WindowSamples;

    // The model expects the last 64 samples of the previous window in front of each window (as the Silero wrapper does).
    private const int ContextSamples = 64;
    private static readonly string[] InputNames = ["input", "state", "sr"];
    private static readonly string[] OutputNames = ["output", "stateN"];

    // Loaded once; Run may be called from several threads (live run and queue), the state lives in each call.
    private static readonly Lazy<InferenceSession> Session = new(() => new InferenceSession(LoadModel()));

    /// <remarks>The model starts fresh at <paramref name="fromMs"/>, which lies in a pause or at a forced cut.</remarks>
    public IReadOnlyList<SpeechRange> Detect(string wavPath, long fromMs) =>
    [
        .. SpeechRangeBuilder.Build(Probabilities(wavPath, fromMs), PcmWav.LengthMs(wavPath) - fromMs)
            .Select(range => new SpeechRange(range.StartMs + fromMs, range.EndMs + fromMs)),
    ];

    private static IEnumerable<float> Probabilities(string wavPath, long fromMs)
    {
        var session = Session.Value;
        using var runOptions = new RunOptions();
        var input = new float[ContextSamples + WindowSamples];
        var state = new float[2 * 1 * 128];
        using var sampleRate = OrtValue.CreateTensorValueFromMemory(new long[] { PcmWav.SampleRate }, []);
        foreach (var window in PcmWav.ReadWindows(wavPath, fromMs, WindowSamples))
        {
            Array.Copy(input, WindowSamples, input, 0, ContextSamples);
            window.CopyTo(input, ContextSamples);
            using var inputValue = OrtValue.CreateTensorValueFromMemory(input, [1, input.Length]);
            using var stateValue = OrtValue.CreateTensorValueFromMemory(state, [2, 1, 128]);
            using var outputs = session.Run(runOptions, InputNames, [inputValue, stateValue, sampleRate], OutputNames);
            outputs[1].GetTensorDataAsSpan<float>().CopyTo(state);
            yield return outputs[0].GetTensorDataAsSpan<float>()[0];
        }
    }

    private static byte[] LoadModel()
    {
        using var stream = typeof(SileroSpeechDetector).Assembly.GetManifestResourceStream("silero_vad.onnx")!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}
