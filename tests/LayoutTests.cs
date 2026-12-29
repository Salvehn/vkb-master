using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace Rudder
{
    internal static class LayoutTests
    {
        // Measure the visible ink as well as the WPF boxes. A text line may
        // fit in a centered rectangle while the actual digits are too high.
        static double InkY(BitmapSource image, FrameworkElement element, Dashboard dash, bool orange)
        {
            var bounds=element.TransformToAncestor(dash.Desktop).TransformBounds(new Rect(element.RenderSize));
            double scale=image.DpiY/96;
            var region=new Int32Rect((int)(bounds.X*scale),(int)(bounds.Y*scale),
                (int)Math.Ceiling(bounds.Width*scale),(int)Math.Ceiling(bounds.Height*scale));
            int stride=region.Width*4;
            byte[] pixels=new byte[stride*region.Height];
            image.CopyPixels(region,pixels,stride,0);
            int top=region.Height,bottom=-1;
            for(int y=0;y<region.Height;y++)
                for(int i=stride*y;i<stride*(y+1);i+=4)
                {
                    int r=pixels[i+2],g=pixels[i+1],b=pixels[i];
                    if(orange ? r>145 && r>g+40 : r>110 && b>110)
                    {
                        top=Math.Min(top,y);bottom=Math.Max(bottom,y);
                    }
                }
            if(bottom<top)throw new Exception("Missing text or icon");
            return region.Y+(top+bottom+1)*.5;
        }

        public static void VerifyBack(Dashboard dash,Button back)
        {
            double worst=0;
            var group=(StackPanel)back.Content;
            var arrow=(FrameworkElement)group.Children[0];
            var text=(TextBlock)group.Children[1];
            foreach(double scale in new[]{1,1.25,1.5,2})
            {
                var image=Check.Render(dash,"mkv"+(int)(100*scale),scale);
                double centre=back.TranslatePoint(new Point(0,back.ActualHeight/2),dash.Desktop).Y*scale;
                double a=InkY(image,arrow,dash,false),b=InkY(image,text,dash,false);
                double error=Math.Max(Math.Abs(a-b),Math.Max(Math.Abs(a-centre),Math.Abs(b-centre)));
                worst=Math.Max(worst,error);
                Console.WriteLine("Gallery {0}%, arrow {1}, label {2}, centre {3}",scale*100,a,b,centre);
            }
            if(worst>1.5)throw new Exception("Gallery button alignment: "+worst+" px");
            Console.WriteLine("PASS gallery button ink at 100–200%, maximum offset {0} px",worst);
        }

        public static void Verify(Dashboard dash)
        {
            var buttons=((Panel)dash.controls[0].Parent).Children.OfType<Button>();
            var left=buttons.Where(b=>b.Tag as string=="StepLeft").ToArray();
            var right=buttons.Where(b=>b.Tag as string=="StepRight").ToArray();
            double worst=0;
            foreach(double scale in new[]{1,1.25,1.5,2})
            {
                var image=Check.Render(dash,"axis"+(int)(100*scale),scale);
                for(int i=0;i<4;i++)
                {
                    double a=InkY(image,left[i],dash,false),b=InkY(image,right[i],dash,false);
                    double difference=Math.Abs(InkY(image,dash.values[i],dash,true)-(a+b)*.5);
                    worst=Math.Max(worst,difference);
                    if(Math.Abs(a-b)>1 || difference>1.5)
                        throw new Exception("Step ink alignment at scale "+scale+" row "+i+": "+difference+" pixels");
                }
            }
            Console.WriteLine("PASS 16 rendered value checks at 100–200%, maximum offset {0} px",worst);
        }
    }
}
