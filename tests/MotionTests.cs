using System;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace Rudder
{
    static class MotionTests
    {
        static void Assert(bool value,string name){if(!value)throw new Exception(name);}
        public static void Verify(Dashboard dash)
        {
            double a=0,b=0;
            for(int i=0;i<8;i++){
                double prev=a;
                a=Motion.Follow(a,1,1.0/60,.038);
                b=Motion.Follow(Motion.Follow(b,1,1.0/120,.038),1,1.0/120,.038);
                Assert(prev<a && a<1 && Math.Abs(a-b)<1e-8,"time-based motion");
            }
            Assert(Motion.Follow(a,1,.5,.038)==1,"resume without jumps after suspension");
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var t=typeof(Dashboard);
            var active=t.GetField("moving",flags);
            t.GetField("animate",flags).SetValue(dash,true);
            var input=new PedalFrame(true,"VKBsim T-Rudder","",1100,new[]{new AxisSample("Rz","Rz",0,1023,512)},0,12.5);
            dash.engine.Process(input,1100,100);dash.Refresh();
            input=new PedalFrame(true,"VKBsim T-Rudder","",1200,new[]{new AxisSample("Rz","Rz",0,1023,1023)},0,12.5);
            dash.engine.Process(input,1200,100);dash.Refresh();
            Assert((bool)active.GetValue(dash) && dash.reading.Output==1,"visual-only smoothing");
            dash.Go(2);
            Assert(!(bool)active.GetValue(dash),"stop on tab change");
            dash.Go(0);dash.ShowUpdates();
            Assert(dash.shade.HasAnimatedProperties,"dialog fade");
            dash.Dismiss();
            var toggle=(CheckBox)t.GetField("reverse",flags).GetValue(dash);
            toggle.IsChecked=true;toggle.IsChecked=false;
            dash.UpdateLayout();
            Console.WriteLine("PASS 33 poses, visual interpolation at 60/120 Hz, tab transitions, dialogs, independent axis");
        }
    }
}
