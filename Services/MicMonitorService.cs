using System.Runtime.InteropServices;

namespace Strix300Control.Services;

/// <summary>
/// Optional lightweight microphone sidetone / loopback test using native WinMM APIs.
/// Always defaults to OFF and cleanly releases audio handles when stopped or disposed.
/// </summary>
public sealed class MicMonitorService : IDisposable
{
    private const int SampleRate = 48000;
    private const short Channels = 1;
    private const short BitsPerSample = 16;
    private const int BufferCount = 4;
    private const int BufferBytes = 1920; // 20 ms at 48 kHz mono 16-bit
    private const uint WaveMapper = 0xFFFFFFFF;
    private const uint CallbackFunction = 0x00030000;
    private const uint WimData = 0x3C0;
    private const uint WomDone = 0x3BD;

    private IntPtr _hWaveIn;
    private IntPtr _hWaveOut;
    private WaveCallback? _inCallback;
    private WaveCallback? _outCallback;
    private readonly List<BufferSlot> _inBuffers = [];
    private readonly List<BufferSlot> _outBuffers = [];
    private int _outIndex;
    private volatile bool _running;
    private readonly object _lock = new();

    public bool IsRunning => _running;
    public float MonitorGain { get; set; } = 0.65f;

    public bool Start(out string? error)
    {
        error = null;
        lock (_lock)
        {
            if (_running) return true;

            try
            {
                int inDev = FindWaveDeviceId(isInput: true, "ROG Strix HS");
                int outDev = FindWaveDeviceId(isInput: false, "ROG Strix HS");

                var fmt = new WaveFormatEx
                {
                    FormatTag = 1,
                    Channels = Channels,
                    SamplesPerSec = SampleRate,
                    BitsPerSample = BitsPerSample,
                    BlockAlign = (short)(Channels * (BitsPerSample / 8)),
                    AvgBytesPerSec = SampleRate * Channels * (BitsPerSample / 8),
                    Size = 0
                };

                _inCallback = OnWaveIn;
                _outCallback = OnWaveOut;

                uint rOut = waveOutOpen(out _hWaveOut, (uint)outDev, ref fmt, _outCallback, IntPtr.Zero, CallbackFunction);
                if (rOut != 0)
                {
                    error = $"Failed to open output device for monitoring (WinMM {rOut}).";
                    CleanupLocked();
                    return false;
                }

                uint rIn = waveInOpen(out _hWaveIn, (uint)inDev, ref fmt, _inCallback, IntPtr.Zero, CallbackFunction);
                if (rIn != 0)
                {
                    error = $"Failed to open microphone for monitoring (WinMM {rIn}).";
                    CleanupLocked();
                    return false;
                }

                int hdrSize = Marshal.SizeOf<WaveHdr>();
                for (int i = 0; i < BufferCount; i++)
                {
                    var outSlot = CreateSlot(hdrSize);
                    waveOutPrepareHeader(_hWaveOut, outSlot.HeaderPtr, hdrSize);
                    _outBuffers.Add(outSlot);

                    var inSlot = CreateSlot(hdrSize);
                    waveInPrepareHeader(_hWaveIn, inSlot.HeaderPtr, hdrSize);
                    waveInAddBuffer(_hWaveIn, inSlot.HeaderPtr, hdrSize);
                    _inBuffers.Add(inSlot);
                }

                _outIndex = 0;
                _running = true;
                waveInStart(_hWaveIn);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                CleanupLocked();
                return false;
            }
        }
    }

    public void Stop()
    {
        lock (_lock)
        {
            CleanupLocked();
        }
    }

    private void OnWaveIn(IntPtr hwi, uint uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2)
    {
        if (!_running || uMsg != WimData || dwParam1 == IntPtr.Zero) return;

        var hdr = Marshal.PtrToStructure<WaveHdr>(dwParam1);
        int recorded = (int)hdr.BytesRecorded;
        if (recorded > 0 && _outBuffers.Count > 0 && _hWaveOut != IntPtr.Zero)
        {
            var outSlot = _outBuffers[_outIndex % _outBuffers.Count];
            _outIndex++;

            var temp = new byte[Math.Min(recorded, BufferBytes)];
            Marshal.Copy(hdr.Data, temp, 0, temp.Length);

            float gain = Math.Clamp(MonitorGain, 0f, 1f);
            for (int i = 0; i + 1 < temp.Length; i += 2)
            {
                short s = (short)(temp[i] | (temp[i + 1] << 8));
                int scaled = Math.Clamp((int)(s * gain), short.MinValue, short.MaxValue);
                temp[i] = (byte)(scaled & 0xFF);
                temp[i + 1] = (byte)((scaled >> 8) & 0xFF);
            }

            Marshal.Copy(temp, 0, outSlot.DataPtr, temp.Length);
            var outHdr = Marshal.PtrToStructure<WaveHdr>(outSlot.HeaderPtr);
            outHdr.BufferLength = (uint)temp.Length;
            Marshal.StructureToPtr(outHdr, outSlot.HeaderPtr, false);
            waveOutWrite(_hWaveOut, outSlot.HeaderPtr, Marshal.SizeOf<WaveHdr>());
        }

        if (_running && _hWaveIn != IntPtr.Zero)
        {
            waveInAddBuffer(_hWaveIn, dwParam1, Marshal.SizeOf<WaveHdr>());
        }
    }

    private void OnWaveOut(IntPtr hwo, uint uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2)
    {
        // Buffers are reused round-robin; nothing to free here.
    }

    private void CleanupLocked()
    {
        _running = false;
        int hdrSize = Marshal.SizeOf<WaveHdr>();

        if (_hWaveIn != IntPtr.Zero)
        {
            try { waveInStop(_hWaveIn); waveInReset(_hWaveIn); } catch { }
            foreach (var s in _inBuffers)
            {
                try { waveInUnprepareHeader(_hWaveIn, s.HeaderPtr, hdrSize); } catch { }
                FreeSlot(s);
            }
            _inBuffers.Clear();
            try { waveInClose(_hWaveIn); } catch { }
            _hWaveIn = IntPtr.Zero;
        }

        if (_hWaveOut != IntPtr.Zero)
        {
            try { waveOutReset(_hWaveOut); } catch { }
            foreach (var s in _outBuffers)
            {
                try { waveOutUnprepareHeader(_hWaveOut, s.HeaderPtr, hdrSize); } catch { }
                FreeSlot(s);
            }
            _outBuffers.Clear();
            try { waveOutClose(_hWaveOut); } catch { }
            _hWaveOut = IntPtr.Zero;
        }
    }

    private static BufferSlot CreateSlot(int hdrSize)
    {
        IntPtr dataPtr = Marshal.AllocHGlobal(BufferBytes);
        IntPtr hdrPtr = Marshal.AllocHGlobal(hdrSize);
        var hdr = new WaveHdr
        {
            Data = dataPtr,
            BufferLength = BufferBytes
        };
        Marshal.StructureToPtr(hdr, hdrPtr, false);
        return new BufferSlot(hdrPtr, dataPtr);
    }

    private static void FreeSlot(BufferSlot slot)
    {
        Marshal.FreeHGlobal(slot.HeaderPtr);
        Marshal.FreeHGlobal(slot.DataPtr);
    }

    private static int FindWaveDeviceId(bool isInput, string nameFragment)
    {
        int count = isInput ? (int)waveInGetNumDevs() : (int)waveOutGetNumDevs();
        for (int i = 0; i < count; i++)
        {
            if (isInput)
            {
                if (waveInGetDevCaps(i, out var caps, (uint)Marshal.SizeOf<WaveInCaps>()) == 0 &&
                    caps.ProductName.Contains(nameFragment, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            else
            {
                if (waveOutGetDevCaps(i, out var caps, (uint)Marshal.SizeOf<WaveOutCaps>()) == 0 &&
                    caps.ProductName.Contains(nameFragment, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
        }
        return unchecked((int)WaveMapper);
    }

    public void Dispose() => Stop();

    private readonly record struct BufferSlot(IntPtr HeaderPtr, IntPtr DataPtr);

    private delegate void WaveCallback(IntPtr handle, uint uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2);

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
    private struct WaveInCaps
    {
        public ushort Mid;
        public ushort Pid;
        public uint DriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string ProductName;
        public uint Formats;
        public ushort Channels;
        public ushort Reserved1;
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

    [DllImport("winmm.dll")] private static extern uint waveInGetNumDevs();
    [DllImport("winmm.dll")] private static extern uint waveOutGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern uint waveInGetDevCaps(int id, out WaveInCaps caps, uint size);
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern uint waveOutGetDevCaps(int id, out WaveOutCaps caps, uint size);
    [DllImport("winmm.dll")] private static extern uint waveInOpen(out IntPtr hwi, uint id, ref WaveFormatEx fmt, WaveCallback cb, IntPtr inst, uint flags);
    [DllImport("winmm.dll")] private static extern uint waveOutOpen(out IntPtr hwo, uint id, ref WaveFormatEx fmt, WaveCallback cb, IntPtr inst, uint flags);
    [DllImport("winmm.dll")] private static extern uint waveInPrepareHeader(IntPtr hwi, IntPtr hdr, int size);
    [DllImport("winmm.dll")] private static extern uint waveInUnprepareHeader(IntPtr hwi, IntPtr hdr, int size);
    [DllImport("winmm.dll")] private static extern uint waveInAddBuffer(IntPtr hwi, IntPtr hdr, int size);
    [DllImport("winmm.dll")] private static extern uint waveInStart(IntPtr hwi);
    [DllImport("winmm.dll")] private static extern uint waveInStop(IntPtr hwi);
    [DllImport("winmm.dll")] private static extern uint waveInReset(IntPtr hwi);
    [DllImport("winmm.dll")] private static extern uint waveInClose(IntPtr hwi);
    [DllImport("winmm.dll")] private static extern uint waveOutPrepareHeader(IntPtr hwo, IntPtr hdr, int size);
    [DllImport("winmm.dll")] private static extern uint waveOutUnprepareHeader(IntPtr hwo, IntPtr hdr, int size);
    [DllImport("winmm.dll")] private static extern uint waveOutWrite(IntPtr hwo, IntPtr hdr, int size);
    [DllImport("winmm.dll")] private static extern uint waveOutReset(IntPtr hwo);
    [DllImport("winmm.dll")] private static extern uint waveOutClose(IntPtr hwo);
}
