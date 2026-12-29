using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Rudder
{
    static class Ink
    {
        static readonly Dictionary<string,SolidColorBrush> brushes = new Dictionary<string,SolidColorBrush>();
        public const string Paper="#F0F3F8", Soft="#B2BDCB", Muted="#9BA9BA", Grey="#343D49", Hot="#FF884E", Mint="#6EDBB4",
            Back="#101319", Card="#1B2028", Border="#303945", Black="#13181F", Clear="#00000000";
        public static Brush B(string hex) {
            SolidColorBrush value;
            if(!brushes.TryGetValue(hex,out value)) {
                value=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
                value.Freeze(); brushes.Add(hex,value);
            }
            return value;
        }
        public static Pen Line(string hex,double width=1,bool dash=false)
        {
            var p=new Pen(B(hex),width);
            if(dash) p.DashStyle=new DashStyle(new double[]{4,4},0);
            p.Freeze(); return p;
        }
        public static void Text(DrawingContext dc,string text,double x,double y,string color,double size=12, double align=.5)
        {
            var f=new FormattedText(text,L.Culture,FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),size,B(color),1);
            dc.DrawText(f,new Point(x-align*f.Width,y-f.Height/2));
        }
        public static void Dot(DrawingContext dc,Point pt)
        {
            dc.DrawEllipse(B("#30FF803E"),null,pt,12,12);
            dc.DrawEllipse(B(Hot),Line("#FFE6D4",1.8),pt,5.5,5.5);
        }
        public static Geometry Path(IList<Point> pts)
        {
            var g=new StreamGeometry();
            using(var ctx=g.Open())
            {
                ctx.BeginFigure(pts[0],false,false);
                for(int i=1;i<pts.Count;i++) ctx.LineTo(pts[i],true,false);
            }
            g.Freeze(); return g;
        }
    }

    sealed class Meter : FrameworkElement
    {
        bool online;
        bool lever;
        public bool Lever { get{return lever;} set{if(value!=lever){lever=value;InvalidateVisual();}} }
        double input,output;
        public void Update(bool on,double x,double y)
        {
            if(online==on && x==input && y==output) return;
            online=on; input=x; output=y; InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc)
        {
            double l=14,w=ActualWidth-2*l,c=l+w/2;
            if(w<=0) return;
            double pos=c+output*w/2;
            var tick=Ink.Line("#515A68",1.3);
            var heavy=Ink.Line("#838C97",1.4);
            for(int i=0;i<=80;i++)
            {
                double x=l+w*i/80;
                dc.DrawLine(i%10==0?heavy:tick,new Point(x,i%10==0?2:i%5==0?8:13),new Point(x,21));
            }
            dc.DrawRoundedRectangle(Ink.B("#3B424B"),null,new Rect(l-2,28,w+4,7),3,3);
            if(online)
            {
                double origin=lever?l:c;
                if(Math.Abs(pos-origin)>.05)
                    dc.DrawRoundedRectangle(Ink.B(Ink.Hot),null,new Rect(Math.Min(origin,pos),28,Math.Abs(origin-pos),7),2,2);
                dc.DrawLine(Ink.Line(Ink.Hot,4),new Point(pos,11),new Point(pos,38));
                var triangle=Geometry.Parse("M-6,0 L6,0 0,7 Z");
                dc.PushTransform(new TranslateTransform(pos,4));
                dc.DrawGeometry(Ink.B(Ink.Hot),null,triangle);
                dc.Pop();
                dc.DrawEllipse(Ink.B("#E5EBF2"),Ink.Line(Ink.Black,1.3),new Point(c+input*w/2,31.5),4,4);
            }
            string[] labels=lever?new[]{"0","25","50","75","100"}:new[]{"−100","−50","0","+50","+100"};
            for(int i=0;i<5;i++) Ink.Text(dc,labels[i],l+w*i/4,54,Ink.Soft,13);
        }
    }

    sealed class Plot : FrameworkElement
    {
        public Profile Shape;
        public bool Timeline;
        bool lever;
        public bool Lever { get{return lever;} set{if(value!=lever){lever=value;InvalidateVisual();}} }
        bool online;
        double x,y;
        struct Sample { public double Ms, X, Y; }
        readonly Queue<Sample> samples=new Queue<Sample>(260);
        readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
        double now;
        public void Update(bool live,double input,double output)
        {
            if(Timeline) Record(live,input,output,clock.Elapsed.TotalMilliseconds);
            if (!Timeline && x==input && y==output && online==live) return;
            online=live; x=input; y=output; InvalidateVisual();
        }
        internal void Record(bool live,double input,double output,double ms)
        {
            if(!live || ms<now) samples.Clear();
            now=ms;
            if(live) samples.Enqueue(new Sample {Ms=ms,X=input,Y=output});
            while(samples.Count>0 && samples.Peek().Ms<now-8000) samples.Dequeue();
        }
        public void Clear() { samples.Clear(); InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc)
        {
            double l=43,t=13,w=ActualWidth-l-20,h=ActualHeight-t-30;
            if(w<=0 || h<=0) return;
            dc.DrawRoundedRectangle(Ink.B("#181C22"),null,new Rect(l,t,w,h),3,3);
            Pen strong=Ink.Line("#48515E"),grid=Ink.Line("#2C333C");
            for(int i=0;i<=8;i++)
            {
                double xx=l+w*i/8, yy=t+h*i/8;
                dc.DrawLine(i==4&&!Timeline?strong:grid,new Point(xx,t),new Point(xx,t+h));
                dc.DrawLine(i==4?strong:grid,new Point(l,yy),new Point(l+w,yy));
                if(i%2==0)
                {
                    Ink.Text(dc,(100-(lever?25*i/2:25*i)).ToString(L.Culture).Replace("-","−"),l-10,yy,Ink.Soft,12,1);
                    string s=Timeline ? (i==8?L.T("сейчас","now"):("−"+(8-i)+L.T(" с"," s"))) : (lever?25*i/2:25*i-100).ToString(L.Culture).Replace("-","−");
                    Ink.Text(dc,s,xx,t+h+17,Ink.Soft,12);
                }
            }
            Point marker;
            if(Timeline)
            {
                if(samples.Count<1)
                {
                    if(!online)
                    {
                        double cx=l+w/2,cy=t+h/2;
                        dc.DrawRoundedRectangle(Ink.B(Ink.Card),Ink.Line(Ink.Grey),new Rect(cx-109,cy-19,218,38),7,7);
                        Ink.Text(dc,L.T("Нет сигнала с оси","No axis signal"),cx,cy,Ink.Soft,14);
                    }
                    return;
                }
                var raw=new List<Point>(); var result=new List<Point>();
                foreach(Sample s in samples)
                {
                    double xx=l+w*(1-(now-s.Ms)/8000);
                    raw.Add(new Point(xx,t+h*(1-s.X)/2));
                    result.Add(new Point(xx,t+h*(1-s.Y)/2));
                }
                dc.DrawGeometry(null,Ink.Line("#CAD4E0",1.8,true),Ink.Path(raw));
                dc.DrawGeometry(null,Ink.Line(Ink.Hot,2.4),Ink.Path(result));
                marker=result[result.Count-1];
            }
            else
            {
                if(Shape==null) return;
                double deadWidth=w*Shape.Dead/100;
                if(deadWidth>0)dc.DrawRectangle(Ink.B("#13FF803E"),null,new Rect(l+(w-deadWidth)/2,t,deadWidth,h));
                dc.DrawLine(Ink.Line("#8993A2",1.3,true),new Point(l,t+h),new Point(l+w,t));
                var points=new List<Point>(301);
                for(int i=0;i<=300;i++)
                    points.Add(new Point(l+w*i/300,t+h*(1-Shape.Response(i/150.0-1))/2));
                var path=Ink.Path(points);
                dc.DrawGeometry(null,Ink.Line("#17FF803E",7),path);
                dc.DrawGeometry(null,Ink.Line(Ink.Hot,2.7),path);
                marker=new Point(l+w*(1+x)/2,t+h*(1-y)/2);
            }
            if(online) Ink.Dot(dc,marker);
        }
    }
}
