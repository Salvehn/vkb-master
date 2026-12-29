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
            calCancel=Click(left,L.T("Отменить","Cancel"),28,498,143,44,CancelCalibration);
            calNext=Click(left,L.T("Начать","Start"),364,498,266,44,delegate {
                if(wizard==null) StartCalibration();
                else if(wizard.Step==4) ApplyCalibration();
            },true);
            Row(right,L.T("Входная ось","Input axis"),24,16,182,38,20,Ink.Paper,true);
            calFind=Click(right,IconText(Aim,L.T("Найти ось","Find axis"),16,6),214,16,124,38,ShowAxisMotion,false,false,L.T("Найти ось","Find axis"));
            source=Combo(right,24,67,139,L.T("Выберите ось для калибровки","Select an axis to calibrate"));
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
            Row(calModeRow,L.T("Режим","Mode"),0,0,66,38,14,Ink.Soft);
            calMode=Combo(calModeRow,72,0,242,L.T("Тип калибровки выбранной оси","Axis calibration mode"));
            calMode.ItemsSource=new[]{L.T("С возвратом в центр","Self-centering"),L.T("Рычаг без центра","Uncentered lever")};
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
            calReset=Click(right,L.T("Сбросить калибровку","Reset calibration"),24,405,314,40,delegate{
                string axis=cfg.Axis,device=cfg.BoundDevice;
                bool stick=cfg.Stick;
                var store=cfg.Cal;
                Confirm(L.T("Сбросить калибровку?","Reset calibration?"),L.T("Для оси ","Axis ")+axis+L.T(" этого устройства во всех профилях снова будет использоваться исходный диапазон USB. Настройки отклика сохранятся."," on this device will use the default USB range in all profiles. Response settings will stay the same."),L.T("Сбросить","Reset"),delegate{
                    var now=engine.Last;
                    if(cfg.BoundDevice!=device || cfg.Stick!=stick || cfg.Axis!=axis || cfg.Cal!=store ||
                        !now.Frame.Connected || now.Axis==null || now.Axis.Id!=axis ||
                        (now.Frame.Device!=null && now.Frame.DeviceKey!=device))
                    {
                        Notice(L.T("Устройство или ось изменились. Сброс отменён.","Device or axis changed. Reset canceled."));
                        return;
                    }
                    engine.Stop();store.Remove(axis);Changed();UpdateCalibration();
                });
            });
            Box(right,24,465,314,1,Ink.Grey);
            Text(right,L.T("Калибровка общая для всех профилей. Хранится на этом ПК. Память устройства не меняется.","Calibration applies to all profiles on this PC. Device memory stays unchanged."),24,481,314,14,Ink.Soft,false,false,TextAlignment.Left,76);
        }
        bool IsPanel {get{return reading.Frame.Connected && reading.Frame.Device!=null && reading.Frame.Device.Axes.Length==0;}}
        void UpdateLocks()
        {
            if(shade!=null && shade.Visibility==Visibility.Visible)return;
            bool free=wizard==null;
            languageButton.IsEnabled=deviceButton.IsEnabled=updateButton.IsEnabled=free;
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
            if(!dirty) Notice(L.T("Калибровка сохранена для оси ","Calibration saved for axis ")+cfg.Axis);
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
                calHeading.Text=L.T("Проверьте результат","Check the result");
                calGuide.Text=cfg.Stick?
                    L.T("Проведите ось от упора до упора. Проверьте диапазон и сохраните калибровку или нажмите «Отменить».","Move the axis through its full range. Check the limits, then save or click Cancel."):
                    L.T("Подвигайте педалями. Сверьте три значения справа и сохраните калибровку. При необходимости нажмите «Отменить» и повторите.","Move the pedals. Check the three values on the right, then save the calibration. To try again, click Cancel.");
            }
            else if(lever)
            {
                calHeading.Text=k<0?L.T("Калибровка рычага","Lever calibration"):k==0?L.T("Установите минимум","Set the minimum"):L.T("Установите максимум","Set the maximum");
                calGuide.Text=k<0?L.T("Установите рычаг на минимум и нажмите «Начать». Мастер измерит оба упора и вычислит середину хода.","Set the lever to minimum and click Start. The wizard measures both stops and finds the midpoint."):
                    k==0?L.T("Удерживайте рычаг в положении минимума до перехода к следующему шагу.","Hold the lever at minimum until the next step."):
                    L.T("Переведите рычаг до противоположного упора и удерживайте, пока шкала не заполнится.","Move the lever to the other stop and hold it until the bar fills.");
            }
            else if(cfg.Stick)
            {
                calHeading.Text=k<0?L.T("Калибровка джойстика","Joystick calibration"):k==0?L.T("Отпустите ручку","Release stick"):
                    k==1?L.T("Первый упор","First stop"):k==2?L.T("Противоположный упор","Opposite stop"):L.T("Вернитесь в центр","Return to center");
                calGuide.Text=k<0?L.T("Отпустите ручку и нажмите «Начать». Затем по очереди отклоните выбранную ось в обе стороны до упора.","Release the stick and click Start. Then move the selected axis to each stop in turn."):
                    k==0?L.T("Оставьте ручку в нейтральном положении на одну секунду. Мастер запомнит центр.","Leave the stick at rest for one second to record the center."):
                    k==1?(cfg.Axis=="X"?L.T("Отклоните ручку влево","Move fully left"):cfg.Axis=="Y"?L.T("Отклоните ручку вперёд","Push fully forward"):L.T("Переведите ось в сторону минимума","Move the axis to its minimum"))+
                        L.T(" до упора и удерживайте до следующего шага."," and hold until the next step."):
                    k==2?L.T("Переведите ручку до противоположного упора и удерживайте, пока шкала не заполнится.","Move the stick to the other stop and hold it until the bar fills."):
                    L.T("Отпустите ручку и дождитесь её возвращения в нейтральное положение.","Release the stick and wait for it to return to center.");
            }
            else
            {
                calHeading.Text=k<0?L.T("Калибровка педалей","Pedal calibration"):k==0?L.T("Отпустите педали","Release pedals"):
                    k==1?L.T("Нажмите левую педаль","Press the left pedal"):k==2?L.T("Нажмите правую педаль","Press the right pedal"):L.T("Вернитесь в центр","Return to center");
                calGuide.Text=k<0?L.T("Уберите ноги с педалей и нажмите «Начать». Затем по очереди нажмите левую и правую педаль до упора. Мастер сам запомнит положения.","Take your feet off the pedals and click Start. Press each pedal fully, left then right. The wizard records each position."):
                    k==0?L.T("Не нажимайте педали одну секунду. Мастер запомнит центр.","Rest for one second to record the neutral position."):
                    k==1?L.T("Плавно дойдите до левого упора и удерживайте педаль до перехода к следующему шагу.","Slowly press the left pedal all the way and hold it until the next step."):
                    k==2?L.T("Плавно дойдите до правого упора и удерживайте педаль, пока шкала не заполнится.","Slowly press the right pedal all the way and hold it until the bar fills."):
                    L.T("Уберите ноги с педалей. Проверьте, что механизм свободно возвращается в центр.","Take your feet off the pedals. Check that they return freely to center.");
            }
        }
        static string CalibrationDate(string stored)
        {
            DateTime stamp;
            if(!L.Russian && DateTime.TryParseExact(stored,"dd.MM.yyyy HH:mm",System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,out stamp))return stamp.ToString("d MMM yyyy HH:mm",L.Culture);
            return stored;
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
                wizard=null;Notice(L.T("Сигнал оси изменился или пропал. Измерения отменены.","Axis signal lost or changed. Calibration canceled."));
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
            calStep.Text=k<0?L.T("ПЕРЕД НАЧАЛОМ","GET READY"):k==4?L.T("ПРОВЕРКА","REVIEW"):L.T("ШАГ ","STEP ")+(k+1)+L.T(" ИЗ "," OF ")+count;
            CalibrationPrompt(k,lever);
            bool showMode=cfg.Stick && k<0 && frame.Connected && source.SelectedIndex>=0;
            calModeRow.Visibility=showMode?Visibility.Visible:Visibility.Collapsed;
            calAxisHint.Visibility=showMode?Visibility.Collapsed:Visibility.Visible;
            calAxisHint.Text=!frame.Connected?L.T("Подключите устройство VKB по USB или выберите его в разделе «Устройства».","Connect your VKB device by USB or select it in Devices."):
                available.Length==0?L.T("На устройстве нет доступных осей.","No axes on this device."):
                source.SelectedIndex<0?L.T("Выберите ось в списке или нажмите «Найти ось» и подвигайте нужным органом управления.","Choose an axis or click Find axis and move the control you want to use."):
                k<0?L.T("Нажмите педаль и проверьте, меняется ли число справа. Для поиска по движению нажмите «Найти ось».","Press a pedal and watch the number on the right. Click Find axis to detect movement."):
                L.T("Число справа показывает исходный сигнал USB с оси ","The value on the right is raw USB input from axis ")+cfg.Axis+".";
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
            calStatus.Text=k<0?(valid?(engine.Active?L.T("На время калибровки вывод vJoy отключится.","Calibration will disable vJoy output."):
                cfg.Stick?L.T("Проверьте входную ось и выберите режим калибровки.","Check the input axis and choose a mode."):L.T("Для начала убедитесь, что выбрана ось педалей.","Check that the pedal axis is selected.")):
                !frame.Connected?frame.Status:available.Length==0?L.T("Нет доступных осей.","No axes available."):source.SelectedIndex<0?
                    L.T("Выберите входную ось справа.","Select an axis on the right."):L.T("Ожидание сигнала с оси ","Waiting for axis ")+cfg.Axis+"."):
                k==4?L.T("Положение после калибровки     ","Calibrated position     ")+PositionPct(limits.Normalize(a.Value),lever):
                wizard.Hint.Length>0?wizard.Hint:L.T("Удерживайте положение…","Hold still…");
            calNext.IsEnabled=valid && (k<0 || k==4);
            calNext.Content=k<0?L.T("Начать","Start"):k==4?L.T("Сохранить калибровку","Save calibration"):L.T("Измерение…","Measuring…");
            calCancel.Visibility=k<0?Visibility.Collapsed:Visibility.Visible;
            calMemory.Text=k<0?L.T("Текущий диапазон","Current range"):L.T("Новые значения","New values");
            stopLabels[0].Text=cfg.Stick?L.T("Минимум","Minimum"):L.T("Левая","Left");
            stopLabels[1].Text=lever?L.T("Середина","Midpoint"):L.T("Центр","Center");
            stopLabels[2].Text=cfg.Stick?L.T("Максимум","Maximum"):L.T("Правая","Right");
            stops[0].Text=valid && (k<0 || k>=(lever?1:2))?limits.Left.ToString(L.Culture):"—";
            stops[1].Text=valid && (k<0 || k>=(lever?4:1))?limits.Mid.ToString(L.Culture):"—";
            stops[2].Text=valid && (k<0 || k>=(lever?4:3))?limits.Right.ToString(L.Culture):"—";
            bool custom=valid && !String.IsNullOrEmpty(limits.Date);
            calReset.IsEnabled=custom && k<0;
            bool shortTravel=k==4 && Math.Abs(limits.Right-(double)limits.Left)<.65*(limits.High-(double)limits.Low);
            calNote.Foreground=Ink.B(shortTravel?Ink.Hot:Ink.Soft);
            calNote.Text=shortTravel?L.T("Малый ход. Проверьте, достигнуты ли оба упора.","Short travel. Check that you reached both stops."):k>=0?L.T("Измерения ещё не сохранены.","Measurements not yet saved."):!valid?L.T("Нет данных","No data"):custom?L.T("Измерено   ","Measured   ")+CalibrationDate(limits.Date):L.T("Исходный диапазон USB","Default USB range");
        }
    }
}
