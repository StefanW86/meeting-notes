using Microsoft.ML.OnnxRuntime;

namespace MeetingNotes.Core.Speakers;

/// <summary>Computes voice prints locally with the WeSpeaker ResNet34-LM model (ONNX, CPU).</summary>
public sealed class OnnxSpeakerEmbedder : ISpeakerEmbedder, IDisposable
{
    private const int MinimumSamples = 24000;

    private readonly InferenceSession _session = new(LoadModel());
    private readonly string _inputName;
    private readonly string _outputName;

    public OnnxSpeakerEmbedder()
    {
        _inputName = _session.InputMetadata.Keys.Single();
        _outputName = _session.OutputMetadata.Keys.Single();
    }

    internal bool IsModelLoaded => _session is not null;

    public float[]? Embed(ReadOnlySpan<short> pcm)
    {
        if (pcm.Length < MinimumSamples)
        {
            return null;
        }

        var features = Fbank.Compute(pcm);
        Fbank.SubtractBandMeans(features);
        var flat = new float[features.Length];
        Buffer.BlockCopy(features, 0, flat, 0, flat.Length * sizeof(float));
        using var input = OrtValue.CreateTensorValueFromMemory(flat, [1, features.GetLength(0), Fbank.Bands]);
        using var runOptions = new RunOptions();
        using var outputs = _session.Run(runOptions, [_inputName], [input], [_outputName]);
        var embedding = outputs[0].GetTensorDataAsSpan<float>().ToArray();
        var norm = (float)Math.Sqrt(embedding.Sum(value => (double)value * value));
        return [.. embedding.Select(value => value / norm)];
    }

    public void Dispose() => _session.Dispose();

    private static byte[] LoadModel()
    {
        using var stream = typeof(OnnxSpeakerEmbedder).Assembly.GetManifestResourceStream("voxceleb_resnet34_LM.onnx")!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}
