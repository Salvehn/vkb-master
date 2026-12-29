using System;

namespace Rudder
{
    // Synthetic HID samples only. No UI, sleeping, HID reads or vJoy output.
    internal static class LeverTests
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Lever calibration: "+message);
        }

        static AxisSample Sample(int value)
        {
            return new AxisSample("Z","Z",0,1000,value);
        }

        static void Endpoints(int first,int second)
        {
            var wizard=new Wizard(Sample(first),true);
            int seq=0;
            Action<int> feed=value=>wizard.Feed(Sample(value),++seq,seq*100L);
            Check(wizard.Lever && wizard.Step==0,"start at minimum");
            for(int i=0;i<7;i++)feed(first);
            Check(wizard.Step==0 && wizard.Progress>0 && wizard.Progress<1,"600 ms is insufficient");
            feed(first);
            Check(wizard.Step==1 && wizard.Result.Left==first && wizard.Progress==0,"first stop after 700 ms");
            for(int i=0;i<10;i++)feed(first);
            Check(wizard.Step==1 && wizard.Progress==0 && wizard.Hint.Length>0,"same end cannot fill both steps");
            for(int i=0;i<7;i++)feed(second);
            Check(wizard.Step==1,"second stop also requires 700 ms");
            feed(second);
            var limits=wizard.Result;
            Check(wizard.Step==4 && limits.Valid(Sample(0)) && !String.IsNullOrEmpty(limits.Date),
                  "go straight to review without measuring neutral");
            Check(limits.Left==first && limits.Right==second && limits.Mid==Math.Ceiling((first+second)/2.0),
                  "ordered endpoints and calculated midpoint");
            Check(limits.Normalize(first)==-1 && limits.Normalize(second)==1 && limits.Normalize(limits.Mid)==0,
                  "orientation and midpoint");
            for(int i=0;i<12;i++)feed(500);
            Check(wizard.Step==4 && limits.Left==first && limits.Right==second,"review remains stable");
        }

        static void Interrupted()
        {
            var wizard=new Wizard(Sample(0),true);
            for(int i=0;i<12;i++)wizard.Feed(Sample(351),i,i*100L);
            Check(wizard.Step==0 && wizard.Progress==0,"reject interior first stop");
            wizard.Feed(Sample(100),12,1200);
            wizard.Feed(Sample(100),13,1450);
            wizard.Feed(Sample(100),14,1700);
            wizard.Feed(Sample(100),14,1900);
            wizard.Feed(new AxisSample("X","X",0,1000,100),15,1950);
            Check(wizard.Step==0,"duplicate sequence and unrelated channel do not advance hold");
            wizard.Feed(Sample(100),16,2100);
            Check(wizard.Step==0 && wizard.Progress==0,"stale hold discarded");
            int seq=16;
            Action<int> feed=value=>wizard.Feed(Sample(value),++seq,2100L+(seq-16)*100L);
            for(int i=0;i<12;i++)feed(i%2==0?100:130);
            Check(wizard.Step==0,"unstable stop rejected");
            for(int i=0;i<8;i++)feed(i==2?348:350);
            Check(wizard.Step==1 && wizard.Result.Left==350,"35 percent boundary and median filtering");
            for(int i=0;i<10;i++)feed(749);
            Check(wizard.Step==1 && wizard.Progress==0,"opposite side with less than 40 percent travel");
            for(int i=0;i<8;i++)feed(750);
            Check(wizard.Step==4 && wizard.Result.Mid==550,"40 percent travel accepted");
        }

        internal static void Verify()
        {
            Endpoints(0,1000);
            Endpoints(960,39);
            Endpoints(650,250);
            Interrupted();
            var centered=new Wizard(Sample(0));
            for(int i=0;i<15;i++)centered.Feed(Sample(0),i,i*100L);
            Check(!centered.Lever && centered.Step==0 && centered.Progress==0,"centered mode still needs neutral first");
            var signed=new Wizard(new AxisSample("Z","Z",-32768,32767,0),true);
            for(int i=0;i<16;i++)
                signed.Feed(new AxisSample("Z","Z",-32768,32767,i<8?32767:-32768),i,i*100L);
            Check(signed.Step==4 && signed.Result.Mid==0 && signed.Result.Normalize(32767)==-1,
                  "reversed signed HID range");
            Console.WriteLine("PASS two-stop lever calibration, travel thresholds, hold times and reversal");
        }
    }
}
