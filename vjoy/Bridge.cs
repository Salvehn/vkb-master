using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Rudder;

// Headless integration test of the actual shipping assembly with real read-only
// input and a local native vJoy test double. Never invoke the program entry point.
internal class Bridge
{
    [DllImport("kernel32.dll", ExactSpelling=true, CharSet=CharSet.Unicode)]
    static extern IntPtr LoadLibraryExW(string file, IntPtr reserved, uint flags);
    [DllImport("vJoyInterface.dll")] static extern int Inspect(int item);
    static void Check(bool state,string message){if(!state) throw new Exception(message);}
    static void Main()
    {
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"vjoy","vJoyInterface.dll");
        IntPtr lib=LoadLibraryExW(path,IntPtr.Zero,0x900);
        Check(lib!=IntPtr.Zero,"Fixture load");
        Type klass=typeof(VirtualOutput);
        object stub=Activator.CreateInstance(klass.GetNestedType("Native",BindingFlags.NonPublic),BindingFlags.NonPublic | BindingFlags.Instance,null,new object[]{lib},null);
        klass.GetField("api",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,stub);
        var cfg=new Config();
        var clock=Stopwatch.StartNew();
        using(var pipeline=new Engine(cfg,true))
        {
            while(pipeline.Last.Axis==null && clock.ElapsedMilliseconds<2500) Thread.Sleep(10);
            Check(pipeline.Last.Axis!=null,"T-Rudder not detected");
            Check(pipeline.Connect(cfg.OutId,cfg.OutAxis),"mock output");
            int low=int.MaxValue,high=int.MinValue;
            while(clock.ElapsedMilliseconds<3200)
            {
                var a=pipeline.Last.Axis;
                Check(a!=null && a.Name=="Rx","physical Rx");
                low=Math.Min(low,a.Value);high=Math.Max(high,a.Value);
                Thread.Sleep(15);
            }
            Console.WriteLine("PASS live "+pipeline.Last.Frame.DeviceName+" -> "+pipeline.Last.Frame.Sequence+
                " packets in "+clock.ElapsedMilliseconds+" ms, Rx min "+low+" max "+high+", "+pipeline.Last.Frame.Hertz.ToString("F2")+" Hz");
            Check(Inspect(0)==1 && Inspect(4)==53 && Inspect(2)>=3,"vJoy fake heartbeat");
            Console.WriteLine("PASS mock vJoy Rz, last value "+Inspect(1)+", writes "+Inspect(2));
            if(low==1024 && high==1024) Check(Inspect(1)==16384,"center");
            cfg.Axis="Ry"; pipeline.Configure(cfg);
            Check(!pipeline.Active && Inspect(0)==0 && Inspect(1)==16384,"release");
        }
        Check(Inspect(3)==1,"one release");
        Console.WriteLine("PASS stopped and centered fake output");
    }
}
