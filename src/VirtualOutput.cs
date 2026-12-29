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
        private volatile Func<string> status;

        // Presence of the installed interface. Only Start runs native vJoy code.
        public bool Available { get { return available; } }
        public bool Active { get { return active; } }
        public string Status { get { return status(); } }

        public VirtualOutput()
        {
            available = InstalledLibrary() != null;
            status = ()=>available ? L.T("vJoy готов к подключению","vJoy ready") : L.T("vJoy не установлен","vJoy not installed");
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

        private bool Fail(Func<string> message)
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
                if (id < 1 || id > 16) return Fail(()=>L.T("Выберите vJoy от 1 до 16","Select vJoy ID 1–16"));
                int index = Array.FindIndex(Names, n => String.Equals(n, axis, StringComparison.OrdinalIgnoreCase));
                if (index < 0) return Fail(()=>L.T("Выберите ось vJoy","Pick a vJoy axis"));

                try
                {
                    if (api == null)
                    {
                        string path = InstalledLibrary();
                        available = path != null;
                        if (!available) return Fail(()=>L.T("vJoy не установлен","vJoy not installed"));
                        // Keep one module reference for the process lifetime. vJoy runs
                        // its own notification thread after the first acquisition.
                        if (module == IntPtr.Zero)
                            module = LoadLibraryExW(path, IntPtr.Zero, 0x100 | 0x800); // DLL_LOAD_DIR | SYSTEM32
                        if (module == IntPtr.Zero) return Fail(()=>L.T("Ошибка загрузки vJoy x64","Cannot load vJoy x64"));
                        api = new Native(module);
                    }

                    if (api.Enabled() == 0) return Fail(()=>L.T("Драйвер vJoy отключён","vJoy driver disabled"));
                    ushort library, driver;
                    if (api.Match(out library, out driver) == 0)
                        return Fail(()=>L.T("Версии vJoy и драйвера различаются","vJoy driver version mismatch"));

                    device = (uint)id;
                    usage = (uint)(0x30 + index);
                    Func<string> label = ()=>L.T("vJoy №","vJoy #") + id;
                    switch (api.State(device))
                    {
                        case 1: break; // VJD_STAT_FREE
                        case 0: case 2: return Fail(()=>label() + L.T(" занят"," busy"));
                        case 3: return Fail(()=>label() + L.T(" не настроен"," not set up"));
                        default: return Fail(()=>label() + L.T(" недоступен"," offline"));
                    }
                    // Some vJoy builds return negative error codes from GetVJDAxisExist.
                    if (api.Exists(device, usage) <= 0 ||
                        api.Min(device, usage, out low) <= 0 ||
                        api.Max(device, usage, out high) <= 0 || high <= low)
                        return Fail(()=>label() + L.T(" без оси "," lacks ") + Names[index]);

                    if (api.Acquire(device) == 0) return Fail(()=>L.T("Не удалось занять ","Could not open ") + label());
                    active = true;
                    if (!Send(0)) return false;
                    status = ()=>label() + " · " + Names[index] + L.T(" · Включено"," · On");
                    return true;
                }
                catch (Exception)
                {
                    Stop();
                    return Fail(()=>L.T("Ошибка интерфейса vJoy","vJoy interface error"));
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
                return Fail(()=>L.T("Связь с vJoy потеряна","vJoy connection lost"));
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
                catch (Exception) { status = ()=>L.T("Ошибка отключения vJoy","vJoy disconnect failed"); return; }
                status = ()=>centered ? L.T("Вывод vJoy выключен","vJoy output off") : L.T("Не удалось вернуть ось в центр","Could not center the axis");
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
