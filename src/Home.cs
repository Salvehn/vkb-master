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
        TextBlock percent, raw, processed, titleAxis;
        internal Plot curve;
        internal Slider[] controls=new Slider[4];
        TextBlock[] values=new TextBlock[4];
        CheckBox reverse;
        static string Pct(double x)
        {
            return (Math.Abs(x)<.0005 ? "0,0" : (x*100).ToString("+0.0;−0.0;0.0"))+" %";
        }
        void Home()
        {
            var c=pages[0];
            var top=Panel(c,0,0,Body,196);
            var artBack=Box(top,1,1,383,192,Ink.Clear,13);
            artBack.Background=new RadialGradientBrush(Color.FromRgb(53,63,76),Color.FromRgb(27,32,40)){RadiusX=.52,RadiusY=.68};
            art=Place(top,new PedalArt(),15,2,352,190);
            Box(top,382,22,1,150,Ink.Grey);
            Text(top,"Ход педалей",411,20,164,20,Ink.Paper,true);
            Box(top,557,23,49,25,"#2B3440",6);
            titleAxis=Text(top,"Rx",557,26,49,13,"#D7DFE9",true,true,TextAlignment.Center);
            percent=Text(top,"—",746,10,261,32,Ink.Hot,true,true,TextAlignment.Right);
            meter=Place(top,new Meter(),401,63,616,66);
            Box(top,414,156,8,8,"#E5EBF2",4);
            raw=Text(top,"",430,149,169,14,Ink.Soft);
            Box(top,597,156,8,8,Ink.Hot,4);
            processed=Text(top,"",613,149,193,14,Ink.Soft);
            var b=Click(top,IconText(Aim,"Калибровать"),831,139,176,41,delegate{Go(1);},true);
            AutomationProperties.SetName(b,"Калибровать");
            var left=Panel(c,0,212,508,356);
            Text(left,"Кривая отклика",24,18,270,20,Ink.Paper,true);
            Text(left,"Вход → Выход, %",277,24,204,13,Ink.Soft,false,false,TextAlignment.Right);
            curve=Place(left,new Plot(),16,59,469,242);
            for(int i=0;i<3;i++) Box(left,67+i*8,324,5,1.5,Ink.Soft);
            Text(left,"Линейная",100,314,119,14,Ink.Soft);
            Box(left,263,323,25,3,Ink.Hot,2);
            Text(left,"Ваш профиль",298,314,169,14,Ink.Soft);
            var right=Panel(c,524,212,516,356);
            Text(right,"Параметры оси",24,18,276,20,Ink.Paper,true);
            var reset=Click(right,IconText("M2,9 A8,8 0 1 1 5,16 M2,2 V9 H9","Сбросить"),376,14,121,36,delegate {
                Confirm("Сбросить отклик?","Для профиля «"+cfg.Selected.Name+"» будут восстановлены исходные параметры. Калибровка сохранится.","Сбросить",delegate{
                    cfg.Profiles[cfg.Current]=new Profile{Name=cfg.Selected.Name}; SyncControls();Changed();});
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
                double y=61+i*57;
                Text(right,labels[i],25,y,336,15).ToolTip=tips[i];
                Box(right,360,y-3,130,27,"#141922",6,"#303844");
                values[i]=Text(right,"",390,y,70,14,Ink.Hot,true,true,TextAlignment.Center);
                var s=controls[i]=Place(right,new Slider{Minimum=i==2?-75:0,Maximum=max[i],
                    TickFrequency=tick[i],SmallChange=tick[i],LargeChange=tick[i]*4,
                    IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,ToolTip=tips[i]},22,y+22,470,23);
                System.Windows.Automation.AutomationProperties.SetName(s,labels[i]);
                s.ValueChanged+=delegate{ChangeControls();};
                var decrease=Click(right,Icon("M0,6 H12",12),361,y-2,28,25,delegate{SetStep(s,-1);},false,true,"Уменьшить — "+labels[i]);
                var increase=Click(right,Icon(Cross,12),461,y-2,28,25,delegate{SetStep(s,1);},false,true,"Увеличить — "+labels[i]);
                decrease.Tag="StepLeft";increase.Tag="StepRight";
                decrease.Background=increase.Background=Ink.B("#212833");
                decrease.Foreground=increase.Foreground=Ink.B("#D9E1EB");
                s.MouseWheel+=delegate(object sender,MouseWheelEventArgs e){ SetStep(s,Math.Sign(e.Delta));e.Handled=true;};
            }
            Box(right,25,296,465,1,Ink.Border);
            reverse=Place(right,new CheckBox{Content="Инвертировать ось",FontSize=15},25,308,463,32);
            reverse.Checked+=delegate{ChangeControls();}; reverse.Unchecked+=delegate{ChangeControls();};
        }
        static void SetStep(Slider s,int sign)
        {
            s.Value=Math.Max(s.Minimum,Math.Min(s.Maximum,s.Value+sign*s.TickFrequency));
        }
        void SyncControls()
        {
            var p=cfg.Selected;
            loading=true;
            controls[0].Value=p.Dead; controls[1].Value=p.Edge; controls[2].Value=p.Expo; controls[3].Value=p.Smooth;
            reverse.IsChecked=p.Inverted; curve.Shape=p; curve.InvalidateVisual();
            ChangeControls();
            loading=false;
        }
        void ChangeControls()
        {
            for(int i=0;i<4;i++)
                values[i].Text=(i==2 && controls[i].Value>0?"+":"")+controls[i].Value.ToString("0.#")+(i==3?" мс":" %");
            if(loading) return;
            var p=cfg.Selected;
            p.Dead=controls[0].Value; p.Edge=controls[1].Value; p.Expo=controls[2].Value;
            p.Smooth=controls[3].Value; p.Inverted=reverse.IsChecked==true;
            Changed();
        }
        void UpdateHome()
        {
            if(selected!=0) return;
            var a=reading.Axis; var ok=a!=null;
            titleAxis.Text=cfg.Axis;
            percent.Text=ok?Pct(reading.Output):"—";
            raw.Text="Вход    "+(ok?Pct(reading.Input):"—");
            processed.Text="Выход    "+(ok?Pct(reading.Output):"—");
            BeginDrawing(0,ok,reading.Input,reading.Output,reading.Input);
        }

        Canvas Dialog(string title,int h)
        {
            shade.Children.Clear();
            shade.Visibility=Visibility.Visible;
            updateButton.IsEnabled=false;
            for(int i=0;i<Children.Count-1;i++) Children[i].IsEnabled=false;
            var p=Panel(shade,(W-510)/2,(H-h)/2,510,h);
            AnimateDialog(p);
            Text(p,title,28,21,448,21,Ink.Paper,true);return p;
        }
        internal void Dismiss()
        {
            updateCard=null;
            shade.BeginAnimation(OpacityProperty,null);
            shade.Visibility=Visibility.Collapsed;
            shade.Children.Clear();
            for(int i=0;i<Children.Count-1;i++) Children[i].IsEnabled=true;
            UpdateLocks();
        }
        internal void Confirm(string title,string body,string yes,Action fn)
        {
            var p=Dialog(title,255);
            Text(p,body,28,65,451,15,Ink.Soft,false,false,TextAlignment.Left,109);
            var no=Click(p,"Отмена",175,190,126,40,Dismiss);
            Click(p,yes,312,190,168,40,delegate{Dismiss();fn();},true);
            no.Focus();
        }
        internal void ProfileDialog(bool create)
        {
            var p=Dialog(create?"Новый профиль":"Изменить профиль",259);
            Text(p,create?"Копия настроек профиля «"+cfg.Selected.Name+"»":"Название профиля",28,63,454,14,Ink.Soft);
            var name=Place(p,new TextBox{ Text=create?"":cfg.Selected.Name,FontSize=16,Foreground=Ink.B(Ink.Paper),
                Background=Ink.B(Ink.Back),BorderBrush=Ink.B(Ink.Grey),CaretBrush=Ink.B(Ink.Hot),BorderThickness=new Thickness(1),
                MaxLength=26,Padding=new Thickness(10,8,10,6)},28,91,452,43);
            var error=Text(p,"",28,144,452,13,Ink.Hot);
            if(!create && cfg.Profiles.Count>1)
            {
                Click(p,"Удалить",26,192,102,40,delegate{
                    Confirm("Удалить профиль?","Профиль «"+cfg.Selected.Name+"» будет удалён. Общая калибровка сохранится.","Удалить",delegate{
                        cfg.Profiles.RemoveAt(cfg.Current);cfg.Current=0;SyncProfiles();Changed();});
                },false,true).Foreground=Ink.B("#FF927B");
            }
            Click(p,"Отмена",204,192,115,40,Dismiss);
            Action save=delegate
            {
                string key=name.Text.Trim();
                if(key.Length<1 || key.Any(char.IsControl)){error.Text="Введите название профиля.";return;}
                if(cfg.Profiles.Any(pr=>(create || pr!=cfg.Selected) && String.Equals(pr.Name,key,StringComparison.OrdinalIgnoreCase)))
                {error.Text="Профиль с таким названием уже есть.";return;}
                if(create){cfg.Profiles.Add(cfg.Selected.Copy());cfg.Current=cfg.Profiles.Count-1;}
                cfg.Selected.Name=key;SyncProfiles();Changed();Dismiss();
            };
            Click(p,create?"Создать":"Сохранить",330,192,150,40,save,true);
            name.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter){save();e.Handled=true;}};
            name.Focus();name.SelectAll();
        }
    }
}
