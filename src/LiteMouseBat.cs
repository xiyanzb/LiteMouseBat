using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("轻鼠电量 LiteMouseBat")]
[assembly: AssemblyDescription("多品牌无线鼠标状态栏实时电量监控（6 大免驱协议 · 纯透明融于任务栏）")]
[assembly: AssemblyProduct("轻鼠电量 LiteMouseBat")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyFileVersion("1.1.1.0")]

namespace LiteMouseBat
{
    #region Native Win32 / HID / SetupAPI Interop

    internal static class NativeWin
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;
            public DEVPROPKEY(Guid g, uint p) { fmtid = g; pid = p; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDP_CAPS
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

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDP_VALUE_CAPS
        {
            public ushort UsagePage;
            public byte ReportID;
            public byte IsAlias;
            public ushort BitField;
            public ushort LinkCollection;
            public ushort LinkUsage;
            public ushort LinkUsagePage;
            public byte IsRange;
            public byte IsStringRange;
            public byte IsDesignatorRange;
            public byte IsAbsolute;
            public byte HasNull;
            public byte Reserved;
            public ushort BitSize;
            public ushort ReportCount;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
            public ushort[] Reserved2;
            public uint UnitsExp;
            public uint Units;
            public int LogicalMin;
            public int LogicalMax;
            public int PhysicalMin;
            public int PhysicalMax;
            public ushort UsageMin;
            public ushort UsageMax;
            public ushort StringMin;
            public ushort StringMax;
            public ushort DesignatorMin;
            public ushort DesignatorMax;
            public ushort DataIndexMin;
            public ushort DataIndexMax;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDD_ATTRIBUTES
        {
            public int Size;
            public ushort VendorID;
            public ushort ProductID;
            public ushort VersionNumber;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE { public int CX, CY; }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly DEVPROPKEY DEVPKEY_Bluetooth_Battery =
            new DEVPROPKEY(new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), 2);
        public static readonly DEVPROPKEY DEVPKEY_Device_FriendlyName =
            new DEVPROPKEY(new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 14);
        public static readonly DEVPROPKEY DEVPKEY_Device_DeviceDesc =
            new DEVPROPKEY(new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 2);
        public static readonly DEVPROPKEY DEVPKEY_Device_IsPresent =
            new DEVPROPKEY(new Guid("540B947E-8B40-45BC-A8A2-6A0B894CBDA2"), 5);
        public static readonly DEVPROPKEY DEVPKEY_Device_ContainerId =
            new DEVPROPKEY(new Guid("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C"), 2);

        public const uint DIGCF_PRESENT = 0x02;
        public const uint DIGCF_ALLCLASSES = 0x04;
        public const uint DIGCF_DEVICEINTERFACE = 0x10;
        public const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        public const uint ERROR_IO_PENDING = 997;

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x02;

        [DllImport("hid.dll")] public static extern void HidD_GetHidGuid(out Guid hidGuid);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetAttributes(IntPtr h, ref HIDD_ATTRIBUTES a);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr pp);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_FreePreparsedData(IntPtr pp);
        [DllImport("hid.dll", SetLastError = true)] public static extern int HidP_GetCaps(IntPtr pp, out HIDP_CAPS caps);
        [DllImport("hid.dll", SetLastError = true)] public static extern int HidP_GetValueCaps(int reportType, [Out] HIDP_VALUE_CAPS[] caps, ref ushort len, IntPtr pp);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_SetFeature(IntPtr h, byte[] buf, int len);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetFeature(IntPtr h, byte[] buf, int len);
        [DllImport("hid.dll", SetLastError = true, CharSet = CharSet.Unicode)] public static extern bool HidD_GetProductString(IntPtr h, StringBuilder buf, int len);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_FlushQueue(IntPtr h);

        [DllImport("setupapi.dll", SetLastError = true)] public static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr hw, uint flags);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)] public static extern IntPtr SetupDiGetClassDevs(IntPtr g, string enumerator, IntPtr hw, uint flags);
        [DllImport("setupapi.dll", SetLastError = true)] public static extern bool SetupDiEnumDeviceInterfaces(IntPtr info, IntPtr devInfo, ref Guid g, uint idx, ref SP_DEVICE_INTERFACE_DATA data);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Auto)] public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr info, ref SP_DEVICE_INTERFACE_DATA data, IntPtr det, uint sz, out uint req, IntPtr devInfo);
        [DllImport("setupapi.dll", SetLastError = true)] public static extern bool SetupDiEnumDeviceInfo(IntPtr info, uint idx, ref SP_DEVINFO_DATA data);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool SetupDiGetDeviceProperty(IntPtr info, ref SP_DEVINFO_DATA data, ref DEVPROPKEY key, out uint propType, IntPtr buf, uint bufSize, out uint reqSize, uint flags);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool SetupDiGetDeviceInstanceId(IntPtr info, ref SP_DEVINFO_DATA data, StringBuilder id, int idSize, out int reqSize);
        [DllImport("setupapi.dll")] public static extern bool SetupDiDestroyDeviceInfoList(IntPtr info);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern IntPtr CreateFile(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool WriteFile(IntPtr h, byte[] buf, uint len, out uint written, ref NativeOverlapped ov);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool ReadFile(IntPtr h, byte[] buf, uint len, out uint read, ref NativeOverlapped ov);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool GetOverlappedResult(IntPtr h, ref NativeOverlapped ov, out uint transferred, bool wait);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool CancelIoEx(IntPtr h, IntPtr ov);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr CreateEvent(IntPtr attr, bool manualReset, bool initState, string name);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern uint WaitForSingleObject(IntPtr h, uint ms);

        [DllImport("user32.dll", SetLastError = true)] public static extern bool DestroyIcon(IntPtr hIcon);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern IntPtr FindWindow(string cls, string txt);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string cls, string txt);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int maxCount);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr hObject);
    }

    #endregion

    #region Device Models & Multi-Brand Protocol Providers

    internal struct MouseBatteryState
    {
        public string DeviceId;
        public string DeviceName;
        public string ProtocolTag;   // e.g. "2.4G 泰凌微", "2.4G Compx", "罗技 HID++", "雷蛇 2.4G", "蓝牙"
        public bool ReceiverFound;
        public bool ValidFrame;
        public bool Online;
        public int BatteryPercent;   // 1..100, -1 if unknown
        public int ChargingState;    // 0 = discharging, 1 = charging, 2 = full
        public DateTime UpdatedAt;
    }

    internal struct HidInterfaceInfo
    {
        public string Path;
        public ushort Vid;
        public ushort Pid;
        public ushort Version;
        public ushort UsagePage;
        public ushort Usage;
        public ushort InLen;
        public ushort OutLen;
        public ushort FeatLen;
        public byte OutReportId;
        public string ProductName;
    }

    internal static class HidScanner
    {
        public static List<HidInterfaceInfo> EnumerateAll()
        {
            var list = new List<HidInterfaceInfo>();
            Guid hidGuid;
            NativeWin.HidD_GetHidGuid(out hidGuid);
            IntPtr info = NativeWin.SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, NativeWin.DIGCF_PRESENT | NativeWin.DIGCF_DEVICEINTERFACE);
            if (info == new IntPtr(-1)) return list;

            try
            {
                uint idx = 0;
                while (true)
                {
                    var data = new NativeWin.SP_DEVICE_INTERFACE_DATA
                    {
                        cbSize = Marshal.SizeOf(typeof(NativeWin.SP_DEVICE_INTERFACE_DATA))
                    };
                    if (!NativeWin.SetupDiEnumDeviceInterfaces(info, IntPtr.Zero, ref hidGuid, idx++, ref data))
                        break;

                    uint req;
                    NativeWin.SetupDiGetDeviceInterfaceDetail(info, ref data, IntPtr.Zero, 0, out req, IntPtr.Zero);
                    IntPtr det = Marshal.AllocHGlobal((int)req);
                    try
                    {
                        Marshal.WriteInt32(det, IntPtr.Size == 8 ? 8 : 6);
                        if (NativeWin.SetupDiGetDeviceInterfaceDetail(info, ref data, det, req, out req, IntPtr.Zero))
                        {
                            string path = Marshal.PtrToStringAuto(IntPtr.Add(det, 4));
                            IntPtr h = NativeWin.CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                            if (h != new IntPtr(-1))
                            {
                                try
                                {
                                    var attr = new NativeWin.HIDD_ATTRIBUTES { Size = Marshal.SizeOf(typeof(NativeWin.HIDD_ATTRIBUTES)) };
                                    if (NativeWin.HidD_GetAttributes(h, ref attr))
                                    {
                                        IntPtr pp;
                                        if (NativeWin.HidD_GetPreparsedData(h, out pp))
                                        {
                                            NativeWin.HIDP_CAPS caps;
                                            NativeWin.HidP_GetCaps(pp, out caps);
                                            byte outRptId = 0;
                                            if (caps.OutputReportByteLength > 0)
                                            {
                                                ushort vcLen = 8;
                                                var vc = new NativeWin.HIDP_VALUE_CAPS[8];
                                                if (NativeWin.HidP_GetValueCaps(1, vc, ref vcLen, pp) == 0x00110000 && vcLen > 0)
                                                    outRptId = vc[0].ReportID;
                                            }
                                            NativeWin.HidD_FreePreparsedData(pp);

                                            var sb = new StringBuilder(128);
                                            string prod = NativeWin.HidD_GetProductString(h, sb, sb.Capacity * 2) ? sb.ToString().Trim() : "";

                                            list.Add(new HidInterfaceInfo
                                            {
                                                Path = path,
                                                Vid = attr.VendorID,
                                                Pid = attr.ProductID,
                                                Version = attr.VersionNumber,
                                                UsagePage = caps.UsagePage,
                                                Usage = caps.Usage,
                                                InLen = caps.InputReportByteLength,
                                                OutLen = caps.OutputReportByteLength,
                                                FeatLen = caps.FeatureReportByteLength,
                                                OutReportId = outRptId,
                                                ProductName = prod
                                            });
                                        }
                                    }
                                }
                                finally
                                {
                                    NativeWin.CloseHandle(h);
                                }
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(det);
                    }
                }
            }
            finally
            {
                NativeWin.SetupDiDestroyDeviceInfoList(info);
            }
            return list;
        }

        public static bool WriteAndReadOverlapped(IntPtr h, byte[] writeBuf, byte[] readBuf, int timeoutMs, Func<byte[], bool> matcher)
        {
            IntPtr wEvt = NativeWin.CreateEvent(IntPtr.Zero, false, false, null);
            IntPtr rEvt = NativeWin.CreateEvent(IntPtr.Zero, false, false, null);
            try
            {
                NativeWin.HidD_FlushQueue(h);

                var wOv = new NativeOverlapped { EventHandle = wEvt };
                uint written;
                if (!NativeWin.WriteFile(h, writeBuf, (uint)writeBuf.Length, out written, ref wOv))
                {
                    if (Marshal.GetLastWin32Error() != NativeWin.ERROR_IO_PENDING) return false;
                    if (NativeWin.WaitForSingleObject(wEvt, 300) != 0)
                    {
                        NativeWin.CancelIoEx(h, IntPtr.Zero);
                        return false;
                    }
                }

                int deadline = Environment.TickCount + timeoutMs;
                while (Environment.TickCount < deadline)
                {
                    int remain = Math.Max(20, deadline - Environment.TickCount);
                    var rOv = new NativeOverlapped { EventHandle = rEvt };
                    Array.Clear(readBuf, 0, readBuf.Length);
                    uint bytesRead;
                    bool ok = NativeWin.ReadFile(h, readBuf, (uint)readBuf.Length, out bytesRead, ref rOv);
                    if (!ok)
                    {
                        if (Marshal.GetLastWin32Error() != NativeWin.ERROR_IO_PENDING) return false;
                        if (NativeWin.WaitForSingleObject(rEvt, (uint)remain) != 0)
                        {
                            NativeWin.CancelIoEx(h, IntPtr.Zero);
                            return false;
                        }
                        if (!NativeWin.GetOverlappedResult(h, ref rOv, out bytesRead, false)) return false;
                    }
                    if (bytesRead > 0 && matcher(readBuf)) return true;
                }
            }
            finally
            {
                if (wEvt != IntPtr.Zero) NativeWin.CloseHandle(wEvt);
                if (rEvt != IntPtr.Zero) NativeWin.CloseHandle(rEvt);
            }
            return false;
        }

        public static bool SetFeatureAndReadOverlapped(IntPtr h, byte[] featBuf, byte[] readBuf, int timeoutMs, Func<byte[], bool> matcher)
        {
            IntPtr rEvt = NativeWin.CreateEvent(IntPtr.Zero, false, false, null);
            try
            {
                NativeWin.HidD_FlushQueue(h);
                if (!NativeWin.HidD_SetFeature(h, featBuf, featBuf.Length)) return false;

                int deadline = Environment.TickCount + timeoutMs;
                while (Environment.TickCount < deadline)
                {
                    int remain = Math.Max(20, deadline - Environment.TickCount);
                    var rOv = new NativeOverlapped { EventHandle = rEvt };
                    Array.Clear(readBuf, 0, readBuf.Length);
                    uint bytesRead;
                    bool ok = NativeWin.ReadFile(h, readBuf, (uint)readBuf.Length, out bytesRead, ref rOv);
                    if (!ok)
                    {
                        if (Marshal.GetLastWin32Error() != NativeWin.ERROR_IO_PENDING) return false;
                        if (NativeWin.WaitForSingleObject(rEvt, (uint)remain) != 0)
                        {
                            NativeWin.CancelIoEx(h, IntPtr.Zero);
                            return false;
                        }
                        if (!NativeWin.GetOverlappedResult(h, ref rOv, out bytesRead, false)) return false;
                    }
                    if (bytesRead > 0 && matcher(readBuf)) return true;
                }
            }
            finally
            {
                if (rEvt != IntPtr.Zero) NativeWin.CloseHandle(rEvt);
            }
            return false;
        }
    }

    /// <summary>
    /// Engine 1: Telink 2.4G Wireless Mice (AULA SC580 / M1372, Delux, Ajazz, Darmoshark, etc.)
    /// VID 0x248A, UsagePage 0xFF00, FeatureReport 33 bytes, ReportID 0x0C, Cmd 01 20
    /// </summary>
    internal static class TelinkProvider
    {
        private static byte _seq = 1;

        public static void Scan(List<HidInterfaceInfo> allHid, List<MouseBatteryState> results)
        {
            foreach (var dev in allHid)
            {
                if (dev.Vid != 0x248A || dev.UsagePage != 0xFF00 || dev.FeatLen != 33) continue;

                var st = ReadPath(dev.Path, dev.Pid, dev.ProductName);
                if (st.ReceiverFound)
                {
                    results.Add(st);
                }
            }
        }

        private static MouseBatteryState ReadPath(string path, ushort pid, string prodName)
        {
            var result = new MouseBatteryState
            {
                DeviceId = string.Format("TELINK_{0:X4}_{1}", pid, path.GetHashCode()),
                DeviceName = string.IsNullOrEmpty(prodName) || prodName.IndexOf("Receiver", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "无线鼠标 (泰凌微)" : prodName,
                ProtocolTag = "2.4G 泰凌微",
                ReceiverFound = false,
                ValidFrame = false,
                Online = false,
                BatteryPercent = -1,
                ChargingState = 0,
                UpdatedAt = DateTime.Now
            };

            IntPtr h = NativeWin.CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h == new IntPtr(-1)) return result;

            try
            {
                result.ReceiverFound = true;
                byte sentSeq = _seq++;
                if (_seq == 0) _seq = 1;

                byte[] req = new byte[33];
                req[0] = 0x0C; req[1] = 0x01; req[2] = 0x20; req[3] = 0x00; req[4] = sentSeq;
                if (!NativeWin.HidD_SetFeature(h, req, 33))
                {
                    result.ReceiverFound = false;
                    return result;
                }

                byte[] resp = new byte[33];
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    Thread.Sleep(45);
                    Array.Clear(resp, 0, resp.Length);
                    resp[0] = 0x0C;
                    if (!NativeWin.HidD_GetFeature(h, resp, 33))
                    {
                        result.ReceiverFound = false;
                        return result;
                    }

                    bool isRealReply =
                        resp[0] == 0x0C &&
                        resp[1] == 0x01 &&
                        resp[2] == 0x20 &&
                        resp[4] == sentSeq &&
                        resp[5] == 0x01 &&
                        resp[6] == 0x10 &&
                        resp[8] >= 32 && resp[8] < 127;

                    if (isRealReply)
                    {
                        var sb = new StringBuilder();
                        for (int i = 8; i <= 12; i++)
                            if (resp[i] >= 32 && resp[i] < 127) sb.Append((char)resp[i]);
                        string modelCode = sb.ToString();
                        if (modelCode == "M1372") result.DeviceName = "狼蛛 SC580 (M1372)";
                        else if (modelCode.Length > 0) result.DeviceName = "无线鼠标 (" + modelCode + ")";

                        int bat = resp[18];
                        int chg = resp[19];
                        int online = resp[21];

                        result.Online = (online != 0);
                        result.ChargingState = chg;
                        if (bat >= 1 && bat <= 100)
                        {
                            result.BatteryPercent = bat;
                            result.ValidFrame = true;
                        }
                        else if (chg == 1 || chg == 2)
                        {
                            result.ValidFrame = true;
                        }
                        break;
                    }
                }
            }
            finally
            {
                NativeWin.CloseHandle(h);
            }
            return result;
        }
    }

    /// <summary>
    /// Engine 2: CompX / Beken 17-byte 2.4G Protocol (VGN Dragonfly, VXE R1, ATK, MCHOSE, Zaopin, Attack Shark, Hitscan, etc.)
    /// VID 0x3554 / 0x373B / 0x089D / 0x248D, UsagePage 0xFF02, In=17, Out=17, ReportID 0x08 Cmd 0x04
    /// </summary>
    internal static class CompxProvider
    {
        public static void Scan(List<HidInterfaceInfo> allHid, List<MouseBatteryState> results)
        {
            foreach (var dev in allHid)
            {
                bool knownVid = (dev.Vid == 0x3554 || dev.Vid == 0x373B || dev.Vid == 0x089D || dev.Vid == 0x248D || dev.Vid == 0x3710);
                if (!knownVid || dev.UsagePage != 0xFF02 || dev.InLen != 17 || dev.OutLen != 17) continue;

                IntPtr h = NativeWin.CreateFile(dev.Path, 0xC0000000, 3, IntPtr.Zero, 3, NativeWin.FILE_FLAG_OVERLAPPED, IntPtr.Zero);
                if (h == new IntPtr(-1)) continue;

                try
                {
                    byte[] req = new byte[17];
                    req[0] = 0x08;
                    req[1] = 0x04;
                    req[16] = 0x49;

                    byte[] resp = new byte[17];
                    bool got = HidScanner.WriteAndReadOverlapped(h, req, resp, 160,
                        r => r[0] == 0x08 && r[1] == 0x04);

                    if (got)
                    {
                        int bat = resp[6];
                        int chg = (resp[7] != 0) ? 1 : 0;
                        bool online = (resp[5] != 0 || bat > 0);
                        if (bat >= 1 && bat <= 100)
                        {
                            string name = !string.IsNullOrEmpty(dev.ProductName) ? dev.ProductName : string.Format("无线鼠标 ({0:X4}:{1:X4})", dev.Vid, dev.Pid);
                            results.Add(new MouseBatteryState
                            {
                                DeviceId = string.Format("COMPX_{0:X4}_{1:X4}", dev.Vid, dev.Pid),
                                DeviceName = name,
                                ProtocolTag = "2.4G CompX",
                                ReceiverFound = true,
                                ValidFrame = true,
                                Online = online,
                                BatteryPercent = bat,
                                ChargingState = (chg == 1 && bat == 100) ? 2 : chg,
                                UpdatedAt = DateTime.Now
                            });
                        }
                    }
                }
                finally
                {
                    NativeWin.CloseHandle(h);
                }
            }
        }
    }

    /// <summary>
    /// Engine 2B: ATK / VXE BITMOUSE NearLink (星闪) & 8K Nano Receiver Protocol
    /// 1) BITMOUSE 64-byte (UsagePage 0xFF05, Usage 0x0001, Out=64, In>=8):
    ///    Covers ATK A9 Plus 2.0 NK (373B:1216 dongle / 373B:1224 cable), VXE R1 NK (373B:1216 / 124C),
    ///    ATK Zero (373B:1154 / 124F / 1155) and sibling 0xFF05 64-byte mice.
    ///    Request: [08][checksum][72][02][00][target][cmd][01][00...]  (checksum = sum(req[2..63]) & 0xFF)
    ///    Reply:   [08][72][status][seq][00][cmd][01][value]...        (status 0xFF = error)
    ///    cmd 0x07 = battery percent (1..100), cmd 0x0F = charging flag (1 = charging), cmd 0x08 = Zero cable charging (2 = charging)
    /// 2) ATK 8K Nano Dongle (373B:1178, UsagePage 0xFF10, Feat>=9, In>=11):
    ///    Feature [00][82][00...] -> Input [82]...[r8: bit7=chg, bits0..6=pct][r9: link]
    /// </summary>
    internal static class Atk2Provider
    {
        private static bool IsWiredBitmousePid(ushort pid)
        {
            return pid == 0x1224 || pid == 0x124C || pid == 0x1154;
        }

        private static bool IsKnownAtkNkPid(ushort pid)
        {
            return pid == 0x1216 || pid == 0x1224 || pid == 0x124C || pid == 0x1154 || pid == 0x124F || pid == 0x1155;
        }

        private static int QueryBitmouse(IntPtr h, int outLen, int inLen, byte rid, byte target, byte cmd, bool fixedChecksum7D, int timeoutMs)
        {
            byte[] req = new byte[outLen];
            req[0] = rid;
            req[2] = 0x72;
            req[3] = 0x02;
            req[4] = 0x00;
            req[5] = target;
            req[6] = cmd;
            req[7] = 0x01;

            if (fixedChecksum7D)
            {
                req[1] = 0x7D;
            }
            else
            {
                int sum = 0;
                for (int i = 2; i < req.Length; i++) sum += req[i];
                req[1] = (byte)(sum & 0xFF);
            }

            byte[] resp = new byte[inLen];
            int resultVal = -1;
            bool aborted = false;

            bool got = HidScanner.WriteAndReadOverlapped(h, req, resp, timeoutMs, r =>
            {
                // Standard BITMOUSE reply: [rid][72][status][seq][00][cmd][01][value]...
                if (r.Length >= 8 && r[0] == rid && r[1] == 0x72 && r[5] == cmd)
                {
                    if (fixedChecksum7D && r[6] != 0x01) return false;
                    if (fixedChecksum7D ? (r[2] != 0x00) : (r[2] == 0xFF))
                    {
                        aborted = true;
                        return true;
                    }
                    resultVal = r[7];
                    return true;
                }
                // Fallback in case a driver omits ReportID prefix: [72][status][seq][00][cmd][01][value]...
                if (r.Length >= 7 && r[0] == 0x72 && r[4] == cmd)
                {
                    if (fixedChecksum7D && r[5] != 0x01) return false;
                    if (fixedChecksum7D ? (r[1] != 0x00) : (r[1] == 0xFF))
                    {
                        aborted = true;
                        return true;
                    }
                    resultVal = r[6];
                    return true;
                }
                return false;
            });

            return (got && !aborted) ? resultVal : -1;
        }

        public static void Scan(List<HidInterfaceInfo> allHid, List<MouseBatteryState> results)
        {
            var seen = new HashSet<string>();

            // Prefer wired cable interfaces before wireless dongles so live charging takes priority
            var ordered = new List<HidInterfaceInfo>();
            foreach (var d in allHid) if (IsWiredBitmousePid(d.Pid)) ordered.Add(d);
            foreach (var d in allHid) if (!IsWiredBitmousePid(d.Pid)) ordered.Add(d);

            bool nkWiredReported = false;

            foreach (var dev in ordered)
            {
                // Branch A: ATK 8K Nano Dongle (373B:1178, UsagePage 0xFF10)
                if (dev.Vid == 0x373B && dev.Pid == 0x1178 && dev.UsagePage == 0xFF10 && dev.FeatLen >= 9 && dev.InLen >= 11)
                {
                    string key8k = "ATK8K_373B_1178";
                    if (seen.Contains(key8k)) continue;
                    IntPtr h8k = NativeWin.CreateFile(dev.Path, 0xC0000000, 3, IntPtr.Zero, 3, NativeWin.FILE_FLAG_OVERLAPPED, IntPtr.Zero);
                    if (h8k == new IntPtr(-1)) continue;
                    try
                    {
                        byte[] feat = new byte[dev.FeatLen];
                        feat[0] = 0x00;
                        feat[1] = 0x82;
                        byte[] resp = new byte[dev.InLen];
                        if (HidScanner.SetFeatureAndReadOverlapped(h8k, feat, resp, 700, r => r.Length >= 10 && r[0] == 0x82))
                        {
                            seen.Add(key8k);
                            bool linked = resp[9] != 0;
                            int pct = resp[8] & 0x7F;
                            bool chg = (resp[8] & 0x80) != 0;
                            string name = !string.IsNullOrEmpty(dev.ProductName) ? dev.ProductName : "ATK 8K Nano 鼠标";
                            if (linked && pct >= 1 && pct <= 100)
                            {
                                results.Add(new MouseBatteryState
                                {
                                    DeviceId = key8k,
                                    DeviceName = name,
                                    ProtocolTag = "2.4G ATK 8K",
                                    ReceiverFound = true,
                                    ValidFrame = true,
                                    Online = true,
                                    BatteryPercent = pct,
                                    ChargingState = chg ? (pct >= 100 ? 2 : 1) : 0,
                                    UpdatedAt = DateTime.Now
                                });
                            }
                            else
                            {
                                results.Add(new MouseBatteryState
                                {
                                    DeviceId = key8k,
                                    DeviceName = name,
                                    ProtocolTag = "2.4G ATK 8K",
                                    ReceiverFound = true,
                                    ValidFrame = false,
                                    Online = false,
                                    BatteryPercent = -1,
                                    ChargingState = 0,
                                    UpdatedAt = DateTime.Now
                                });
                            }
                        }
                    }
                    finally
                    {
                        NativeWin.CloseHandle(h8k);
                    }
                    continue;
                }

                // Branch B: ATK / VXE BITMOUSE 64-byte NearLink & Zero protocol (UsagePage 0xFF05)
                bool knownVid = (dev.Vid == 0x373B || dev.Vid == 0x3554 || dev.Vid == 0x3710);
                if (!knownVid || dev.UsagePage != 0xFF05 || dev.OutLen < 64 || dev.InLen < 8) continue;

                bool wired = IsWiredBitmousePid(dev.Pid);
                // Avoid duplicate entry if NK mouse is plugged in via USB-C while its 1216 dongle is also plugged in
                if (dev.Pid == 0x1216 && nkWiredReported) continue;

                // Share stable DeviceId across cable + dongle for NearLink mice so sleep/charging state persists smoothly
                string key = (dev.Vid == 0x373B && (dev.Pid == 0x1216 || dev.Pid == 0x1224 || dev.Pid == 0x124C))
                    ? "ATKNK_373B_1216"
                    : string.Format("ATK2_{0:X4}_{1:X4}", dev.Vid, dev.Pid);
                if (seen.Contains(key)) continue;

                IntPtr h = NativeWin.CreateFile(dev.Path, 0xC0000000, 3, IntPtr.Zero, 3, NativeWin.FILE_FLAG_OVERLAPPED, IntPtr.Zero);
                if (h == new IntPtr(-1)) continue;

                try
                {
                    bool isZero = (dev.Vid == 0x373B && (dev.Pid == 0x1154 || dev.Pid == 0x124F || dev.Pid == 0x1155));

                    // Build candidate Report IDs: prefer 0x08 (standard BITMOUSE), then descriptor OutReportId if different
                    var rptIds = new List<byte> { 0x08 };
                    if (dev.OutReportId != 0 && !rptIds.Contains(dev.OutReportId)) rptIds.Add(dev.OutReportId);

                    // Target byte: 0x01 for dongles and NK cable; ZeroCable (0x1154) uses 0x00; fallback 0x00 on other wired PIDs
                    var targets = new List<byte>();
                    if (dev.Pid == 0x1154) { targets.Add(0x00); targets.Add(0x01); }
                    else if (wired) { targets.Add(0x01); targets.Add(0x00); }
                    else { targets.Add(0x01); }

                    int parsedPct = -1;
                    int parsedChg = 0;
                    byte matchedRid = 0x08;
                    byte matchedTarget = 0x01;

                    foreach (byte rid in rptIds)
                    {
                        foreach (byte target in targets)
                        {
                            int lvl = QueryBitmouse(h, dev.OutLen, dev.InLen, rid, target, 0x07, isZero, 700);
                            if (lvl >= 1 && lvl <= 100)
                            {
                                parsedPct = lvl;
                                matchedRid = rid;
                                matchedTarget = target;
                                break;
                            }
                        }
                        if (parsedPct >= 1) break;
                    }

                    string name = !string.IsNullOrEmpty(dev.ProductName)
                        ? dev.ProductName
                        : (dev.Pid == 0x1216 ? "ATK / VXE 星闪鼠标" : string.Format("ATK 2.0 无线鼠标 ({0:X4}:{1:X4})", dev.Vid, dev.Pid));

                    if (parsedPct >= 1 && parsedPct <= 100)
                    {
                        if (isZero)
                        {
                            if (wired)
                            {
                                int zc = QueryBitmouse(h, dev.OutLen, dev.InLen, matchedRid, matchedTarget, 0x08, true, 300);
                                if (zc == 0x02) parsedChg = (parsedPct >= 100) ? 2 : 1;
                            }
                        }
                        else
                        {
                            int cf = QueryBitmouse(h, dev.OutLen, dev.InLen, matchedRid, matchedTarget, 0x0F, false, 350);
                            if (cf == 1 || (wired && cf != 0))
                                parsedChg = (parsedPct >= 100) ? 2 : 1;
                        }

                        seen.Add(key);
                        if (wired && (dev.Pid == 0x1224 || dev.Pid == 0x124C)) nkWiredReported = true;

                        results.Add(new MouseBatteryState
                        {
                            DeviceId = key,
                            DeviceName = name,
                            ProtocolTag = wired ? "ATK 星闪有线" : "ATK 星闪 2.4G",
                            ReceiverFound = true,
                            ValidFrame = true,
                            Online = true,
                            BatteryPercent = parsedPct,
                            ChargingState = parsedChg,
                            UpdatedAt = DateTime.Now
                        });
                    }
                    else if (dev.Vid == 0x373B && IsKnownAtkNkPid(dev.Pid))
                    {
                        // Known ATK NearLink/Zero receiver is present, mouse is likely asleep — preserve last reading
                        seen.Add(key);
                        results.Add(new MouseBatteryState
                        {
                            DeviceId = key,
                            DeviceName = name,
                            ProtocolTag = wired ? "ATK 星闪有线" : "ATK 星闪 2.4G",
                            ReceiverFound = true,
                            ValidFrame = false,
                            Online = false,
                            BatteryPercent = -1,
                            ChargingState = 0,
                            UpdatedAt = DateTime.Now
                        });
                    }
                }
                finally
                {
                    NativeWin.CloseHandle(h);
                }
            }
        }
    }

    /// <summary>
    /// Engine 3: Logitech HID++ 2.0 (GPW/GPX, G304, G502, G703, G903, MX Master/Anywhere, Unifying/Bolt/LIGHTSPEED)
    /// VID 0x046D, UsagePage 0xFF00, supports Feature 0x1004 (Unified Battery) & 0x1000 (Battery Status)
    /// </summary>
    internal static class LogitechProvider
    {
        public static void Scan(List<HidInterfaceInfo> allHid, List<MouseBatteryState> results)
        {
            var seen = new HashSet<string>();
            foreach (var dev in allHid)
            {
                if (dev.Vid != 0x046D || dev.UsagePage != 0xFF00) continue;
                if (dev.InLen < 7 || dev.OutLen < 7) continue;

                // Prefer 20-byte long report (0x11) if available, otherwise 7-byte short report (0x10)
                bool useLong = (dev.InLen >= 20 && dev.OutLen >= 20);
                int rptLen = useLong ? 20 : 7;
                byte rptId = useLong ? (byte)0x11 : (byte)0x10;

                IntPtr h = NativeWin.CreateFile(dev.Path, 0xC0000000, 3, IntPtr.Zero, 3, NativeWin.FILE_FLAG_OVERLAPPED, IntPtr.Zero);
                if (h == new IntPtr(-1)) continue;

                try
                {
                    // Probe direct (0xFF) and receiver slots (1..6)
                    byte[] slots = { 0xFF, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 };
                    foreach (byte slot in slots)
                    {
                        string key = string.Format("LOGI_{0:X4}_{1:X2}", dev.Pid, slot);
                        if (seen.Contains(key)) continue;

                        MouseBatteryState st;
                        if (TryQuerySlot(h, rptId, rptLen, slot, dev.Pid, dev.ProductName, out st))
                        {
                            seen.Add(key);
                            results.Add(st);
                            if (slot == 0xFF) break; // direct connection has only 1 device
                        }
                    }
                }
                finally
                {
                    NativeWin.CloseHandle(h);
                }
            }
        }

        private static bool TryQuerySlot(IntPtr h, byte rptId, int rptLen, byte devIdx, ushort pid, string prodName, out MouseBatteryState state)
        {
            state = default(MouseBatteryState);
            const byte swId = 0x0A;

            // 1) Resolve feature 0x1004 (Unified Battery) via Root (featureIndex=0, func=0)
            byte featIdx = ResolveFeature(h, rptId, rptLen, devIdx, swId, 0x10, 0x04);
            bool isUnified = (featIdx > 0);
            if (!isUnified)
            {
                // Fallback: feature 0x1000 (Legacy Battery Status)
                featIdx = ResolveFeature(h, rptId, rptLen, devIdx, swId, 0x10, 0x00);
            }
            if (featIdx == 0) return false;

            // 2) Query battery info (func 1 for 0x1004, func 0 for 0x1000)
            byte[] req = new byte[rptLen];
            req[0] = rptId;
            req[1] = devIdx;
            req[2] = featIdx;
            req[3] = (byte)((isUnified ? 0x10 : 0x00) | swId);

            byte[] resp = new byte[rptLen];
            bool ok = HidScanner.WriteAndReadOverlapped(h, req, resp, 160,
                r => r[1] == devIdx && r[2] == featIdx && (r[3] & 0x0F) == swId);
            if (!ok) return false;

            int pct = resp[4];
            if (isUnified && pct == 0 && resp[5] > 0)
            {
                // Coarse level fallback: 1=Critical(5%), 2=Low(15%), 4=Good(55%), 8=Full(95%)
                pct = resp[5] == 1 ? 5 : (resp[5] == 2 ? 15 : (resp[5] == 4 ? 55 : 95));
            }
            if (pct < 1 || pct > 100) return false;

            int rawStatus = resp[6];
            int chgState = 0;
            if (rawStatus == 1 || rawStatus == 2 || rawStatus == 4) chgState = 1;
            else if (rawStatus == 3) chgState = 2;

            string display = !string.IsNullOrEmpty(prodName) ? prodName : string.Format("罗技无线设备 ({0:X4})", pid);
            if (devIdx != 0xFF) display += " #" + devIdx;

            state = new MouseBatteryState
            {
                DeviceId = string.Format("LOGI_{0:X4}_{1:X2}", pid, devIdx),
                DeviceName = display,
                ProtocolTag = "罗技 HID++",
                ReceiverFound = true,
                ValidFrame = true,
                Online = true,
                BatteryPercent = pct,
                ChargingState = chgState,
                UpdatedAt = DateTime.Now
            };
            return true;
        }

        private static byte ResolveFeature(IntPtr h, byte rptId, int rptLen, byte devIdx, byte swId, byte hi, byte lo)
        {
            byte[] req = new byte[rptLen];
            req[0] = rptId;
            req[1] = devIdx;
            req[2] = 0x00; // Root feature
            req[3] = swId; // Func 0: getFeature
            req[4] = hi;
            req[5] = lo;

            byte[] resp = new byte[rptLen];
            bool ok = HidScanner.WriteAndReadOverlapped(h, req, resp, 120,
                r => r[1] == devIdx && (r[2] == 0x00 || r[2] == 0xFF) && (r[3] & 0x0F) == swId);
            if (!ok || resp[2] == 0xFF) return 0;
            return resp[4];
        }
    }

    /// <summary>
    /// Engine 4: Razer 90-byte Feature Report Protocol (Viper V2/V3 Pro, DeathAdder V2/V3 Pro, Basilisk, Orochi, Cobra)
    /// VID 0x1532, FeatureReport 91 bytes (ReportID 0x00 + 90-byte Razer payload), CmdClass 0x07, CmdId 0x80 / 0x84
    /// </summary>
    internal static class RazerProvider
    {
        public static void Scan(List<HidInterfaceInfo> allHid, List<MouseBatteryState> results)
        {
            var seen = new HashSet<ushort>();
            foreach (var dev in allHid)
            {
                if (dev.Vid != 0x1532 || dev.FeatLen != 91 || seen.Contains(dev.Pid)) continue;

                IntPtr h = NativeWin.CreateFile(dev.Path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (h == new IntPtr(-1)) continue;

                try
                {
                    byte[] batResp;
                    if (!SendRazerCmd(h, 0x1F, 0x07, 0x80, out batResp) &&
                        !SendRazerCmd(h, 0x3F, 0x07, 0x80, out batResp))
                        continue;

                    int rawBat = batResp[10]; // index 1 (reportId) + 9 (arg1)
                    int pct = (int)Math.Round(rawBat * 100.0 / 255.0);
                    if (pct < 1 || pct > 100) continue;

                    int chg = 0;
                    byte[] chgResp;
                    if (SendRazerCmd(h, 0x1F, 0x07, 0x84, out chgResp) ||
                        SendRazerCmd(h, 0x3F, 0x07, 0x84, out chgResp))
                    {
                        if (chgResp[10] == 1) chg = (pct >= 100) ? 2 : 1;
                    }

                    seen.Add(dev.Pid);
                    results.Add(new MouseBatteryState
                    {
                        DeviceId = string.Format("RAZER_{0:X4}", dev.Pid),
                        DeviceName = !string.IsNullOrEmpty(dev.ProductName) ? dev.ProductName : string.Format("雷蛇无线鼠标 ({0:X4})", dev.Pid),
                        ProtocolTag = "雷蛇 2.4G",
                        ReceiverFound = true,
                        ValidFrame = true,
                        Online = true,
                        BatteryPercent = pct,
                        ChargingState = chg,
                        UpdatedAt = DateTime.Now
                    });
                }
                finally
                {
                    NativeWin.CloseHandle(h);
                }
            }
        }

        private static bool SendRazerCmd(IntPtr h, byte txId, byte cmdClass, byte cmdId, out byte[] resp)
        {
            resp = new byte[91];
            byte[] req = new byte[91];
            req[0] = 0x00;     // Report ID
            req[1] = 0x00;     // Status: new command
            req[2] = txId;     // Transaction ID
            req[6] = 0x02;     // Data size
            req[7] = cmdClass; // Command class 0x07 = power
            req[8] = cmdId;    // 0x80 = battery, 0x84 = charging

            byte crc = 0;
            for (int i = 3; i <= 88; i++) crc ^= req[i];
            req[89] = crc;

            if (!NativeWin.HidD_SetFeature(h, req, 91)) return false;
            Thread.Sleep(35);

            resp[0] = 0x00;
            if (!NativeWin.HidD_GetFeature(h, resp, 91)) return false;
            return (resp[1] == 0x02 && resp[7] == cmdClass && resp[8] == cmdId);
        }
    }

    /// <summary>
    /// Engine 5: Universal Standard Bluetooth Battery (Windows DEVPKEY_Bluetooth_Battery)
    /// Supports ALL Bluetooth mice (Logitech BT, Razer BT, Apple Magic Mouse, Xiaomi, Microsoft, AULA BT, VGN BT, Rapoo BT, etc.)
    /// </summary>
    internal static class BluetoothProvider
    {
        public static void Scan(List<MouseBatteryState> results)
        {
            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Step A: Collect ContainerIds of currently connected Mouse devices (so we prioritize real Bluetooth mice over earbuds!)
            var mouseContainers = new HashSet<Guid>();
            Guid mouseClass = new Guid("4D36E96F-E325-11CE-BFC1-08002BE10318");
            IntPtr mInfo = NativeWin.SetupDiGetClassDevs(ref mouseClass, IntPtr.Zero, IntPtr.Zero, NativeWin.DIGCF_PRESENT);
            if (mInfo != new IntPtr(-1))
            {
                try
                {
                    uint i = 0;
                    while (true)
                    {
                        var d = new NativeWin.SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf(typeof(NativeWin.SP_DEVINFO_DATA)) };
                        if (!NativeWin.SetupDiEnumDeviceInfo(mInfo, i++, ref d)) break;
                        Guid cid;
                        if (TryReadGuidProp(mInfo, ref d, NativeWin.DEVPKEY_Device_ContainerId, out cid) && cid != Guid.Empty)
                            mouseContainers.Add(cid);
                    }
                }
                finally { NativeWin.SetupDiDestroyDeviceInfoList(mInfo); }
            }

            // Step B: Scan present Bluetooth devices with DEVPKEY_Bluetooth_Battery
            foreach (string enumerator in new[] { "BTHENUM", "BTHLE", "BTHLEDEVICE" })
            {
                IntPtr info = NativeWin.SetupDiGetClassDevs(IntPtr.Zero, enumerator, IntPtr.Zero, NativeWin.DIGCF_PRESENT | NativeWin.DIGCF_ALLCLASSES);
                if (info == new IntPtr(-1)) continue;

                try
                {
                    uint idx = 0;
                    while (true)
                    {
                        var dev = new NativeWin.SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf(typeof(NativeWin.SP_DEVINFO_DATA)) };
                        if (!NativeWin.SetupDiEnumDeviceInfo(info, idx++, ref dev)) break;

                        byte bat;
                        if (!TryReadByteProp(info, ref dev, NativeWin.DEVPKEY_Bluetooth_Battery, out bat)) continue;
                        if (bat < 1 || bat > 100) continue;

                        string name = ReadStringProp(info, ref dev, NativeWin.DEVPKEY_Device_FriendlyName);
                        if (string.IsNullOrEmpty(name)) name = ReadStringProp(info, ref dev, NativeWin.DEVPKEY_Device_DeviceDesc);
                        if (string.IsNullOrEmpty(name)) continue;

                        Guid cid;
                        bool isMouse = TryReadGuidProp(info, ref dev, NativeWin.DEVPKEY_Device_ContainerId, out cid) && mouseContainers.Contains(cid);
                        bool nameLooksMouse = name.IndexOf("Mouse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              name.IndexOf("鼠标", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              name.IndexOf("MX ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              name.IndexOf("SC580", StringComparison.OrdinalIgnoreCase) >= 0;

                        // Filter out headphones/speakers unless user only wants mice (only include mice/HID peripherals)
                        if (!isMouse && !nameLooksMouse) continue;

                        if (seenNames.Contains(name)) continue;
                        seenNames.Add(name);

                        var idSb = new StringBuilder(256);
                        int reqId;
                        NativeWin.SetupDiGetDeviceInstanceId(info, ref dev, idSb, idSb.Capacity, out reqId);

                        results.Add(new MouseBatteryState
                        {
                            DeviceId = "BT_" + name,
                            DeviceName = name,
                            ProtocolTag = "蓝牙",
                            ReceiverFound = true,
                            ValidFrame = true,
                            Online = true,
                            BatteryPercent = bat,
                            ChargingState = 0,
                            UpdatedAt = DateTime.Now
                        });
                    }
                }
                finally
                {
                    NativeWin.SetupDiDestroyDeviceInfoList(info);
                }
            }
        }

        private static bool TryReadByteProp(IntPtr info, ref NativeWin.SP_DEVINFO_DATA dev, NativeWin.DEVPROPKEY key, out byte val)
        {
            val = 0;
            uint ptype, req;
            NativeWin.SetupDiGetDeviceProperty(info, ref dev, ref key, out ptype, IntPtr.Zero, 0, out req, 0);
            if (req == 0 || req > 8) return false;
            IntPtr buf = Marshal.AllocHGlobal((int)req);
            try
            {
                if (NativeWin.SetupDiGetDeviceProperty(info, ref dev, ref key, out ptype, buf, req, out req, 0))
                {
                    val = Marshal.ReadByte(buf);
                    return true;
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
            return false;
        }

        private static bool TryReadGuidProp(IntPtr info, ref NativeWin.SP_DEVINFO_DATA dev, NativeWin.DEVPROPKEY key, out Guid val)
        {
            val = Guid.Empty;
            uint ptype, req;
            NativeWin.SetupDiGetDeviceProperty(info, ref dev, ref key, out ptype, IntPtr.Zero, 0, out req, 0);
            if (req != 16) return false;
            IntPtr buf = Marshal.AllocHGlobal(16);
            try
            {
                if (NativeWin.SetupDiGetDeviceProperty(info, ref dev, ref key, out ptype, buf, 16, out req, 0))
                {
                    byte[] raw = new byte[16];
                    Marshal.Copy(buf, raw, 0, 16);
                    val = new Guid(raw);
                    return true;
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
            return false;
        }

        private static string ReadStringProp(IntPtr info, ref NativeWin.SP_DEVINFO_DATA dev, NativeWin.DEVPROPKEY key)
        {
            uint ptype, req;
            NativeWin.SetupDiGetDeviceProperty(info, ref dev, ref key, out ptype, IntPtr.Zero, 0, out req, 0);
            if (req == 0 || req > 1024) return "";
            IntPtr buf = Marshal.AllocHGlobal((int)req);
            try
            {
                if (NativeWin.SetupDiGetDeviceProperty(info, ref dev, ref key, out ptype, buf, req, out req, 0))
                    return (Marshal.PtrToStringUni(buf) ?? "").Trim();
            }
            finally { Marshal.FreeHGlobal(buf); }
            return "";
        }
    }

    internal static class MultiBrandScanner
    {
        private static readonly object _scanLock = new object();

        public static List<MouseBatteryState> ScanAll()
        {
            lock (_scanLock)
            {
                var results = new List<MouseBatteryState>();
                var allHid = HidScanner.EnumerateAll();

                // Run all 6 multi-brand engines safely
                try { TelinkProvider.Scan(allHid, results); } catch { }
                try { CompxProvider.Scan(allHid, results); } catch { }
                try { Atk2Provider.Scan(allHid, results); } catch { }
                try { LogitechProvider.Scan(allHid, results); } catch { }
                try { RazerProvider.Scan(allHid, results); } catch { }
                try { BluetoothProvider.Scan(results); } catch { }

                return results;
            }
        }
    }

    #endregion

    #region Graphics Renderer (Seamless Transparent Taskbar Bar + Pixel-Crisp 16x16 Tray Icon)

    internal static class BatteryGraphics
    {
        public static bool IsLightTaskbar()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("SystemUsesLightTheme");
                        if (v is int) return ((int)v) == 1;
                    }
                }
            }
            catch { }
            return false;
        }

        public static GraphicsPath CreateRoundedRect(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void DrawBolt(Graphics g, RectangleF r, Brush b)
        {
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float w = r.Width;
            float h = r.Height;
            PointF[] pts =
            {
                new PointF(cx + w * 0.08f, cy - h * 0.44f),
                new PointF(cx - w * 0.28f, cy + h * 0.05f),
                new PointF(cx - w * 0.02f, cy + h * 0.05f),
                new PointF(cx - w * 0.10f, cy + h * 0.44f),
                new PointF(cx + w * 0.28f, cy - h * 0.06f),
                new PointF(cx + w * 0.02f, cy - h * 0.06f)
            };
            g.FillPolygon(b, pts);
        }

        public static Bitmap RenderTaskbarWidget(MouseBatteryState state, int lowThreshold, int displayPercent, bool isEstimatedCharging, int sizeLevel, bool showCapsuleBg)
        {
            float scale = sizeLevel == 0 ? 0.88f : (sizeLevel == 2 ? 1.18f : 1.0f);
            bool chg = state.ReceiverFound && state.ChargingState == 1;
            bool full = state.ReceiverFound && state.ChargingState == 2;
            int pct = displayPercent;
            bool low = state.ReceiverFound && !chg && !full && pct >= 1 && pct <= lowThreshold;
            bool asleep = state.ReceiverFound && !chg && !full && !state.Online;
            bool lightBar = IsLightTaskbar();

            string labelText;
            if (!state.ReceiverFound) labelText = "--%";
            else if (chg && pct >= 1) labelText = pct + "%";
            else if (chg) labelText = "充电中";
            else if (full) labelText = "100%";
            else labelText = pct >= 1 ? (pct + "%") : "--%";

            bool isCjkLabel = (labelText == "充电中");
            int w = (int)Math.Round((isCjkLabel ? 106 : 94) * scale);
            int h = (int)Math.Round(34 * scale);

            var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                RectangleF outer = new RectangleF(1f, 1f, w - 2f, h - 2f);
                using (var pillPath = CreateRoundedRect(outer, 8f * scale))
                {
                    if (showCapsuleBg)
                    {
                        Color pillBg = lightBar ? Color.FromArgb(145, 255, 255, 255) : Color.FromArgb(145, 36, 36, 42);
                        Color pillBorder = lightBar ? Color.FromArgb(40, 15, 23, 42) : Color.FromArgb(45, 255, 255, 255);
                        using (var bgBrush = new SolidBrush(pillBg)) g.FillPath(bgBrush, pillPath);
                        using (var pen = new Pen(pillBorder, 1f)) g.DrawPath(pen, pillPath);
                    }
                    else
                    {
                        using (var hitBrush = new SolidBrush(Color.FromArgb(1, 0, 0, 0)))
                            g.FillPath(hitBrush, pillPath);
                    }
                }

                float batW = 32f * scale;
                float batH = 18f * scale;
                float batX = 5f * scale;
                float batY = (h - batH) / 2f;
                RectangleF batBody = new RectangleF(batX, batY, batW, batH);
                RectangleF batCap = new RectangleF(batX + batW + 1.5f * scale, batY + batH * 0.27f, 2.8f * scale, batH * 0.46f);

                Color outlineColor, fillColor, textColor;
                if (!state.ReceiverFound)
                {
                    outlineColor = lightBar ? Color.FromArgb(110, 120, 135) : Color.FromArgb(156, 163, 175);
                    fillColor = Color.Transparent;
                    textColor = outlineColor;
                }
                else if (low)
                {
                    outlineColor = Color.FromArgb(220, 38, 38);
                    fillColor = Color.FromArgb(220, 38, 38);
                    textColor = Color.FromArgb(220, 38, 38);
                }
                else if (chg || full)
                {
                    outlineColor = Color.FromArgb(21, 128, 61);
                    fillColor = Color.FromArgb(22, 163, 74);
                    textColor = lightBar ? Color.FromArgb(21, 128, 61) : Color.FromArgb(74, 222, 128);
                }
                else if (asleep)
                {
                    outlineColor = lightBar ? Color.FromArgb(100, 116, 139) : Color.FromArgb(156, 163, 175);
                    fillColor = Color.FromArgb(148, 163, 184);
                    textColor = outlineColor;
                }
                else
                {
                    outlineColor = lightBar ? Color.FromArgb(24, 30, 38) : Color.FromArgb(240, 244, 248);
                    fillColor = pct >= 50 ? Color.FromArgb(22, 163, 74) : Color.FromArgb(234, 150, 12);
                    textColor = lightBar ? Color.FromArgb(15, 23, 42) : Color.White;
                }

                using (var capPath = CreateRoundedRect(batCap, 1.3f * scale))
                using (var capBrush = new SolidBrush(outlineColor))
                    g.FillPath(capBrush, capPath);

                using (var bodyPath = CreateRoundedRect(batBody, 4.2f * scale))
                {
                    Color track = low ? Color.FromArgb(30, 220, 38, 38)
                                : (lightBar ? Color.FromArgb(18, 15, 23, 42) : Color.FromArgb(28, 255, 255, 255));
                    using (var tb = new SolidBrush(track)) g.FillPath(tb, bodyPath);

                    if (chg || full)
                    {
                        using (var fb = new SolidBrush(fillColor)) g.FillPath(fb, bodyPath);
                        DrawBolt(g, new RectangleF(batBody.X + 4f * scale, batBody.Y + 1.5f * scale, batBody.Width - 8f * scale, batBody.Height - 3f * scale), Brushes.White);
                    }
                    else if (state.ReceiverFound && pct >= 1)
                    {
                        float pad = 2.6f * scale;
                        float innerMaxW = batBody.Width - pad * 2f;
                        float innerW = Math.Max(3.5f * scale, innerMaxW * Math.Min(100, pct) / 100f);
                        RectangleF fillRect = new RectangleF(batBody.X + pad, batBody.Y + pad, innerW, batBody.Height - pad * 2f);
                        using (var fp = CreateRoundedRect(fillRect, 2.0f * scale))
                        using (var fb = new SolidBrush(fillColor))
                            g.FillPath(fb, fp);
                    }

                    using (var pen = new Pen(outlineColor, 1.9f * scale)) g.DrawPath(pen, bodyPath);
                }

                float textX = batCap.Right + 5f * scale;
                RectangleF textRect = new RectangleF(textX, 0f, w - textX - 2f * scale, h);
                string fontFamily = isCjkLabel ? "Microsoft YaHei UI" : "Segoe UI";
                float fontSize = (isCjkLabel ? 14f : 16.5f) * scale;

                using (var font = new Font(fontFamily, fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                using (var tb = new SolidBrush(textColor))
                {
                    g.DrawString(labelText, font, tb, textRect, sf);
                }
            }
            return bmp;
        }

        private static readonly string[][] PixelDigits4x7 = new string[][]
        {
            new[] { ".##.", "#..#", "#..#", "#..#", "#..#", "#..#", ".##." },
            new[] { "..#.", ".##.", "..#.", "..#.", "..#.", "..#.", ".###" },
            new[] { ".##.", "#..#", "...#", "..#.", ".#..", "#...", "####" },
            new[] { "###.", "...#", "...#", ".##.", "...#", "...#", "###." },
            new[] { "#..#", "#..#", "#..#", "####", "...#", "...#", "...#" },
            new[] { "####", "#...", "###.", "...#", "...#", "#..#", ".##." },
            new[] { ".##.", "#...", "###.", "#..#", "#..#", "#..#", ".##." },
            new[] { "####", "...#", "..#.", "..#.", ".#..", ".#..", ".#.." },
            new[] { ".##.", "#..#", "#..#", ".##.", "#..#", "#..#", ".##." },
            new[] { ".##.", "#..#", "#..#", ".###", "...#", "..#.", ".##." }
        };

        private static readonly string[][] PixelDigits3x7 = new string[][]
        {
            new[] { "###", "#.#", "#.#", "#.#", "#.#", "#.#", "###" },
            new[] { ".#.", "##.", ".#.", ".#.", ".#.", ".#.", "###" }
        };

        private static void DrawPixelNumber(Bitmap bmp, string num, int areaX, int areaY, int areaW, int areaH, Color color)
        {
            if (num == "100")
            {
                int startX = areaX + (areaW - 11) / 2;
                int startY = areaY + (areaH - 7) / 2;
                int[] dIdx = { 1, 0, 0 };
                for (int k = 0; k < 3; k++)
                {
                    string[] rows = PixelDigits3x7[dIdx[k]];
                    int ox = startX + k * 4;
                    for (int r = 0; r < 7; r++)
                        for (int c = 0; c < 3; c++)
                            if (rows[r][c] == '#') SetPixelSafe(bmp, ox + c, startY + r, color);
                }
                return;
            }

            int count = num.Length;
            int totalWidth = count * 4 + (count - 1);
            int sx = areaX + (areaW - totalWidth) / 2;
            int sy = areaY + (areaH - 7) / 2;
            for (int i = 0; i < count; i++)
            {
                char ch = num[i];
                if (ch < '0' || ch > '9') continue;
                string[] rows = PixelDigits4x7[ch - '0'];
                int ox = sx + i * 5;
                for (int r = 0; r < 7; r++)
                    for (int c = 0; c < 4; c++)
                        if (rows[r][c] == '#') SetPixelSafe(bmp, ox + c, sy + r, color);
            }
        }

        private static void SetPixelSafe(Bitmap bmp, int x, int y, Color c)
        {
            if (x >= 0 && x < bmp.Width && y >= 0 && y < bmp.Height) bmp.SetPixel(x, y, c);
        }

        public static Icon RenderSmallTrayIcon(MouseBatteryState state, int lowThreshold, int displayPercent, bool showChargingNumberFrame)
        {
            bool chg = state.ReceiverFound && state.ChargingState == 1;
            bool full = state.ReceiverFound && state.ChargingState == 2;
            int pct = displayPercent;
            bool low = state.ReceiverFound && !chg && !full && pct >= 1 && pct <= lowThreshold;
            bool lightBar = IsLightTaskbar();

            const int sz = 16;
            using (var bmp = new Bitmap(sz, sz, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.None;
                g.Clear(Color.Transparent);

                Color border = low ? Color.FromArgb(220, 38, 38)
                             : (chg || full) ? Color.FromArgb(21, 128, 61)
                             : (!state.Online && state.ReceiverFound) ? (lightBar ? Color.FromArgb(100, 116, 139) : Color.FromArgb(156, 163, 175))
                             : (lightBar ? Color.FromArgb(24, 32, 44) : Color.FromArgb(235, 240, 248));

                using (var bPen = new Pen(border, 1f))
                using (var bBrush = new SolidBrush(border))
                {
                    if (chg || full)
                    {
                        using (var fb = new SolidBrush(Color.FromArgb(22, 163, 74)))
                            g.FillRectangle(fb, 1, 3, 12, 10);
                    }
                    else if (low)
                    {
                        using (var fb = new SolidBrush(Color.FromArgb(220, 38, 38)))
                            g.FillRectangle(fb, 1, 3, 12, 10);
                    }
                    else
                    {
                        using (var bg = new SolidBrush(lightBar ? Color.FromArgb(235, 248, 252, 248) : Color.FromArgb(210, 30, 34, 42)))
                            g.FillRectangle(bg, 1, 3, 12, 10);

                        if (state.ReceiverFound && pct >= 1)
                        {
                            int fillW = Math.Max(1, (int)Math.Round(12.0 * Math.Min(100, pct) / 100.0));
                            Color fillC = !state.Online
                                ? (lightBar ? Color.FromArgb(203, 213, 225) : Color.FromArgb(71, 85, 105))
                                : (pct >= 50
                                    ? (lightBar ? Color.FromArgb(134, 239, 172) : Color.FromArgb(22, 163, 74))
                                    : (lightBar ? Color.FromArgb(253, 224, 71) : Color.FromArgb(202, 138, 4)));
                            using (var fb = new SolidBrush(fillC))
                                g.FillRectangle(fb, 1, 3, fillW, 10);
                        }
                    }

                    g.DrawLine(bPen, 1, 2, 12, 2);
                    g.DrawLine(bPen, 1, 13, 12, 13);
                    g.DrawLine(bPen, 0, 3, 0, 12);
                    g.DrawLine(bPen, 13, 3, 13, 12);
                    g.FillRectangle(bBrush, 14, 5, 2, 6);
                }

                if (chg && pct >= 1 && showChargingNumberFrame)
                {
                    DrawPixelNumber(bmp, Math.Min(99, pct).ToString(), 1, 3, 12, 10, Color.White);
                }
                else if (chg)
                {
                    int[,] bolt = {
                        {7,3},{6,4},{7,4},{5,5},{6,5},{4,6},{5,6},{6,6},{7,6},{8,6},
                        {5,7},{6,7},{7,7},{8,7},{9,7},{6,8},{7,8},{6,9},{5,10},{5,11}
                    };
                    for (int i = 0; i < bolt.GetLength(0); i++)
                        SetPixelSafe(bmp, bolt[i, 0], bolt[i, 1], Color.White);
                }
                else if (full)
                {
                    DrawPixelNumber(bmp, "100", 1, 3, 12, 10, Color.White);
                }
                else if (!state.ReceiverFound || pct < 1)
                {
                    using (var b = new SolidBrush(border))
                    {
                        g.FillRectangle(b, 3, 7, 3, 2);
                        g.FillRectangle(b, 8, 7, 3, 2);
                    }
                }
                else
                {
                    Color digitColor = low ? Color.White : (lightBar ? Color.FromArgb(15, 23, 42) : Color.White);
                    DrawPixelNumber(bmp, pct.ToString(), 1, 3, 12, 10, digitColor);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                        return (Icon)temp.Clone();
                }
                finally { NativeWin.DestroyIcon(hIcon); }
            }
        }
    }

    #endregion

    #region Taskbar Overlay Form & Application Context

    internal sealed class TaskbarBatteryBar : Form
    {
        private bool _dragging = false;
        private Point _dragStartMouse;
        private int _dragStartLeft;
        private bool _movedDuringDrag = false;
        private bool _hiddenForFullscreen = false;

        public bool PositionLocked { get; set; }
        public int CustomX { get; set; }
        public event Action<int> PositionChanged;
        public event Action ClickedRefresh;

        public TaskbarBatteryBar(ContextMenuStrip menu)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ContextMenuStrip = menu;
            CustomX = -1;
            Cursor = Cursors.Hand;

            MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && !PositionLocked)
                {
                    _dragging = true;
                    _movedDuringDrag = false;
                    _dragStartMouse = Cursor.Position;
                    _dragStartLeft = Left;
                }
            };
            MouseMove += (s, e) =>
            {
                if (_dragging)
                {
                    int dx = Cursor.Position.X - _dragStartMouse.X;
                    if (Math.Abs(dx) > 3) _movedDuringDrag = true;
                    if (_movedDuringDrag)
                    {
                        var bounds = Screen.PrimaryScreen.Bounds;
                        Left = Math.Max(bounds.Left + 4, Math.Min(bounds.Right - Width - 4, _dragStartLeft + dx));
                    }
                }
            };
            MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    bool wasMoved = _movedDuringDrag;
                    _dragging = false;
                    _movedDuringDrag = false;
                    if (wasMoved)
                    {
                        CustomX = Left;
                        if (PositionChanged != null) PositionChanged(CustomX);
                    }
                    else if (ClickedRefresh != null) ClickedRefresh();
                }
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= NativeWin.WS_EX_LAYERED | NativeWin.WS_EX_TOOLWINDOW | NativeWin.WS_EX_TOPMOST | NativeWin.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        public void ApplyBitmap(Bitmap bmp)
        {
            if (IsDisposed || !IsHandleCreated) return;

            Size = bmp.Size;
            SnapToTaskbar();

            IntPtr screenDc = NativeWin.GetDC(IntPtr.Zero);
            IntPtr memDc = NativeWin.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeWin.SelectObject(memDc, hBitmap);

                var size = new NativeWin.SIZE { CX = bmp.Width, CY = bmp.Height };
                var srcPt = new NativeWin.POINT { X = 0, Y = 0 };
                var dstPt = new NativeWin.POINT { X = Left, Y = Top };
                var blend = new NativeWin.BLENDFUNCTION
                {
                    BlendOp = NativeWin.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = NativeWin.AC_SRC_ALPHA
                };
                NativeWin.UpdateLayeredWindow(Handle, screenDc, ref dstPt, ref size, memDc, ref srcPt, 0, ref blend, NativeWin.ULW_ALPHA);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero) NativeWin.SelectObject(memDc, oldBitmap);
                if (hBitmap != IntPtr.Zero) NativeWin.DeleteObject(hBitmap);
                NativeWin.DeleteDC(memDc);
                NativeWin.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        public void SnapToTaskbar()
        {
            var screen = Screen.PrimaryScreen;
            var bounds = screen.Bounds;
            var work = screen.WorkingArea;

            int tbTop = work.Bottom;
            int tbHeight = bounds.Bottom - work.Bottom;
            if (tbHeight < 24)
            {
                NativeWin.RECT rt;
                IntPtr tb = NativeWin.FindWindow("Shell_TrayWnd", null);
                if (tb != IntPtr.Zero && NativeWin.GetWindowRect(tb, out rt) && (rt.Bottom - rt.Top) >= 24)
                {
                    tbTop = rt.Top;
                    tbHeight = rt.Bottom - rt.Top;
                }
                else { tbTop = bounds.Bottom - 48; tbHeight = 48; }
            }

            int y = tbTop + (tbHeight - Height) / 2;
            int x;
            if (CustomX >= 0)
            {
                x = Math.Max(bounds.Left + 4, Math.Min(bounds.Right - Width - 4, CustomX));
            }
            else
            {
                int trayLeft = bounds.Right - 360;
                IntPtr tb = NativeWin.FindWindow("Shell_TrayWnd", null);
                if (tb != IntPtr.Zero)
                {
                    IntPtr tn = NativeWin.FindWindowEx(tb, IntPtr.Zero, "TrayNotifyWnd", null);
                    NativeWin.RECT rn;
                    if (tn != IntPtr.Zero && NativeWin.GetWindowRect(tn, out rn) && rn.Left > bounds.Left + 200 && rn.Left < bounds.Right - 60)
                        trayLeft = rn.Left;
                }
                x = trayLeft - Width - 10;
            }
            Location = new Point(x, y);
        }

        public void MaintainTopMostAndFullscreen()
        {
            if (IsDisposed || !IsHandleCreated) return;

            if (IsForegroundFullscreen())
            {
                if (Visible) { _hiddenForFullscreen = true; Hide(); }
                return;
            }

            if (_hiddenForFullscreen && !Visible) { _hiddenForFullscreen = false; Show(); }
            if (Visible && !_dragging)
            {
                NativeWin.SetWindowPos(Handle, NativeWin.HWND_TOPMOST, 0, 0, 0, 0,
                    NativeWin.SWP_NOMOVE | NativeWin.SWP_NOSIZE | NativeWin.SWP_NOACTIVATE);
            }
        }

        private static bool IsForegroundFullscreen()
        {
            IntPtr fg = NativeWin.GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            var sb = new StringBuilder(64);
            NativeWin.GetClassName(fg, sb, sb.Capacity);
            string cls = sb.ToString();
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") return false;
            NativeWin.RECT r;
            if (!NativeWin.GetWindowRect(fg, out r)) return false;
            var b = Screen.PrimaryScreen.Bounds;
            return (r.Left <= b.Left && r.Top <= b.Top && r.Right >= b.Right && r.Bottom >= b.Bottom);
        }
    }

    internal sealed class TrayAppContext : ApplicationContext
    {
        private const string AppName = "LiteMouseBat";
        private const string RegRunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RegCfgPath = @"Software\LiteMouseBat";
        private const string LegacyRegCfgPath1 = @"Software\MouseBatteryPro";
        private const string LegacyRegCfgPath2 = @"Software\SC580BatteryTray";

        private readonly Control _invoker;
        private readonly NotifyIcon _trayIcon;
        private readonly TaskbarBatteryBar _bar;
        private readonly System.Windows.Forms.Timer _pollTimer;
        private readonly System.Windows.Forms.Timer _zOrderTimer;
        private readonly System.Windows.Forms.Timer _chgAnimTimer;
        private readonly ToolStripMenuItem _headerItem;
        private readonly ToolStripMenuItem _devicesRoot;
        private readonly ToolStripMenuItem _showBarItem;
        private readonly ToolStripMenuItem _autoStartItem;
        private readonly ToolStripMenuItem _notifyItem;
        private readonly ToolStripMenuItem _capsuleItem;
        private readonly ToolStripMenuItem _lockItem;
        private readonly ToolStripMenuItem _sizeRoot;
        private readonly ToolStripMenuItem _thresholdRoot;

        private readonly Dictionary<string, int> _lastKnownByDevice = new Dictionary<string, int>();
        private readonly Dictionary<string, DateTime> _chargeStartByDevice = new Dictionary<string, DateTime>();
        private readonly Dictionary<string, int> _chargeStartPctByDevice = new Dictionary<string, int>();
        private double _chargeSecPerPercent = 55.0; // auto-calibrated (~1.1%/min default for 500mAh mouse)
        private int _persistedLastPct = -1;
        private long _persistedChargeStartTicks = 0;
        private List<MouseBatteryState> _detectedDevices = new List<MouseBatteryState>();
        private MouseBatteryState _activeState;
        private string _selectedDeviceId = "";
        private int _lowThreshold = 20;
        private int _sizeLevel = 1;
        private bool _showTaskbarBar = true;
        private bool _showCapsuleBg = false;
        private bool _positionLocked = false;
        private int _customX = -1;
        private bool _lowNotifyEnabled = true;
        private bool _lowNotifiedThisCycle = false;
        private int _consecutiveLowCount = 0;
        private bool _chgShowNumberFrame = false;
        private int _pollRunning = 0;
        private Icon _currentIcon = null;

        public TrayAppContext()
        {
            _invoker = new Control();
            var _ = _invoker.Handle; // Force UI-thread HWND creation even when taskbar bar is hidden
            LoadSettings();

            var menu = new ContextMenuStrip();

            _headerItem = new ToolStripMenuItem("轻鼠电量 · 扫描中...") { Enabled = false };
            var refreshItem = new ToolStripMenuItem("立即刷新电量", null, (s, e) => TriggerPollAsync());
            _devicesRoot = new ToolStripMenuItem("切换监控设备（自动识别多品牌）");
            _devicesRoot.DropDownItems.Add(new ToolStripMenuItem("正在扫描设备...") { Enabled = false });

            _showBarItem = new ToolStripMenuItem("显示任务栏电量组件", null, (s, e) => ToggleShowBar()) { Checked = _showTaskbarBar };

            _sizeRoot = new ToolStripMenuItem("状态栏组件大小");
            string[] sizeNames = { "小号", "中号（默认）", "大号（超清晰）" };
            for (int i = 0; i < sizeNames.Length; i++)
            {
                int lvl = i;
                _sizeRoot.DropDownItems.Add(new ToolStripMenuItem(sizeNames[i], null, (s, e) => SetSizeLevel(lvl))
                {
                    Checked = (lvl == _sizeLevel),
                    Tag = lvl
                });
            }

            _capsuleItem = new ToolStripMenuItem("显示胶囊底框（关掉纯透明融于任务栏）", null, (s, e) => ToggleCapsule()) { Checked = _showCapsuleBg };
            _lockItem = new ToolStripMenuItem("锁定位置（不勾选可直接拖动）", null, (s, e) => ToggleLock()) { Checked = _positionLocked };
            var resetPosItem = new ToolStripMenuItem("重置到任务栏托盘左侧", null, (s, e) => ResetPosition());

            _thresholdRoot = new ToolStripMenuItem("低电量变红阈值");
            foreach (int t in new[] { 10, 15, 20, 25, 30 })
            {
                int val = t;
                _thresholdRoot.DropDownItems.Add(new ToolStripMenuItem(val + "%", null, (s, e) => SetThreshold(val))
                {
                    Checked = (val == _lowThreshold),
                    Tag = val
                });
            }

            _notifyItem = new ToolStripMenuItem("低电量系统弹窗提醒", null, (s, e) => ToggleNotify()) { Checked = _lowNotifyEnabled };
            _autoStartItem = new ToolStripMenuItem("开机自动启动", null, (s, e) => ToggleAutoStart()) { Checked = IsAutoStartEnabled() };
            var aboutItem = new ToolStripMenuItem("支持品牌与使用说明", null, (s, e) => ShowSupportedInfo());
            var diagItem = new ToolStripMenuItem("复制硬件诊断报告（反馈适配新鼠标用）", null, (s, e) => CopyDiagnosticReport());
            var exitItem = new ToolStripMenuItem("退出", null, (s, e) => ExitApp());

            menu.Items.Add(_headerItem);
            menu.Items.Add(_devicesRoot);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(refreshItem);
            menu.Items.Add(_showBarItem);
            menu.Items.Add(_sizeRoot);
            menu.Items.Add(_capsuleItem);
            menu.Items.Add(_lockItem);
            menu.Items.Add(resetPosItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_thresholdRoot);
            menu.Items.Add(_notifyItem);
            menu.Items.Add(_autoStartItem);
            menu.Items.Add(aboutItem);
            menu.Items.Add(diagItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            _bar = new TaskbarBatteryBar(menu) { PositionLocked = _positionLocked, CustomX = _customX };
            _bar.PositionChanged += x => { _customX = x; SaveSettings(); };
            _bar.ClickedRefresh += () => TriggerPollAsync();
            if (_showTaskbarBar) _bar.Show();

            _trayIcon = new NotifyIcon { ContextMenuStrip = menu, Visible = true, Text = "轻鼠电量 · 扫描中..." };
            _trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (!_showTaskbarBar) ToggleShowBar();
                    else { TriggerPollAsync(); _bar.MaintainTopMostAndFullscreen(); }
                }
            };

            _pollTimer = new System.Windows.Forms.Timer { Interval = 4000 };
            _pollTimer.Tick += (s, e) => TriggerPollAsync();
            _pollTimer.Start();

            _zOrderTimer = new System.Windows.Forms.Timer { Interval = 900 };
            _zOrderTimer.Tick += (s, e) => { if (_showTaskbarBar) _bar.MaintainTopMostAndFullscreen(); };
            _zOrderTimer.Start();

            // Alternate 16x16 tray icon between ⚡ and dynamic charging % every 2.5 seconds while charging
            _chgAnimTimer = new System.Windows.Forms.Timer { Interval = 2500 };
            _chgAnimTimer.Tick += (s, e) =>
            {
                if (_activeState.ReceiverFound && _activeState.ChargingState == 1)
                {
                    _chgShowNumberFrame = !_chgShowNumberFrame;
                    UpdateVisuals();
                }
            };
            _chgAnimTimer.Start();

            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.UserPreferenceChanged += OnThemeChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

            UpdateVisuals();
            TriggerPollAsync();
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume) TriggerPollAsync();
        }

        private void OnThemeChanged(object sender, UserPreferenceChangedEventArgs e) { UpdateVisuals(); }

        private void OnDisplayChanged(object sender, EventArgs e) { _bar.SnapToTaskbar(); UpdateVisuals(); }

        private void LoadSettings()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RegCfgPath)
                    ?? Registry.CurrentUser.OpenSubKey(LegacyRegCfgPath1)
                    ?? Registry.CurrentUser.OpenSubKey(LegacyRegCfgPath2))
                {
                    if (key != null)
                    {
                        object t = key.GetValue("LowThreshold");
                        if (t is int && (int)t >= 5 && (int)t <= 50) _lowThreshold = (int)t;
                        object n = key.GetValue("LowNotify");
                        if (n is int) _lowNotifyEnabled = ((int)n) != 0;
                        object sz = key.GetValue("SizeLevel");
                        if (sz is int && (int)sz >= 0 && (int)sz <= 2) _sizeLevel = (int)sz;
                        object sb = key.GetValue("ShowTaskbarBar");
                        if (sb is int) _showTaskbarBar = ((int)sb) != 0;
                        object bg = key.GetValue("ShowCapsuleBg");
                        if (bg is int) _showCapsuleBg = ((int)bg) != 0;
                        object lk = key.GetValue("PositionLocked");
                        if (lk is int) _positionLocked = ((int)lk) != 0;
                        object cx = key.GetValue("CustomX");
                        if (cx is int) _customX = (int)cx;
                        var sel = key.GetValue("SelectedDeviceId") as string;
                        if (!string.IsNullOrEmpty(sel)) _selectedDeviceId = sel;
                        object lp = key.GetValue("LastDischargingPct");
                        if (lp is int && (int)lp >= 1 && (int)lp <= 100) _persistedLastPct = (int)lp;
                        var cs = key.GetValue("ChargeStartUtcTicks") as string;
                        long ticks;
                        if (!string.IsNullOrEmpty(cs) && long.TryParse(cs, out ticks)) _persistedChargeStartTicks = ticks;
                        var sp = key.GetValue("ChargeSecPerPct") as string;
                        double spp;
                        if (!string.IsNullOrEmpty(sp) && double.TryParse(sp, out spp) && spp >= 15.0 && spp <= 240.0) _chargeSecPerPercent = spp;
                    }
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RegCfgPath))
                {
                    if (key != null)
                    {
                        key.SetValue("LowThreshold", _lowThreshold, RegistryValueKind.DWord);
                        key.SetValue("LowNotify", _lowNotifyEnabled ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("SizeLevel", _sizeLevel, RegistryValueKind.DWord);
                        key.SetValue("ShowTaskbarBar", _showTaskbarBar ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("ShowCapsuleBg", _showCapsuleBg ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("PositionLocked", _positionLocked ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("CustomX", _customX, RegistryValueKind.DWord);
                        key.SetValue("SelectedDeviceId", _selectedDeviceId ?? "", RegistryValueKind.String);
                        if (_persistedLastPct >= 1 && _persistedLastPct <= 100)
                            key.SetValue("LastDischargingPct", _persistedLastPct, RegistryValueKind.DWord);
                        key.SetValue("ChargeStartUtcTicks", _persistedChargeStartTicks.ToString(), RegistryValueKind.String);
                        key.SetValue("ChargeSecPerPct", _chargeSecPerPercent.ToString("F1"), RegistryValueKind.String);
                    }
                }
            }
            catch { }
        }

        private void ToggleShowBar()
        {
            _showTaskbarBar = !_showTaskbarBar;
            _showBarItem.Checked = _showTaskbarBar;
            SaveSettings();
            if (_showTaskbarBar) { _bar.Show(); UpdateVisuals(); _bar.MaintainTopMostAndFullscreen(); }
            else { _bar.Hide(); }
        }

        private void SetSizeLevel(int lvl)
        {
            _sizeLevel = lvl;
            foreach (ToolStripMenuItem item in _sizeRoot.DropDownItems) item.Checked = ((int)item.Tag == lvl);
            SaveSettings();
            UpdateVisuals();
        }

        private void ToggleCapsule()
        {
            _showCapsuleBg = !_showCapsuleBg;
            _capsuleItem.Checked = _showCapsuleBg;
            SaveSettings();
            UpdateVisuals();
        }

        private void ToggleLock()
        {
            _positionLocked = !_positionLocked;
            _lockItem.Checked = _positionLocked;
            _bar.PositionLocked = _positionLocked;
            SaveSettings();
        }

        private void ResetPosition()
        {
            _customX = -1;
            _bar.CustomX = -1;
            SaveSettings();
            UpdateVisuals();
        }

        private void SetThreshold(int val)
        {
            _lowThreshold = val;
            foreach (ToolStripMenuItem item in _thresholdRoot.DropDownItems) item.Checked = ((int)item.Tag == val);
            _lowNotifiedThisCycle = false;
            _consecutiveLowCount = 0;
            SaveSettings();
            UpdateVisuals();
        }

        private void ToggleNotify()
        {
            _lowNotifyEnabled = !_lowNotifyEnabled;
            _notifyItem.Checked = _lowNotifyEnabled;
            SaveSettings();
        }

        private bool IsAutoStartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RegRunPath, false))
                    return key != null && !string.IsNullOrEmpty(key.GetValue(AppName) as string);
            }
            catch { return false; }
        }

        private void ToggleAutoStart()
        {
            bool enable = !_autoStartItem.Checked;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RegRunPath, true))
                {
                    if (key != null)
                    {
                        if (enable) key.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                        else key.DeleteValue(AppName, false);
                    }
                }
                _autoStartItem.Checked = enable;
            }
            catch (Exception ex)
            {
                MessageBox.Show("设置开机自启失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowSupportedInfo()
        {
            string info =
                "轻鼠电量 LiteMouseBat v1.1.1（多品牌通用版）\n\n" +
                "内置 6 大免驱协议，插上接收器或连蓝牙自动识别：\n" +
                "1. 狼蛛 / 泰凌微 2.4G（SC580 及同方案国产无线鼠标）\n" +
                "2. CompX 17字节 2.4G（VGN 蜻蜓、VXE R1、迈从、Zaopin、攻击鲨等）\n" +
                "3. ATK BITMOUSE 星闪 NearLink / 8K Nano（ATK A9 Plus 2.0 NK、VXE R1 NK、ATK Zero / 8K 接收器）\n" +
                "4. 罗技 HID++ 2.0（GPW 狗屁王、G304、G502、MX Master/Anywhere 等）\n" +
                "5. 雷蛇 2.4G（毒蝰、炼狱蝰蛇、巴塞利斯蛇、八岐大蛇等）\n" +
                "6. 全品牌蓝牙鼠标（Windows 原生蓝牙电量协议通吃）\n\n" +
                "如果您的鼠标暂未识别，请右键点击「复制硬件诊断报告」发给开发者快速适配！";
            MessageBox.Show(info, "轻鼠电量 LiteMouseBat v1.1.1 · 支持列表", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void CopyDiagnosticReport()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("=== LiteMouseBat v1.1.1 Hardware Diagnostic Report ===");
                var all = HidScanner.EnumerateAll();
                foreach (var d in all)
                {
                    if (d.UsagePage >= 0xFF00 || d.FeatLen > 0)
                    {
                        sb.AppendLine(string.Format("VID={0:X4} PID={1:X4} UP={2:X4} U={3:X4} IN={4} OUT={5} FEAT={6} OUT_RID={7:X2} PROD={8}",
                            d.Vid, d.Pid, d.UsagePage, d.Usage, d.InLen, d.OutLen, d.FeatLen, d.OutReportId, d.ProductName));
                        if ((d.Vid == 0x373B || d.Vid == 0x3554 || d.Vid == 0x3710) && d.UsagePage == 0xFF05 && d.OutLen >= 64 && d.InLen >= 8)
                        {
                            IntPtr ph = NativeWin.CreateFile(d.Path, 0xC0000000, 3, IntPtr.Zero, 3, NativeWin.FILE_FLAG_OVERLAPPED, IntPtr.Zero);
                            if (ph == new IntPtr(-1))
                            {
                                sb.AppendLine("  [FF05 Probe] Open failed, Win32Err=" + Marshal.GetLastWin32Error());
                            }
                            else
                            {
                                try
                                {
                                    byte[] q = new byte[d.OutLen];
                                    q[0] = 0x08; q[1] = 0x7D; q[2] = 0x72; q[3] = 0x02; q[5] = 0x01; q[6] = 0x07; q[7] = 0x01;
                                    byte[] rx = new byte[d.InLen];
                                    bool ok = HidScanner.WriteAndReadOverlapped(ph, q, rx, 500, r => r.Length >= 8);
                                    sb.AppendLine("  [FF05 Probe] ok=" + ok + " rx=" + BitConverter.ToString(rx, 0, Math.Min(16, rx.Length)));
                                }
                                finally { NativeWin.CloseHandle(ph); }
                            }
                        }
                    }
                }
                sb.AppendLine("Detected count: " + _detectedDevices.Count);
                foreach (var m in _detectedDevices)
                    sb.AppendLine(string.Format("  -> {0} [{1}] bat={2} chg={3} on={4} valid={5}", m.DeviceName, m.ProtocolTag, m.BatteryPercent, m.ChargingState, m.Online, m.ValidFrame));
                Clipboard.SetText(sb.ToString());
                MessageBox.Show("已将所有私有 HID 硬件接口参数复制到剪贴板，直接粘贴发给开发者即可快速适配！", "诊断报告已复制", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void TriggerPollAsync()
        {
            if (Interlocked.CompareExchange(ref _pollRunning, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    var list = MultiBrandScanner.ScanAll();
                    if (!_invoker.IsDisposed && _invoker.IsHandleCreated)
                    {
                        _invoker.BeginInvoke((Action)(() => ApplyScanResults(list)));
                    }
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref _pollRunning, 0);
                }
            });
        }

        private void ApplyScanResults(List<MouseBatteryState> list)
        {
            _detectedDevices = list;

            // Update per-device last known real battery %, charging start time & auto-calibrate charging speed
            bool stateDirty = false;
            foreach (var d in list)
            {
                if (d.ValidFrame && d.ChargingState == 0 && d.BatteryPercent >= 1 && d.BatteryPercent <= 100)
                {
                    // If we just unplugged after charging >= 2 minutes, auto-calibrate real charging speed!
                    if (_chargeStartByDevice.ContainsKey(d.DeviceId) && _chargeStartPctByDevice.ContainsKey(d.DeviceId))
                    {
                        double elapsedSec = (DateTime.UtcNow - _chargeStartByDevice[d.DeviceId]).TotalSeconds;
                        int deltaPct = d.BatteryPercent - _chargeStartPctByDevice[d.DeviceId];
                        if (elapsedSec >= 90 && deltaPct >= 2 && deltaPct <= 80)
                        {
                            double measured = elapsedSec / deltaPct;
                            if (measured >= 15.0 && measured <= 240.0)
                                _chargeSecPerPercent = _chargeSecPerPercent * 0.4 + measured * 0.6;
                        }
                    }
                    _lastKnownByDevice[d.DeviceId] = d.BatteryPercent;
                    _chargeStartByDevice.Remove(d.DeviceId);
                    _chargeStartPctByDevice.Remove(d.DeviceId);
                    if (_persistedLastPct != d.BatteryPercent || _persistedChargeStartTicks != 0)
                    {
                        _persistedLastPct = d.BatteryPercent;
                        _persistedChargeStartTicks = 0;
                        stateDirty = true;
                    }
                }
                else if (d.ValidFrame && d.ChargingState == 1)
                {
                    if (!_chargeStartByDevice.ContainsKey(d.DeviceId))
                    {
                        // Restore persisted start time if app restarted while already charging
                        DateTime startUtc = (_persistedChargeStartTicks > 0 && (DateTime.UtcNow - new DateTime(_persistedChargeStartTicks, DateTimeKind.Utc)).TotalHours < 8)
                            ? new DateTime(_persistedChargeStartTicks, DateTimeKind.Utc)
                            : DateTime.UtcNow;
                        _chargeStartByDevice[d.DeviceId] = startUtc;
                        int basePct = _lastKnownByDevice.ContainsKey(d.DeviceId)
                            ? _lastKnownByDevice[d.DeviceId]
                            : (_persistedLastPct >= 1 && _persistedLastPct < 100 ? _persistedLastPct : -1);
                        _chargeStartPctByDevice[d.DeviceId] = basePct;
                        _persistedChargeStartTicks = startUtc.Ticks;
                        stateDirty = true;
                    }
                    if (d.BatteryPercent >= 1 && d.BatteryPercent < 100)
                        _lastKnownByDevice[d.DeviceId] = d.BatteryPercent;
                }
                else if (d.ValidFrame && d.ChargingState == 2)
                {
                    _lastKnownByDevice[d.DeviceId] = 100;
                    _chargeStartByDevice.Remove(d.DeviceId);
                    _chargeStartPctByDevice.Remove(d.DeviceId);
                    if (_persistedLastPct != 100 || _persistedChargeStartTicks != 0)
                    {
                        _persistedLastPct = 100;
                        _persistedChargeStartTicks = 0;
                        stateDirty = true;
                    }
                }
            }
            if (stateDirty) SaveSettings();

            // Rebuild device switcher menu
            _devicesRoot.DropDownItems.Clear();
            if (list.Count == 0)
            {
                _devicesRoot.DropDownItems.Add(new ToolStripMenuItem("未检测到支持的无线鼠标") { Enabled = false });
                _activeState = new MouseBatteryState { ReceiverFound = false, DeviceName = "未检测到无线鼠标" };
                UpdateVisuals();
                return;
            }

            MouseBatteryState chosen = list[0];
            bool foundSelected = false;
            foreach (var d in list)
            {
                if (!string.IsNullOrEmpty(_selectedDeviceId) && d.DeviceId == _selectedDeviceId)
                {
                    chosen = d;
                    foundSelected = true;
                    break;
                }
            }
            if (!foundSelected) _selectedDeviceId = chosen.DeviceId;

            foreach (var d in list)
            {
                string id = d.DeviceId;
                int dispPct = d.BatteryPercent >= 1 ? d.BatteryPercent : (_lastKnownByDevice.ContainsKey(id) ? _lastKnownByDevice[id] : -1);
                string txt = string.Format("{0} [{1}] · {2}",
                    d.DeviceName,
                    d.ProtocolTag,
                    d.ChargingState == 1 ? "充电中 ⚡" : (dispPct >= 1 ? (dispPct + "%") : "--"));
                var item = new ToolStripMenuItem(txt, null, (s, e) =>
                {
                    _selectedDeviceId = id;
                    _consecutiveLowCount = 0;
                    _lowNotifiedThisCycle = false;
                    SaveSettings();
                    TriggerPollAsync();
                })
                {
                    Checked = (id == _selectedDeviceId)
                };
                _devicesRoot.DropDownItems.Add(item);
            }

            // If this single RF poll timed out on the chosen device, keep last valid state untouched
            if (chosen.ReceiverFound && !chosen.ValidFrame && _activeState.ReceiverFound && _activeState.DeviceId == chosen.DeviceId)
                return;

            _activeState = chosen;
            UpdateVisuals();

            bool dummyEst;
            int activePct = GetActiveDisplayPercent(out dummyEst);
            if (_activeState.ReceiverFound && _activeState.ValidFrame && _activeState.ChargingState == 0 && activePct >= 1)
            {
                if (activePct <= _lowThreshold)
                {
                    _consecutiveLowCount++;
                    if (_lowNotifyEnabled && !_lowNotifiedThisCycle && _consecutiveLowCount >= 3)
                    {
                        _lowNotifiedThisCycle = true;
                        _trayIcon.ShowBalloonTip(5000, _activeState.DeviceName + " 电量低",
                            string.Format("当前剩余电量仅 {0}%，请及时插线充电。", activePct),
                            ToolTipIcon.Warning);
                    }
                }
                else
                {
                    _consecutiveLowCount = 0;
                    if (activePct >= _lowThreshold + 5) _lowNotifiedThisCycle = false;
                }
            }
            else if (_activeState.ChargingState > 0)
            {
                _consecutiveLowCount = 0;
                _lowNotifiedThisCycle = false;
            }
        }

        private int GetActiveDisplayPercent(out bool isEstimatedCharging)
        {
            isEstimatedCharging = false;
            if (_activeState.ReceiverFound && _activeState.ChargingState == 1)
            {
                // Hardware reports genuine live charging % (e.g. Logitech, Razer, VGN CompX)
                if (_activeState.BatteryPercent >= 1 && _activeState.BatteryPercent < 100)
                    return _activeState.BatteryPercent;

                // VBAT-only mouse (e.g. AULA SC580 pulls raw byte to 100 on plug-in):
                // Dynamically calculate estimated charging progress from pre-charge %, capped at 99% until full!
                isEstimatedCharging = true;
                int startPct = (!string.IsNullOrEmpty(_activeState.DeviceId) && _chargeStartPctByDevice.ContainsKey(_activeState.DeviceId))
                    ? _chargeStartPctByDevice[_activeState.DeviceId]
                    : (_persistedLastPct >= 1 && _persistedLastPct < 100 ? _persistedLastPct : -1);
                if (startPct < 1) return -1;
                double elapsedSec = (!string.IsNullOrEmpty(_activeState.DeviceId) && _chargeStartByDevice.ContainsKey(_activeState.DeviceId))
                    ? Math.Max(0, (DateTime.UtcNow - _chargeStartByDevice[_activeState.DeviceId]).TotalSeconds)
                    : 0;
                int gained = (int)Math.Floor(elapsedSec / _chargeSecPerPercent);
                return Math.Min(99, Math.Max(1, startPct + gained));
            }
            if (_activeState.BatteryPercent >= 1) return _activeState.BatteryPercent;
            if (!string.IsNullOrEmpty(_activeState.DeviceId) && _lastKnownByDevice.ContainsKey(_activeState.DeviceId))
                return _lastKnownByDevice[_activeState.DeviceId];
            return _persistedLastPct;
        }

        private void UpdateVisuals()
        {
            bool isEstChg;
            int dispPct = GetActiveDisplayPercent(out isEstChg);
            if (_showTaskbarBar)
            {
                using (var barBmp = BatteryGraphics.RenderTaskbarWidget(_activeState, _lowThreshold, dispPct, isEstChg, _sizeLevel, _showCapsuleBg))
                    _bar.ApplyBitmap(barBmp);
            }

            var oldIcon = _currentIcon;
            _currentIcon = BatteryGraphics.RenderSmallTrayIcon(_activeState, _lowThreshold, dispPct, _chgShowNumberFrame);
            _trayIcon.Icon = _currentIcon;
            if (oldIcon != null) oldIcon.Dispose();

            string devName = string.IsNullOrEmpty(_activeState.DeviceName) ? "无线鼠标" : _activeState.DeviceName;
            string statusText, tipText;

            if (!_activeState.ReceiverFound)
            {
                statusText = "轻鼠电量 · 未检测到支持的无线鼠标";
                tipText = statusText;
            }
            else if (_activeState.ChargingState == 1)
            {
                int chgMin = 0;
                if (!string.IsNullOrEmpty(_activeState.DeviceId) && _chargeStartByDevice.ContainsKey(_activeState.DeviceId))
                    chgMin = (int)Math.Floor((DateTime.UtcNow - _chargeStartByDevice[_activeState.DeviceId]).TotalMinutes);
                string durText = chgMin >= 1 ? string.Format("已充 {0} 分钟", chgMin) : "刚插线";

                if (isEstChg)
                {
                    statusText = string.Format("{0} · 充电中 约 {1}% ⚡（{2}，拔线自动校准）", devName, dispPct, durText);
                    tipText = string.Format("{0} | 充电中 ~{1}% ⚡ ({2})", devName, dispPct, durText);
                }
                else
                {
                    statusText = string.Format("{0} · 充电中 {1}% ⚡（{2}）", devName, dispPct, durText);
                    tipText = string.Format("{0} | 充电中 {1}% ⚡ ({2})", devName, dispPct, durText);
                }
            }
            else if (_activeState.ChargingState == 2)
            {
                statusText = devName + " · 已充满 100% ⚡";
                tipText = statusText;
            }
            else if (dispPct >= 1 && dispPct <= _lowThreshold)
            {
                statusText = string.Format("{0} · 电量低 {1}%！", devName, dispPct);
                tipText = string.Format("{0} | 电量低 {1}% 请充电", devName, dispPct);
            }
            else if (!_activeState.Online)
            {
                statusText = string.Format("{0} · {1}%（休眠中）", devName, dispPct >= 1 ? dispPct.ToString() : "--");
                tipText = string.Format("{0} | {1}% (休眠中)", devName, dispPct >= 1 ? dispPct.ToString() : "--");
            }
            else
            {
                statusText = string.Format("{0} · {1}%（{2}）", devName, dispPct >= 1 ? dispPct.ToString() : "--", _activeState.ProtocolTag);
                tipText = string.Format("{0} | {1}% ({2})", devName, dispPct >= 1 ? dispPct.ToString() : "--", _activeState.ProtocolTag);
            }

            _headerItem.Text = statusText;
            _trayIcon.Text = tipText.Length > 63 ? tipText.Substring(0, 63) : tipText;
        }

        private void ExitApp()
        {
            _pollTimer.Stop();
            _zOrderTimer.Stop();
            _chgAnimTimer.Stop();
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.UserPreferenceChanged -= OnThemeChanged;
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            if (_currentIcon != null) _currentIcon.Dispose();
            _bar.Close();
            _bar.Dispose();
            _invoker.Dispose();
            ExitThread();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, @"Global\LiteMouseBat_SingleInstance", out createdNew))
            {
                if (!createdNew) return;
                NativeWin.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => { };
                Application.Run(new TrayAppContext());
            }
        }
    }

    #endregion
}
