using System;
using System.Diagnostics;
using System.Threading;

namespace Rudder
{
    public sealed class SignalFilter
    {
        public double State;
        public double Advance(double target, double deltaMs, double smoothingMs)
        {
            if (smoothingMs<=0 || deltaMs>500) return State=target;
            double alpha=1-Math.Exp(-Math.Max(0,deltaMs)/smoothingMs);
            State+=(target-State)*alpha;
            if (Math.Abs(State-target)<.00002) State=target;
            return State;
        }
    }

    // One snapshot per HID update; UI work never blocks pedal input or output.
    public sealed class Reading
    {
        public readonly PedalFrame Frame;
        public readonly AxisSample Axis;
        public readonly Limits Range;
        public readonly double Input, Output;
        public Reading(PedalFrame f,AxisSample a,Limits range,double x,double y)
        {
            Frame=f; Axis=a; Range=range; Input=x; Output=y;
        }
    }

    public sealed class Engine : IDisposable
    {
        readonly PedalInput hid=new PedalInput();
        readonly VirtualOutput output=new VirtualOutput();
        readonly AutoResetEvent ready=new AutoResetEvent(false);
        readonly SignalFilter filter=new SignalFilter();
        readonly object gate=new object();
        readonly Thread worker;
        volatile bool exiting;
        volatile Reading last;
        string axisName;
        Limits custom;
        Profile profile;
        double sent=Double.NaN;
        long lastSent;
        public Reading Last {get{return last;}}
        public bool Active {get{return output.Active;}}
        public bool Available {get{return output.Available;}}
        public string Status {get{return output.Status;}}
        public Engine(Config settings,bool start)
        {
            Configure(settings);
            last=new Reading(hid.Latest,null,null,0,0);
            if(!start) return;
            worker=new Thread(Run){Name="T-Rudder signal",IsBackground=true};
            hid.FrameReady=Wake;
            worker.Start(); hid.Start();
        }
        void Wake() { if (!exiting) ready.Set(); }
        public void Configure(Config settings)
        {
            lock(gate)
            {
                if(axisName!=settings.Axis) { output.Stop(); filter.State=0; }
                axisName=settings.Axis;
                profile=settings.Selected.Copy();
                settings.Cal.TryGetValue(axisName,out custom);
            }
            Wake();
        }
        public bool Connect(int id,string axis)
        {
            lock(gate)
            {
                if(last.Axis==null || !hid.Latest.Connected) return false;
                sent=Double.NaN;
                bool success=output.Start(id,axis);
                Wake(); return success;
            }
        }
        public void Stop() { lock(gate) output.Stop(); }
        void Run()
        {
            var clock=Stopwatch.StartNew();
            double previous=0;
            while(!exiting)
            {
                double now=clock.Elapsed.TotalMilliseconds;
                bool settling=Process(hid.Latest,now,now-previous);
                previous=now;
                ready.WaitOne(settling?5:150);
            }
        }
        internal bool Process(PedalFrame f, double now, double dt)
        {
            lock(gate)
            {
                AxisSample axis=null;
                if (f.Connected) foreach(AxisSample a in f.Axes) if(a.Id==axisName) {axis=a;break;}
                if(axis==null)
                {
                    if(output.Active) output.Stop();
                    last=new Reading(f,null,null,0,0);
                    filter.State=0; return false;
                }
                var range=custom!=null && custom.Valid(axis)?custom:Limits.Defaults(axis);
                double x=range.Normalize(axis.Value);
                double target=profile.Response(x);
                double y=filter.Advance(target,dt,profile.Smooth);
                last=new Reading(f,axis,range,x,y);
                if (output.Active && (Double.IsNaN(sent) || Math.Abs(y-sent)>.00002 || now-lastSent>250))
                {
                    output.Send(y); lastSent=(long)now; sent=y;
                }
                return y!=target;
            }
        }
        public void Dispose()
        {
            exiting=true; hid.FrameReady=null; ready.Set();
            hid.Dispose();
            if(worker!=null) worker.Join();
            output.Dispose(); ready.Dispose();
        }
    }
}
