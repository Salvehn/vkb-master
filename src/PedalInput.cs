// VKB read-only HID input. .NET Framework 4.8, no third-party DLLs.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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

    internal sealed class ButtonPress
    {
        internal readonly int Id;
        internal ButtonPress(int id) { Id=id; }
    }

    public sealed class PedalFrame
    {
        public readonly bool Connected;
        public readonly string DeviceName, Status;
        public readonly long Sequence;
        public readonly int DefaultAxis;
        public readonly double Hertz;
        public readonly PedalDevice Device;
        public string DeviceKey { get { return Device == null ? "" : Device.Key; } }
        public string UsbId { get { return Device == null ? "" : Device.UsbId; } }
        private readonly AxisSample[] axes;
        public AxisSample[] Axes { get { return (AxisSample[])axes.Clone(); } }
        private static readonly int[] NoButtons = new int[0];
        private readonly int[] buttons;
        public int[] Buttons { get { return buttons.Length == 0 ? NoButtons : (int[])buttons.Clone(); } }
        public readonly string Hat;
        internal ButtonPress[] Recent;

        public PedalFrame(bool connected, string deviceName, string status, long sequence,
                          AxisSample[] axes, int defaultAxis, double hertz, PedalDevice device = null,
                          int[] buttons = null, string hat = "")
        {
            Connected = connected;
            DeviceName = deviceName;
            Status = status;
            Sequence = sequence;
            this.axes = axes == null ? new AxisSample[0] : (AxisSample[])axes.Clone();
            DefaultAxis = defaultAxis;
            Hertz = hertz;
            Device = device;
            this.buttons = buttons == null || buttons.Length == 0 ? NoButtons : (int[])buttons.Clone();
            Hat = hat ?? "";
        }
    }

    public sealed class PedalInput : IDisposable
    {
        // Selection changes and stop invalidate the same generation. Only a
        // worker holding a matching token may publish snapshots.
        private readonly object gate = new object();
        private readonly ManualResetEvent interrupt = new ManualResetEvent(false);
        private Thread worker;
        private bool disposed;
        private string selected = "";
        private long sequence, generation;
        private volatile PedalFrame latest = new PedalFrame(false, "VKB", L.T("Поиск педалей…","Pedal search…"), 0, null, -1, 0);

        public PedalFrame Latest { get { return latest; } }
        internal Action FrameReady;
        private void Notify() { var call = FrameReady; if (call != null) call(); }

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

        public void SelectDevice(string key)
        {
            key = key ?? "";
            lock (gate)
            {
                if (disposed || String.Equals(selected, key, StringComparison.OrdinalIgnoreCase)) return;
                selected = key;
                ++generation;
                latest = new PedalFrame(false, "VKB", L.T("Поиск устройства…","Finding device…"), sequence, null, -1, 0);
                interrupt.Set();
            }
            Notify();
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                disposed = true;
                ++generation;
                latest = new PedalFrame(false, "VKB", L.T("Чтение остановлено","Input stopped"), sequence, null, -1, 0);
                interrupt.Set();
                if (worker == null) interrupt.Close();
            }
            if (worker != null && worker != Thread.CurrentThread) worker.Join(1500);
            Notify();
        }

        private void Offline(long token, string reason)
        {
            lock (gate)
            {
                if (token != generation || disposed) return;
                latest = new PedalFrame(false, "VKB", reason, sequence, null, -1, 0);
            }
            Notify();
        }

        internal static PedalDevice Choose(PedalDevice[] devices, string key)
        {
            if (devices == null) return null;
            bool automatic = String.IsNullOrEmpty(key);
            PedalDevice best = null;
            foreach (var d in devices)
            {
                if (d == null || d.Bootloader) continue;
                if (!automatic)
                {
                    if (String.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase)) return d;
                }
                else if (d.Dedicated && d.Axes.Length != 0 && (best == null || d.Priority < best.Priority)) best = d;
            }
            return best;
        }

        private void Run()
        {
            try
            {
                for (;;)
                {
                    string key;
                    long token;
                    lock (gate)
                    {
                        if (disposed) return;
                        interrupt.Reset();
                        key = selected;
                        token = generation;
                    }
                    try
                    {
                        var devices = new List<PedalDevice>(Discover());
                        PedalDevice d = Choose(devices.ToArray(), key);
                        if (d == null) Offline(token, key != "" ? L.T("Устройство отключено","Device disconnected") :
                            devices.Count == 0 ? L.T("Подключите VKB по USB","Connect VKB via USB") : L.T("Выберите устройство VKB","Select a VKB device"));
                        while (d != null && !interrupt.WaitOne(0))
                        {
                            try
                            {
                                // Keep this source until it disconnects, stops
                                // sending valid reports, or is explicitly changed.
                                ReadDevice(d, token, key == "");
                                break;
                            }
                            catch (UnauthorizedAccessException) { Offline(token, L.T("Нет доступа к устройству","Device access denied")); }
                            catch (TimeoutException) { Offline(token, L.T("Нет данных от устройства","No device data")); }
                            catch (InvalidDataException e) { Offline(token, e.Message); }
                            catch (IOException) { Offline(token, L.T("Связь с устройством потеряна","Device connection lost")); }
                            catch (Win32Exception e) { Offline(token, L.T("Ошибка подключения USB (","USB error (") + e.NativeErrorCode + ")"); }
                            // Skip a silent/busy interface for the rest of this pass.
                            devices.Remove(d);
                            d = Choose(devices.ToArray(), key);
                        }
                    }
                    catch (Exception e) { Offline(token, L.T("Ошибка HID (","HID error (") + e.GetType().Name + ")"); }
                    interrupt.WaitOne(900);
                }
            }
            finally { interrupt.Close(); }
        }

        public static PedalDevice[] Discover()
        {
            Guid guid;
            HidD_GetHidGuid(out guid);
            uint size;
            if (CM_Get_Device_Interface_List_SizeW(out size, ref guid, null, 0) != 0 ||
                size < 2 || size > 4 * 1024 * 1024) return new PedalDevice[0];
            char[] paths = new char[size];
            if (CM_Get_Device_Interface_ListW(ref guid, null, paths, size, 0) != 0) return new PedalDevice[0];
            var devices = new List<PedalDevice>();
            foreach (string path in new string(paths).Split('\0'))
            {
                if (!path.StartsWith(@"\\?\hid#vid_231d&pid_", StringComparison.OrdinalIgnoreCase)) continue;
                // Access mask zero: query descriptor metadata, never request an input stream.
                using (SafeFileHandle file = CreateFileW(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                {
                    if (file.IsInvalid) continue;
                    Attributes info = new Attributes { Size = Marshal.SizeOf(typeof(Attributes)) };
                    IntPtr descriptor;
                    if (!HidD_GetAttributes(file, ref info) || info.Vendor != 0x231D ||
                        !HidD_GetPreparsedData(file, out descriptor)) continue;
                    try
                    {
                        Caps caps;
                        ExtraControls extra;
                        var channels = Describe(descriptor, out caps, out extra);
                        var name = new StringBuilder(128);
                        string product = HidD_GetProductString(file, name, name.Capacity * 2) ? name.ToString() : "";
                        var device = new PedalDevice(path, product, info.Product, channels.Select(c => c.Name).ToArray());
                        if (!device.Bootloader) devices.Add(device);
                    }
                    catch (InvalidDataException) { } // Non-game collection or no usable controls.
                    finally { HidD_FreePreparsedData(descriptor); }
                }
            }
            return devices.OrderBy(d => d.Priority).ThenBy(d => d.Key, StringComparer.Ordinal).ToArray();
        }

        internal static bool GameCollection(ushort page, ushort usage)
        {
            return page == 1 && (usage == 4 || usage == 5 || usage == 8);
        }

        private static List<Channel> Describe(IntPtr descriptor, out Caps caps, out ExtraControls extra)
        {
            if (HidP_GetCaps(descriptor, out caps) != HidSuccess || !GameCollection(caps.Page, caps.Usage) ||
                caps.InputBytes < 2 || caps.InputValues > 1024)
                throw new InvalidDataException(L.T("Неверное описание контроллера HID","Invalid HID descriptor"));
            var channels = caps.InputValues == 0 ? new List<Channel>() : Channels(descriptor, caps.InputValues, caps.InputBytes);
            extra = new ExtraControls(descriptor, caps);
            if (channels.Count == 0 && !extra.HasButtons && !extra.HasHat)
                throw new InvalidDataException(L.T("Нет игровых осей, кнопок или POV","No game axes, buttons or POV"));
            return channels;
        }

        private void ReadDevice(PedalDevice device, long token, bool automatic)
        {
            // GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, OPEN_EXISTING, FILE_FLAG_OVERLAPPED.
            using (SafeFileHandle file = CreateFileW(device.Path, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
            {
                if (file.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
                Attributes info = new Attributes { Size = Marshal.SizeOf(typeof(Attributes)) };
                if (!HidD_GetAttributes(file, ref info) || info.Vendor != 0x231D || info.Product != device.Product)
                    throw new InvalidDataException(L.T("Проверьте подключение VKB","Check the VKB connection"));
                IntPtr descriptor;
                if (!HidD_GetPreparsedData(file, out descriptor)) throw new Win32Exception(Marshal.GetLastWin32Error());
                try
                {
                    Caps caps;
                    ExtraControls extra;
                    var channels = Describe(descriptor, out caps, out extra);
                    if (!channels.Select(c => c.Name).SequenceEqual(device.Axes))
                        throw new InvalidDataException(L.T("Изменилась конфигурация осей","Axis layout changed"));
                    Pump(file, device, descriptor, channels, caps.InputBytes, extra, token, automatic);
                }
                finally { HidD_FreePreparsedData(descriptor); }
            }
        }

        private sealed class Channel
        {
            public string Name;
            public ushort Usage, DataIndex;
            public ValueCaps Caps;
            public bool Indexed;
            public PackedValues Packed;
            public int Slot;

            public bool Read(IntPtr descriptor, byte[] packet, HidData[] data, uint count, out uint raw)
            {
                raw = 0;
                if (Indexed)
                {
                    for (int i = 0; i < count; ++i)
                        if (data[i].Index == DataIndex) { raw = data[i].Raw; return true; }
                    return false;
                }
                if (Packed != null)
                {
                    // The Windows parser represents repeated fields in one
                    // main item as a single usage value array. Read it once.
                    if (Slot == 0)
                        Packed.Valid = HidP_GetUsageValueArray(0, Caps.Page, Caps.Link, Usage, Packed.Bytes,
                            (ushort)Packed.Bytes.Length, descriptor, packet, packet.Length) == HidSuccess;
                    if (Packed.Valid) { raw = Unpack(Packed.Bytes, Caps.Bits, Slot); return true; }
                    if (Slot != 0) return false;
                }
                return HidP_GetUsageValue(0, Caps.Page, Caps.Link, Usage, out raw,
                                           descriptor, packet, packet.Length) == HidSuccess;
            }
        }

        private sealed class PackedValues
        {
            public byte[] Bytes;
            public bool Valid;
        }

        internal static uint Unpack(byte[] bytes, int bits, int slot)
        {
            int offset = bits * slot;
            ulong word = 0;
            for (int i = offset / 8, j = 0; i < (offset + bits + 7) / 8; ++i, j += 8)
                word |= (ulong)bytes[i] << j;
            return (uint)((word >> (offset % 8)) & ((1UL << bits) - 1));
        }

        static readonly string[] DesktopAxes = { "X", "Y", "Z", "Rx", "Ry", "Rz", "Slider", "Dial", "Wheel" };
        // HID Usage Tables, Simulation Controls page. Exclude digital switches.
        static readonly string[] SimulationAxes = {
            "Aileron", "AilTrim", "AntiTorque", null, null, "Collective", "DiveBrake", null,
            "Elevator", "ElevTrim", "Rudder", "Throttle", null, null, null, "ToeBrake",
            "Trigger", null, null, "Flaps", "Accel", "Brake", "Clutch", null, "Steering"
        };

        private static List<Channel> Channels(IntPtr descriptor, ushort count, int packetLength)
        {
            ValueCaps[] values = new ValueCaps[count];
            if (HidP_GetValueCaps(0, values, ref count, descriptor) != HidSuccess)
                throw new InvalidDataException(L.T("Не удалось прочитать список осей","Could not read the axis list"));
            List<Channel> channels = new List<Channel>();
            for (int i = 0; i < count; ++i)
            {
                ValueCaps cap = values[i];
                // T-Rudder firmware pads its report with slots on undefined usage page 0.
                if (cap.Absolute == 0 || cap.Alias != 0 || cap.Maximum <= cap.Minimum || cap.Bits < 1 || cap.Bits > 32)
                    continue;
                var names = cap.Page == 1 ? DesktopAxes : cap.Page == 2 ? SimulationAxes : null;
                if (names == null) continue;
                int first = cap.Page == 1 ? 0x30 : 0xB0;
                int last = Math.Min(cap.Range != 0 ? cap.UsageMax : cap.Usage, first + names.Length - 1);
                for (int u = Math.Max(first, cap.Usage); u <= last; ++u)
                {
                    string name = names[u - first];
                    if (name == null) continue;
                    int slots = cap.Range == 0 && cap.ReportCount > 1 ? cap.ReportCount : 1;
                    int bytes = (slots * cap.Bits + 7) / 8;
                    int index = cap.DataIndex + u - cap.Usage;
                    if (index > UInt16.MaxValue || bytes > packetLength || channels.Count + slots > UInt16.MaxValue)
                        throw new InvalidDataException(L.T("Неверная длина данных осей HID","Invalid HID axis data length"));
                    var packed = slots == 1 ? null : new PackedValues { Bytes = new byte[bytes] };
                    for (int j = 0; j < slots; ++j)
                        channels.Add(new Channel { Name = name, Usage = (ushort)u, Caps = cap,
                            DataIndex = (ushort)index, Slot = j, Packed = packed });
                }
            }
            channels = channels.OrderBy(c => c.Usage).ThenBy(c => c.Caps.Report).ThenBy(c => c.DataIndex).ToList();
            // Separate HID fields may share one usage. In the same report
            // GetUsageValue would read the first occurrence for every slider.
            foreach (var group in channels.GroupBy(c => new { c.Caps.Report, c.Name }))
                if (group.Count() > 1)
                    foreach (var c in group) c.Indexed = c.Packed == null;
            foreach (var group in channels.GroupBy(c => c.Name))
            {
                int n = 0;
                foreach (var c in group) if (++n > 1) c.Name += n.ToString();
            }
            return channels;
        }

        internal static bool Decode(uint raw, int bits, int minimum, int maximum, out int value)
        {
            value = unchecked((int)raw);
            if (bits < 1 || bits > 32 || maximum <= minimum) return false;
            if (minimum < 0 && bits < 32)
                value = value << (32 - bits) >> (32 - bits);
            return value >= minimum && value <= maximum;
        }

        // Separate report IDs need not arrive together. Do not invent values for
        // unseen axes, or keep an old deflection if just one report goes quiet.
        internal static AxisSample[] Present(AxisSample[] samples, long[] seen, long now)
        {
            int count = 0;
            for (int i = 0; i < samples.Length; ++i)
            {
                if (now - seen[i] > 1200) samples[i] = null;
                if (samples[i] != null) ++count;
            }
            return count == samples.Length ? samples : samples.Where(a => a != null).ToArray();
        }

        static readonly string[] Directions = { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" };
        internal static string HatDirection(int raw, int minimum, int maximum)
        {
            // Typical HID hats use 0..7 (neutral 8/15), or 1..8 (neutral 0).
            // Some devices declare a fourth/eighth index for the null state.
            int start = Math.Max(0, minimum);
            if (raw < start || raw > maximum) return "";
            int span = maximum - start;
            int index = raw - start;
            if (span == 3 || span == 4) return index < 4 ? Directions[index * 2] : "";
            return span >= 7 && index < 8 ? Directions[index] : "";
        }

        // Reports can arrive at different rates. A release only clears the
        // corresponding report's buttons. Usage page 9 is already one-based.
        internal sealed class ButtonReports
        {
            readonly Dictionary<byte, int[]> active = new Dictionary<byte, int[]>();
            internal int[] Pressed = new int[0];
            // Preserve short encoder pulses that begin and end between two UI ticks.
            // Reuse the same immutable log until a new button is actually pressed.
            internal ButtonPress[] Recent = new ButtonPress[0];
            internal bool Update(byte report, ushort[] usages, int count)
            {
                if (count < 0 || count > usages.Length) count = 0;
                int[] previous;
                if (!active.TryGetValue(report, out previous) && count == 0) return false;
                if (previous != null && previous.Length == count)
                {
                    int i = 0;
                    while (i < count && previous[i] == usages[i]) ++i;
                    if (i == count) return false;
                }
                var ids = usages.Take(count).Where(id => id > 0).Select(id => (int)id).Distinct().OrderBy(id => id).ToArray();
                if (previous != null && previous.SequenceEqual(ids)) return false;
                if (ids.Length == 0) active.Remove(report);
                else active[report] = ids;
                var next = active.Values.SelectMany(v => v).Distinct().OrderBy(id => id).ToArray();
                var added = next.Except(Pressed).Select(id => new ButtonPress(id)).ToArray();
                if (added.Length > 0) Recent = Recent.Concat(added).Skip(Math.Max(0, Recent.Length + added.Length - 128)).ToArray();
                Pressed = next;
                return true;
            }
        }

        sealed class ExtraControls
        {
            readonly HashSet<byte> buttonIds = new HashSet<byte>();
            readonly ushort[] usages;
            readonly ValueCaps hat;
            internal readonly ButtonReports Buttons = new ButtonReports();
            internal string Hat = "";
            internal bool HasButtons { get { return usages != null && buttonIds.Count > 0; } }
            internal bool HasHat { get { return hat.Page == 1; } }
            internal bool Matches(byte report)
            {
                return (HasButtons && buttonIds.Contains(report)) || (HasHat && hat.Report == report);
            }

            internal ExtraControls(IntPtr descriptor, Caps caps)
            {
                ushort count = caps.InputButtons;
                if (count > 0 && count <= 1024)
                {
                    var all = new ButtonCaps[count];
                    if (HidP_GetButtonCaps(0, all, ref count, descriptor) == HidSuccess)
                    {
                        for (int i = 0; i < count; ++i)
                        {
                            var b = all[i];
                            int last = b.Range == 0 ? b.Usage : b.UsageMax;
                            if (b.Page == 9 && last > 0 && last >= b.Usage) buttonIds.Add(b.Report);
                        }
                        uint size = HidP_MaxUsageListLength(0, 9, descriptor);
                        if (size > 0 && size <= 4096) usages = new ushort[size];
                    }
                }
                count = caps.InputValues;
                if (count == 0) return;
                var values = new ValueCaps[count];
                if (HidP_GetValueCaps(0, values, ref count, descriptor) != HidSuccess) return;
                for (int i = 0; i < count; ++i)
                {
                    var v = values[i];
                    if (v.Page == 1 && v.Absolute != 0 && v.Bits >= 2 && v.Bits <= 32 &&
                        v.Maximum - (double)v.Minimum >= 3 && v.Usage <= 0x39 &&
                        (v.Range != 0 ? v.UsageMax : v.Usage) >= 0x39)
                    {
                        hat = v;
                        break;
                    }
                }
            }

            internal bool Read(IntPtr descriptor, byte[] packet)
            {
                bool changed = false;
                if (usages != null && buttonIds.Contains(packet[0]))
                {
                    uint count = (uint)usages.Length;
                    int status = HidP_GetUsages(0, 9, 0, usages, ref count, descriptor, packet, packet.Length);
                    changed = Buttons.Update(packet[0], usages, status == HidSuccess ? (int)count : 0);
                }
                if (hat.Page == 1 && hat.Report == packet[0])
                {
                    uint raw;
                    int value;
                    string direction = HidP_GetUsageValue(0, 1, hat.Link, 0x39, out raw, descriptor,
                        packet, packet.Length) == HidSuccess && Decode(raw, hat.Bits, hat.Minimum, hat.Maximum, out value)
                        ? HatDirection(value, hat.Minimum, hat.Maximum) : "";
                    changed |= direction != Hat;
                    Hat = direction;
                }
                return changed;
            }
        }

        private void Pump(SafeFileHandle file, PedalDevice device, IntPtr descriptor, List<Channel> channels,
                          int length, ExtraControls extra, long token, bool automatic)
        {
            bool panel = channels.Count == 0;
            string status = !panel ? L.T("Подключено","Connected") : !extra.HasButtons ? L.T("Подключено · POV","Connected · POV") :
                            extra.HasHat ? L.T("Подключено · кнопки и POV","Connected · buttons + POV") : L.T("Подключено · кнопки","Connected · buttons");
            string primary = device.SuggestedAxis;
            byte[] packet = new byte[length];
            HidData[] indexed = null;
            if (channels.Any(c => c.Indexed))
            {
                uint size = HidP_MaxDataListLength(0, descriptor);
                if (size == 0 || size > 65536) throw new InvalidDataException(L.T("Неверные индексы осей HID","Invalid HID axis indices"));
                indexed = new HidData[size];
            }
            AxisSample[] samples = new AxisSample[channels.Count];
            long[] seen = new long[channels.Count];
            Stopwatch clock = Stopwatch.StartNew();
            int intervals = 0;
            double rate = 0;
            long first = -1, lastGood = 0;
            WaitHandle[] handles = { interrupt, null };

            // Buffer size 1 keeps each asynchronous request exactly one packet.
            using (FileStream stream = new FileStream(file, FileAccess.Read, 1, true))
            {
                // Event-only panels can be silent until the first press. Report
                // the open interface without fabricating a sample or an axis.
                if (panel)
                {
                    lock (gate)
                    {
                        if (token != generation || disposed || automatic) return;
                        latest = new PedalFrame(true, device.Name, status, sequence, samples, -1, 0, device);
                    }
                    Notify();
                }
                while (!interrupt.WaitOne(0))
                {
                    Task<int> pending = stream.ReadAsync(packet, 0, length);
                    handles[1] = ((IAsyncResult)pending).AsyncWaitHandle;
                    // Device removal completes the pending HID read with an
                    // error. The interrupt still cancels it on switch or exit.
                    int result = WaitHandle.WaitAny(handles, panel ? Timeout.Infinite : 1200);
                    if (result != 1)
                    {
                        CancelIoEx(file, IntPtr.Zero);
                        // Cancellation may finish later. Keep the operation's
                        // buffer/event alive, but never block device switching
                        // on a driver that has not acknowledged CancelIoEx.
                        pending.ContinueWith(done =>
                        {
                            if (done.IsFaulted) GC.KeepAlive(done.Exception);
                            done.Dispose();
                        }, TaskScheduler.Default);
                        if (result == 0) return;
                        throw new TimeoutException();
                    }
                    int received;
                    using (pending) received = pending.GetAwaiter().GetResult();
                    if (received != length) throw new IOException();
                    long ms = clock.ElapsedMilliseconds;
                    uint dataCount = indexed == null ? 0 : (uint)indexed.Length;
                    if (indexed != null && HidP_GetData(0, indexed, ref dataCount, descriptor, packet, length) != HidSuccess)
                        dataCount = 0;
                    bool updated = false;
                    for (int i = 0; i < channels.Count; ++i)
                    {
                        Channel channel = channels[i];
                        ValueCaps cap = channel.Caps;
                        if (packet[0] != cap.Report) continue;
                        uint raw;
                        int value;
                        if (!channel.Read(descriptor, packet, indexed, dataCount, out raw) ||
                            !Decode(raw, cap.Bits, cap.Minimum, cap.Maximum, out value)) continue;
                        if (samples[i] == null || samples[i].Value != value)
                            samples[i] = new AxisSample(channel.Name, channel.Name, cap.Minimum, cap.Maximum, value);
                        seen[i] = ms;
                        updated = true;
                    }
                    bool buttonsChanged = extra.Read(descriptor, packet);
                    if (panel)
                    {
                        if (!extra.Matches(packet[0])) continue;
                        updated = true;
                    }
                    if (!updated)
                    {
                        if (ms - lastGood > 1200) throw new TimeoutException();
                        // Button-only packets must not advance axis calibration,
                        // keep a disconnected axis alive or inflate its sample rate.
                        if (!buttonsChanged || first < 0) continue;
                    }
                    else
                    {
                        lastGood = ms;
                        long now = clock.ElapsedTicks;
                        if (first < 0) first = now;
                        else ++intervals;
                        if (now - first >= Stopwatch.Frequency / 2)
                        {
                            rate = intervals * (double)Stopwatch.Frequency / (now - first);
                            first = now;
                            intervals = 0;
                        }
                    }
                    AxisSample[] visible = Present(samples, seen, ms);
                    int index = Array.FindIndex(visible, a => a.Id == primary);
                    lock (gate)
                    {
                        if (token != generation || disposed) return;
                        if (updated) ++sequence;
                        latest = new PedalFrame(true, device.Name, status, sequence, visible, index,
                                                rate, device, extra.Buttons.Pressed, extra.Hat) { Recent = extra.Buttons.Recent };
                    }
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
            [FieldOffset(46)] public ushort InputButtons;
            [FieldOffset(48)] public ushort InputValues;
        }
        [StructLayout(LayoutKind.Explicit, Size = 72)]
        private struct ButtonCaps
        {
            [FieldOffset(0)] public ushort Page;
            [FieldOffset(2)] public byte Report;
            [FieldOffset(12)] public byte Range;
            [FieldOffset(56)] public ushort Usage;
            [FieldOffset(58)] public ushort UsageMax;
        }
        [StructLayout(LayoutKind.Explicit, Size = 72)]
        private struct ValueCaps
        {
            [FieldOffset(0)] public ushort Page;
            [FieldOffset(2)] public byte Report;
            [FieldOffset(3)] public byte Alias;
            [FieldOffset(6)] public ushort Link;
            [FieldOffset(12)] public byte Range;
            [FieldOffset(15)] public byte Absolute;
            [FieldOffset(18)] public ushort Bits;
            [FieldOffset(20)] public ushort ReportCount;
            [FieldOffset(40)] public int Minimum;
            [FieldOffset(44)] public int Maximum;
            [FieldOffset(56)] public ushort Usage;
            [FieldOffset(58)] public ushort UsageMax;
            [FieldOffset(68)] public ushort DataIndex;
        }
        [StructLayout(LayoutKind.Explicit, Size = 8)]
        private struct HidData
        {
            [FieldOffset(0)] public ushort Index;
            [FieldOffset(4)] public uint Raw;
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
        private static extern int HidP_GetButtonCaps(int type, [Out] ButtonCaps[] caps, ref ushort count, IntPtr descriptor);
        [DllImport("hid.dll")]
        private static extern uint HidP_MaxUsageListLength(int type, ushort page, IntPtr descriptor);
        [DllImport("hid.dll")]
        private static extern int HidP_GetUsages(int type, ushort page, ushort link, [Out] ushort[] usages,
                                                ref uint count, IntPtr descriptor, byte[] packet, int length);
        [DllImport("hid.dll")]
        private static extern uint HidP_MaxDataListLength(int type, IntPtr descriptor);
        [DllImport("hid.dll")]
        private static extern int HidP_GetData(int type, [Out] HidData[] data, ref uint count, IntPtr descriptor,
                                              byte[] packet, int length);
        [DllImport("hid.dll")]
        private static extern int HidP_GetUsageValueArray(int type, ushort page, ushort link, ushort usage,
            [Out] byte[] values, ushort bytes, IntPtr descriptor, byte[] packet, int length);
        [DllImport("hid.dll")]
        private static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage,
                                                     out uint raw, IntPtr descriptor, byte[] packet, int length);
    }
}
