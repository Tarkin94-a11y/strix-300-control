using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Strix300Control.Models;

namespace Strix300Control.Services;

/// <summary>
/// Read-only diagnostics inspecting what ASUS / Armoury Crate drivers, APOs, services,
/// and background processes are currently attached to the headset. Never modifies the system.
/// </summary>
public sealed class DriverDiagnosticsService
{
    private static readonly string[] WatchedServices =
    [
        "ArmouryCrateService",
        "ROG Live Service",
        "asComSvc",
        "AsusCertService",
        "AsusFanControlService",
        "ArmouryLiveUpdate",
        "ArmouryCrateDownloadTool",
        "AsusROGLSLService",
        "AsusUpdateCheck"
    ];

    private static readonly string[] WatchedProcesses =
    [
        "ArmourySocketServer",
        "asus_framework",
        "ArmouryAudioAgent",
        "ledcontrolservice3",
        "ArmouryCrate.UserSessionHelper",
        "ArmouryCrate",
        "ROGLiveService"
    ];

    public DriverStatusReport Inspect()
    {
        bool usbPresent = false;
        string audioDesc = "—", audioProvider = "—", audioVer = "—";
        bool usingMsUsbAudio = false;

        try
        {
            using var mi00 = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB\VID_0B05&PID_1859&MI_00");
            if (mi00 is not null)
            {
                foreach (var sub in mi00.GetSubKeyNames())
                {
                    usbPresent = true;
                    using var devKey = mi00.OpenSubKey(sub);
                    string svc = devKey?.GetValue("Service") as string ?? "";
                    usingMsUsbAudio = string.Equals(svc, "usbaudio", StringComparison.OrdinalIgnoreCase);
                    audioDesc = devKey?.GetValue("FriendlyName") as string
                        ?? devKey?.GetValue("DeviceDesc") as string
                        ?? "USB Audio Device";
                    string drvRef = devKey?.GetValue("Driver") as string ?? "";
                    if (!string.IsNullOrWhiteSpace(drvRef))
                    {
                        using var clsKey = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Class\{drvRef}");
                        audioProvider = clsKey?.GetValue("ProviderName") as string ?? "—";
                        audioVer = clsKey?.GetValue("DriverVersion") as string ?? "—";
                    }
                    break;
                }
            }
        }
        catch { /* ignore */ }

        bool hidInf = false;
        string hidInfo = "Není nainstalován (používá se čistý Windows HID).";
        try
        {
            using var mi03 = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB\VID_0B05&PID_1859&MI_03");
            if (mi03 is not null)
            {
                foreach (var sub in mi03.GetSubKeyNames())
                {
                    using var devKey = mi03.OpenSubKey(sub);
                    string drvRef = devKey?.GetValue("Driver") as string ?? "";
                    if (!string.IsNullOrWhiteSpace(drvRef))
                    {
                        using var clsKey = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Class\{drvRef}");
                        string prov = clsKey?.GetValue("ProviderName") as string ?? "";
                        string inf = clsKey?.GetValue("InfPath") as string ?? "";
                        string ver = clsKey?.GetValue("DriverVersion") as string ?? "";
                        if (prov.Contains("ASUS", StringComparison.OrdinalIgnoreCase))
                        {
                            hidInf = true;
                            hidInfo = $"{inf} ({ver}) — ASUS wrapper nad input.inf s ArmouryLiveUpdate.exe.";
                        }
                        else
                        {
                            hidInfo = $"{inf} ({prov} {ver})";
                        }
                    }
                    break;
                }
            }
        }
        catch { /* ignore */ }

        bool savitech = false;
        string savitechInfo = "Nepřítomen.";
        string savitechDll = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\drivers\LhdcXAsusUsbApo.dll");
        if (File.Exists(savitechDll))
        {
            var fi = new FileInfo(savitechDll);
            savitech = true;
            savitechInfo = $"LhdcXAsusUsbApo.dll ({fi.Length / (1024.0 * 1024.0):0.0} MB) — softwarový APO efekt od ASUS/Savitech.";
        }

        bool fortemedia = false;
        string fortemediaInfo = "Nepřítomen.";
        string fmDat = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\drivers\SAMSfpu_0B051859.dat");
        if (File.Exists(fmDat))
        {
            fortemedia = true;
            fortemediaInfo = "SAMSfpu_0B051859.dat / FMUSBAPO — softwarové potlačení šumu mikrofonu.";
        }

        var services = QueryWatchedServices();

        var procs = new List<string>();
        try
        {
            foreach (var procName in WatchedProcesses)
            {
                var found = Process.GetProcessesByName(procName);
                if (found.Length > 0)
                {
                    long memMb = found.Sum(p =>
                    {
                        try { return p.WorkingSet64; } catch { return 0L; }
                    }) / (1024 * 1024);
                    procs.Add($"{procName}.exe ({memMb} MB)");
                    foreach (var p in found) p.Dispose();
                }
            }
        }
        catch { /* ignore */ }

        return new DriverStatusReport
        {
            HeadsetUsbPresent = usbPresent,
            AudioDriverName = CleanDesc(audioDesc),
            AudioDriverProvider = audioProvider,
            AudioDriverVersion = audioVer,
            UsingMicrosoftUsbAudio = usingMsUsbAudio,
            SavitechApoAttached = savitech,
            SavitechApoInfo = savitechInfo,
            ForteMediaApoAttached = fortemedia,
            ForteMediaApoInfo = fortemediaInfo,
            RogAudioHidInfPresent = hidInf,
            RogAudioHidInfo = hidInfo,
            ArmouryServices = services,
            ArmouryProcesses = procs
        };
    }

    private static List<ServiceStatusItem> QueryWatchedServices()
    {
        var result = new List<ServiceStatusItem>();
        IntPtr scm = OpenSCManager(null, null, 0x0001 /* SC_MANAGER_CONNECT */);
        if (scm == IntPtr.Zero) return result;
        try
        {
            foreach (var name in WatchedServices)
            {
                IntPtr svc = OpenService(scm, name, 0x0004 /* SERVICE_QUERY_STATUS */);
                if (svc == IntPtr.Zero) continue;
                try
                {
                    string statusText = "Neznámý";
                    if (QueryServiceStatus(svc, out var st))
                    {
                        statusText = st.CurrentState switch
                        {
                            4 => "Běží",
                            1 => "Zastavena",
                            2 => "Spouští se",
                            3 => "Zastavuje se",
                            _ => st.CurrentState.ToString()
                        };
                    }

                    string display = name;
                    string startType = "—";
                    using (var rk = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{name}"))
                    {
                        if (rk is not null)
                        {
                            if (rk.GetValue("DisplayName") is string dn && !string.IsNullOrWhiteSpace(dn))
                                display = dn;
                            startType = rk.GetValue("Start") is int stVal ? stVal switch
                            {
                                2 => "Auto",
                                3 => "Ručně",
                                4 => "Zakázána",
                                _ => stVal.ToString()
                            } : "—";
                        }
                    }

                    result.Add(new ServiceStatusItem(name, display, statusText, startType));
                }
                finally
                {
                    CloseServiceHandle(svc);
                }
            }
        }
        finally
        {
            CloseServiceHandle(scm);
        }
        return result;
    }

    private static string CleanDesc(string raw)
    {
        int semi = raw.LastIndexOf(';');
        return semi >= 0 && semi + 1 < raw.Length ? raw[(semi + 1)..] : raw;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceStatus
    {
        public uint ServiceType;
        public uint CurrentState;
        public uint ControlsAccepted;
        public uint Win32ExitCode;
        public uint ServiceSpecificExitCode;
        public uint CheckPoint;
        public uint WaitHint;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenSCManager(string? machineName, string? databaseName, uint desiredAccess);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenService(IntPtr scManager, string serviceName, uint desiredAccess);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool QueryServiceStatus(IntPtr service, out ServiceStatus serviceStatus);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CloseServiceHandle(IntPtr scObject);
}
