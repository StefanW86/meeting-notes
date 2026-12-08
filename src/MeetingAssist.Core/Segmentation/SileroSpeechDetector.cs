using Microsoft.ML.OnnxRuntime;

namespace MeetingAssist.Core.Segmentation;

/// <summary>Finds speech with the Silero VAD model (ONNX, CPU).</summary>
public sealed class SileroSpeechDetector : ISpeechDetector
{
    private const int WindowSamples = 512;

    // The model expects the last 64 samples of the previous window in front of each window (as the Silero wrapper does).
    private const int ContextSamples = 64;
    private const float SpeechThreshold = 0.5f;
    private static readonly string[] InputNames = ["input", "state", "sr"];
    private static readonly string[] OutputNames = ["output", "stateN"];

    public IReadOnlyList<SpeechRange> Detect(string wavPath)
    {
        using var session = new InferenceSession(LoadModel());
        using var runOptions = new RunOptions();
        var input = new float[ContextSamples + WindowSamples];
        var state = new float[2 * 1 * 128];
        var ranges = new List<SpeechRange>();
        long? speechStart = null;
        long windowStart = 0;
        using var sampleRate = OrtValue.CreateTensorValueFromMemory(new long[] { PcmWav.SampleRate }, []);
        foreach (var window in PcmWav.ReadWindows(wavPath, WindowSamples))
        {
            Array.Copy(input, WindowSamples, input, 0, ContextSamples);
            window.CopyTo(input, ContextSamples);
            using var inputValue = OrtValue.CreateTensorValueFromMemory(input, [1, input.Length]);
            using var stateValue = OrtValue.CreateTensorValueFromMemory(state, [2, 1, 128]);
            using var outputs = session.Run(runOptions, InputNames, [inputValue, stateValue, sampleRate], OutputNames);
            var isSpeech = outputs[0].GetTensorDataAsSpan<float>()[0] >= SpeechThreshold;
            outputs[1].GetTensorDataAsSpan<float>().CopyTo(state);

            if (isSpeech && speechStart is null)
            {
                speechStart = windowStart;
            }
            else if (!isSpeech && speechStart is { } start)
            {
                ranges.Add(new SpeechRange(ToMs(start), ToMs(windowStart)));
                speechStart = null;
            }

            windowStart += WindowSamples;
        }

        if (speechStart is { } open)
        {
            ranges.Add(new SpeechRange(ToMs(open), Math.Min(ToMs(windowStart), PcmWav.LengthMs(wavPath))));
        }

        return ranges;
    }

    private static long ToMs(long samples) => samples * 1000 / PcmWav.SampleRate;

    private static byte[] LoadModel()
    {
        using var stream = typeof(SileroSpeechDetector).Assembly.GetManifestResourceStream("silero_vad.onnx")!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}
