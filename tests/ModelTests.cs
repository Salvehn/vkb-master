using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Rudder
{
    static class ModelTests
    {
        static void Edges(BitmapSource photo)
        {
            int w=photo.PixelWidth,h=photo.PixelHeight;
            var image=new FormatConvertedBitmap(photo,PixelFormats.Bgra32,null,0);
            var pixels=new byte[w*h*4];
            image.CopyPixels(pixels,w*4,0);
            long opaque=0;
            for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    if(pixels[(y*w+x)*4+3]<128)continue;
                    if(x<2 || x>=w-2 || y<2 || y>=h-2)throw new Exception("Product touches the edge");
                    opaque++;
                }
            if(opaque<w*h/10)throw new Exception("Insufficient product coverage");
        }
        public static void Verify()
        {
            var names=Dashboard.Products;
            int width=240*names.Length;
            var all=new DrawingVisual();
            var hero=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(all,BitmapScalingMode.HighQuality);
            RenderOptions.SetBitmapScalingMode(hero,BitmapScalingMode.HighQuality);
            using(var dc=all.RenderOpen())
            using(var h=hero.RenderOpen())
            {
                dc.DrawRectangle(Ink.B(Ink.Back),null,new Rect(0,0,width,768));
                h.DrawRectangle(Ink.B(Ink.Back),null,new Rect(0,0,2072,1116));
                for(int i=0;i<names.Length;i++)
                {
                    var key=Dashboard.Series[i];
                    Ink.Text(dc,names[i],120+240*i,25,Ink.Paper,18);
                    for(int j=0;j<3;j++)
                    {
                        string id=key+(j==0?"":j==1?"_a":"_b");
                        Edges(HardwareArt.Shot(id));
                        var box=new Rect(i*240+5,48+j*240,230,230);
                        dc.DrawRoundedRectangle(Ink.B(Ink.Card),null,box,8,8);
                        HardwareArt.Product(dc,id,box);
                    }
                    int x=20+i%4*512,y=20+i/4*546;
                    var surface=new RadialGradientBrush(Color.FromRgb(54,63,76),Color.FromRgb(22,27,34)){RadiusX=.69,RadiusY=.68};
                    h.DrawRoundedRectangle(surface,Ink.Line(Ink.Border),new Rect(x,y,496,530),16,16);
                    HardwareArt.Product(h,key,new Rect(x+10,y+6,476,462));
                    h.DrawRoundedRectangle(Ink.B(Ink.Hot),null,new Rect(x+28,y+494,21,3),1.5,1.5);
                    Ink.Text(h,names[i],x+65,y+494,Ink.Paper,24,0);
                }
            }
            Save(all,width,768,"turns");
            Save(hero,2072,1116,"lineup");
            Console.WriteLine("PASS {0} product views, transparent borders and silhouette area",names.Length*3);
        }
        static void Save(DrawingVisual picture,int w,int h,string id)
        {
            var still=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            still.Render(picture);
            Check.Save(still,id);
        }
    }
}
