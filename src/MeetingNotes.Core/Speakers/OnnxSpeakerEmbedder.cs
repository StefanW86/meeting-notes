using Microsoft.ML.OnnxRuntime;

namespace MeetingNotes.Core.Speakers;

/// <summary>Computes voice prints locally with the WeSpeaker ResNet34-LM model (ONNX, CPU).</summary>
public sealed class OnnxSpeakerEmbedder : ISpeakerEmbedder, IDisposable
{
    private const int MinimumSamples = 24000;

    // The 26 MB model is read with the first voice print, not at the start of the app; Lazy is thread-safe.
    private readonly Lazy<Model> _model = new(() =>
    {
        var session = new InferenceSession(LoadModel());
        return new Model(session, session.InputMetadata.Keys.Single(), session.OutputMetadata.Keys.Single());
    });

    internal bool IsModelLoaded => _model.IsValueCreated;

    public float[]? Embed(ReadOnlySpan<short> pcm)
    {
        if (pcm.Length < MinimumSamples)
        {
            return null;
        }

        var model = _model.Value;
        var features = Fbank.Compute(pcm);
        Fbank.SubtractBandMeans(features);
        var flat = new float[features.Length];
        Buffer.BlockCopy(features, 0, flat, 0, flat.Length * sizeof(float));
        using var input = OrtValue.CreateTensorValueFromMemory(flat, [1, features.GetLength(0), Fbank.Bands]);
        using var runOptions = new RunOptions();
        using var outputs = model.Session.Run(runOptions, [model.InputName], [input], [model.OutputName]);
        var embedding = outputs[0].GetTensorDataAsSpan<float>().ToArray();
        var norm = (float)Math.Sqrt(embedding.Sum(value => (double)value * value));
        return [.. embedding.Select(value => value / norm)];
    }

    public void Dispose()
    {
        if (_model.IsValueCreated)
        {
            _model.Value.Session.Dispose();
        }
    }

    private sealed record Model(InferenceSession Session, string InputName, string OutputName);

    private static byte[] LoadModel()
    {
        using var stream = typeof(OnnxSpeakerEmbedder).Assembly.GetManifestResourceStream("voxceleb_resnet34_LM.onnx")!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}
