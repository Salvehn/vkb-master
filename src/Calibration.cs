using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        internal Wizard wizard;
        internal ComboBox source,calMode;
        internal Button calFind;
        TextBlock calStep,calHeading,calGuide,calStatus,calValue,calNote,calMemory,calAxisHint;
        TextBlock[] stops=new TextBlock[3],stopLabels=new TextBlock[3];
        readonly Border[] calProgress=new Border[4],calTracks=new Border[4];
        const double SegmentWidth=146;
        Meter calMeter;
        PedalArt calArt;
        StickArt calStickArt;
        Canvas calModeRow;
        Button calNext,calCancel,calReset;
        string axesKey="";
        string wizardDevice,wizardAxis;
        bool wizardStick;
        void Calibration()
        {
            var c=pages[1];
            var left=Panel(c,0,0,660,568);
            var right=Panel(c,676,0,364,568);
            calStep=Text(left,"",28,24,602,13,Ink.Hot,true,true);
            calHeading=Text(left,"",28,54,602,26,Ink.Paper,true);
            calGuide=Text(left,"",28,100,602,16,Ink.Soft,false,false,TextAlignment.Left,54);
            calArt=Place(left,new PedalArt(),164,158,330,190);
            calStickArt=Place(left,new StickArt{Animate=animate,Visibility=Visibility.Collapsed},164,158,330,190);
            calMeter=Place(left,new Meter(),36,351,586,67);
            for(int i=0;i<calProgress.Length;i++)
            {
                double x=28+i*(SegmentWidth+6);
                calTracks[i]=Box(left,x,439,SegmentWidth,5,Ink.Grey,2.5);
                calProgress[i]=Box(left,x,439,0,5,Ink.Hot,2.5);
            }
            calStatus=Text(left,"",28,456,602,14,Ink.Soft);
            calCancel=Click(left,"Отменить",28,498,143,44,CancelCalibration);
            calNext=Click(left,"Начать",364,498,266,44,delegate {
                if(wizard==null) StartCalibration();
                else if(wizard.Step==4) ApplyCalibration();
            },true);
            Row(right,"Входная ось",24,16,182,38,20,Ink.Paper,true);
            calFind=Click(right,IconText(Aim,"Найти ось",16,6),214,16,124,38,ShowAxisMotion,false,false,"Найти ось");
            source=Combo(right,24,67,139,"Выберите ось для калибровки");
            source.SelectionChanged+=delegate
            {
                if(loading || source.SelectedIndex<0 || wizard!=null) return;
                string id=source.SelectedItem as string;
                if(id==null || cfg.Axis==id) return;
                ChooseAxis(id);
            };
            calValue=Row(right,"",171,67,167,38,15,Ink.Hot,true,true,TextAlignment.Right);
            calAxisHint=Text(right,"",24,116,314,14,Ink.Soft,false,false,TextAlignment.Left,64);
            calModeRow=Place(right,new Canvas{Visibility=Visibility.Collapsed},24,124,314,38);
            Row(calModeRow,"Режим",0,0,66,38,14,Ink.Soft);
            calMode=Combo(calModeRow,72,0,242,"Тип калибровки выбранной оси");
            calMode.ItemsSource=new[]{"С возвратом в центр","Рычаг без центра"};
            calMode.SelectionChanged+=delegate
            {
                if(loading || wizard!=null || !cfg.Stick || calMode.SelectedIndex<0 ||
                    String.IsNullOrEmpty(cfg.Axis) || !reading.Frame.Connected) return;
                bool lever=calMode.SelectedIndex==1;
                if(lever==cfg.Lever) return;
                cfg.Lever=lever;
                Changed(); UpdateCalibration();
            };
            Box(right,24,185,314,1,Ink.Grey);
            calMemory=Text(right,"",24,207,314,18,Ink.Paper,true);
            for(int i=0;i<3;i++)
            {
                double x=24+i*108;
                Box(right,x,249,98,76,Ink.Black,7);
                stopLabels[i]=Row(right,"",x,263,98,20,13,Ink.Soft,false,false,TextAlignment.Center);
                stops[i]=Row(right,"",x,287,98,24,18,Ink.Paper,true,true,TextAlignment.Center);
            }
            calNote=Text(right,"",24,343,314,14,Ink.Soft,false,false,TextAlignment.Left,55);
            calReset=Click(right,"Сбросить калибровку",24,405,314,40,delegate{
                string axis=cfg.Axis,device=cfg.BoundDevice;
                bool stick=cfg.Stick;
                var store=cfg.Cal;
                Confirm("Сбросить калибровку?","Для оси "+axis+" этого устройства во всех профилях снова будет использоваться исходный диапазон USB. Настройки отклика сохранятся.","Сбросить",delegate{
                    var now=engine.Last;
                    if(cfg.BoundDevice!=device || cfg.Stick!=stick || cfg.Axis!=axis || cfg.Cal!=store ||
                        !now.Frame.Connected || now.Axis==null || now.Axis.Id!=axis ||
                        (now.Frame.Device!=null && now.Frame.DeviceKey!=device))
                    {
                        Notice("Устройство или ось изменились. Сброс отменён.");
                        return;
                    }
                    engine.Stop();store.Remove(axis);Changed();UpdateCalibration();
                });
            });
            Box(right,24,465,314,1,Ink.Grey);
            Text(right,"Калибровка общая для всех профилей. Хранится на этом ПК. Память устройства не меняется.",24,481,314,14,Ink.Soft,false,false,TextAlignment.Left,76);
        }
        bool IsPanel {get{return reading.Frame.Connected && reading.Frame.Device!=null && reading.Frame.Device.Axes.Length==0;}}
        void UpdateLocks()
        {
            if(shade!=null && shade.Visibility==Visibility.Visible)return;
            bool free=wizard==null;
            deviceButton.IsEnabled=updateButton.IsEnabled=free;
            profiles.IsEnabled=edit.IsEnabled=add.IsEnabled=free && !IsPanel;
            source.IsEnabled=free && reading.Frame.Connected && source.Items.Count>0;
            calFind.IsEnabled=source.IsEnabled && reading.Frame.Axes.Length>0;
            calMode.IsEnabled=source.IsEnabled && cfg.Stick && source.SelectedIndex>=0;
            for(int i=0;i<4;i++) tabs[i].IsEnabled=IsPanel?i==2:free || i==1;
        }
        internal void StartCalibration()
        {
            if(wizard!=null || !reading.Frame.Connected || reading.Axis==null || reading.Axis.Id!=cfg.Axis ||
                (reading.Frame.Device!=null && reading.Frame.DeviceKey!=cfg.BoundDevice)) return;
            noticeUntil=0;
            wizardDevice=cfg.BoundDevice;wizardAxis=cfg.Axis;wizardStick=cfg.Stick;
            engine.Stop(); wizard=new Wizard(reading.Axis,cfg.Stick && cfg.Lever);
            UpdateLocks(); UpdateCalibration();
        }
        internal void CancelCalibration()
        {
            wizard=null; UpdateLocks();UpdateCalibration();
        }
        internal void ApplyCalibration()
        {
            var a=reading.Axis;
            if(wizard==null || wizard.Step!=4 || !WizardMatches(reading) || !WizardMatches(engine.Last) || !wizard.Result.Valid(a)) return;
            cfg.Cal[cfg.Axis]=wizard.Result; Changed(); SaveNow(); CancelCalibration();
            if(!dirty) Notice("Калибровка сохранена для оси "+cfg.Axis);
            Go(0);
        }
        bool WizardMatches(Reading sample)
        {
            return sample.Frame.Connected && sample.Axis!=null && sample.Axis.Id==wizardAxis &&
                cfg.Axis==wizardAxis && cfg.BoundDevice==wizardDevice && cfg.Stick==wizardStick &&
                (sample.Frame.Device==null || sample.Frame.DeviceKey==wizardDevice) &&
                sample.Axis.Minimum==wizard.Result.Low && sample.Axis.Maximum==wizard.Result.High;
        }
        void CalibrationPrompt(int k,bool lever)
        {
            if(k==4)
            {
                calHeading.Text="Проверьте результат";
                calGuide.Text=cfg.Stick?
                    "Проведите ось от упора до упора. Проверьте диапазон и сохраните калибровку или нажмите «Отменить».":
                    "Подвигайте педалями. Сверьте три значения справа и сохраните калибровку. При необходимости нажмите «Отменить» и повторите.";
            }
            else if(lever)
            {
                calHeading.Text=k<0?"Калибровка рычага":k==0?"Установите минимум":"Установите максимум";
                calGuide.Text=k<0?"Установите рычаг на минимум и нажмите «Начать». Мастер измерит оба упора и вычислит середину хода.":
                    k==0?"Удерживайте рычаг в положении минимума до перехода к следующему шагу.":
                    "Переведите рычаг до противоположного упора и удерживайте, пока шкала не заполнится.";
            }
            else if(cfg.Stick)
            {
                calHeading.Text=k<0?"Калибровка джойстика":k==0?"Отпустите ручку":
                    k==1?"Первый упор":k==2?"Противоположный упор":"Вернитесь в центр";
                calGuide.Text=k<0?"Отпустите ручку и нажмите «Начать». Затем по очереди отклоните выбранную ось в обе стороны до упора.":
                    k==0?"Оставьте ручку в нейтральном положении на одну секунду. Мастер запомнит центр.":
                    k==1?(cfg.Axis=="X"?"Отклоните ручку влево":cfg.Axis=="Y"?"Отклоните ручку вперёд":"Переведите ось в сторону минимума")+
                        " до упора и удерживайте до следующего шага.":
                    k==2?"Переведите ручку до противоположного упора и удерживайте, пока шкала не заполнится.":
                    "Отпустите ручку и дождитесь её возвращения в нейтральное положение.";
            }
            else
            {
                calHeading.Text=k<0?"Калибровка педалей":k==0?"Отпустите педали":
                    k==1?"Нажмите левую педаль":k==2?"Нажмите правую педаль":"Вернитесь в центр";
                calGuide.Text=k<0?"Уберите ноги с педалей и нажмите «Начать». Затем по очереди нажмите левую и правую педаль до упора. Мастер сам запомнит положения.":
                    k==0?"Не нажимайте педали одну секунду. Мастер запомнит центр.":
                    k==1?"Плавно дойдите до левого упора и удерживайте педаль до перехода к следующему шагу.":
                    k==2?"Плавно дойдите до правого упора и удерживайте педаль, пока шкала не заполнится.":
                    "Уберите ноги с педалей. Проверьте, что механизм свободно возвращается в центр.";
            }
        }
        void UpdateCalibration()
        {
            if(selected!=1) return;
            var a=reading.Axis;
            var frame=reading.Frame;
            bool valid=frame.Connected && a!=null && a.Id==cfg.Axis &&
                (frame.Device==null || frame.DeviceKey==cfg.BoundDevice);
            // A sparse HID report can omit an axis while it is stationary.
            string[] available=frame.Device!=null?frame.Device.Axes:frame.Axes.Select(v=>v.Id).ToArray();
            string key=String.Join("|",available);
            bool wasLoading=loading;
            loading=true;
            try
            {
                if(key!=axesKey)
                {
                    axesKey=key;
                    source.ItemsSource=available;
                }
                if((source.SelectedItem as string)!=cfg.Axis)source.SelectedIndex=Array.IndexOf(available,cfg.Axis);
                calMode.SelectedIndex=cfg.Lever?1:0;
            }
            finally {loading=wasLoading;}
            if(wizard!=null && !WizardMatches(reading))
            {
                wizard=null;Notice("Сигнал оси изменился или пропал. Измерения отменены.");
            }
            UpdateLocks();
            calValue.Text=valid?a.Value+" / "+a.Maximum:"—";
            double rawX=valid?Limits.Defaults(a).Normalize(a.Value):0;
            if(wizard!=null) wizard.Feed(a,frame.Sequence,time.ElapsedMilliseconds);
            int k=wizard==null?-1:wizard.Step;
            bool lever=wizard!=null?wizard.Lever:cfg.Stick && cfg.Lever;
            int count=lever?2:4;
            Limits limits=wizard!=null?wizard.Result:valid?cfg.GetLimits(a):null;
            double requested=k==1?-1:k==2?1:k==0 || k==3?0:valid?limits.Normalize(a.Value):0;
            calArt.Visibility=cfg.Stick?Visibility.Collapsed:Visibility.Visible;
            calStickArt.Visibility=cfg.Stick?Visibility.Visible:Visibility.Collapsed;
            calMeter.Lever=lever;
            if(cfg.Stick)calStickArt.Update(frame,cfg.Axis,!valid?Double.NaN:k==4?limits.Normalize(a.Value):rawX,lever);
            BeginDrawing(1,valid,rawX,k==4?limits.Normalize(a.Value):rawX,requested);
            calStep.Text=k<0?"ПЕРЕД НАЧАЛОМ":k==4?"ПРОВЕРКА":"ШАГ "+(k+1)+" ИЗ "+count;
            CalibrationPrompt(k,lever);
            bool showMode=cfg.Stick && k<0 && frame.Connected && source.SelectedIndex>=0;
            calModeRow.Visibility=showMode?Visibility.Visible:Visibility.Collapsed;
            calAxisHint.Visibility=showMode?Visibility.Collapsed:Visibility.Visible;
            calAxisHint.Text=!frame.Connected?"Подключите устройство VKB по USB или выберите его в разделе «Устройства».":
                available.Length==0?"На устройстве нет доступных осей.":
                source.SelectedIndex<0?"Выберите ось в списке или нажмите «Найти ось» и подвигайте нужным органом управления.":
                k<0?"Нажмите педаль и проверьте, меняется ли число справа. Для поиска по движению нажмите «Найти ось».":
                "Число справа показывает исходный сигнал USB с оси "+cfg.Axis+".";
            double width=lever?SegmentWidth*2+6:SegmentWidth;
            for(int i=0;i<calProgress.Length;i++)
            {
                calTracks[i].Visibility=calProgress[i].Visibility=i<count?Visibility.Visible:Visibility.Collapsed;
                if(i>=count)continue;
                double x=28+i*(width+6);
                SetLeft(calTracks[i],x);SetLeft(calProgress[i],x);
                calTracks[i].Width=width;
                calProgress[i].Width=width*(i<k?1:i==k?wizard.Progress:0);
            }
            calStatus.Text=k<0?(valid?(engine.Active?"На время калибровки вывод vJoy отключится.":
                cfg.Stick?"Проверьте входную ось и выберите режим калибровки.":"Для начала убедитесь, что выбрана ось педалей."):
                !frame.Connected?frame.Status:available.Length==0?"Нет доступных осей.":source.SelectedIndex<0?
                    "Выберите входную ось справа.":"Ожидание сигнала с оси "+cfg.Axis+"."):
                k==4?"Положение после калибровки     "+PositionPct(limits.Normalize(a.Value),lever):
                wizard.Hint.Length>0?wizard.Hint:"Удерживайте положение…";
            calNext.IsEnabled=valid && (k<0 || k==4);
            calNext.Content=k<0?"Начать":k==4?"Сохранить калибровку":"Измерение…";
            calCancel.Visibility=k<0?Visibility.Collapsed:Visibility.Visible;
            calMemory.Text=k<0?"Текущий диапазон":"Новые значения";
            stopLabels[0].Text=cfg.Stick?"Минимум":"Левая";
            stopLabels[1].Text=lever?"Середина":"Центр";
            stopLabels[2].Text=cfg.Stick?"Максимум":"Правая";
            stops[0].Text=valid && (k<0 || k>=(lever?1:2))?limits.Left.ToString():"—";
            stops[1].Text=valid && (k<0 || k>=(lever?4:1))?limits.Mid.ToString():"—";
            stops[2].Text=valid && (k<0 || k>=(lever?4:3))?limits.Right.ToString():"—";
            bool custom=valid && !String.IsNullOrEmpty(limits.Date);
            calReset.IsEnabled=custom && k<0;
            bool shortTravel=k==4 && Math.Abs(limits.Right-(double)limits.Left)<.65*(limits.High-(double)limits.Low);
            calNote.Foreground=Ink.B(shortTravel?Ink.Hot:Ink.Soft);
            calNote.Text=shortTravel?"Малый ход. Проверьте, достигнуты ли оба упора.":k>=0?"Измерения ещё не сохранены.":!valid?"Нет данных":custom?"Измерено   "+limits.Date:"Исходный диапазон USB";
        }
    }
}
