using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.IO;

namespace Rudder
{
    // Each recognized series has a separate transparent product render. The
    // neutral USB illustration is only for unidentified or disconnected sources.
    internal sealed class HardwareArt : FrameworkElement
    {
        const double W=134, H=112;
        const string Edge="#B7C7DA", Line="#7C8DA4", Light="#E1E9F1", Dark="#111720";
        const string Black="#1A202A", Side="#242D39", Top="#3D4A5C", Hot="#FF9B64";
        static readonly Dictionary<string,BitmapSource> images=new Dictionary<string,BitmapSource>();
        string family="generic";
        int angle;
        public int Angle
        {
            get{return angle;}
            set{if(value==angle)return;angle=value;InvalidateVisual();}
        }

        public HardwareArt()
        {
            IsHitTestVisible=false;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        }
        public string Family
        {
            get{return family;}
            set{if(value==family)return;family=value;InvalidateVisual();}
        }
        internal static BitmapSource Shot(string key)
        {
            if(key=="pedals" || key=="pedals5")return PedalArt.Shot(16,key=="pedals5");
            if(String.IsNullOrEmpty(key)||key=="generic")return null;
            BitmapSource shot;
            if(images.TryGetValue(key,out shot))return shot;
            using(var src=typeof(HardwareArt).Assembly.GetManifestResourceStream("vkb-"+key+".png"))
            {
                if(src==null)throw new FileNotFoundException("Missing product render: "+key);
                var bmp=new BitmapImage();
                bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;
                bmp.StreamSource=src;bmp.EndInit();
                bmp.Freeze();images.Add(key,bmp);return bmp;
            }
        }
        internal static void Product(DrawingContext dc,string key,Rect rect)
        {
            var photo=Shot(key);
            if(photo==null)return;
            double scale=Math.Min(rect.Width/photo.PixelWidth,rect.Height/photo.PixelHeight);
            double w=photo.PixelWidth*scale, h=photo.PixelHeight*scale;
            double cx=rect.Left+rect.Width/2,cy=rect.Top+rect.Height/2;
            var shadow=new RadialGradientBrush(Color.FromArgb(188,3,7,10),Color.FromArgb(0,3,7,10));
            double ty=key.StartsWith("fsm") ? .245 : key.StartsWith("pedals") ? .30 : .39;
            double rx=key.StartsWith("gladiator") || key.StartsWith("gunfighter") ? .30 : .49;
            dc.DrawEllipse(shadow,null,new Point(cx,cy+h*ty),w*rx,h*.10);
            dc.DrawImage(photo,new Rect(cx-w/2,cy-h/2,w,h));
        }
        protected override void OnRender(DrawingContext dc)
        {
            if(Shot(family)!=null)
            {
                string suffix=angle==1?"_a":angle==2?"_b":"";
                Product(dc,family+suffix,new Rect(0,0,ActualWidth,ActualHeight));return;
            }
            double scale=Math.Min(1.2,Math.Min(ActualWidth/W,ActualHeight/H));
            if(scale<=0)return;
            dc.PushTransform(new MatrixTransform(scale,0,0,scale,
                (ActualWidth-W*scale)/2,(ActualHeight-H*scale)/2));
            Generic(dc);
            dc.Pop();
        }

        static Pen Stroke(string color,double width)
        {
            return color==null?null:new Pen(Ink.B(color),width){
                StartLineCap=PenLineCap.Round, EndLineCap=PenLineCap.Round, LineJoin=PenLineJoin.Round
            };
        }

        static void Shape(DrawingContext d,string path,string fill=null,string edge=Edge,double width=1.15)
        {
            d.DrawGeometry(fill==null?null:Ink.B(fill),Stroke(edge,width),Geometry.Parse(path));
        }

        static void Oval(DrawingContext d,double x,double y,double w,double h,string color,string edge=null)
        {
            d.DrawEllipse(Ink.B(color),Stroke(edge,1),new Point(x,y),w,h);
        }

        static void Key(DrawingContext d,double x,double y,double w,double h,string color,string edge=Line)
        {
            d.DrawRoundedRectangle(Ink.B(color),Stroke(edge,.9),new Rect(x,y,w,h),1.2,1.2);
        }

        static void Generic(DrawingContext d)
        {
            // Unknown HID family: depict the USB connection, not a particular grip.
            Shape(d,"M36,86 C10,67 33,32 57,36 C75,39 74,67 95,71 C116,74 120,49 102,41",null,Line,7);
            Shape(d,"M36,86 C10,67 33,32 57,36 C75,39 74,67 95,71 C116,74 120,49 102,41",null,Black,4.8);
            d.PushTransform(new RotateTransform(-32,94,34));
            Key(d,85,9,18,17,Line,Light);
            Key(d,88,14,4,5,Dark,null);
            Key(d,96,14,4,5,Dark,null);
            Key(d,81,25,26,22,Side,Edge);
            Shape(d,"M85,30 H103 M85,34 H103",null,Line,1.4);
            d.Pop();
            Key(d,32,66,54,30,Black,Edge);
            Key(d,32,63,54,27,Top,Edge);
            Key(d,38,70,19,12,Dark,Line);
            Shape(d,"M42,74 H53 M42,78 H53",null,Edge,1.2);
            Oval(d,72,76,3,3,Hot,Dark);
            Oval(d,79,76,1.5,1.5,Line);
        }
    }
}
