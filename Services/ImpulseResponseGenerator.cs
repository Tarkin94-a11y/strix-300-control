using System.IO;

namespace Strix300Control.Services;

/// <summary>
/// Generates tiny, normalized 48 kHz stereo algorithmic impulse response WAV files
/// for Equalizer APO's native Convolution engine — zero external dependencies or bundled assets.
/// </summary>
public static class ImpulseResponseGenerator
{
    private const int SampleRate = 48000;

    public static string WriteRoomIr(string outputPath, string presetName, double mixPercent)
    {
        var (decaySec, preDelayMs, damp, earlyCount, seed) = presetName switch
        {
            "Theater" => (0.65, 18.0, 0.42, 10, 102),
            "Concert Hall" => (1.15, 28.0, 0.35, 14, 103),
            "Stadium" => (1.55, 42.0, 0.50, 16, 104),
            "Room" => (0.32, 8.0, 0.55, 8, 105),
            "Cathedral" => (1.85, 36.0, 0.28, 18, 106),
            _ => (0.42, 11.0, 0.48, 9, 101) // Studio
        };

        double wet = Math.Clamp(mixPercent / 100.0, 0.0, 1.0) * 0.65;
        int totalSamples = (int)(SampleRate * decaySec);
        int preDelaySamples = (int)(SampleRate * preDelayMs / 1000.0);

        var left = new double[totalSamples];
        var right = new double[totalSamples];

        // Dry impulse at sample 0 preserves full direct clarity and punch.
        left[0] = 1.0;
        right[0] = 1.0;

        var rng = new Random(seed);

        // Early reflections (stereo spread)
        for (int r = 0; r < earlyCount; r++)
        {
            double frac = (r + 1.0) / (earlyCount + 1.0);
            int posL = Math.Min(totalSamples - 1, preDelaySamples + (int)(frac * SampleRate * 0.055 * (0.85 + rng.NextDouble() * 0.3)));
            int posR = Math.Min(totalSamples - 1, preDelaySamples + (int)(frac * SampleRate * 0.055 * (0.85 + rng.NextDouble() * 0.3)));
            double amp = wet * 0.38 * (1.0 - frac * 0.55);
            double sign = (r % 2 == 0) ? 1.0 : -1.0;
            left[posL] += amp * sign;
            right[posR] += amp * (-sign);
        }

        // Smooth exponentially decaying stereo diffuse tail with simple one-pole low-pass damping.
        double lpL = 0, lpR = 0;
        double tau = totalSamples / 5.2;
        for (int i = preDelaySamples; i < totalSamples; i++)
        {
            double env = Math.Exp(-(i - preDelaySamples) / tau);
            double nL = rng.NextDouble() * 2.0 - 1.0;
            double nR = rng.NextDouble() * 2.0 - 1.0;
            lpL = lpL * damp + nL * (1.0 - damp);
            lpR = lpR * damp + nR * (1.0 - damp);
            left[i] += lpL * env * wet * 0.14;
            right[i] += lpR * env * wet * 0.14;
        }

        // Normalize gently so overall energy stays safe and never clips.
        double peak = 1.0;
        for (int i = 0; i < totalSamples; i++)
        {
            peak = Math.Max(peak, Math.Abs(left[i]));
            peak = Math.Max(peak, Math.Abs(right[i]));
        }
        double norm = 0.92 / peak;

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        WriteStereoPcm16Wav(outputPath, left, right, norm);
        return outputPath;
    }

    private static void WriteStereoPcm16Wav(string path, double[] left, double[] right, double norm)
    {
        int samples = left.Length;
        int dataBytes = samples * 2 * 2;
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var bw = new BinaryWriter(fs);

        bw.Write("RIFF"u8);
        bw.Write(36 + dataBytes);
        bw.Write("WAVE"u8);

        bw.Write("fmt "u8);
        bw.Write(16);
        bw.Write((short)1); // PCM
        bw.Write((short)2); // Stereo
        bw.Write(SampleRate);
        bw.Write(SampleRate * 4);
        bw.Write((short)4);
        bw.Write((short)16);

        bw.Write("data"u8);
        bw.Write(dataBytes);
        for (int i = 0; i < samples; i++)
        {
            short sL = (short)Math.Clamp((int)Math.Round(left[i] * norm * short.MaxValue), short.MinValue, short.MaxValue);
            short sR = (short)Math.Clamp((int)Math.Round(right[i] * norm * short.MaxValue), short.MinValue, short.MaxValue);
            bw.Write(sL);
            bw.Write(sR);
        }
    }
}
