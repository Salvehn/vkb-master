using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Rudder
{
    // Each detent is a separate projection of the articulated 3D assembly.
    // The base and camera stay fixed. Only the levers, their bars and the links move.
    public sealed class PedalArt : FrameworkElement
    {
        static readonly BitmapSource[][] frames={new BitmapSource[33],new BitmapSource[33]};
        static readonly int[] warming=new int[2];
        int current=16;
        bool mkV;
        internal bool MkV
        {
            get{return mkV;}
            set{if(value==mkV)return;mkV=value;InvalidateVisual();}
        }
        internal static void WarmImages(bool mkV)
        {
            if(Interlocked.Exchange(ref warming[mkV?1:0],1)!=0)return;
            ThreadPool.QueueUserWorkItem(delegate{
                for(int d=1;d<=16;d++) { Shot(16-d,mkV);Shot(16+d,mkV); }
            });
        }
        double position;
        public double Position {
            get{return position;}
            set{
                position=double.IsNaN(value)?0:Math.Max(-1,Math.Min(1,value));
                int index=16+(int)Math.Round(position*16);
                if(index!=current){current=index;InvalidateVisual();}
            }
        }
        public PedalArt()
        {
            IsHitTestVisible=false;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        }
        internal static BitmapSource Shot(int i,bool mkV=false)
        {
            var shots=frames[mkV?1:0];
            if(shots[i]==null)
            {
                string key=(mkV?"pedals5-":"pedals-")+i.ToString("00")+".png";
                using(var stream=typeof(PedalArt).Assembly.GetManifestResourceStream(key))
                {
                    if(stream==null)throw new FileNotFoundException(key);
                    var bmp=new BitmapImage();
                    bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;
                    bmp.StreamSource=stream;bmp.EndInit();
                    bmp.Freeze();Interlocked.CompareExchange(ref shots[i],bmp,null);
                }
            }
            return shots[i];
        }
        protected override void OnRender(DrawingContext dc)
        {
            var image=Shot(current,mkV);
            double scale=Math.Min(ActualWidth/image.PixelWidth,ActualHeight/image.PixelHeight);
            double w=image.PixelWidth*scale, h=image.PixelHeight*scale;
            var shadow=new RadialGradientBrush(Color.FromArgb(180,3,7,10),Color.FromArgb(0,3,7,10));
            shadow.GradientStops.Add(new GradientStop(Color.FromArgb(118,3,7,10),.54));
            dc.DrawEllipse(shadow,null,new Point(ActualWidth*.5,ActualHeight*.81),w*.50,h*.165);
            dc.DrawImage(image,new Rect((ActualWidth-w)/2,(ActualHeight-h)/2,w,h));
        }
    }
}
