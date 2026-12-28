namespace Strix300Control.Models;

public sealed class AppSettings
{
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public bool GlobalMicHotkeyEnabled { get; set; } = true;
    public bool EqEnabled { get; set; } = false;
    public string ActiveEqPreset { get; set; } = "Flat";
    public double PreampDb { get; set; } = 0.0;
    public double[] CustomEqBands { get; set; } = new double[10];
    public double[] LastAppliedEqBands { get; set; } = new double[10];
}

public sealed record EqPreset(string Name, string Description, double PreampDb, double[] GainsDb)
{
    public static readonly int[] Frequencies = [31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000];
    public static readonly string[] FrequencyLabels = ["31", "62", "125", "250", "500", "1k", "2k", "4k", "8k", "16k"];

    public static readonly IReadOnlyList<EqPreset> BuiltIn =
    [
        new("Flat", "Neutral, no adjustments", 0.0, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]),
        new("Gaming", "Fuller bass and crisp details", -2.5, [3.0, 2.5, 1.0, 0, 0, 1.0, 2.0, 2.5, 2.0, 1.0]),
        new("FPS (Footsteps)", "Boosted footsteps and cues, reduced rumble", -3.0, [-3.0, -2.5, -1.0, 0.5, 1.5, 2.5, 4.0, 4.5, 2.5, 0.5]),
        new("Music", "Balanced V-shape tuning for music", -3.0, [3.5, 3.0, 1.5, 0, -0.5, 0, 1.5, 2.5, 3.0, 2.5]),
        new("Movie", "Deep sub-bass and clear dialogue", -3.5, [4.5, 4.0, 2.0, 0.5, 1.5, 2.0, 1.5, 1.0, 1.5, 1.0]),
        new("Voice", "Clear speech for Discord and calls", -2.0, [-5.0, -4.0, -2.0, 1.0, 3.0, 3.5, 3.0, 1.5, -1.0, -2.0]),
        new("Bass Boost", "Strong low end without clipping", -5.5, [6.0, 5.5, 4.0, 2.0, 0.5, 0, 0, 0, 0.5, 0.5]),
        new("Custom", "User-defined curve", 0.0, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]),
    ];
}

public sealed class HeadsetSnapshot
{
    public bool UsbConnected { get; init; }
    public bool RenderAvailable { get; init; }
    public bool CaptureAvailable { get; init; }

    public string? RenderEndpointId { get; init; }
    public string RenderName { get; init; } = "—";
    public string RenderFormat { get; init; } = "—";
    public bool RenderIsDefault { get; init; }
    public bool RenderIsDefaultComm { get; init; }
    public float RenderVolume { get; init; }
    public float RenderVolumeDb { get; init; }
    public bool RenderMuted { get; init; }
    public float RenderPeakLeft { get; init; }
    public float RenderPeakRight { get; init; }

    public string? CaptureEndpointId { get; init; }
    public string CaptureName { get; init; } = "—";
    public string CaptureFormat { get; init; } = "—";
    public bool CaptureIsDefault { get; init; }
    public bool CaptureIsDefaultComm { get; init; }
    public float CaptureVolume { get; init; }
    public float CaptureVolumeDb { get; init; }
    public bool CaptureMuted { get; init; }
    public float CapturePeak { get; init; }

    public HidDeviceInfo HidInfo { get; init; } = new();
}

public sealed class HidDeviceInfo
{
    public bool Found { get; init; }
    public string DevicePath { get; init; } = string.Empty;
    public string Manufacturer { get; init; } = "—";
    public string Product { get; init; } = "—";
    public ushort UsagePage { get; init; }
    public ushort Usage { get; init; }
    public ushort InputLength { get; init; }
    public ushort OutputLength { get; init; }
    public ushort FeatureLength { get; init; }
}

public sealed class DriverStatusReport
{
    public bool HeadsetUsbPresent { get; init; }
    public string AudioDriverName { get; init; } = "—";
    public string AudioDriverProvider { get; init; } = "—";
    public string AudioDriverVersion { get; init; } = "—";
    public bool UsingMicrosoftUsbAudio { get; init; }

    public bool SavitechApoAttached { get; init; }
    public string SavitechApoInfo { get; init; } = string.Empty;

    public bool ForteMediaApoAttached { get; init; }
    public string ForteMediaApoInfo { get; init; } = string.Empty;

    public bool RogAudioHidInfPresent { get; init; }
    public string RogAudioHidInfo { get; init; } = string.Empty;

    public List<ServiceStatusItem> ArmouryServices { get; init; } = [];
    public List<string> ArmouryProcesses { get; init; } = [];
}

public sealed record ServiceStatusItem(string Name, string DisplayName, string Status, string StartType);
