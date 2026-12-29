using System;
using System.Windows;
using System.Windows.Media;

namespace Rudder
{
    // Original family illustrations. The grip or module on a particular
    // controller can be different from the representative configuration.
    internal sealed class HardwareArt : FrameworkElement
    {
        const double W=134, H=112;
        const string Edge="#B7C7DA", Line="#7C8DA4", Light="#E1E9F1", Dark="#111720";
        const string Black="#1A202A", Side="#242D39", Top="#3D4A5C", Red="#EE6246", Hot="#FF9B64";
        string family="generic";
        DrawingGroup art;

        public HardwareArt() { IsHitTestVisible=false; }

        public string Family
        {
            get { return family; }
            set
            {
                string key=(value??"generic").ToLowerInvariant();
                if(key==family) return;
                family=key;
                art=null;
                InvalidateVisual();
            }
        }

        protected override Size MeasureOverride(Size size)
        {
            return new Size(Math.Min(size.Width,W),Math.Min(size.Height,H));
        }

        protected override void OnRender(DrawingContext dc)
        {
            double scale=Math.Min(RenderSize.Width/W,RenderSize.Height/H);
            if(scale<=0) return;
            if(art==null)
            {
                art=new DrawingGroup();
                using(var d=art.Open())
                {
                    switch(family)
                    {
                        case "gladiator": Gladiator(d); break;
                        case "gunfighter": Gunfighter(d); break;
                        case "stecs": Throttle(d); break;
                        case "gnx": Quadrant(d); break;
                        case "sem": SideModule(d); break;
                        case "fsm": Switchboard(d); break;
                        default: Generic(d); break;
                    }
                }
                art.Freeze();
            }
            dc.PushTransform(new MatrixTransform(scale,0,0,scale,
                (RenderSize.Width-W*scale)/2,(RenderSize.Height-H*scale)/2));
            dc.DrawDrawing(art);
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

        static void Hat(DrawingContext d,double x,double y,double r)
        {
            Oval(d,x,y+.6,r+.6,r+.6,Dark);
            Oval(d,x,y,r,r,Top,Edge);
            var p=Stroke(Black,1.2);
            double a=r*.56;
            d.DrawLine(p,new Point(x-a,y),new Point(x+a,y));
            d.DrawLine(p,new Point(x,y-a),new Point(x,y+a));
        }

        static void Knob(DrawingContext d,double x,double y)
        {
            Oval(d,x,y,4.2,2.4,Dark,Line);
            Key(d,x-3.3,y-5,6.6,5,Top,Edge);
            Oval(d,x,y-5,3.3,1.8,Light,Line);
            d.DrawLine(Stroke(Dark,1),new Point(x,y-5),new Point(x+1.7,y-6));
        }

        static void Boot(DrawingContext d,double y)
        {
            for(int i=0;i<4;i++)
                Oval(d,67,y-2.6*i,17-2.55*i,4.7-i*.47,i==3?Dark:Black,Line);
        }

        static void Grip(DrawingContext d,bool metal)
        {
            // Sculpted grip, heel shelf and the front finger grooves.
            Shape(d,"M57,26 L78,24 82,34 Q75,46 80,58 L78,65 Q68,70 57,65 L60,57 Q62,48 57,40 L53,36 Z",Side);
            Shape(d,"M60,33 L72,30 Q66,45 70,60 L60,64 Q65,51 60,43 Z",Top,null);
            Shape(d,"M76,36 Q73,49 76,60 M61,42 L64,43 M62,48 L65,49 M62,54 L65,55",null,Line,.9);
            Shape(d,"M54,58 Q66,63 81,58 L87,60 85,64 Q71,71 54,64 L50,61 Z",Black);
            Shape(d,"M53,61 Q69,67 84,61",null,Line,1);
            Shape(d,"M75,20 L84,21 Q90,27 85,36 L81,38 82,30 77,28 Z",Red,Hot,1);
            if(metal)
            {
                Shape(d,"M84,32 Q91,39 83,57 L81,56 Q86,41 81,36 Z",Line,Edge,1);
                Shape(d,"M76,16 L82,5 Q88,3 88,9 L83,22 Z",Side,Edge);
                Shape(d,"M48,11 L56,8 63,9 67,5 78,6 83,12 82,23 76,31 62,35 53,32 51,25 45,23 44,16 Z",Side);
                Shape(d,"M48,13 L56,10 62,12 68,8 76,9 79,16 74,27 61,32 54,28 53,21 47,20 Z",Top,Line,1);
                Hat(d,53,16,3.7);
                Hat(d,68,13,3.8);
                Hat(d,71,23,3.8);
                Hat(d,60,25,3.8);
                Oval(d,77,13,2.5,2.5,Red,Hot);
                Oval(d,51,24,2.3,2.3,Black,Edge);
            }
            else
            {
                Shape(d,"M51,9 L66,6 77,9 83,16 80,27 72,34 58,35 53,30 47,28 45,20 Z",Side);
                Shape(d,"M51,11 L65,8 74,11 77,18 73,29 60,32 53,27 48,24 48,17 Z",Top,Line,1);
                Hat(d,55,17,4.2);
                Hat(d,67,14,4.1);
                Hat(d,67,25,4.2);
                Oval(d,55,27,3,3,Black,Edge);
                Key(d,74,14,5,6,Red,Hot);
                Oval(d,60,10.5,1.1,1.1,"#86DEFF");
                Shape(d,"M51,31 L46,32 46,37 52,40 58,38",Black);
                Oval(d,51,35,2.2,2,Top,Edge);
            }
        }

        static void Gladiator(DrawingContext d)
        {
            Shape(d,"M25,86 L44,67 94,70 108,78 108,93 89,106 28,101 24,97 Z",Black);
            Shape(d,"M25,86 L45,66 96,69 108,77 88,96 29,91 Z",Top);
            Shape(d,"M29,91 L88,96 108,77 M88,96 L89,105 M31,98 L85,102",null,Line,1);
            Oval(d,67,77,22,7,Side,Dark);
            Boot(d,77);
            Grip(d,false);
            d.PushTransform(new RotateTransform(5,59,88));
            for(int i=0;i<3;i++) Key(d,48+i*8,86,6,3.6,Black,Edge);
            Key(d,36,82,6,5,Side,Edge);
            Shape(d,"M39,83 L41,79",null,Light,2);
            Key(d,77,82,9,7,Black,Edge);
            Shape(d,"M78,84 H85 M78,86 H85",null,Line,.9);
            d.Pop();
            Key(d,92,76,6,6,Black,Line);
            Shape(d,"M93,78 H97 M93,80 H97",null,Edge,.8);
            Oval(d,32,89,1.5,1,Hot);
        }

        static void Gunfighter(DrawingContext d)
        {
            Shape(d,"M19,96 L48,83 112,88 114,92 88,106 22,101 19,100 Z",Black);
            Shape(d,"M19,96 L48,82 111,87 114,89 88,103 22,98 Z",Top,Edge,1);
            Oval(d,28,95,2,1,Dark,Line);
            Oval(d,87,100,2,1,Dark,Line);
            Shape(d,"M43,77 H91 V89 C91,99 43,99 43,89 Z",Black);
            Shape(d,"M48,80 L62,83 V95 L48,92 Z",Side,null);
            Oval(d,67,77,24,7.4,Top,Edge);
            Oval(d,67,76,20,5.9,Dark,Line);
            Boot(d,75);
            Shape(d,"M48,83 V90 M85,84 V91 M56,86 Q66,89 78,86",null,Line,.9);
            Oval(d,67,92,1.4,1.3,Hot);
            Grip(d,true);
        }

        static void Throttle(DrawingContext d)
        {
            // STECS split levers above two travel slots and the forward STEM panel.
            Shape(d,"M15,73 L59,43 119,49 120,71 79,104 15,95 Z",Black);
            Shape(d,"M15,73 L60,40 118,49 77,83 Z",Top);
            Shape(d,"M77,83 L118,49 119,69 78,101 Z",Side,Line,1);
            Shape(d,"M17,90 L78,99 114,70 M86,79 L114,56 M86,83 L114,60",null,Line,1);
            Shape(d,"M28,65 L56,43 M52,68 L80,46",null,Dark,7);
            Shape(d,"M28,65 L56,43 M52,68 L80,46",null,Line,1);
            for(int i=0;i<2;i++)
            {
                d.PushTransform(new TranslateTransform(i*24,i*3));
                Shape(d,"M40,29 L54,32 45,54 37,59 32,56 Z",Black);
                Shape(d,"M45,36 L39,53 35,56",null,Line,1.3);
                Shape(d,"M28,23 L33,15 48,11 58,15 56,34 45,42 27,39 24,34 Z",Side);
                Shape(d,"M28,23 L33,15 48,11 55,14 46,24 Z",Top,Line,1);
                Shape(d,"M27,24 Q33,21 44,24 L44,36 40,39 27,36 25,33 Z",Red,Hot,1);
                Shape(d,"M29,28 L41,30 M29,31 L41,33 M29,34 L41,36",null,"#972E26",1);
                d.Pop();
            }
            Shape(d,"M71,24 L82,18 92,22 91,38 83,47 69,44 Z",Black);
            Hat(d,80,30,4.4);
            Oval(d,85,39,2.4,2.4,Red,Hot);
            Oval(d,75,39,2,2,Line,Edge);
            Knob(d,99,51);
            Knob(d,89,59);
            d.PushTransform(new RotateTransform(8,48,80));
            Key(d,18,70,59,19,Side,Line);
            for(int i=0;i<8;i++) Key(d,22+(i%4)*6,74+(i/4)*6,4.5,4,Black,Edge);
            Knob(d,52,80);
            Knob(d,63,80);
            Shape(d,"M71,82 L73,76",null,Light,2.1);
            Oval(d,52,85,1.2,1.2,Hot);
            d.Pop();
        }

        static void Quadrant(DrawingContext d)
        {
            // GNX-THQ with three independently positioned lever heads.
            Shape(d,"M24,79 L49,45 107,52 109,83 85,104 24,96 Z",Black);
            Shape(d,"M24,79 L49,43 107,51 84,87 Z",Top);
            Shape(d,"M84,87 L107,51 109,82 85,102 Z",Side,Line,1);
            Shape(d,"M91,86 L104,68 M91,90 L104,72",null,Line,.95);
            string[] colors={Light,"#6BA2F7",Red};
            for(int i=0;i<3;i++)
            {
                d.PushTransform(new TranslateTransform(18*i,i*2.35));
                Shape(d,"M40,67 L54,49",null,Dark,6);
                Shape(d,"M40,67 L54,49",null,Line,1);
                d.PushTransform(new TranslateTransform(i==1?4:0,i==1?-5:0));
                Shape(d,"M46,60 L40,26",null,Edge,6);
                Shape(d,"M46,60 L40,26",null,Black,4);
                Shape(d,"M32,19 L39,15 46,17 47,27 42,31 33,29 Z",Side,Edge,1);
                Key(d,31,18,12,11,colors[i],Light);
                Shape(d,"M33,22 H41 M33,25 H41",null,i==0?Line:Black,.9);
                d.Pop();
                d.Pop();
            }
            d.PushTransform(new RotateTransform(7,53,81));
            for(int i=0;i<8;i++)
                Key(d,32+(i%4)*11,75+(i/4)*7.5,8,5.6,Black,Edge);
            d.Pop();
            Shape(d,"M29,93 L80,99",null,Line,1);
        }

        static void SideModule(DrawingContext d)
        {
            // SEM: angled tabletop case, switch bank, mode selector and paired levers.
            d.PushTransform(new MatrixTransform(1,.105,-.24,.88,33,13));
            Shape(d,"M0,70 H83 V1 L88,18 V86 H5 Z",Black);
            Shape(d,"M83,1 L88,18 V86 L83,70 Z",Side,Line,1);
            Shape(d,"M4,81 H83 M86,37 V68",null,Line,1);
            Key(d,0,0,83,70,Top,Edge);
            Key(d,3,3,77,64,Side,Line);
            Shape(d,"M45,6 V64 M6,40 H41 M6,17 H41",null,Line,.85);
            for(int i=0;i<2;i++)
            {
                double x=11+i*12;
                Key(d,x-4,7,8,7,Black,Edge);
                Key(d,x-4,22,8,13,Dark);
                Oval(d,x,28,2.7,2.7,Top,Line);
                d.DrawLine(Stroke(Light,3),new Point(x,28),new Point(x-1,20+i*14));
            }
            Oval(d,36,26,6.1,6.1,Black,Edge);
            Oval(d,36,25,4.4,4.4,Red,Hot);
            Oval(d,36,34,1.3,1.3,Hot);
            for(int i=0;i<3;i++)
                Key(d,7,44+i*7,10,5,"#214940",Ink.Mint);
            Oval(d,31,54,9,9,Dark,Line);
            Oval(d,30,52,6.7,6.7,Light,Edge);
            Shape(d,"M30,52 L27,47",null,Black,2);
            Key(d,59,31,8,8,Black,Edge);
            for(int i=0;i<2;i++)
            {
                d.PushTransform(new TranslateTransform(0,i*35));
                Key(d,60,6,6,22,Dark);
                Shape(d,"M50,8 H55 M50,26 H55 M70,8 H75 M70,26 H75",null,Line,1.1);
                d.PushTransform(new TranslateTransform(0,i*8));
                Shape(d,"M63,16 L60,10",null,Edge,5);
                Key(d,49,9,23,7,Top,Edge);
                Key(d,48,6,23,7,i==0?Edge:Line,Light);
                Shape(d,"M52,9 H67",null,Side,1);
                d.Pop();
                d.Pop();
            }
            d.Pop();
        }

        static void Switchboard(DrawingContext d)
        {
            // FSM-GA: vertical instrument face with two encoders and a ribbed wheel.
            d.PushTransform(new MatrixTransform(1,.085,-.055,1,12,25));
            Shape(d,"M0,0 L7,-6 H115 V48 L108,55 H0 Z",Black);
            Shape(d,"M0,0 L7,-6 H115 L108,0 Z",Top,Edge,1);
            Shape(d,"M108,0 L115,-6 V48 L108,55 Z",Side,Line,1);
            Key(d,0,0,108,55,Side,Edge);
            Key(d,3,3,102,49,Black);
            Shape(d,"M6,36 H102 M27,7 V32 M82,7 V32",null,Line,.9);
            for(int i=0;i<2;i++)
            {
                double x=16+i*77;
                Oval(d,x,20,8.8,8.8,Dark,Line);
                Oval(d,x-2,21,7.8,7.8,Top,Edge);
                Oval(d,x-2,21,5.1,5.1,Side,Line);
                d.DrawLine(Stroke(Light,1.5),new Point(x-2,17),new Point(x-2,14));
                Key(d,x-5,7,9,1.5,Line,null);
            }
            for(int i=0;i<12;i++)
            {
                double x=29+(i%6)*7+(i%6>=3?11:0),y=11+i/6*12;
                Key(d,x,y,5,7,Top,Edge);
                Oval(d,x+2.5,y-2.7,1.1,1.05,i==2?Hot:i%5==0?Ink.Mint:Line);
            }
            for(int i=0;i<4;i++)
            {
                Key(d,10+i*24,41,16,7,Side,Edge);
                Key(d,14+i*24,43,8,1.5,Line,null);
            }
            Key(d,50,8,9,24,Dark,Line);
            for(int i=0;i<7;i++) Key(d,51.5,10+i*3,6,1.5,i==3?Light:Line,null);
            d.Pop();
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
