namespace Strix300Control.Models;

public sealed class AppSettings
{
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public bool GlobalMicHotkeyEnabled { get; set; } = true;

    // Sound Optimization Profile
    public string ActiveSoundProfile { get; set; } = "Flat";

    // Channel Volume (SL, RL, FL, FC, Sub, FR, RR, SR) in dB (-6 to +9)
    public double[] ChannelGainsDb { get; set; } = new double[8];

    // Spatial & Enhancements
    public bool VirtualSurroundEnabled { get; set; } = false;
    public bool BassBoostEnabled { get; set; } = false;
    public double BassBoostAmount { get; set; } = 50.0; // 0..100 %
    public bool CompressorEnabled { get; set; } = false;
    public double CompressorAmount { get; set; } = 50.0; // 0..100 %
    public bool VoiceClarityEnabled { get; set; } = false;
    public double VoiceClarityAmount { get; set; } = 50.0; // 0..100 %

    // Reverb
    public bool ReverbEnabled { get; set; } = false;
    public string ReverbPreset { get; set; } = "Studio";
    public double ReverbAmount { get; set; } = 35.0; // 0..100 %

    // Equalizer
    public bool EqEnabled { get; set; } = false;
    public string ActiveEqPreset { get; set; } = "Flat";
    public double PreampDb { get; set; } = 0.0;
    public double[] CustomEqBands { get; set; } = new double[10];
    public double[] LastAppliedEqBands { get; set; } = new double[10];

    // Microphone Enhancements
    public bool NoiseGateEnabled { get; set; } = false;
    public double NoiseGateAmount { get; set; } = 35.0; // 0..100 %
    public bool PerfectVoiceEnabled { get; set; } = false;
    public double PerfectVoiceAmount { get; set; } = 60.0; // 0..100 %
}

public sealed record EqPreset(string Name, string Description, double PreampDb, double[] GainsDb)
{
    public static readonly int[] Frequencies = [32, 64, 125, 250, 500, 1000, 2000, 4000, 8000, 16000];
    public static readonly string[] FrequencyLabels = ["32", "64", "125", "250", "500", "1K", "2K", "4K", "8K", "16K"];

    public static readonly string[] ChannelLabels = ["SL", "RL", "FL", "FC", "Sub", "FR", "RR", "SR"];
    public static readonly string[] ReverbPresets = ["Studio", "Theater", "Concert Hall", "Stadium", "Room", "Cathedral"];

    public static readonly IReadOnlyList<EqPreset> BuiltIn =
    [
        new("Flat", "Neutral, no adjustments", 0.0, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]),
        new("Default", "Subtle balanced lift", -1.5, [1.5, 1.0, -1.0, -0.5, 0, 0.5, 1.5, 2.0, 1.0, 1.0]),
        new("Gaming", "Fuller bass and crisp details", -2.5, [3.0, 2.5, 1.0, 0, 0, 1.0, 2.0, 2.5, 2.0, 1.0]),
        new("FPS (Footsteps)", "Boosted footsteps and cues, reduced rumble", -3.0, [-3.0, -2.5, -1.0, 0.5, 1.5, 2.5, 4.0, 4.5, 2.5, 0.5]),
        new("Music", "Balanced V-shape tuning for music", -3.0, [3.5, 3.0, 1.5, 0, -0.5, 0, 1.5, 2.5, 3.0, 2.5]),
        new("Movie", "Deep sub-bass and clear dialogue", -3.5, [4.5, 4.0, 2.0, 0.5, 1.5, 2.0, 1.5, 1.0, 1.5, 1.0]),
        new("Voice", "Clear speech for Discord and calls", -2.0, [-5.0, -4.0, -2.0, 1.0, 3.0, 3.5, 3.0, 1.5, -1.0, -2.0]),
        new("Bass Boost", "Strong low end without clipping", -5.5, [6.0, 5.5, 4.0, 2.0, 0.5, 0, 0, 0, 0.5, 0.5]),
        new("Custom", "User-defined curve", 0.0, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]),
    ];
}

public sealed record SoundProfilePreset(
    string Name,
    bool VirtualSurround,
    bool BassBoost,
    double BassBoostAmount,
    bool Compressor,
    double CompressorAmount,
    bool VoiceClarity,
    double VoiceClarityAmount,
    bool Reverb,
    string ReverbPreset,
    double ReverbAmount,
    string EqPresetName)
{
    public static readonly IReadOnlyList<SoundProfilePreset> BuiltIn =
    [
        new("Flat", false, false, 0, false, 0, false, 0, false, "Studio", 0, "Flat"),
        new("FPS", true, false, 20, true, 40, true, 55, false, "Studio", 0, "FPS (Footsteps)"),
        new("Gaming", true, true, 45, false, 30, true, 30, true, "Room", 20, "Gaming"),
        new("Racing", true, true, 65, true, 35, false, 0, false, "Stadium", 15, "Bass Boost"),
        new("RPG", true, true, 40, false, 25, true, 35, true, "Concert Hall", 25, "Gaming"),
        new("Movie", true, true, 55, true, 45, true, 50, true, "Theater", 30, "Movie"),
        new("Music", false, true, 30, false, 0, false, 0, false, "Studio", 15, "Music"),
        new("Communication", false, false, 0, true, 50, true, 75, false, "Studio", 0, "Voice"),
        new("Custom", false, false, 50, false, 50, false, 50, false, "Studio", 35, "Custom"),
    ];
}

public sealed record AudioSessionItem(
    string Id,
    string DisplayName,
    uint ProcessId,
    float Volume,
    bool Muted,
    float Peak);

public sealed class HeadsetSnapshot
{
    public bool UsbConnected { get; init; }
    public bool RenderAvailable { get; init; }
    public bool CaptureAvailable { get; init; }

    public string? RenderEndpointId { get; init; }
    public string RenderName { get; init; } = "—";
    public string RenderFormat { get; init; } = "—";
    public string RenderBitDepth { get; init; } = "16 Bits";
    public string RenderSampleRate { get; init; } = "48000 Hz";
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
