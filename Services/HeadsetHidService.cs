using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Strix300Control.Models;

namespace Strix300Control.Services;

/// <summary>
/// Read-only inspection of the ROG Strix Fusion 300 HID interface (VID_0B05&PID_1859&MI_03).
/// Intentionally does not transmit unverified raw bytes to firmware.
/// Once the LED packet format (Static / Breathing / Off) is verified via USB capture,
/// write support can be added here cleanly.
/// </summary>
public sealed class HeadsetHidService
{
    private const string Filter = "vid_0b05&pid_1859";
    private const int DigcfPresent = 0x02;
    private const int DigcfDeviceInterface = 0x10;
    private const uint FileShareReadWrite = 0x03;
    private const uint OpenExisting = 3;

    public HidDeviceInfo QueryDevice()
    {
        HidD_GetHidGuid(out Guid hidGuid);
        IntPtr deviceInfoSet = SetupDiGetClassDevs(ref hidGuid, null, IntPtr.Zero, DigcfPresent | DigcfDeviceInterface);
        if (deviceInfoSet == IntPtr.Zero || deviceInfoSet == new IntPtr(-1))
            return new HidDeviceInfo();

        try
        {
            var data = new SpDeviceInterfaceData { CbSize = Marshal.SizeOf<SpDeviceInterfaceData>() };
            for (int i = 0; SetupDiEnumDeviceInterfaces(deviceInfoSet, IntPtr.Zero, ref hidGuid, i, ref data); i++)
            {
                var detail = new SpDeviceInterfaceDetailData { CbSize = IntPtr.Size == 8 ? 8 : 6 };
                if (!SetupDiGetDeviceInterfaceDetail(deviceInfoSet, ref data, ref detail, Marshal.SizeOf(detail), out _, IntPtr.Zero))
                    continue;

                if (detail.DevicePath.IndexOf(Filter, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                using var handle = CreateFile(detail.DevicePath, 0, FileShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
                if (handle.IsInvalid)
                {
                    return new HidDeviceInfo
                    {
                        Found = true,
                        DevicePath = detail.DevicePath
                    };
                }

                ushort usagePage = 0, usage = 0, inLen = 0, outLen = 0, featLen = 0;
                if (HidD_GetPreparsedData(handle, out IntPtr preparsed))
                {
                    try
                    {
                        if (HidP_GetCaps(preparsed, out var caps) == 0x00110000)
                        {
                            usagePage = caps.UsagePage;
                            usage = caps.Usage;
                            inLen = caps.InputReportByteLength;
                            outLen = caps.OutputReportByteLength;
                            featLen = caps.FeatureReportByteLength;
                        }
                    }
                    finally
                    {
                        HidD_FreePreparsedData(preparsed);
                    }
                }

                var sb = new StringBuilder(256);
                string mfg = HidD_GetManufacturerString(handle, sb, sb.Capacity * 2) ? sb.ToString() : "—";
                sb.Clear();
                string prod = HidD_GetProductString(handle, sb, sb.Capacity * 2) ? sb.ToString() : "—";

                return new HidDeviceInfo
                {
                    Found = true,
                    DevicePath = detail.DevicePath,
                    Manufacturer = mfg,
                    Product = prod,
                    UsagePage = usagePage,
                    Usage = usage,
                    InputLength = inLen,
                    OutputLength = outLen,
                    FeatureLength = featLen
                };
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }

        return new HidDeviceInfo();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpDeviceInterfaceData
    {
        public int CbSize;
        public Guid InterfaceClassGuid;
        public int Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct SpDeviceInterfaceDetailData
    {
        public int CbSize;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
        public string DevicePath;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HidpCaps
    {
        public ushort Usage;
        public ushort UsagePage;
        public ushort InputReportByteLength;
        public ushort OutputReportByteLength;
        public ushort FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
        public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes;
        public ushort NumberInputButtonCaps;
        public ushort NumberInputValueCaps;
        public ushort NumberInputDataIndices;
        public ushort NumberOutputButtonCaps;
        public ushort NumberOutputValueCaps;
        public ushort NumberOutputDataIndices;
        public ushort NumberFeatureButtonCaps;
        public ushort NumberFeatureValueCaps;
        public ushort NumberFeatureDataIndices;
    }

    [DllImport("hid.dll")]
    private static extern void HidD_GetHidGuid(out Guid hidGuid);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, string? enumerator, IntPtr hwndParent, int flags);

    [DllImport("setupapi.dll")]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, int memberIndex, ref SpDeviceInterfaceData deviceInterfaceData);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SpDeviceInterfaceData deviceInterfaceData, ref SpDeviceInterfaceDetailData deviceInterfaceDetailData, int detailSize, out int requiredSize, IntPtr deviceInfoData);

    [DllImport("setupapi.dll")]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("hid.dll")]
    private static extern bool HidD_GetPreparsedData(SafeFileHandle hidDeviceObject, out IntPtr preparsedData);

    [DllImport("hid.dll")]
    private static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

    [DllImport("hid.dll")]
    private static extern int HidP_GetCaps(IntPtr preparsedData, out HidpCaps capabilities);

    [DllImport("hid.dll", CharSet = CharSet.Unicode)]
    private static extern bool HidD_GetManufacturerString(SafeFileHandle hidDeviceObject, StringBuilder buffer, int bufferLength);

    [DllImport("hid.dll", CharSet = CharSet.Unicode)]
    private static extern bool HidD_GetProductString(SafeFileHandle hidDeviceObject, StringBuilder buffer, int bufferLength);
}
