using System.Runtime.InteropServices;
using Strix300Control.Models;

namespace Strix300Control.Services;

/// <summary>
/// Pure Windows Core Audio (WASAPI) controller targeting the ROG Strix Fusion 300
/// (USB VID_0B05 & PID_1859) without any ASUS driver or Armoury Crate dependency.
/// </summary>
public sealed class CoreAudioService : IDisposable
{
    public const string TargetVidPid = "vid_0b05&pid_1859";
    private const int ERender = 0;
    private const int ECapture = 1;
    private const int EConsole = 0;
    private const int EMultimedia = 1;
    private const int ECommunications = 2;
    private const int DeviceStateActive = 1;
    private const int ClsCtxAll = 23;

    private static readonly PropertyKey PKeyFriendlyName = new(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 14);
    private static readonly PropertyKey PKeyDeviceDesc = new(new Guid("b3f8fa53-0004-438e-9003-51a46e139bfc"), 6);
    private static readonly PropertyKey PKeyEndpointInterfacePath = new(new Guid("233164c8-1b2c-4c7d-bc68-b671687a2567"), 1);
    private static readonly PropertyKey PKeyDeviceFormat = new(new Guid("f19f064d-082c-4e27-bc73-6882a1bb8e4c"), 0);
    private static readonly PropertyKey PKeyEnumeratorInstance = new(new Guid("b3f8fa53-0004-438e-9003-51a46e139bfc"), 2);

    private static Guid IidEndpointVolume = new("5CDF2C82-841E-4546-9722-0CF74078229A");
    private static Guid IidMeterInfo = new("C02216F6-8C67-4B5B-9D00-D008E73E0064");

    private IMMDeviceEnumerator? _enumerator;
    private string? _cachedRenderId;
    private string? _cachedCaptureId;
    private IAudioEndpointVolume? _renderVolume;
    private IAudioMeterInformation? _renderMeter;
    private IAudioEndpointVolume? _captureVolume;
    private IAudioMeterInformation? _captureMeter;
    private HeadsetSnapshot _cachedMetadata = new();
    private long _lastDiscoveryTick = -10_000;
    private bool _disposed;

    public CoreAudioService()
    {
        _enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
    }

    public HeadsetSnapshot ReadSnapshot(HidDeviceInfo hidInfo, bool forceDiscovery = false)
    {
        if (_disposed || _enumerator is null)
            return new HeadsetSnapshot { HidInfo = hidInfo };

        try
        {
            long now = Environment.TickCount64;
            bool needDiscovery = forceDiscovery || (now - _lastDiscoveryTick) >= 1500;
            if (needDiscovery)
            {
                _lastDiscoveryTick = now;
                RefreshMetadataAndHandles();
            }

            float rVol = 0, rDb = 0, rPeakL = 0, rPeakR = 0;
            bool rMute = false;
            if (_renderVolume is not null)
            {
                try
                {
                    _renderVolume.GetMasterVolumeLevelScalar(out rVol);
                    _renderVolume.GetMasterVolumeLevel(out rDb);
                    _renderVolume.GetMute(out rMute);
                }
                catch { InvalidateRenderHandles(); _lastDiscoveryTick = -10_000; }
            }
            if (_renderMeter is not null)
            {
                try
                {
                    _renderMeter.GetMeteringChannelCount(out int ch);
                    if (ch >= 2)
                    {
                        var vals = new float[ch];
                        _renderMeter.GetChannelsPeakValues(ch, vals);
                        rPeakL = vals[0];
                        rPeakR = vals[1];
                    }
                    else
                    {
                        _renderMeter.GetPeakValue(out float p);
                        rPeakL = p;
                        rPeakR = p;
                    }
                }
                catch { /* ignore transient meter error */ }
            }

            float cVol = 0, cDb = 0, cPeak = 0;
            bool cMute = false;
            if (_captureVolume is not null)
            {
                try
                {
                    _captureVolume.GetMasterVolumeLevelScalar(out cVol);
                    _captureVolume.GetMasterVolumeLevel(out cDb);
                    _captureVolume.GetMute(out cMute);
                }
                catch { InvalidateCaptureHandles(); _lastDiscoveryTick = -10_000; }
            }
            if (_captureMeter is not null)
            {
                try
                {
                    _captureMeter.GetPeakValue(out cPeak);
                }
                catch { /* ignore */ }
            }

            var meta = _cachedMetadata;
            return new HeadsetSnapshot
            {
                UsbConnected = meta.RenderAvailable || meta.CaptureAvailable || hidInfo.Found,
                RenderAvailable = meta.RenderAvailable,
                CaptureAvailable = meta.CaptureAvailable,
                RenderEndpointId = meta.RenderEndpointId,
                RenderName = meta.RenderName,
                RenderFormat = meta.RenderFormat,
                RenderIsDefault = meta.RenderIsDefault,
                RenderIsDefaultComm = meta.RenderIsDefaultComm,
                RenderVolume = rVol,
                RenderVolumeDb = rDb,
                RenderMuted = rMute,
                RenderPeakLeft = rPeakL,
                RenderPeakRight = rPeakR,
                CaptureEndpointId = meta.CaptureEndpointId,
                CaptureName = meta.CaptureName,
                CaptureFormat = meta.CaptureFormat,
                CaptureIsDefault = meta.CaptureIsDefault,
                CaptureIsDefaultComm = meta.CaptureIsDefaultComm,
                CaptureVolume = cVol,
                CaptureVolumeDb = cDb,
                CaptureMuted = cMute,
                CapturePeak = cPeak,
                HidInfo = hidInfo
            };
        }
        catch
        {
            InvalidateRenderHandles();
            InvalidateCaptureHandles();
            _lastDiscoveryTick = -10_000;
            return new HeadsetSnapshot { HidInfo = hidInfo };
        }
    }

    private void RefreshMetadataAndHandles()
    {
        if (_enumerator is null) return;
        string? defaultRenderConsole = GetDefaultEndpointId(ERender, EConsole);
        string? defaultRenderComm = GetDefaultEndpointId(ERender, ECommunications);
        string? defaultCaptureConsole = GetDefaultEndpointId(ECapture, EConsole);
        string? defaultCaptureComm = GetDefaultEndpointId(ECapture, ECommunications);

        var renderDev = FindTargetEndpoint(ERender, out var renderId, out var renderName, out var renderFormat);
        var captureDev = FindTargetEndpoint(ECapture, out var captureId, out var captureName, out var captureFormat);

        UpdateRenderHandles(renderDev, renderId);
        UpdateCaptureHandles(captureDev, captureId);

        if (renderDev is not null) Marshal.ReleaseComObject(renderDev);
        if (captureDev is not null) Marshal.ReleaseComObject(captureDev);

        _cachedMetadata = new HeadsetSnapshot
        {
            RenderAvailable = renderId is not null,
            CaptureAvailable = captureId is not null,
            RenderEndpointId = renderId,
            RenderName = renderName ?? "—",
            RenderFormat = renderFormat ?? "—",
            RenderIsDefault = renderId is not null && string.Equals(renderId, defaultRenderConsole, StringComparison.OrdinalIgnoreCase),
            RenderIsDefaultComm = renderId is not null && string.Equals(renderId, defaultRenderComm, StringComparison.OrdinalIgnoreCase),
            CaptureEndpointId = captureId,
            CaptureName = captureName ?? "—",
            CaptureFormat = captureFormat ?? "—",
            CaptureIsDefault = captureId is not null && string.Equals(captureId, defaultCaptureConsole, StringComparison.OrdinalIgnoreCase),
            CaptureIsDefaultComm = captureId is not null && string.Equals(captureId, defaultCaptureComm, StringComparison.OrdinalIgnoreCase)
        };
    }

    public void SetRenderVolume(float scalar)
    {
        scalar = Math.Clamp(scalar, 0f, 1f);
        try
        {
            var empty = Guid.Empty;
            _renderVolume?.SetMasterVolumeLevelScalar(scalar, ref empty);
        }
        catch { InvalidateRenderHandles(); }
    }

    public void SetRenderMute(bool mute)
    {
        try
        {
            var empty = Guid.Empty;
            _renderVolume?.SetMute(mute, ref empty);
        }
        catch { InvalidateRenderHandles(); }
    }

    public void ToggleRenderMute()
    {
        if (_renderVolume is null) return;
        try
        {
            _renderVolume.GetMute(out bool muted);
            var empty = Guid.Empty;
            _renderVolume.SetMute(!muted, ref empty);
        }
        catch { InvalidateRenderHandles(); }
    }

    public void SetCaptureVolume(float scalar)
    {
        scalar = Math.Clamp(scalar, 0f, 1f);
        try
        {
            var empty = Guid.Empty;
            _captureVolume?.SetMasterVolumeLevelScalar(scalar, ref empty);
        }
        catch { InvalidateCaptureHandles(); }
    }

    public void SetCaptureMute(bool mute)
    {
        try
        {
            var empty = Guid.Empty;
            _captureVolume?.SetMute(mute, ref empty);
        }
        catch { InvalidateCaptureHandles(); }
    }

    public bool? ToggleCaptureMute()
    {
        if (_captureVolume is null) return null;
        try
        {
            _captureVolume.GetMute(out bool muted);
            bool next = !muted;
            var empty = Guid.Empty;
            _captureVolume.SetMute(next, ref empty);
            return next;
        }
        catch
        {
            InvalidateCaptureHandles();
            return null;
        }
    }

    public bool SetDefaultEndpoint(string endpointId)
    {
        try
        {
            var policy = (IPolicyConfig)new PolicyConfigClientCom();
            try
            {
                policy.SetDefaultEndpoint(endpointId, EConsole);
                policy.SetDefaultEndpoint(endpointId, EMultimedia);
                policy.SetDefaultEndpoint(endpointId, ECommunications);
                return true;
            }
            finally
            {
                Marshal.ReleaseComObject(policy);
            }
        }
        catch
        {
            return false;
        }
    }

    private string? GetDefaultEndpointId(int dataFlow, int role)
    {
        if (_enumerator is null) return null;
        int hr = _enumerator.GetDefaultAudioEndpoint(dataFlow, role, out var dev);
        if (hr != 0 || dev is null) return null;
        try
        {
            dev.GetId(out string id);
            return id;
        }
        finally
        {
            Marshal.ReleaseComObject(dev);
        }
    }

    private IMMDevice? FindTargetEndpoint(int dataFlow, out string? id, out string? name, out string? format)
    {
        id = null;
        name = null;
        format = null;
        if (_enumerator is null) return null;

        int hr = _enumerator.EnumAudioEndpoints(dataFlow, DeviceStateActive, out var col);
        if (hr != 0 || col is null) return null;
        try
        {
            col.GetCount(out int count);
            for (int i = 0; i < count; i++)
            {
                col.Item(i, out var dev);
                if (dev is null) continue;

                bool keep = false;
                try
                {
                    if (dev.OpenPropertyStore(0, out var store) == 0 && store is not null)
                    {
                        try
                        {
                            string iface = GetPropString(store, PKeyEndpointInterfacePath);
                            string inst = GetPropString(store, PKeyEnumeratorInstance);
                            string desc = GetPropString(store, PKeyDeviceDesc);
                            string friendly = GetPropString(store, PKeyFriendlyName);

                            bool matches =
                                iface.Contains(TargetVidPid, StringComparison.OrdinalIgnoreCase) ||
                                inst.Contains(TargetVidPid, StringComparison.OrdinalIgnoreCase) ||
                                desc.Contains("ROG Strix HS", StringComparison.OrdinalIgnoreCase) ||
                                friendly.Contains("ROG Strix HS", StringComparison.OrdinalIgnoreCase) ||
                                friendly.Contains("FUSION 300", StringComparison.OrdinalIgnoreCase);

                            if (matches)
                            {
                                dev.GetId(out id);
                                name = string.IsNullOrWhiteSpace(friendly) ? desc : friendly;
                                format = ReadDeviceFormat(store);
                                keep = true;
                                return dev;
                            }
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(store);
                        }
                    }
                }
                finally
                {
                    if (!keep) Marshal.ReleaseComObject(dev);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(col);
        }
        return null;
    }

    private void UpdateRenderHandles(IMMDevice? dev, string? id)
    {
        if (id == _cachedRenderId && (id is null || _renderVolume is not null)) return;
        InvalidateRenderHandles();
        _cachedRenderId = id;
        if (dev is null) return;
        try
        {
            if (dev.Activate(ref IidEndpointVolume, ClsCtxAll, IntPtr.Zero, out var volObj) == 0)
                _renderVolume = (IAudioEndpointVolume)volObj;
            if (dev.Activate(ref IidMeterInfo, ClsCtxAll, IntPtr.Zero, out var meterObj) == 0)
                _renderMeter = (IAudioMeterInformation)meterObj;
        }
        catch
        {
            InvalidateRenderHandles();
        }
    }

    private void UpdateCaptureHandles(IMMDevice? dev, string? id)
    {
        if (id == _cachedCaptureId && (id is null || _captureVolume is not null)) return;
        InvalidateCaptureHandles();
        _cachedCaptureId = id;
        if (dev is null) return;
        try
        {
            if (dev.Activate(ref IidEndpointVolume, ClsCtxAll, IntPtr.Zero, out var volObj) == 0)
                _captureVolume = (IAudioEndpointVolume)volObj;
            if (dev.Activate(ref IidMeterInfo, ClsCtxAll, IntPtr.Zero, out var meterObj) == 0)
                _captureMeter = (IAudioMeterInformation)meterObj;
        }
        catch
        {
            InvalidateCaptureHandles();
        }
    }

    private void InvalidateRenderHandles()
    {
        _cachedRenderId = null;
        if (_renderVolume is not null) { Marshal.ReleaseComObject(_renderVolume); _renderVolume = null; }
        if (_renderMeter is not null) { Marshal.ReleaseComObject(_renderMeter); _renderMeter = null; }
    }

    private void InvalidateCaptureHandles()
    {
        _cachedCaptureId = null;
        if (_captureVolume is not null) { Marshal.ReleaseComObject(_captureVolume); _captureVolume = null; }
        if (_captureMeter is not null) { Marshal.ReleaseComObject(_captureMeter); _captureMeter = null; }
    }

    private static string GetPropString(IPropertyStore store, PropertyKey key)
    {
        if (store.GetValue(ref key, out var pv) != 0) return string.Empty;
        try
        {
            return pv.vt == 31 && pv.p != IntPtr.Zero
                ? Marshal.PtrToStringUni(pv.p) ?? string.Empty
                : string.Empty;
        }
        finally
        {
            PropVariantClear(ref pv);
        }
    }

    private static string ReadDeviceFormat(IPropertyStore store)
    {
        var key = PKeyDeviceFormat;
        if (store.GetValue(ref key, out var pv) != 0) return "—";
        try
        {
            // VT_BLOB = 65: pointer at offset 16 on x64 (cbSize at offset 8).
            if (pv.vt != 65 || pv.blobSize < 18 || pv.blobPtr == IntPtr.Zero) return "—";
            ushort channels = (ushort)Marshal.ReadInt16(pv.blobPtr, 2);
            int sampleRate = Marshal.ReadInt32(pv.blobPtr, 4);
            ushort bits = (ushort)Marshal.ReadInt16(pv.blobPtr, 14);
            string chLabel = channels switch
            {
                1 => "Mono",
                2 => "Stereo",
                6 => "5.1",
                8 => "7.1",
                _ => $"{channels} kan."
            };
            return $"{bits}-bit / {sampleRate / 1000.0:0.#} kHz / {chLabel}";
        }
        finally
        {
            PropVariantClear(ref pv);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        InvalidateRenderHandles();
        InvalidateCaptureHandles();
        if (_enumerator is not null)
        {
            Marshal.ReleaseComObject(_enumerator);
            _enumerator = null;
        }
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant pvar);

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey(Guid fmtid, uint pid)
    {
        public Guid fmtid = fmtid;
        public uint pid = pid;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct PropVariant
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public IntPtr p;
        [FieldOffset(8)] public uint blobSize;
        [FieldOffset(16)] public IntPtr blobPtr;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorCom { }

    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class PolicyConfigClientCom { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    }

    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetAt(int index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out int count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid eventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint ch, float levelDb, ref Guid eventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint ch, float level, ref Guid eventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint ch, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint ch, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid eventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
        [PreserveSig] int GetMeteringChannelCount(out int channelCount);
        [PreserveSig] int GetChannelsPeakValues(int channelCount, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] peakValues);
    }

    [Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string id, out IntPtr format);
        [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, int def, out IntPtr format);
        [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr endpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string id, int def, out long defaultPeriod, out long minPeriod);
        [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string id, ref long period);
        [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string id, out IntPtr mode);
        [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr mode);
        [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr key, out PropVariant value);
        [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr key, ref PropVariant value);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string id, int visible);
    }
}
