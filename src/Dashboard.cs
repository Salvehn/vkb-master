using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;
using Shapes=System.Windows.Shapes;

namespace Rudder
{
    public sealed partial class Dashboard : Canvas, IDisposable
    {
        public const int W=1100,H=720;
        const double Body=1040;
        internal readonly Config cfg;
        readonly string file;
        internal readonly Engine engine;
        readonly Stopwatch time=Stopwatch.StartNew();
        readonly DispatcherTimer timer;
        long saveAt,noticeUntil;
        bool loading,dirty,disposed;
        string saveState;
        internal int selected=-1;
        Canvas[] pages=new Canvas[4];
        readonly Button[] tabs=new Button[4];
        Border highlight,led,ledHalo,navBackground,navLine,statusLine;
        Canvas statusBar;
        TextBlock connection,foot,saved;
        internal ComboBox profiles;
        Button add,edit;
        internal Canvas shade;
        internal Reading reading;

        public Dashboard(string path,bool live)
        {
            file=path;
            animate=live && SystemParameters.ClientAreaAnimation;
            string message;
            cfg=Config.Read(file,out message);
            L.Apply(cfg.Language);
            saveState=File.Exists(file)?L.T("Профиль сохранён","Profile saved"):L.T("Автосохранение","Autosave");
            engine=new Engine(cfg,live);
            reading=engine.Last;
            Width=W; Height=H; Background=Ink.B(Ink.Back);
            TextElementFont();
            using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("theme.xaml"))
                Resources=(ResourceDictionary)XamlReader.Load(src);
            BuildPages();
            Desktop=BuildDesktop();
            InitUpdates(live);
            SyncProfiles(); Go(0); Refresh();
            if(message.Length>0) Notice(message,8000);
            Desktop.PreviewKeyDown+=Keys;
            timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(32)};
            timer.Tick+=delegate{Refresh();};
            if(live)timer.Start();
        }
        void BuildPages()
        {
            Header();
            for(int i=0;i<4;i++) pages[i]=Place(this,new Canvas {Visibility=Visibility.Collapsed},30,86,Body,568);
            Home(); Calibration(); Diagnostics(); Game();
            Footer();
            shade=Place(this,new Canvas {Background=Ink.B("#B407090D"),Visibility=Visibility.Collapsed},0,0,W,H);
            shade.MouseDown+=delegate(object sender,MouseButtonEventArgs e){
                // Presses inside the card also bubble through the overlay.
                if(e.ChangedButton!=MouseButton.Left || e.OriginalSource!=shade)return;
                e.Handled=true;
                Dismiss();
            };
        }
        void TextElementFont()
        {
            System.Windows.Documents.TextElement.SetFontFamily(this,new FontFamily("Segoe UI"));
            System.Windows.Documents.TextElement.SetFontSize(this,14);
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
        }
        static T Place<T>(Canvas host,T child,double x,double y,double w,double h) where T:FrameworkElement
        {
            child.Width=w; child.Height=h;
            SetLeft(child,x);SetTop(child,y);host.Children.Add(child); return child;
        }
        static Border Box(Canvas c,double x,double y,double w,double h,string color,double radius=0,string border=null)
        {
            return Place(c,new Border{Background=Ink.B(color),CornerRadius=new CornerRadius(radius),
                BorderBrush=border==null?null:Ink.B(border),BorderThickness=new Thickness(border==null?0:1)},x,y,w,h);
        }
        static Canvas Panel(Canvas c,double x,double y,double w,double h)
        {
            var b=Box(c,x,y,w,h,Ink.Card,14,Ink.Border);
            var p=new Canvas(); b.Child=p; return p;
        }
        static TextBlock Label(string value,double size,string color,bool bold,bool mono,TextAlignment align)
        {
            return new TextBlock{Text=value,FontSize=size,Foreground=Ink.B(color),TextAlignment=align,
                FontFamily=new FontFamily(mono?"Cascadia Mono, Consolas":"Segoe UI"),
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                TextTrimming=TextTrimming.CharacterEllipsis};
        }
        static TextBlock Text(Canvas c,string value,double x,double y,double w,double size=14,string color=Ink.Paper,
            bool bold=false,bool mono=false,TextAlignment align=TextAlignment.Left,double height=0)
        {
            var label=Label(value,size,color,bold,mono,align);
            if(height>0)label.TextWrapping=TextWrapping.Wrap;
            return Place(c,label,x,y,w,height>0?height:double.NaN);
        }
        // Center the font's measured line in the same bounds as the surrounding control.
        static TextBlock Inside(Border box,string value,double size=14,string color=Ink.Paper,
            bool bold=false,bool mono=false,TextAlignment align=TextAlignment.Center)
        {
            var label=Label(value,size,color,bold,mono,align);
            label.VerticalAlignment=VerticalAlignment.Center;
            box.Child=label;
            return label;
        }
        static TextBlock Row(Canvas c,string value,double x,double y,double w,double h,double size=14,string color=Ink.Paper,
            bool bold=false,bool mono=false,TextAlignment align=TextAlignment.Left)
        {
            return Inside(Place(c,new Border(),x,y,w,h),value,size,color,bold,mono,align);
        }
        static Button Click(Canvas c,object content,double x,double y,double w,double h,Action action,
            bool primary=false,bool link=false,string title="")
        {
            var b=Place(c,new Button{Content=content},x,y,w,h);
            if(primary)b.Tag="Primary";
            if(primary || link)
            {
                b.Background=Ink.B(primary?Ink.Hot:Ink.Clear);
                b.BorderBrush=b.Background;
                b.Foreground=Ink.B(primary?"#171411":Ink.Soft);
            }
            if(title.Length>0){b.ToolTip=title; AutomationProperties.SetName(b,title);}
            b.Click+=delegate { action(); };
            return b;
        }
        static ComboBox Combo(Canvas c,double x,double y,double w,string title)
        {
            var combo=Place(c,new ComboBox{ToolTip=title},x,y,w,38);
            AutomationProperties.SetName(combo,title);
            return combo;
        }
        static Shapes.Path Icon(string path,double size=18,double stroke=1.6)
        {
            var data=Geometry.Parse(path).Clone();
            var bounds=data.Bounds;
            double scale=(size-stroke)/Math.Max(bounds.Width,bounds.Height);
            data.Transform=new MatrixTransform(scale,0,0,scale,
                size/2-scale*(bounds.X+bounds.Width/2),size/2-scale*(bounds.Y+bounds.Height/2));
            data.Freeze();
            var icon=new Shapes.Path {Data=data,StrokeThickness=stroke,StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                Stretch=Stretch.None,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
            icon.SetBinding(Shapes.Path.StrokeProperty,new System.Windows.Data.Binding("Foreground"){
                RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor,typeof(Button),1)});
            return icon;
        }
        static StackPanel IconText(string path,string label,double size=18,double gap=8)
        {
            var stack=new StackPanel{Orientation=Orientation.Horizontal};
            stack.Children.Add(Icon(path,size));
            stack.Children.Add(new TextBlock{Text=label,Margin=new Thickness(gap,0,0,0),VerticalAlignment=VerticalAlignment.Center});
            return stack;
        }
        static StackPanel ExternalLink(string label)
        {
            var stack=new StackPanel{Orientation=Orientation.Horizontal};
            stack.Children.Add(new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center});
            var arrow=Icon("M1,11 L11,1 M2,1 H11 V10",11,1.4);
            arrow.Margin=new Thickness(7,0,0,0);
            stack.Children.Add(arrow);
            AutomationProperties.SetName(stack,label);
            return stack;
        }
        internal const string Logo="M0,0 H10 L18,17 L26,0 H36 L22,28 H14 Z M0,12 H4 L9,22 H5 Z M32,12 H36 L31,22 H27 Z";
        const string Aim="M10,0 L10,5 M10,15 L10,20 M0,10 L5,10 M15,10 L20,10 M18,10 A8,8 0 1 1 2,10 A8,8 0 1 1 18,10 M11,10 A1,1 0 1 1 9,10 A1,1 0 1 1 11,10";
        const string Cross="M10,2 L10,18 M2,10 L18,10";
        const string Pencil="M2,18 L3,13 14,2 Q15,1 16,2 L18,4 Q19,5 18,6 L7,17 Z M12,4 L16,8";
        const string Wave="M0,10 L5,10 8,2 12,18 15,10 20,10";
        const string Tune="M1,3 H5 M10,3 H19 M1,10 H11 M16,10 H19 M1,17 H5 M10,17 H19 M5,3 a2.5,2.5 0 1 1 5,0 a2.5,2.5 0 1 1 -5,0 M11,10 a2.5,2.5 0 1 1 5,0 a2.5,2.5 0 1 1 -5,0 M5,17 a2.5,2.5 0 1 1 5,0 a2.5,2.5 0 1 1 -5,0";
        const string Pad="M5,3 Q3,3 2,7 L0,15 Q0,20 4,17 L7,14 H15 L18,17 Q22,20 22,15 L20,7 Q19,3 17,3 Z M4,9 H10 M7,6 V12 M15,10 h0.3 M18,7 h0.3";
        void Header()
        {
            navBackground=Box(this,0,0,W,65,"#181D25");
            Row(this,L.T("Профиль","Profile"),674,13,78,38,14,Ink.Soft);
            profiles=Combo(this,751,13,223,L.T("Профиль отклика для игры","Game response profile"));
            profiles.SelectionChanged+=delegate
            {
                profiles.ToolTip=profiles.SelectedItem??L.T("Профиль отклика для игры","Game response profile");
                if(loading || profiles.SelectedIndex<0) return;
                cfg.Current=profiles.SelectedIndex; SyncControls(); Changed();
            };
            add=Click(this,Icon(Cross,16),982,13,40,38,delegate{ProfileDialog(true);},false,false,L.T("Создать копию профиля","Duplicate profile"));
            edit=Click(this,Icon(Pencil,16),1030,13,40,38,delegate{ProfileDialog(false);},false,false,L.T("Изменить профиль","Edit profile"));
            navLine=Box(this,0,65,W,1,Ink.Border);
            string[] labels={L.T("Настройка","Tuning"),L.T("Калибровка","Calibration"),L.T("Диагностика","Diagnostics"),L.T("Вывод в игру","Game output")};
            string[] icons={Tune,Aim,Wave,Pad};
            int[] widths={132,146,152,156};
            int xpos=22;
            for(int i=0;i<4;i++)
            {
                int n=i;
                tabs[i]=Click(this,IconText(icons[i],labels[i],18,10),xpos,10,widths[i],44,delegate{Go(n);},false,true);
                tabs[i].FontSize=15;
                AutomationProperties.SetName(tabs[i],labels[i]);
                xpos+=widths[i]+12;
            }
            highlight=Box(this,30,63,128,3,Ink.Hot,1.5);
        }
        void Footer()
        {
            statusBar=Place(this,new Canvas(),0,H-47,W,47);
            statusLine=Box(statusBar,0,0,W,1,Ink.Border);
            foot=Row(statusBar,"",30,1,540,46,13,Ink.Soft);
            saved=Row(statusBar,"",578,1,407,46,13,Ink.Soft,false,false,TextAlignment.Right);
            Box(statusBar,1004,16,1,16,Ink.Grey);
            Row(statusBar,"v"+ReleasePlan.Current,1006,1,64,46,13,Ink.Muted,false,true,TextAlignment.Right).IsHitTestVisible=false;
        }
        void FitPanel(double width,double height)
        {
            double scale=Math.Min(width/W,height/H);
            double extra=Math.Max(0,height/scale-H);
            Height=shade.Height=H+extra;
            SetTop(statusBar,Height-statusBar.Height);
            foreach(var page in pages)SetTop(page,86+extra/2);
            // Let the horizontal bands reach both edges of a wide window.
            foreach(FrameworkElement band in new FrameworkElement[]{navBackground,navLine,statusLine,shade})
            {
                band.Width=width/scale;
                SetLeft(band,(W-band.Width)/2);
            }
            foreach(FrameworkElement dialog in shade.Children)
            {
                SetTop(dialog,(Height-dialog.Height)/2);
                SetLeft(dialog,(shade.Width-dialog.Width)/2);
            }
        }
        internal void Go(int index)
        {
            if(IsPanel && index!=2)index=2;
            if(wizard!=null && selected!=index) { Notice(L.T("Сначала завершите или отмените калибровку","Finish or cancel calibration first")); return; }
            int previous=selected;
            selected=index;
            for(int i=0;i<pages.Length;i++) {
                pages[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed;
                tabs[i].Foreground=Ink.B(i==index?Ink.Hot:Ink.Soft);
            }
            PageMotion(previous,index);
            if(index==0)UpdateHome();
            if(index==1)UpdateCalibration();
            if(index==3) UpdateGame();
        }
        void Keys(object source,KeyEventArgs e)
        {
            if(shade.IsVisible || shade.Visibility==Visibility.Visible)
            {
                if(e.Key==Key.Escape) { Dismiss(); e.Handled=true; }
                return;
            }
            if(e.Key==Key.Escape && wizard!=null){CancelCalibration();e.Handled=true;}
            if((Keyboard.Modifiers & ModifierKeys.Control)!=0 && e.Key>=Key.D1 && e.Key<=Key.D4)
            {Go((int)e.Key-(int)Key.D1);e.Handled=true;}
        }
        internal void Refresh()
        {
            var previous=reading.Frame;
            reading=engine.Last;
            HandleDevice(previous);
            if(!cfg.Stick && reading.Frame.Device!=null && reading.Frame.DeviceKey==cfg.BoundDevice)
            {
                art.MkV=calArt.MkV=cfg.UseMkV(reading.Frame.Device);
                if(timer!=null && timer.IsEnabled)PedalArt.WarmImages(art.MkV);
            }
            bool live=reading.Axis!=null;
            bool hid=reading.Frame.Connected;
            if(previous.Connected!=hid && !dirty)noticeUntil=0;
            RefreshDeviceTitle();
            UpdateAxisMotion();
            foot.Text=IsPanel?L.T("USB HID   ·   Кнопочная панель   ·   Проверка кнопок и POV","USB HID   ·   Button panel   ·   Buttons and POV"):
               !live?(hid?L.T("Выберите входную ось в разделе «Калибровка»","Select an input axis under Calibration"):L.T("Нет сигнала   ·   Выберите источник в разделе «Устройства»","No signal   ·   Select a source under Devices")):
               "USB HID   /   "+reading.Axis.Name+"     ·     "+(engine.Active?L.T("Вывод в игру   ·   ","Game output   ·   ")+engine.Status :
               L.T("Штатный ввод   ·   Профиль действует только в приложении","Direct input   ·   Profile applied in the app only"));
            if(time.ElapsedMilliseconds>=noticeUntil) {
                saved.Foreground=Ink.B(Ink.Muted); saved.Text=dirty?L.T("Сохранение…","Saving…"):saveState;
            }
            if(dirty && time.ElapsedMilliseconds>=saveAt) SaveNow();
            TickUpdates();
            timeline.Lever=cfg.Lever;
            UpdateHome(); UpdateCalibration(); UpdateDiag();
            if(selected==3 || installer!=null) UpdateGame();
        }
        void Changed()
        {
            if(loading) return;
            engine.Configure(cfg);
            curve.Shape=cfg.Response; curve.InvalidateVisual();
            dirty=true; saveAt=time.ElapsedMilliseconds+350;
            if(selected==3) UpdateGame();
        }
        void SaveNow()
        {
            try { cfg.Write(file);dirty=false;saveState=L.T("Профиль сохранён","Profile saved"); }
            catch(Exception) { saveAt=time.ElapsedMilliseconds+5000; Notice(L.T("Не удалось сохранить профиль на диск","Could not save your profile"),5500); }
        }
        void Notice(string message,int ms=3600)
        {
            noticeUntil=time.ElapsedMilliseconds+ms;
            saved.Foreground=Ink.B(Ink.Hot); saved.Text=message;
        }
        void SyncProfiles()
        {
            loading=true;
            profiles.ItemsSource=cfg.Profiles.Select(p=>p.Name).ToList();profiles.SelectedIndex=cfg.Current;
            loading=false; SyncControls();
        }
        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            timer.Stop();StopDrawing();DisposeUpdates();engine.Dispose(); if(dirty) SaveNow();
        }
    }
}
