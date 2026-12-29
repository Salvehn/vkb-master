using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        internal Wizard wizard;
        internal ComboBox source;
        TextBlock calStep,calHeading,calGuide,calStatus,calValue,calNote,calMemory,calAxisHint;
        TextBlock[] stops=new TextBlock[3];
        readonly Border[] calProgress=new Border[4];
        const double SegmentWidth=146;
        Meter calMeter;
        PedalArt calArt;
        Button calNext,calCancel,calReset;
        string axesKey="";
        void Calibration()
        {
            var c=pages[1];
            var left=Panel(c,0,0,660,568);
            var right=Panel(c,676,0,364,568);
            calStep=Text(left,"",28,24,602,13,Ink.Hot,true,true);
            calHeading=Text(left,"",28,54,602,26,Ink.Paper,true);
            calGuide=Text(left,"",28,100,602,16,Ink.Soft,false,false,TextAlignment.Left,54);
            calArt=Place(left,new PedalArt(),164,158,330,190);
            calMeter=Place(left,new Meter(),36,351,586,67);
            for(int i=0;i<calProgress.Length;i++)
            {
                double x=28+i*(SegmentWidth+6);
                Box(left,x,439,SegmentWidth,5,Ink.Grey,2.5);
                calProgress[i]=Box(left,x,439,0,5,Ink.Hot,2.5);
            }
            calStatus=Text(left,"",28,456,602,14,Ink.Soft);
            calCancel=Click(left,"Отменить",28,498,143,44,CancelCalibration);
            calNext=Click(left,"Начать",364,498,266,44,delegate {
                if(wizard==null) StartCalibration();
                else if(wizard.Step==4) ApplyCalibration();
            },true);
            Text(right,"Входная ось",24,23,200,20,Ink.Paper,true);
            source=Combo(right,24,67,139,"Выберите ось, которая меняется при движении педалей");
            source.SelectionChanged+=delegate
            {
                if(loading || source.SelectedIndex<0 || wizard!=null) return;
                string id=source.SelectedItem as string;
                if(id==null || cfg.Axis==id) return;
                cfg.Axis=id;engine.Stop();timeline.Clear();Changed(); UpdateCalibration();
            };
            calValue=Row(right,"",171,67,167,38,15,Ink.Hot,true,true,TextAlignment.Right);
            calAxisHint=Text(right,"",24,116,314,14,Ink.Soft,false,false,TextAlignment.Left,64);
            Box(right,24,185,314,1,Ink.Grey);
            calMemory=Text(right,"",24,207,314,18,Ink.Paper,true);
            string[] labels={"Левая","Центр","Правая"};
            for(int i=0;i<3;i++)
            {
                double x=24+i*108;
                Box(right,x,249,98,76,Ink.Black,7);
                Row(right,labels[i],x,263,98,20,13,Ink.Soft,false,false,TextAlignment.Center);
                stops[i]=Row(right,"",x,287,98,24,18,Ink.Paper,true,true,TextAlignment.Center);
            }
            calNote=Text(right,"",24,343,314,14,Ink.Soft,false,false,TextAlignment.Left,55);
            calReset=Click(right,"Сбросить калибровку",24,405,314,40,delegate{
                Confirm("Сбросить калибровку?","Для оси "+cfg.Axis+" во всех профилях снова будет использоваться исходный диапазон USB. Настройки отклика сохранятся.","Сбросить",delegate{
                    engine.Stop();cfg.Cal.Remove(cfg.Axis);Changed();UpdateCalibration();
                });
            });
            Box(right,24,465,314,1,Ink.Grey);
            Text(right,"Калибровка общая для всех профилей. Хранится на этом ПК. Память педалей не меняется.",24,481,314,14,Ink.Soft,false,false,TextAlignment.Left,76);
        }
        void UpdateLocks()
        {
            if(shade!=null && shade.Visibility==Visibility.Visible)return;
            bool free=wizard==null;
            updateButton.IsEnabled=free;
            profiles.IsEnabled=edit.IsEnabled=add.IsEnabled=free;
            source.IsEnabled=free && reading.Frame.Connected;
            for(int i=0;i<4;i++) tabs[i].IsEnabled=free || i==1;
        }
        internal void StartCalibration()
        {
            if(reading.Axis==null || reading.Axis.Id!=cfg.Axis) return;
            noticeUntil=0;
            engine.Stop(); wizard=new Wizard(reading.Axis);
            UpdateLocks(); UpdateCalibration();
        }
        internal void CancelCalibration()
        {
            wizard=null; UpdateLocks();UpdateCalibration();
        }
        internal void ApplyCalibration()
        {
            var a=reading.Axis;
            if(wizard==null || wizard.Step!=4 || a==null || !wizard.Result.Valid(a)) return;
            cfg.Cal[cfg.Axis]=wizard.Result; Changed(); SaveNow(); CancelCalibration();
            if(!dirty) Notice("Калибровка сохранена для оси "+cfg.Axis);
            Go(0);
        }
        void UpdateCalibration()
        {
            if(selected!=1) return;
            var a=reading.Axis;
            bool valid=a!=null && a.Id==cfg.Axis;
            var available=reading.Frame.Axes;
            string key=String.Join("|",available.Select(v=>v.Id));
            if(key!=axesKey)
            {
                axesKey=key;loading=true;
                source.ItemsSource=available.Select(s=>s.Id).ToArray();
                source.SelectedItem=cfg.Axis;loading=false;
            }
            if(wizard!=null && !valid)
            {
                wizard=null;Notice("Связь потеряна. Измерения отменены.");
            }
            UpdateLocks();
            calValue.Text=valid?a.Value+" / "+a.Maximum:"—";
            double rawX=valid?Limits.Defaults(a).Normalize(a.Value):0;
            if(wizard!=null) wizard.Feed(a,reading.Frame.Sequence,time.ElapsedMilliseconds);
            int k=wizard==null?-1:wizard.Step;
            Limits limits=wizard!=null?wizard.Result:valid?cfg.GetLimits(a):null;
            double requested=k==1?-1:k==2?1:k==0 || k==3?0:valid?limits.Normalize(a.Value):0;
            BeginDrawing(1,valid,rawX,k==4?limits.Normalize(a.Value):rawX,requested);
            calStep.Text=k<0?"ПЕРЕД НАЧАЛОМ":k==4?"ПРОВЕРКА":"ШАГ "+(k+1)+" ИЗ 4";
            string[] titles={"Калибровка педалей","Отпустите педали","Нажмите левую педаль","Нажмите правую педаль","Вернитесь в центр","Проверьте результат"};
            string[] guides={
                "Уберите ноги с педалей и нажмите «Начать». Затем по очереди нажмите левую и правую педаль до упора. Мастер сам запомнит положения.",
                "Не нажимайте педали одну секунду. Мастер запомнит центр.",
                "Плавно дойдите до левого упора и удерживайте педаль до перехода к следующему шагу.",
                "Плавно дойдите до правого упора и удерживайте педаль, пока шкала не заполнится.",
                "Уберите ноги с педалей. Проверьте, что механизм свободно возвращается в центр.",
                "Подвигайте педалями. Сверьте три значения справа и сохраните калибровку. При необходимости нажмите «Отменить» и повторите."};
            calHeading.Text=titles[k+1];calGuide.Text=guides[k+1];
            calAxisHint.Text=!reading.Frame.Connected?"Подключите педали по USB. Доступные оси появятся в списке.":
                k<0?"Для Mk.IV начните с Rx. Нажмите педаль и проверьте, меняется ли число справа.":
                "Число справа показывает исходный сигнал USB с оси "+cfg.Axis+".";
            for(int i=0;i<calProgress.Length;i++)
                calProgress[i].Width=SegmentWidth*(i<k?1:i==k?wizard.Progress:0);
            calStatus.Text=k<0?(valid?(engine.Active?"На время калибровки вывод vJoy отключится.":"Для начала убедитесь, что выбрана ось педалей."):
                reading.Frame.Connected?"Выберите входную ось справа.":reading.Frame.Status):
                k==4?"Положение после калибровки     "+Pct(limits.Normalize(a.Value)):
                wizard.Hint.Length>0?wizard.Hint:"Удерживайте положение…";
            calNext.IsEnabled=valid && (k<0 || k==4);
            calNext.Content=k<0?"Начать":k==4?"Сохранить калибровку":"Измерение…";
            calCancel.Visibility=k<0?Visibility.Collapsed:Visibility.Visible;
            calMemory.Text=k<0?"Текущий диапазон":"Новые значения";
            stops[0].Text=valid && (k<0 || k>=2)?limits.Left.ToString():"—";
            stops[1].Text=valid && (k<0 || k>=1)?limits.Mid.ToString():"—";
            stops[2].Text=valid && (k<0 || k>=3)?limits.Right.ToString():"—";
            bool custom=valid && !String.IsNullOrEmpty(limits.Date);
            calReset.IsEnabled=custom && k<0;
            bool shortTravel=k==4 && Math.Abs(limits.Right-limits.Left)<.65*(limits.High-limits.Low);
            calNote.Foreground=Ink.B(shortTravel?Ink.Hot:Ink.Soft);
            calNote.Text=shortTravel?"Малый ход. Убедитесь, что нажимали педали до упора.":k>=0?"Измерения ещё не сохранены.":!valid?"Нет данных":custom?"Измерено   "+limits.Date:"Исходный диапазон USB";
        }
    }
}
