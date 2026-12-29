using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        Meter meter;
        PedalArt art;
        StickArt stickArt;
        TextBlock percent, raw, processed, titleAxis,axisHeading;
        Button calibrateHome;
        internal ComboBox homeAxis;
        string homeAxesKey;
        Canvas curveCard,settingsCard;
        internal Plot curve;
        internal Slider[] controls=new Slider[4];
        internal readonly TextBlock[] values=new TextBlock[4];
        CheckBox reverse;
        static string Pct(double x)
        {
            return (Math.Abs(x)<.0005 ? "0,0" : (x*100).ToString("+0.0;−0.0;0.0"))+" %";
        }
        static string PositionPct(double x,bool lever)
        {
            return lever?((x+1)*50).ToString("0.0")+" %":Pct(x);
        }
        void Home()
        {
            var c=pages[0];
            var top=Panel(c,0,0,Body,196);
            var artBack=Box(top,1,1,383,192,Ink.Clear,13);
            artBack.Background=new RadialGradientBrush(Color.FromRgb(53,63,76),Color.FromRgb(27,32,40)){RadiusX=.52,RadiusY=.68};
            art=Place(top,new PedalArt(),15,2,352,190);
            stickArt=Place(top,new StickArt{Animate=animate},15,2,352,190);
            Box(top,382,22,1,150,Ink.Grey);
            axisHeading=Row(top,"Ход педалей",414,14,140,42,20,Ink.Paper,true);
            titleAxis=Inside(Box(top,556,22,74,26,"#2B3440",6),"Rx",13,"#D7DFE9",true,true);
            homeAxis=Combo(top,556,16,142,"Входная ось контроллера");
            homeAxis.SelectionChanged+=delegate{if(!loading)ChooseAxis(homeAxis.SelectedItem as string);};
            percent=Row(top,"—",746,10,260,50,32,Ink.Hot,true,true,TextAlignment.Right);
            meter=Place(top,new Meter(),400,63,620,66);
            Box(top,414,155,8,8,"#E5EBF2",4);
            Row(top,"Вход",432,138,46,42,14,Ink.Soft);
            raw=Row(top,"",480,138,100,42,14,Ink.Paper,true,true);
            Box(top,596,155,8,8,Ink.Hot,4);
            Row(top,"Выход",614,138,58,42,14,Ink.Soft);
            processed=Row(top,"",674,138,120,42,14,Ink.Paper,true,true);
            calibrateHome=Click(top,IconText(Aim,"Калибровать"),830,138,176,42,delegate{Go(1);},true);
            AutomationProperties.SetName(calibrateHome,"Калибровать");
            var left=curveCard=Panel(c,0,212,508,356);
            Row(left,"Кривая отклика",24,16,240,32,20,Ink.Paper,true);
            Row(left,"Вход → Выход, %",277,16,205,32,13,Ink.Soft,false,false,TextAlignment.Right);
            curve=Place(left,new Plot(),16,59,469,242);
            for(int i=0;i<3;i++) Box(left,67+i*8,323,5,2,Ink.Soft);
            Row(left,"Линейная",100,308,119,32,14,Ink.Soft);
            Box(left,263,322.5,25,3,Ink.Hot,2);
            Row(left,"Ваш профиль",298,308,169,32,14,Ink.Soft);
            var right=settingsCard=Panel(c,524,212,516,356);
            Row(right,"Параметры оси",24,16,276,32,20,Ink.Paper,true);
            var reset=Click(right,IconText("M2,9 A8,8 0 1 1 5,16 M2,2 V9 H9","Сбросить",16),380,14,120,36,delegate {
                Confirm("Сбросить отклик?","Для профиля «"+cfg.Selected.Name+"» будут восстановлены исходные параметры. Калибровка сохранится.","Сбросить",delegate{
                    cfg.ResetResponse(); SyncControls();Changed();});
            },false,true);
            reset.FontWeight=FontWeights.Normal;AutomationProperties.SetName(reset,"Сбросить параметры");
            string[] labels={"Мёртвая зона в центре","Мёртвая зона по краям","Кривизна отклика","Сглаживание"};
            string[] tips={"Игнорирует небольшие отклонения в обе стороны от нейтрали.",
                "Полное отклонение достигается раньше физического упора.",
                "Плюс смягчает центр, минус повышает чувствительность. Ноль даёт линейный отклик.",
                "Время фильтра в миллисекундах. Большие значения уменьшают дрожание и замедляют отклик."};
            double[] max={25,25,100,150}; double[] tick={.5,.5,1,5};
            for(int i=0;i<4;i++)
            {
                double y=58+i*57;
                Row(right,labels[i],24,y,324,28,15).ToolTip=tips[i];
                var field=Box(right,360,y,130,28,"#141922",6,"#303844");
                field.Padding=new Thickness(28,0,28,0);
                values[i]=Inside(field,"",14,Ink.Hot,true,true);
                var s=controls[i]=Place(right,new Slider{Minimum=i==2?-75:0,Maximum=max[i],
                    TickFrequency=tick[i],SmallChange=tick[i],LargeChange=tick[i]*4,
                    IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,ToolTip=tips[i]},21,y+28,472,20);
                System.Windows.Automation.AutomationProperties.SetName(s,labels[i]);
                s.ValueChanged+=delegate{ChangeControls();};
                var decrease=Click(right,Icon("M0,6 H12",12),361,y+1,28,26,delegate{SetStep(s,-1);},false,true,"Уменьшить — "+labels[i]);
                var increase=Click(right,Icon(Cross,12),461,y+1,28,26,delegate{SetStep(s,1);},false,true,"Увеличить — "+labels[i]);
                decrease.Tag="StepLeft";increase.Tag="StepRight";
                decrease.Background=increase.Background=Ink.B("#212833");
                decrease.Foreground=increase.Foreground=Ink.B("#D9E1EB");
                s.MouseWheel+=delegate(object sender,MouseWheelEventArgs e){ SetStep(s,Math.Sign(e.Delta));e.Handled=true;};
            }
            Box(right,24,296,466,1,Ink.Border);
            reverse=Place(right,new CheckBox{Content="Инвертировать ось",FontSize=15},24,308,466,32);
            reverse.Checked+=delegate{ChangeControls();}; reverse.Unchecked+=delegate{ChangeControls();};
        }
        static void SetStep(Slider s,int sign)
        {
            s.Value=Math.Max(s.Minimum,Math.Min(s.Maximum,s.Value+sign*s.TickFrequency));
        }
        void SyncControls()
        {
            var p=cfg.Response;
            loading=true;
            controls[0].Value=p.Dead; controls[1].Value=p.Edge; controls[2].Value=p.Expo; controls[3].Value=p.Smooth;
            reverse.IsChecked=p.Inverted; curve.Shape=p; curve.InvalidateVisual();
            ChangeControls();
            loading=false;
        }
        void ChangeControls()
        {
            for(int i=0;i<4;i++)
                values[i].Text=controls[i].Value.ToString(i==2?"+0;−0;0":"0.#")+(i==3?" мс":" %");
            if(loading) return;
            var p=cfg.Response;
            p.Dead=controls[0].Value; p.Edge=controls[1].Value; p.Expo=controls[2].Value;
            p.Smooth=controls[3].Value; p.Inverted=reverse.IsChecked==true;
            Changed();
        }
        void UpdateHome()
        {
            if(selected!=0) return;
            var a=reading.Axis; var ok=a!=null;
            var f=reading.Frame;
            var device=f.Device;
            bool panel=f.Connected && device!=null && device.Axes.Length==0;
            art.Visibility=cfg.Stick?Visibility.Collapsed:Visibility.Visible;
            stickArt.Visibility=cfg.Stick?Visibility.Visible:Visibility.Collapsed;
            bool lever=cfg.Lever;
            meter.Lever=curve.Lever=lever;
            if(cfg.Stick)stickArt.Update(f,cfg.Axis,ok?reading.Input:Double.NaN,lever);
            axisHeading.Text=panel?"Панель":lever?"Ход рычага":cfg.Stick?"Входная ось":"Ход педалей";
            ((Border)titleAxis.Parent).Visibility=cfg.Stick?Visibility.Collapsed:Visibility.Visible;
            homeAxis.Visibility=cfg.Stick && !panel?Visibility.Visible:Visibility.Collapsed;
            if(cfg.Stick && homeAxesKey!=f.DeviceKey+"|"+cfg.Axis)
            {
                homeAxesKey=f.DeviceKey+"|"+cfg.Axis;
                loading=true;
                homeAxis.ItemsSource=device==null?f.Axes.Select(v=>v.Id).ToArray():device.Axes;
                homeAxis.SelectedItem=cfg.Axis;
                loading=false;
            }
            homeAxis.IsEnabled=f.Connected && !panel;
            calibrateHome.IsEnabled=!panel;
            curveCard.IsEnabled=settingsCard.IsEnabled=!panel;
            curveCard.Opacity=settingsCard.Opacity=panel?.4:1;
            titleAxis.Text=String.IsNullOrEmpty(cfg.Axis)?"—":cfg.Axis;
            percent.Text=ok?PositionPct(reading.Output,lever):"—";
            raw.Text=ok?PositionPct(reading.Input,lever):"—";
            processed.Text=ok?PositionPct(reading.Output,lever):"—";
            BeginDrawing(0,ok,reading.Input,reading.Output,reading.Input);
        }

        Canvas Dialog(string title,int h,int width=510)
        {
            shade.Children.Clear();
            shade.Visibility=Visibility.Visible;
            deviceButton.IsEnabled=updateButton.IsEnabled=false;
            for(int i=0;i<Children.Count-1;i++) Children[i].IsEnabled=false;
            var p=Panel(shade,(shade.Width-width)/2,(Height-h)/2,width,h);
            AnimateDialog(p);
            Text(p,title,28,21,448,21,Ink.Paper,true);return p;
        }
        void RestoreDialog(Border prior)
        {
            shade.Children.Clear();
            shade.Children.Add(prior);
            SetLeft(prior,(shade.Width-prior.Width)/2);
            SetTop(prior,(Height-prior.Height)/2);
            AnimateDialog((Canvas)prior.Child);
        }
        Action returnToDialog;
        internal void Dismiss()
        {
            if(returnToDialog!=null){var back=returnToDialog;returnToDialog=null;back();return;}
            updateCard=null;
            motionScan=null;deviceCard=null;
            shade.BeginAnimation(OpacityProperty,null);
            shade.Visibility=Visibility.Collapsed;
            shade.Children.Clear();
            for(int i=0;i<Children.Count-1;i++) Children[i].IsEnabled=true;
            UpdateLocks();
        }
        internal void Confirm(string title,string body,string yes,Action fn)
        {
            var p=Dialog(title,240);
            Text(p,body,28,65,452,15,Ink.Soft,false,false,TextAlignment.Left,94);
            var no=Click(p,"Отмена",176,170,126,42,Dismiss);
            Click(p,yes,312,170,168,42,delegate{ returnToDialog=null;Dismiss();fn(); },true);
            no.Focus();
        }
        internal void ProfileDialog(bool create)
        {
            var p=Dialog(create?"Новый профиль":"Изменить профиль",268);
            Row(p,"Название профиля",28,58,348,26,14,Ink.Soft);
            var count=Row(p,"",378,58,102,26,13,Ink.Muted,false,true,TextAlignment.Right);
            var name=Place(p,new TextBox{ Text=create?"":cfg.Selected.Name,FontSize=16,Foreground=Ink.B(Ink.Paper),
                Background=Ink.B(Ink.Back),BorderBrush=Ink.B(Ink.Grey),CaretBrush=Ink.B(Ink.Hot),BorderThickness=new Thickness(1),
                MaxLength=26,Padding=new Thickness(10,0,10,0),VerticalContentAlignment=VerticalAlignment.Center},28,91,452,44);
            AutomationProperties.SetName(name,"Название профиля");
            var error=Text(p,"",28,145,452,13,Ink.Soft,false,false,TextAlignment.Left,40);
            Action hint=delegate{
                count.Text=name.Text.Length+" / "+name.MaxLength;
                error.Foreground=Ink.B(Ink.Soft);
                error.Text=create?"Настройки будут скопированы из профиля «"+cfg.Selected.Name+"».":"";
            };
            name.TextChanged+=delegate{hint();};hint();
            if(!create && cfg.Profiles.Count>1)
            {
                Click(p,"Удалить",28,198,102,42,delegate{
                    var editor=(Border)p.Parent;
                    Confirm("Удалить профиль?","Профиль «"+cfg.Selected.Name+"» будет удалён. Общая калибровка сохранится.","Удалить",delegate{
                        cfg.Profiles.RemoveAt(cfg.Current);cfg.Current=0;SyncProfiles();Changed();});
                    returnToDialog=delegate{RestoreDialog(editor);name.Focus();};
                },false,true).Foreground=Ink.B("#FF927B");
            }
            Click(p,"Отмена",204,198,116,42,Dismiss);
            Action save=delegate
            {
                string key=name.Text.Trim();
                error.Foreground=Ink.B(Ink.Hot);
                if(key.Length<1 || key.Any(char.IsControl)){error.Text="Введите название профиля.";return;}
                if(cfg.Profiles.Any(pr=>(create || pr!=cfg.Selected) && String.Equals(pr.Name,key,StringComparison.OrdinalIgnoreCase)))
                {error.Text="Профиль с таким названием уже есть.";return;}
                if(create){cfg.Profiles.Add(cfg.Selected.Copy());cfg.Current=cfg.Profiles.Count-1;}
                cfg.Selected.Name=key;SyncProfiles();Changed();Dismiss();
            };
            Click(p,create?"Создать":"Сохранить",330,198,150,42,save,true);
            name.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter){save();e.Handled=true;}};
            name.Focus();name.SelectAll();
        }
    }
}
