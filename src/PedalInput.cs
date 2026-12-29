// VKBsim T-Rudder, read-only HID input. .NET Framework 4.8, no third-party DLLs.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Rudder
{
    public sealed class AxisSample
    {
        public readonly string Id, Name;
        public readonly int Minimum, Maximum, Value;

        public AxisSample(string id, string name, int minimum, int maximum, int value)
        {
            Id = id;
            Name = name;
            Minimum = minimum;
            Maximum = maximum;
            Value = value;
        }
    }

    public sealed class PedalFrame
    {
        public readonly bool Connected;
        public readonly string DeviceName, Status;
        public readonly long Sequence;
        public readonly int DefaultAxis;
        public readonly double Hertz;
        private readonly AxisSample[] axes;
        public AxisSample[] Axes { get { return (AxisSample[])axes.Clone(); } }

        public PedalFrame(bool connected, string deviceName, string status, long sequence,
                          AxisSample[] axes, int defaultAxis, double hertz)
        {
            Connected = connected;
            DeviceName = deviceName;
            Status = status;
            Sequence = sequence;
            this.axes = axes == null ? new AxisSample[0] : (AxisSample[])axes.Clone();
            DefaultAxis = defaultAxis;
            Hertz = hertz;
        }
    }

    public sealed class PedalInput : IDisposable
    {
        private const string Product = "VKBsim T-Rudder";
        private readonly object gate = new object();
        private readonly ManualResetEvent stopping = new ManualResetEvent(false);
        private Thread worker;
        private bool disposed;
        private long sequence;
        private volatile PedalFrame latest = new PedalFrame(false, Product, "Поиск педалей…", 0, null, -1, 0);

        public PedalFrame Latest { get { return latest; } }
        internal Action FrameReady;
        private void Notify() { var call=FrameReady; if(call!=null) call(); }

        public void Start()
        {
            lock (gate)
            {
                if (disposed) throw new ObjectDisposedException("PedalInput");
                if (worker != null) return;
                worker = new Thread(Run) { Name = "VKB HID", IsBackground = true };
                worker.Start();
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                disposed = true;
                stopping.Set();
                if (worker == null) stopping.Close();
                else worker.Join(1500);
                Offline("Чтение остановлено");
            }
        }

        private void Offline(string reason)
        {
            latest = new PedalFrame(false, Product, reason, sequence, null, -1, 0);
            Notify();
        }

        private void Run()
        {
            try
            {
                while (!stopping.WaitOne(0))
                {
                    try
                    {
                        string path = FindDevice();
                        if (path == null) Offline("Подключите педали по USB");
                        else ReadDevice(path);
                    }
                    catch (UnauthorizedAccessException) { Offline("Нет доступа к педалям"); }
                    catch (TimeoutException) { Offline("Нет данных от педалей"); }
                    catch (InvalidDataException e) { Offline(e.Message); }
                    catch (IOException) { Offline("Связь с педалями потеряна"); }
                    catch (Win32Exception e)
                    {
                        Offline(e.NativeErrorCode == 5 || e.NativeErrorCode == 32
                            ? "Доступ к педалям занят"
                            : "Ошибка подключения USB (" + e.NativeErrorCode + ")");
                    }
                    catch (Exception e) { Offline("Ошибка HID (" + e.GetType().Name + ")"); }
                    if (stopping.WaitOne(950)) break;
                }
            }
            finally { stopping.Close(); }
        }

        private static string FindDevice()
        {
            // Enumerate interface names only. Never open unrelated HID devices.
            Guid guid;
            HidD_GetHidGuid(out guid);
            uint size;
            if (CM_Get_Device_Interface_List_SizeW(out size, ref guid, null, 0) != 0 ||
                size < 2 || size > 4 * 1024 * 1024) return null;
            char[] paths = new char[size];
            if (CM_Get_Device_Interface_ListW(ref guid, null, paths, size, 0) != 0) return null;
            const string wanted = @"\\?\hid#vid_231d&pid_011f";
            foreach (string path in new string(paths).Split('\0'))
            {
                if (path.StartsWith(wanted, StringComparison.OrdinalIgnoreCase) &&
                    path.Length > wanted.Length && (path[wanted.Length] == '#' || path[wanted.Length] == '&'))
                    return path;
            }
            return null;
        }

        private void ReadDevice(string path)
        {
            // GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, OPEN_EXISTING, FILE_FLAG_OVERLAPPED.
            using (SafeFileHandle file = CreateFileW(path, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
            {
                if (file.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
                Attributes info = new Attributes { Size = Marshal.SizeOf(typeof(Attributes)) };
                if (!HidD_GetAttributes(file, ref info) || info.Vendor != 0x231D || info.Product != 0x011F)
                    throw new InvalidDataException("Проверьте подключение VKB T-Rudder");
                StringBuilder name = new StringBuilder(128);
                string product = HidD_GetProductString(file, name, name.Capacity * 2) ? name.ToString().Trim() : Product;
                if (String.IsNullOrEmpty(product)) product = Product;
                IntPtr descriptor;
                if (!HidD_GetPreparsedData(file, out descriptor)) throw new Win32Exception(Marshal.GetLastWin32Error());
                try
                {
                    Caps caps;
                    if (HidP_GetCaps(descriptor, out caps) != HidSuccess || caps.Page != 1 ||
                        (caps.Usage != 4 && caps.Usage != 5) || caps.InputBytes < 2 ||
                        caps.InputValues < 1 || caps.InputValues > 1024)
                        throw new InvalidDataException("Неверное описание педалей HID");
                    List<Channel> channels = Channels(descriptor, caps.InputValues);
                    if (channels.Count == 0) throw new InvalidDataException("Не найдены оси педалей");
                    Pump(file, product, descriptor, channels, caps.InputBytes);
                }
                finally { HidD_FreePreparsedData(descriptor); }
            }
        }

        private sealed class Channel
        {
            public string Name;
            public ushort Usage;
            public ValueCaps Caps;
        }

        private static List<Channel> Channels(IntPtr descriptor, ushort count)
        {
            ValueCaps[] values = new ValueCaps[count];
            if (HidP_GetValueCaps(0, values, ref count, descriptor) != HidSuccess)
                throw new InvalidDataException("Не удалось прочитать список осей");
            List<Channel> channels = new List<Channel>();
            string[] names = { "X", "Y", "Z", "Rx", "Ry", "Rz", "Slider", "Dial", "Wheel" };
            for (int i = 0; i < count; ++i)
            {
                ValueCaps cap = values[i];
                // T-Rudder firmware pads its report with slots on undefined usage page 0.
                if (cap.Absolute == 0 || cap.Maximum <= cap.Minimum || cap.Bits < 1 || cap.Bits > 32)
                    continue;
                int last = cap.Range != 0 ? cap.UsageMax : cap.Usage;
                for (int u = cap.Usage; u <= last && u < cap.Usage + 64; ++u)
                {
                    string name = null;
                    if (cap.Page == 1 && u >= 0x30 && u <= 0x38) name = names[u - 0x30];
                    if (cap.Page == 2 && u == 0xBA) name = "Rudder";
                    if (name == null || channels.Exists(c => c.Name == name)) continue;
                    channels.Add(new Channel { Name = name, Usage = (ushort)u, Caps = cap });
                }
            }
            channels.Sort((left, right) => left.Usage.CompareTo(right.Usage));
            return channels;
        }

        private void Pump(SafeFileHandle file, string product, IntPtr descriptor, List<Channel> channels, int length)
        {
            int primary = channels.FindIndex(c => c.Name == "Rudder");
            if (primary < 0) primary = channels.FindIndex(c => c.Name == "Rx");
            if (primary < 0) primary = 0;
            byte[] packet = new byte[length];
            AxisSample[] samples = new AxisSample[channels.Count];
            Stopwatch clock = Stopwatch.StartNew();
            int intervals = 0;
            double rate = 0;
            long first = -1, lastGood = 0;
            WaitHandle[] handles = { stopping, null };

            // A buffer at least as large as one complete HID report would trigger
            // FileStream's read-ahead. Size 1 keeps each request exactly one packet.
            using (FileStream stream = new FileStream(file, FileAccess.Read, 1, true))
            {
                while (!stopping.WaitOne(0))
                {
                    IAsyncResult pending = stream.BeginRead(packet, 0, length, null, null);
                    int received;
                    using (handles[1] = pending.AsyncWaitHandle)
                    {
                        int result = WaitHandle.WaitAny(handles, 1200);
                        if (result != 1)
                        {
                            CancelIoEx(file, IntPtr.Zero);
                            try { stream.EndRead(pending); } catch (IOException) { }
                            if (result == 0) return;
                            throw new TimeoutException();
                        }
                        received = stream.EndRead(pending);
                    }
                    if (received != length) throw new IOException();
                    bool updated = false;
                    for (int i = 0; i < channels.Count; ++i)
                    {
                        Channel channel = channels[i];
                        ValueCaps cap = channel.Caps;
                        if (packet[0] != cap.Report) continue;
                        uint raw;
                        if (HidP_GetUsageValue(0, cap.Page, cap.Link, channel.Usage, out raw,
                                               descriptor, packet, length) != HidSuccess) continue;
                        int value = unchecked((int)raw);
                        if (cap.Minimum < 0 && cap.Bits < 32)
                            value = value << (32 - cap.Bits) >> (32 - cap.Bits);
                        if (value < cap.Minimum || value > cap.Maximum) continue;
                        if (samples[i] == null || samples[i].Value != value)
                            samples[i] = new AxisSample(channel.Name, channel.Name, cap.Minimum, cap.Maximum, value);
                        updated = true;
                    }
                    if (!updated || Array.IndexOf(samples, null) >= 0)
                    {
                        if (clock.ElapsedMilliseconds - lastGood > 1200) throw new TimeoutException();
                        continue;
                    }
                    lastGood = clock.ElapsedMilliseconds;
                    long now = clock.ElapsedTicks;
                    if (first < 0) first = now;
                    else
                    {
                        ++intervals;
                        if (now - first >= Stopwatch.Frequency / 2)
                        {
                            rate = intervals * (double)Stopwatch.Frequency / (now - first);
                            first = now;
                            intervals = 0;
                        }
                    }
                    latest = new PedalFrame(true, product, "Подключено", ++sequence, samples, primary, rate);
                    Notify();
                }
            }
        }

        // Offsets and lengths match hidsdi.h and hidpi.h, including their reserved fields.
        private const int HidSuccess = 0x00110000;
        [StructLayout(LayoutKind.Sequential)]
        private struct Attributes
        {
            public int Size;
            public ushort Vendor, Product, Version;
        }
        [StructLayout(LayoutKind.Explicit, Size = 64)]
        private struct Caps
        {
            [FieldOffset(0)] public ushort Usage;
            [FieldOffset(2)] public ushort Page;
            [FieldOffset(4)] public ushort InputBytes;
            [FieldOffset(48)] public ushort InputValues;
        }
        [StructLayout(LayoutKind.Explicit, Size = 72)]
        private struct ValueCaps
        {
            [FieldOffset(0)] public ushort Page;
            [FieldOffset(2)] public byte Report;
            [FieldOffset(6)] public ushort Link;
            [FieldOffset(12)] public byte Range;
            [FieldOffset(15)] public byte Absolute;
            [FieldOffset(18)] public ushort Bits;
            [FieldOffset(40)] public int Minimum;
            [FieldOffset(44)] public int Maximum;
            [FieldOffset(56)] public ushort Usage;
            [FieldOffset(58)] public ushort UsageMax;
        }
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint CM_Get_Device_Interface_List_SizeW(out uint size, ref Guid cls, string id, uint flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint CM_Get_Device_Interface_ListW(ref Guid cls, string id, [Out] char[] paths, uint size, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);
        [DllImport("kernel32.dll")]
        private static extern bool CancelIoEx(SafeFileHandle file, IntPtr operation);
        [DllImport("hid.dll")]
        private static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll")]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool HidD_GetAttributes(SafeFileHandle file, ref Attributes info);
        [DllImport("hid.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool HidD_GetProductString(SafeFileHandle file, StringBuilder name, int bytes);
        [DllImport("hid.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool HidD_GetPreparsedData(SafeFileHandle file, out IntPtr descriptor);
        [DllImport("hid.dll")]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool HidD_FreePreparsedData(IntPtr descriptor);
        [DllImport("hid.dll")]
        private static extern int HidP_GetCaps(IntPtr descriptor, out Caps caps);
        [DllImport("hid.dll")]
        private static extern int HidP_GetValueCaps(int type, [Out] ValueCaps[] caps, ref ushort count, IntPtr descriptor);
        [DllImport("hid.dll")]
        private static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage,
                                                     out uint raw, IntPtr descriptor, byte[] packet, int length);
    }
}
