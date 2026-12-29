using System;
using System.Windows;
using System.Windows.Media;

namespace Rudder
{
    public sealed class StickArt : FrameworkElement
    {
        const double Radius = 65;
        static readonly Point Centre = new Point(86, 95);
        static readonly Typeface Digits = new Typeface(new FontFamily("Cascadia Mono, Consolas"),
            FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        static readonly string[] Directions = { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" };
        static readonly string[] EnglishDirections = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        // Raw HID snapshots retain the existing direction codes in both languages.
        internal static string HatLabel(string value)
        {
            int index = Array.IndexOf(Directions, value);
            return index < 0 || L.Russian ? value : EnglishDirections[index];
        }
        static readonly DrawingGroup Dial = MakeDial();
        static readonly DependencyProperty MarkerX = DependencyProperty.Register("MarkerX",typeof(double),typeof(StickArt),
            new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
        static readonly DependencyProperty MarkerY = DependencyProperty.Register("MarkerY",typeof(double),typeof(StickArt),
            new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
        internal bool Animate;
        bool connected;
        bool lever;
        bool instrumentsOnly;
        string family="generic";
        string rawCode, rawRange;
        double? x, y;
        string selected, buttons = "", hat = "";

        public StickArt()
        {
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
            MouseLeftButtonUp+=delegate{
                if(family=="generic")return;
                instrumentsOnly=!instrumentsOnly;
                RefreshMode();
                InvalidateVisual();
            };
        }
        void RefreshMode()
        {
            bool known=family!="generic";
            IsHitTestVisible=known;
            Cursor=known?System.Windows.Input.Cursors.Hand:null;
            ToolTip=!known?null:instrumentsOnly?L.T("Показать модель устройства","Show device model"):L.T("Показать показания осей, кнопок и POV","Show axes, buttons and POV");
        }

        void SetMarker(DependencyProperty property,double? previous,double? next,bool follow)
        {
            double from=(double)GetValue(property), to=next.GetValueOrDefault();
            if(follow && previous==next)return;
            SetValue(property,to);
            if(follow && previous.HasValue && next.HasValue && Math.Abs(from-to)>.0005)
                BeginAnimation(property,Motion.Tween(from,to,54));
            else BeginAnimation(property,null);
        }

        internal void Update(PedalFrame frame, string selectedAxis, double selectedValue, bool asLever=false)
        {
            bool live = frame != null && frame.Connected;
            string kind=live?Dashboard.Family(frame.Device):"generic";
            if(family!=kind)
            {
                family=kind; instrumentsOnly=false; RefreshMode(); InvalidateVisual();
            }
            double? horizontal = null, vertical = null;
            string pressed = "", direction = "";
            string code=null, range=null;
            if (live)
            {
                foreach (var axis in frame.Axes)
                {
                    if(asLever && axis!=null && axis.Id==selectedAxis)
                    {
                        code=axis.Value.ToString(L.Culture);
                        range=axis.Minimum+" … "+axis.Maximum;
                        break;
                    }
                    if (axis == null || (axis.Id != "X" && axis.Id != "Y") || axis.Maximum <= axis.Minimum) continue;
                    double value = axis.Id == selectedAxis && !Double.IsNaN(selectedValue) &&
                        !Double.IsInfinity(selectedValue) ? Math.Max(-1, Math.Min(1, selectedValue)) :
                        Limits.Defaults(axis).Normalize(axis.Value);
                    if (axis.Id == "X") horizontal = value;
                    else vertical = value;
                }
                pressed = Pressed(frame.Buttons);
                direction = frame.Hat ?? "";
            }
            if(asLever)
            {
                horizontal=vertical=null;
                if(live && !Double.IsNaN(selectedValue))horizontal=selectedValue;
            }
            if (connected == live && lever==asLever && x == horizontal && y == vertical && selected == selectedAxis &&
                buttons == pressed && hat == direction && rawCode==code && rawRange==range) return;
            bool follow=Animate && live && connected && selectedAxis==selected && lever==asLever;
            SetMarker(MarkerX,x,horizontal,follow);
            SetMarker(MarkerY,y,vertical,follow);
            lever=asLever;
            rawCode=code; rawRange=range;
            connected = live;
            x = horizontal;
            y = vertical;
            selected = selectedAxis;
            buttons = pressed;
            hat = direction;
            InvalidateVisual();
        }

        // Keep the remaining count visible even for large button combinations.
        static string Pressed(int[] ids)
        {
            if (ids == null || ids.Length == 0) return "";
            string list = "";
            for (int i = 0; i < ids.Length; i++)
            {
                string candidate = list + (i == 0 ? "" : " ") + ids[i];
                string tail = i + 1 == ids.Length ? "" : " +" + (ids.Length - i - 1);
                if (candidate.Length + tail.Length > 10) return list + " +" + (ids.Length - i);
                list = candidate;
            }
            return list;
        }

        static DrawingGroup MakeDial()
        {
            var group = new DrawingGroup();
            using (var dc = group.Open())
            {
                dc.DrawEllipse(Ink.B(Ink.Black), Ink.Line("#465261"), Centre, 80, 80);
                dc.DrawEllipse(Ink.B("#19212B"), Ink.Line("#495664"), Centre, Radius, Radius);
                dc.DrawEllipse(null, Ink.Line(Ink.Grey), Centre, Radius / 2, Radius / 2);
                var minor = Ink.Line("#4C5969", 1.2);
                var major = Ink.Line(Ink.Muted, 1.6);
                for (int i = 0; i < 48; ++i)
                {
                    double angle = i * Math.PI / 24;
                    var ray = new Vector(Math.Cos(angle), Math.Sin(angle));
                    bool large = i % 6 == 0;
                    dc.DrawLine(large ? major : minor, Centre + ray * (large ? 69 : 73), Centre + ray * 76);
                }
                var grid = Ink.Line("#566476");
                dc.DrawLine(grid, Centre + new Vector(-Radius, 0), Centre + new Vector(Radius, 0));
                dc.DrawLine(grid, Centre + new Vector(0, -Radius), Centre + new Vector(0, Radius));
                for (int i = -3; i <= 3; i++)
                {
                    if (i == 0) continue;
                    double offset = i * Radius / 4, size = Math.Abs(i) == 2 ? 4 : 2;
                    dc.DrawLine(grid, Centre + new Vector(offset, -size), Centre + new Vector(offset, size));
                    dc.DrawLine(grid, Centre + new Vector(-size, offset), Centre + new Vector(size, offset));
                }
                dc.DrawEllipse(Ink.B(Ink.Black), Ink.Line(Ink.Muted), Centre, 3.5, 3.5);
            }
            group.Freeze();
            return group;
        }

        static void Value(DrawingContext dc, string text, double right, double middle, string color, double size)
        {
            var run = new FormattedText(text, L.Culture, FlowDirection.LeftToRight, Digits, size, Ink.B(color), 1);
            dc.DrawText(run, new Point(right - run.Width, middle - run.Height / 2));
        }

        void Readout(DrawingContext dc, string name, double? value, double top)
        {
            bool active = value.HasValue && selected == name;
            string accent = active ? Ink.Hot : Ink.Soft;
            Value(dc, name, 197, top, accent, 15);
            string text = value.HasValue ? (Math.Abs(value.Value) < .0005 ? 0d.ToString("0.0", L.Culture) :
                (value.Value * 100).ToString("+0.0;−0.0;0.0", L.Culture)) + L.T(" %","%") : "—";
            Value(dc, text, 322, top, active ? Ink.Hot : value.HasValue ? Ink.Paper : Ink.Muted, 16);
            double bar = top + 14;
            dc.DrawRoundedRectangle(Ink.B(Ink.Grey), null, new Rect(186, bar, 136, 4), 2, 2);
            if (value.HasValue && Math.Abs(value.Value) > .001)
            {
                double dx = 68 * value.Value;
                dc.DrawRoundedRectangle(Ink.B(accent), null, new Rect(254 + Math.Min(dx, 0), bar, Math.Abs(dx), 4), 2, 2);
            }
            dc.DrawLine(Ink.Line(Ink.Muted), new Point(254, bar - 2), new Point(254, bar + 6));
        }

        void LeverView(DrawingContext dc,bool compact=false)
        {
            dc.DrawRoundedRectangle(Ink.B(Ink.Black),Ink.Line("#465261"),new Rect(36,10,124,170),13,13);
            dc.DrawRoundedRectangle(Ink.B("#202832"),Ink.Line("#3A4652"),new Rect(76,20,44,150),8,8);
            dc.DrawRoundedRectangle(Ink.B("#10151B"),null,new Rect(93,26,10,138),5,5);
            for(int i=0;i<=20;i++)
            {
                bool major=i%5==0;
                double top=31+i*6.4;
                var line=Ink.Line(major?Ink.Soft:"#546171",major?1.4:1);
                dc.DrawLine(line,new Point(major?46:53,top),new Point(63,top));
                dc.DrawLine(line,new Point(133,top),new Point(major?150:143,top));
                if(major)Value(dc,(100-i*5).ToString(L.Culture),27,top,Ink.Soft,12);
            }
            if(x.HasValue)
            {
                double y0=95-64*(double)GetValue(MarkerX);
                dc.DrawRoundedRectangle(Ink.B(Ink.Hot),null,new Rect(96,y0,4,159-y0),2,2);
                dc.DrawRoundedRectangle(Ink.B("#0B1017"),null,new Rect(58,y0-13,80,30),7,7);
                dc.DrawRoundedRectangle(Ink.B("#364352"),Ink.Line("#A0B1C2"),new Rect(59,y0-14,78,28),6,6);
                for(int i=-2;i<=2;i++)
                    dc.DrawLine(Ink.Line(i==0?Ink.Hot:"#1A232D",i==0?3:1.2),new Point(65,y0+i*4),new Point(131,y0+i*4));
            }
            if(compact)return;
            Ink.Text(dc,L.T("Значение HID","HID value"),186,25,Ink.Soft,13,0);
            Ink.Text(dc,rawCode??"—",186,52,Ink.Paper,22,0);
            Ink.Text(dc,rawRange??L.T("Нет сигнала","No signal"),186,81,Ink.Soft,
                rawRange!=null && rawRange.Length>17?10:13,0);
        }

        void StickView(DrawingContext dc,bool compact=false)
        {
            dc.DrawDrawing(Dial);
            if (x.HasValue || y.HasValue)
            {
                // HID Y grows downwards. Preserve full square travel even outside
                // the reference circle when the stick is pushed into a corner.
                var pt = Centre + new Vector((double)GetValue(MarkerX)*Radius, (double)GetValue(MarkerY)*Radius);
                if (x.HasValue && y.HasValue)
                {
                    var guide = Ink.Line("#99FF884E", 1, true);
                    dc.DrawLine(guide, new Point(pt.X, Centre.Y), pt);
                    dc.DrawLine(guide, new Point(Centre.X, pt.Y), pt);
                }
                Ink.Dot(dc, pt);
            }
            else
            {
                dc.DrawRoundedRectangle(Ink.B(Ink.Black), Ink.Line(Ink.Grey), new Rect(30, 80, 112, 30), 6, 6);
                Ink.Text(dc, connected ? L.T("Нет осей X/Y","No X/Y axes") : L.T("Нет сигнала","No signal"), Centre.X, Centre.Y, Ink.Soft, 13);
            }

            if(compact)return;
            Readout(dc, "X", x, 30);
            Readout(dc, "Y", y, 72);
        }
        protected override void OnRender(DrawingContext dc)
        {
            double scale = Math.Min(ActualWidth / 330, ActualHeight / 190);
            if (scale <= 0) return;
            dc.PushTransform(new TranslateTransform((ActualWidth - 330 * scale) / 2, (ActualHeight - 190 * scale) / 2));
            dc.PushTransform(new ScaleTransform(scale, scale));
            if(!instrumentsOnly && family!="generic")
            {
                dc.DrawRectangle(Brushes.Transparent,null,new Rect(-5,0,335,190));
                HardwareArt.Product(dc,family,new Rect(-7,0,190,190));
                dc.PushTransform(new TranslateTransform(254-86*.79,70-95*.79));
                dc.PushTransform(new ScaleTransform(.79,.79));
                if(lever)LeverView(dc,true);else StickView(dc,true);
                dc.Pop();dc.Pop();
                if(lever)
                {
                    Ink.Text(dc,"HID",192,161,Ink.Soft,13,0);
                    Value(dc,rawCode??"—",316,161,Ink.Paper,14);
                }
                else
                {
                    Ink.Text(dc,"X",201,148,selected=="X"?Ink.Hot:Ink.Soft,13,0);
                    Ink.Text(dc,"Y",201,171,selected=="Y"?Ink.Hot:Ink.Soft,13,0);
                    Value(dc,x.HasValue?(x.Value*100).ToString("+0.0;−0.0;0.0", L.Culture)+L.T(" %","%"):"—",306,148,selected=="X"?Ink.Hot:Ink.Paper,14);
                    Value(dc,y.HasValue?(y.Value*100).ToString("+0.0;−0.0;0.0", L.Culture)+L.T(" %","%"):"—",306,171,selected=="Y"?Ink.Hot:Ink.Paper,14);
                }
                dc.Pop();dc.Pop();return;
            }
            if(family!="generic")dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,330,190));
            if(lever)LeverView(dc);else StickView(dc);
            dc.DrawLine(Ink.Line("#414B57"), new Point(186, 104), new Point(322, 104));
            Ink.Text(dc, L.T("Кнопки","Buttons"), 186, 125, Ink.Soft, 13, 0);
            Value(dc, buttons.Length == 0 ? "—" : buttons, 322, 125, buttons.Length == 0 ? Ink.Muted : Ink.Mint, 13);
            Ink.Text(dc, L.T("Хатка","Hat"), 186, 156, Ink.Soft, 13, 0);
            int direction = Array.IndexOf(Directions, hat);
            Value(dc, hat.Length == 0 ? "—" : HatLabel(hat), 295, 156, hat.Length == 0 ? Ink.Muted : Ink.Mint, 14);
            var pov = new Point(312, 156);
            dc.DrawEllipse(Ink.B(Ink.Black), Ink.Line("#626F7F"), pov, 9, 9);
            double angle = direction * Math.PI / 4;
            var offset = direction < 0 ? new Vector() : new Vector(Math.Sin(angle), -Math.Cos(angle)) * 5;
            dc.DrawEllipse(Ink.B(direction < 0 ? Ink.Muted : Ink.Mint), null, pov + offset, 2.5, 2.5);
            dc.Pop();
            dc.Pop();
        }
    }
}
