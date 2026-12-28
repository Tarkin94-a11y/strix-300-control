using System.Runtime.InteropServices;

namespace Strix300Control.Services;

/// <summary>
/// Synthesizes a clean spatial pan test tone sweeping Left -> Front-Left -> Center -> Front-Right -> Right
/// directly to the ROG Strix HS output via WinMM — zero bundled audio files.
/// </summary>
public sealed class SpatialDemoService : IDisposable
{
    private const int SampleRate = 48000;
    private volatile bool _playing;
    private CancellationTokenSource? _cts;

    public bool IsPlaying => _playing;

    public void PlayOrStop(Action? onFinished = null)
    {
        if (_playing)
        {
            Stop();
            return;
        }

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _playing = true;

        Task.Run(() =>
        {
            try
            {
                byte[] pcm = BuildSpatialSweepPcm();
                int devId = FindOutputDevice("ROG Strix HS");

                var fmt = new WaveFormatEx
                {
                    FormatTag = 1,
                    Channels = 2,
                    SamplesPerSec = SampleRate,
                    BitsPerSample = 16,
                    BlockAlign = 4,
                    AvgBytesPerSec = SampleRate * 4,
                    Size = 0
                };

                if (waveOutOpen(out IntPtr hwo, (uint)devId, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0)
                    return;

                try
                {
                    IntPtr dataPtr = Marshal.AllocHGlobal(pcm.Length);
                    IntPtr hdrPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WaveHdr>());
                    try
                    {
                        Marshal.Copy(pcm, 0, dataPtr, pcm.Length);
                        var hdr = new WaveHdr
                        {
                            Data = dataPtr,
                            BufferLength = (uint)pcm.Length
                        };
                        Marshal.StructureToPtr(hdr, hdrPtr, false);

                        waveOutPrepareHeader(hwo, hdrPtr, Marshal.SizeOf<WaveHdr>());
                        waveOutWrite(hwo, hdrPtr, Marshal.SizeOf<WaveHdr>());

                        int durationMs = (int)(pcm.Length / (double)(SampleRate * 4) * 1000.0) + 120;
                        int elapsed = 0;
                        while (elapsed < durationMs && !token.IsCancellationRequested)
                        {
                            Thread.Sleep(40);
                            elapsed += 40;
                        }

                        waveOutReset(hwo);
                        waveOutUnprepareHeader(hwo, hdrPtr, Marshal.SizeOf<WaveHdr>());
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(hdrPtr);
                        Marshal.FreeHGlobal(dataPtr);
                    }
                }
                finally
                {
                    waveOutClose(hwo);
                }
            }
            catch
            {
                // Ignore transient device errors.
            }
            finally
            {
                _playing = false;
                onFinished?.Invoke();
            }
        }, token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _playing = false;
    }

    private static byte[] BuildSpatialSweepPcm()
    {
        // 5 soft chime cues sweeping smoothly around the listener:
        // Left -> Front-Left -> Center -> Front-Right -> Right
        double[] pans = [-1.0, -0.5, 0.0, 0.5, 1.0];
        double[] freqs = [392.0, 440.0, 523.25, 440.0, 392.0];
        int cueSamples = (int)(SampleRate * 0.52);
        int gapSamples = (int)(SampleRate * 0.08);
        int totalSamples = pans.Length * (cueSamples + gapSamples);

        var bytes = new byte[totalSamples * 4];
        int writeIdx = 0;

        for (int c = 0; c < pans.Length; c++)
        {
            double pan = pans[c];
            double angle = (pan + 1.0) * Math.PI * 0.25; // equal-power pan law
            double gL = Math.Cos(angle);
            double gR = Math.Sin(angle);
            double freq = freqs[c];

            for (int i = 0; i < cueSamples; i++)
            {
                double t = i / (double)SampleRate;
                double attack = Math.Min(1.0, t / 0.015);
                double release = Math.Exp(-t * 5.2);
                double wave = (Math.Sin(2.0 * Math.PI * freq * t) * 0.72 +
                               Math.Sin(2.0 * Math.PI * freq * 2.0 * t) * 0.18) * attack * release * 0.36;

                short sL = (short)Math.Clamp((int)(wave * gL * short.MaxValue), short.MinValue, short.MaxValue);
                short sR = (short)Math.Clamp((int)(wave * gR * short.MaxValue), short.MinValue, short.MaxValue);

                bytes[writeIdx++] = (byte)(sL & 0xFF);
                bytes[writeIdx++] = (byte)((sL >> 8) & 0xFF);
                bytes[writeIdx++] = (byte)(sR & 0xFF);
                bytes[writeIdx++] = (byte)((sR >> 8) & 0xFF);
            }
            writeIdx += gapSamples * 4;
        }
        return bytes;
    }

    private static int FindOutputDevice(string nameFragment)
    {
        int count = (int)waveOutGetNumDevs();
        for (int i = 0; i < count; i++)
        {
            if (waveOutGetDevCaps(i, out var caps, (uint)Marshal.SizeOf<WaveOutCaps>()) == 0 &&
                caps.ProductName.Contains(nameFragment, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1; // WAVE_MAPPER
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveFormatEx
    {
        public short FormatTag;
        public short Channels;
        public int SamplesPerSec;
        public int AvgBytesPerSec;
        public short BlockAlign;
        public short BitsPerSample;
        public short Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHdr
    {
        public IntPtr Data;
        public uint BufferLength;
        public uint BytesRecorded;
        public IntPtr User;
        public uint Flags;
        public uint Loops;
        public IntPtr Next;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WaveOutCaps
    {
        public ushort Mid;
        public ushort Pid;
        public uint DriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string ProductName;
        public uint Formats;
        public ushort Channels;
        public ushort Reserved1;
        public uint Support;
    }

    [DllImport("winmm.dll")] private static extern uint waveOutGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern uint waveOutGetDevCaps(int id, out WaveOutCaps caps, uint size);
    [DllImport("winmm.dll")] private static extern uint waveOutOpen(out IntPtr hwo, uint id, ref WaveFormatEx fmt, IntPtr cb, IntPtr inst, uint flags);
    [DllImport("winmm.dll")] private static extern uint waveOutPrepareHeader(IntPtr hwo, IntPtr hdr, int size);
    [DllImport("winmm.dll")] private static extern uint waveOutUnprepareHeader(IntPtr hwo, IntPtr hdr, int size);
    [DllImport("winmm.dll")] private static extern uint waveOutWrite(IntPtr hwo, IntPtr hdr, int size);
    [DllImport("winmm.dll")] private static extern uint waveOutReset(IntPtr hwo);
    [DllImport("winmm.dll")] private static extern uint waveOutClose(IntPtr hwo);
}
