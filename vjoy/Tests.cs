using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.IO;
using Rudder;

class OutputTests
{
    [DllImport("kernel32.dll", ExactSpelling=true, CharSet=CharSet.Unicode)]
    static extern IntPtr LoadLibraryExW(string file, IntPtr reserved, uint flags);
    [DllImport("vJoyInterface.dll")] static extern int Inspect(int item);
    [DllImport("vJoyInterface.dll")] static extern void Mode(int item);
    static int checks;
    static void Check(bool success, string name)
    {
        if (!success) throw new Exception(name);
        checks++;
    }
    static int Main()
    {
        L.Apply("ru");
        try {
            using (var missing = new VirtualOutput()) {
                if (missing.Available) throw new Exception("Stop: actual vJoy may be present");
                Check(!missing.Start(1, "Rz"), "uninstalled and local DLL ignored");
                Check(!missing.Active && !missing.Send(0), "unavailable");
                Check(missing.Status == "vJoy не установлен", "absent status");
                Console.WriteLine("Installed driver absent, local DLL ignored.");
            }
            // Inject an isolated native test double. No production path override.
            IntPtr library = LoadLibraryExW(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vJoyInterface.dll"), IntPtr.Zero, 0x900);
            Check(library != IntPtr.Zero, "fixture");
            Type klass = typeof(VirtualOutput);
            Type native = klass.GetNestedType("Native", BindingFlags.NonPublic);
            object stub = Activator.CreateInstance(native, BindingFlags.NonPublic | BindingFlags.Instance, null, new object[]{ library }, null);
            klass.GetField("api", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, stub);
            var output = new VirtualOutput();
            Check(!output.Start(0, "Rz") && !output.Start(17,"Rz") && !output.Start(1,"xx") && !output.Start(1, null), "invalid parameters");
            foreach (int mode in new[]{1,2,3,4,5,7,9}) {
                Mode(mode);
                Check(!output.Start(1,"Rz") && !output.Active && Inspect(5)==0 && Inspect(2)==0, "unavailable mode "+mode);
            }
            Mode(6);
            Check(!output.Start(1,"Rz") && !output.Active && Inspect(5)==1 && Inspect(2)==0, "lost acquisition race");
            Mode(0);
            int i = 0;
            foreach(string axis in new[]{"X","Y","Z","Rx","rY","Rz"}) {
                Check(output.Start(16,axis) && output.Active && Inspect(0)==16 && Inspect(4)==48+i++, "axis "+axis);
                Check(Inspect(1)==16384, "center on open");
                Check(output.Send(-2) && Inspect(1)==0, "negative clipping");
                Check(output.Send(1.1) && Inspect(1)==32767, "positive clipping");
                Check(output.Send(double.NaN) && Inspect(1)==16384, "nan");
                Check(output.Send(double.PositiveInfinity) && Inspect(1)==16384, "infinity");
                Check(output.Send(0.5) && Inspect(1)==24575, "half scale");
                output.Stop(); output.Stop();
                Check(Inspect(1)==16384 && Inspect(3)==i && !output.Active && Inspect(0)==0, "center on stop");
            }
            Mode(8);
            Check(output.Start(1,"Rz") && Inspect(1)==-25, "asymmetric center");
            Check(output.Send(-1) && Inspect(1)==-100 && output.Send(1) && Inspect(1)==50, "asymmetric limits");
            Mode(10);
            Check(!output.Send(-1) && !output.Active && Inspect(0)==0, "loss of output");
            Check(!output.Start(2,"X") && !output.Active && Inspect(0)==0, "loss on start");
            Mode(0);
            Check(output.Start(2,"X") && output.Send(-1), "reconnected");
            Check(output.Start(3,"Ry") && Inspect(0)==3 && Inspect(1)==16384, "change device");
            using(var other = new VirtualOutput())
                Check(!other.Start(3,"Ry") && Inspect(0)==3, "avoid own occupied");
            output.Send(1);
            output.Dispose(); output.Dispose();
            Check(Inspect(0)==0 && !output.Active && Inspect(1)==16384, "dispose");
            Check(!output.Start(3,"Ry") && !output.Send(0), "already disposed");
            Console.WriteLine("Passed {0} checks including injected x64 DLL.",checks);
            return 0;
        } catch(Exception e) { Console.WriteLine(e); return 1; }
    }
}
