using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Rudder
{
    // Presentation only. The input thread, calibration and vJoy use the original readings.
    internal static class Motion
    {
        public static double Follow(double value,double target,double seconds,double tau)
        {
            if(seconds>.18)return target;
            double rest=(target-value)*Math.Exp(-Math.Max(0,seconds)/tau);
            return Math.Abs(rest)<.0006?target:target-rest;
        }
        public static DoubleAnimation Tween(double from,double to,int duration)
        {
            return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(duration)){
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},
                FillBehavior=FillBehavior.Stop
            };
        }
        public static void Reveal(FrameworkElement element,double shiftX,double shiftY,int duration)
        {
            var move=new TranslateTransform();
            element.RenderTransform=move;
            move.BeginAnimation(TranslateTransform.XProperty,Tween(shiftX,0,duration));
            move.BeginAnimation(TranslateTransform.YProperty,Tween(shiftY,0,duration));
            element.BeginAnimation(UIElement.OpacityProperty,Tween(.25,1,duration));
        }
        public static void To(FrameworkElement element,DependencyProperty key,double next,bool animate,int ms)
        {
            double prior=(double)element.GetValue(key);
            element.SetValue(key,next);
            if(animate && !Double.IsNaN(prior) && Math.Abs(next-prior)>.1)
                element.BeginAnimation(key,Tween(prior,next,ms));
        }
    }

    public sealed partial class Dashboard
    {
        bool moving,animate;
        double lastPaint,visualInput,visualOutput,visualArt,wantX,wantY,wantArt;
        int animatedTab=-1;
        bool visualLive;

        void BeginDrawing(int page,bool live,double x,double y,double pedal)
        {
            bool jump=animatedTab!=page || live!=visualLive || !animate || !live;
            wantX=x;wantY=y;wantArt=pedal;visualLive=live;animatedTab=page;
            if(jump)
            {
                visualInput=x;visualOutput=y;visualArt=pedal;
                PaintInstruments();StopDrawing();return;
            }
            if(!moving && (x!=visualInput || y!=visualOutput || pedal!=visualArt))
            {
                moving=true;
                lastPaint=time.Elapsed.TotalSeconds;
                CompositionTarget.Rendering+=DrawFrame;
            }
        }
        void DrawFrame(object sender,EventArgs e)
        {
            if(disposed || animatedTab!=selected){ StopDrawing();return; }
            double now=time.Elapsed.TotalSeconds,dt=now-lastPaint;
            if(dt<.001)return;
            lastPaint=now;
            visualInput=Motion.Follow(visualInput,wantX,dt,.022);
            visualOutput=Motion.Follow(visualOutput,wantY,dt,.022);
            visualArt=Motion.Follow(visualArt,wantArt,dt,selected==1 && wizard!=null ? .080 : .038);
            PaintInstruments();
            if(visualInput==wantX && visualOutput==wantY && visualArt==wantArt)StopDrawing();
        }
        void PaintInstruments()
        {
            if(animatedTab==0)
            {
                art.Position=visualArt;
                meter.Update(visualLive,visualInput,visualOutput);
                curve.Update(visualLive,visualInput,visualOutput);
            }
            if(animatedTab==1)
            {
                calArt.Position=visualArt;
                calMeter.Update(visualLive,visualInput,visualOutput);
            }
        }
        void StopDrawing()
        {
            if(!moving)return;
            CompositionTarget.Rendering-=DrawFrame;
            moving=false;
        }
        void PageMotion(int previous,int index)
        {
            bool transition=animate && index!=previous && previous>=0;
            Motion.To(highlight,Canvas.LeftProperty,GetLeft(tabs[index])+5,transition,190);
            Motion.To(highlight,WidthProperty,tabs[index].Width-10,transition,190);
            if(index!=previous)
            {
                StopDrawing();
                if(transition)Motion.Reveal(pages[index],(index>previous?1:-1)*10,3,200);
            }
        }
        void AnimateDialog(Canvas panel)
        {
            if(!animate)return;
            Motion.Reveal((Border)panel.Parent,0,10,170);
            shade.BeginAnimation(OpacityProperty,Motion.Tween(0,1,145));
        }
    }
}
