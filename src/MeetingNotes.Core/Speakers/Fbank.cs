namespace MeetingNotes.Core.Speakers;

/// <summary>Log mel filter bank features as Kaldi computes them (torchaudio.compliance.kaldi.fbank, as WeSpeaker uses them).</summary>
internal static class Fbank
{
    public const int Bands = 80;
    private const int SampleRate = 16000;
    private const int FrameLength = 400;
    private const int FrameShift = 160;
    private const int FftLength = 512;
    private const double LowHz = 20;
    private const double Preemphasis = 0.97;

    // Machine epsilon of float, the floor torchaudio puts under the energies before the logarithm.
    private const double EnergyFloor = 1.1920929e-7;

    private static readonly double[] Window = PoveyWindow();
    private static readonly double[,] MelBanks = CreateMelBanks();

    /// <summary>Features [frame, band] for 25 ms frames every 10 ms; frames reach only as far as the samples do.</summary>
    public static float[,] Compute(ReadOnlySpan<short> pcm)
    {
        var frames = pcm.Length < FrameLength ? 0 : 1 + ((pcm.Length - FrameLength) / FrameShift);
        var features = new float[frames, Bands];
        var real = new double[FftLength];
        var imaginary = new double[FftLength];
        for (var frame = 0; frame < frames; frame++)
        {
            var samples = pcm.Slice(frame * FrameShift, FrameLength);
            double mean = 0;
            foreach (var sample in samples)
            {
                mean += sample;
            }

            mean /= FrameLength;
            Array.Clear(real);
            Array.Clear(imaginary);
            for (var i = 0; i < FrameLength; i++)
            {
                var previous = samples[Math.Max(i - 1, 0)] - mean;
                real[i] = (samples[i] - mean - (Preemphasis * previous)) * Window[i];
            }

            Fft(real, imaginary);
            for (var band = 0; band < Bands; band++)
            {
                double energy = 0;
                for (var bin = 0; bin < FftLength / 2; bin++)
                {
                    energy += MelBanks[band, bin] * ((real[bin] * real[bin]) + (imaginary[bin] * imaginary[bin]));
                }

                features[frame, band] = (float)Math.Log(Math.Max(energy, EnergyFloor));
            }
        }

        return features;
    }

    /// <summary>Subtracts the mean of each band over all frames.</summary>
    public static void SubtractBandMeans(float[,] features)
    {
        var frames = features.GetLength(0);
        for (var band = 0; band < Bands; band++)
        {
            double sum = 0;
            for (var frame = 0; frame < frames; frame++)
            {
                sum += features[frame, band];
            }

            var mean = (float)(sum / frames);
            for (var frame = 0; frame < frames; frame++)
            {
                features[frame, band] -= mean;
            }
        }
    }

    private static double[] PoveyWindow() =>
        [.. Enumerable.Range(0, FrameLength).Select(i => Math.Pow(0.5 - (0.5 * Math.Cos(2 * Math.PI * i / (FrameLength - 1))), 0.85))];

    private static double Mel(double hz) => 1127 * Math.Log(1 + (hz / 700));

    private static double[,] CreateMelBanks()
    {
        var banks = new double[Bands, FftLength / 2];
        var low = Mel(LowHz);
        var delta = (Mel(SampleRate / 2.0) - low) / (Bands + 1);
        for (var band = 0; band < Bands; band++)
        {
            var (left, center, right) = (low + (band * delta), low + ((band + 1) * delta), low + ((band + 2) * delta));
            for (var bin = 0; bin < FftLength / 2; bin++)
            {
                var mel = Mel(bin * (double)SampleRate / FftLength);
                banks[band, bin] = Math.Max(0, Math.Min((mel - left) / (center - left), (right - mel) / (right - center)));
            }
        }

        return banks;
    }

    /// <summary>In-place radix-2 FFT.</summary>
    private static void Fft(double[] real, double[] imaginary)
    {
        var n = real.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            var bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1)
            {
                j ^= bit;
            }

            j ^= bit;
            if (i < j)
            {
                (real[i], real[j]) = (real[j], real[i]);
                (imaginary[i], imaginary[j]) = (imaginary[j], imaginary[i]);
            }
        }

        for (var length = 2; length <= n; length <<= 1)
        {
            var angle = -2 * Math.PI / length;
            for (var start = 0; start < n; start += length)
            {
                for (var k = 0; k < length / 2; k++)
                {
                    var (cos, sin) = (Math.Cos(angle * k), Math.Sin(angle * k));
                    var (a, b) = (start + k, start + k + (length / 2));
                    var tr = (real[b] * cos) - (imaginary[b] * sin);
                    var ti = (real[b] * sin) + (imaginary[b] * cos);
                    (real[b], imaginary[b]) = (real[a] - tr, imaginary[a] - ti);
                    (real[a], imaginary[a]) = (real[a] + tr, imaginary[a] + ti);
                }
            }
        }
    }
}
