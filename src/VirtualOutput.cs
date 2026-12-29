using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Rudder
{
    // vJoy's native API owns process-wide state. Serialize acquisition, output and release.
    public sealed class VirtualOutput : IDisposable
    {
        private static readonly object Gate = new object();
        private static readonly string[] Names = { "X", "Y", "Z", "Rx", "Ry", "Rz" };
        private static Native api;
        private static IntPtr module;
        private uint device, usage;
        private int low, high;
        private bool disposed;
        private volatile bool available;
        private volatile bool active;
        private volatile string status;

        // Presence of the installed interface. Only Start runs native vJoy code.
        public bool Available { get { return available; } }
        public bool Active { get { return active; } }
        public string Status { get { return status; } }

        public VirtualOutput()
        {
            available = InstalledLibrary() != null;
            status = available ? "vJoy готов к подключению" : "vJoy не установлен";
        }

        private static string InstalledLibrary()
        {
            // The x64 installer uses {commonpf}\vJoy\x64. Never consult PATH or the
            // current/application directory, and reject links to other locations.
            if (IntPtr.Size != 8) return null;
            try
            {
                string root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                if (String.IsNullOrEmpty(root) || !Path.IsPathRooted(root)) return null;
                string folder = Path.Combine(root, "vJoy");
                string bin = Path.Combine(folder, "x64");
                string path = Path.Combine(bin, "vJoyInterface.dll");
                if (!File.Exists(path)) return null;
                var attributes = File.GetAttributes(folder) | File.GetAttributes(bin) | File.GetAttributes(path);
                return (attributes & FileAttributes.ReparsePoint) == 0 ? path : null;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (System.Security.SecurityException) { return null; }
        }

        private bool Fail(string message)
        {
            status = message;
            return false;
        }

        public bool Start(int id, string axis)
        {
            lock (Gate)
            {
                if (disposed) return false;
                Stop();
                if (id < 1 || id > 16) return Fail("Выберите vJoy от 1 до 16");
                int index = Array.FindIndex(Names, n => String.Equals(n, axis, StringComparison.OrdinalIgnoreCase));
                if (index < 0) return Fail("Выберите ось vJoy");

                try
                {
                    if (api == null)
                    {
                        string path = InstalledLibrary();
                        available = path != null;
                        if (!available) return Fail("vJoy не установлен");
                        // Keep one module reference for the process lifetime. vJoy runs
                        // its own notification thread after the first acquisition.
                        if (module == IntPtr.Zero)
                            module = LoadLibraryExW(path, IntPtr.Zero, 0x100 | 0x800); // DLL_LOAD_DIR | SYSTEM32
                        if (module == IntPtr.Zero) return Fail("Ошибка загрузки vJoy x64");
                        api = new Native(module);
                    }

                    if (api.Enabled() == 0) return Fail("Драйвер vJoy отключён");
                    ushort library, driver;
                    if (api.Match(out library, out driver) == 0)
                        return Fail("Версии vJoy и драйвера различаются");

                    device = (uint)id;
                    usage = (uint)(0x30 + index);
                    string label = "vJoy №" + id;
                    switch (api.State(device))
                    {
                        case 1: break; // VJD_STAT_FREE
                        case 0: case 2: return Fail(label + " занят");
                        case 3: return Fail(label + " не настроен");
                        default: return Fail(label + " недоступен");
                    }
                    // Some vJoy builds return negative error codes from GetVJDAxisExist.
                    if (api.Exists(device, usage) <= 0 ||
                        api.Min(device, usage, out low) <= 0 ||
                        api.Max(device, usage, out high) <= 0 || high <= low)
                        return Fail(label + " без оси " + Names[index]);

                    if (api.Acquire(device) == 0) return Fail("Не удалось занять " + label);
                    active = true;
                    if (!Send(0)) return false;
                    status = label + " · " + Names[index] + " · Включено";
                    return true;
                }
                catch (Exception)
                {
                    Stop();
                    return Fail("Ошибка интерфейса vJoy");
                }
            }
        }

        private int Position(double value)
        {
            double fraction = (1 + Math.Max(-1, Math.Min(1, value))) * 0.5;
            return (int)Math.Round(low + fraction * ((double)high - low), MidpointRounding.AwayFromZero);
        }

        public bool Send(double normalized)
        {
            lock (Gate)
            {
                if (!active) return false;
                if (Double.IsNaN(normalized) || Double.IsInfinity(normalized)) normalized = 0;
                try
                {
                    if (api.Set(Position(normalized), device, usage) != 0) return true;
                }
                catch (Exception) { }
                Stop();
                return Fail("Связь с vJoy потеряна");
            }
        }

        public void Stop()
        {
            lock (Gate)
            {
                if (!active) return;
                active = false;
                bool centered = false;
                try { centered = api.Set(Position(0), device, usage) != 0; }
                catch (Exception) { }
                try { api.Release(device); }
                catch (Exception) { status = "Ошибка отключения vJoy"; return; }
                status = centered ? "Вывод vJoy выключен" : "Не удалось вернуть ось в центр";
            }
        }

        public void Dispose()
        {
            lock (Gate)
            {
                disposed = true;
                Stop();
            }
        }

        [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibraryExW(string path, IntPtr file, uint flags);
        [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr library, string symbol);

        // ABI from vJoy SDK/inc/vjoyinterface.h. Win32 BOOL and LONG are 32-bit on x64.
        private sealed class Native
        {
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate int Probe();
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate int Version(out ushort dll, out ushort driver);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate int Query(uint id);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate int Axis(uint id, uint usage);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate int Bound(uint id, uint usage, out int value);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate void Close(uint id);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate int Write(int value, uint id, uint usage);

            internal readonly Probe Enabled;
            internal readonly Version Match;
            internal readonly Query State, Acquire;
            internal readonly Axis Exists;
            internal readonly Bound Min, Max;
            internal readonly Close Release;
            internal readonly Write Set;

            private static T Bind<T>(IntPtr library, string symbol) where T : class
            {
                IntPtr pointer = GetProcAddress(library, symbol);
                if (pointer == IntPtr.Zero) throw new EntryPointNotFoundException(symbol);
                return (T)(object)Marshal.GetDelegateForFunctionPointer(pointer, typeof(T));
            }

            internal Native(IntPtr library)
            {
                Enabled = Bind<Probe>(library, "vJoyEnabled");
                Match = Bind<Version>(library, "DriverMatch");
                State = Bind<Query>(library, "GetVJDStatus");
                Acquire = Bind<Query>(library, "AcquireVJD");
                Release = Bind<Close>(library, "RelinquishVJD");
                Exists = Bind<Axis>(library, "GetVJDAxisExist");
                Min = Bind<Bound>(library, "GetVJDAxisMin");
                Max = Bind<Bound>(library, "GetVJDAxisMax");
                Set = Bind<Write>(library, "SetAxis");
            }
        }
    }
}
