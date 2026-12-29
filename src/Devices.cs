using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        internal Button deviceButton,applyDevice,applyMotion;
        internal ComboBox deviceChoice,roleChoice,axisChoice,modelChoice;
        internal Canvas deviceCard;
        bool compactStatus;
        AxisMotion motionScan;
        TextBlock motionTitle,motionDetails;
        Border motionBar;
        string motionDevice,awaitMotion;
        long motionSequence;

        internal static string Family(PedalDevice d)
        {
            if(d==null)return "generic";
            string n=d.Name.ToUpperInvariant().Replace(" ","");
            if(d.Dedicated)return d.MkV?"pedals5":"pedals";
            if(n.Contains("STECS"))return "stecs";
            if(n.Contains("GUNFIGHTER") || n.Contains("MCG"))return "gunfighter";
            if(n.Contains("GLADIATOR"))return "gladiator";
            if(n.Contains("THQ"))return "gnx";
            if(n.Contains("SEM"))return "sem";
            if(n.Contains("FSM"))return "fsm";
            if(n.Contains("GNX"))return d.Axes.Length==0?"sem":"gnx";
            if(n.Contains("NXT"))return "gladiator";
            return "generic";
        }

        void RefreshDeviceTitle()
        {
            var f=reading.Frame;
            ledHalo.Background=Ink.B(f.Connected?"#1C3031":"#292F39");
            led.Background=Ink.B(f.Connected?Ink.Mint:Ink.Muted);
            connection.Foreground=Ink.B(f.Connected?Ink.Mint:Ink.Soft);
            string label=f.Connected?f.DeviceName:f.Status;
            if(compactStatus)label=f.Connected?L.T("Подключено","Connected"):L.T("Нет связи","Offline");
            connection.Text=label;
            deviceButton.ToolTip=f.Connected?f.DeviceName+"  ·  "+f.UsbId+L.T("\nВыбрать устройство и ось","\nSelect a device and axis"):f.Status+L.T("\nВыбрать устройство VKB","\nSelect a VKB device");
        }

        void HandleDevice(PedalFrame previous)
        {
            var f=reading.Frame;
            if(previous.DeviceKey!=f.DeviceKey || (previous.Connected && !f.Connected))
            {
                if(wizard!=null){wizard=null;UpdateLocks();}
                if(motionScan!=null)Dismiss();
                if(motionScan==null && awaitMotion!=null && previous.Connected && previous.DeviceKey==awaitMotion)
                    awaitMotion=null;
                ResetDiagnostics();
                axesKey=null;homeAxesKey=null;
                UpdateLocks();
                if(IsPanel && selected!=2)Go(2);
            }
            if(f.Device!=null && f.Connected)
            {
                if((cfg.BoundDevice!=f.DeviceKey || previous.DeviceKey!=f.DeviceKey || !previous.Connected) &&
                    cfg.Bind(f.Device,cfg.PreferredDevice!="" && cfg.Stick))
                {
                    engine.Stop();SyncControls();Changed();
                }
                if(awaitMotion==f.DeviceKey && f.Axes.Length>0 && shade.Visibility!=Visibility.Visible && selected==1)
                {
                    awaitMotion=null;
                    ShowAxisMotion();
                }
            }
        }

        internal void ChooseAxis(string id)
        {
            if(String.IsNullOrEmpty(id) || id==cfg.Axis || wizard!=null)return;
            var frame=reading.Frame;
            if(!frame.Connected || (frame.Device!=null && frame.DeviceKey!=cfg.BoundDevice))return;
            if(frame.Device!=null ? !frame.Device.Axes.Contains(id) : !frame.Axes.Any(a=>a.Id==id))return;
            engine.Stop();
            cfg.Axis=id;
            DefaultMode(frame.Device);
            axesKey=null;homeAxesKey=null;
            ResetDiagnostics();SyncControls();Changed();
            reading=engine.Last;
        }

        void DefaultMode(PedalDevice device)
        {
            if(device==null || !cfg.Stick || cfg.LeverAxes.ContainsKey(device.Key+"/"+cfg.Axis))return;
            if(Family(device)=="stecs" || device.Name.IndexOf("THQ",StringComparison.OrdinalIgnoreCase)>=0)
                cfg.Lever=true;
        }

        internal async void ShowDevices()
        {
            if(wizard!=null)return;
            var card=deviceCard=Dialog(L.T("Устройства VKB","VKB devices"),220);
            Text(card,L.T("Ищем игровые контроллеры USB…","Finding USB controllers…"),28,75,452,15,Ink.Soft);
            Click(card,L.T("Отмена","Cancel"),340,148,140,42,Dismiss);
            try
            {
                var devices=await Task.Run(()=>PedalInput.Discover());
                if(!disposed && deviceCard==card)DeviceList(devices);
            }
            catch(Exception)
            {
                if(!disposed && deviceCard==card){Dismiss();Notice(L.T("Не удалось прочитать список устройств VKB","Couldn’t list VKB devices"));}
            }
        }

        internal void DeviceList(PedalDevice[] devices)
        {
            var card=deviceCard=Dialog(L.T("Устройства VKB","VKB devices"),524,840);
            Click(card,IconText(RefreshIcon,L.T("Обновить","Refresh"),16),676,16,136,36,ShowDevices,false,true,L.T("Обновить список","Refresh list"));
            Text(card,L.T("Источник сигнала","Input device"),380,69,432,14,Ink.Soft);
            var choice=deviceChoice=Combo(card,380,95,432,L.T("Выберите контроллер VKB","Select a VKB controller"));
            var list=devices.Select(d=>d.Name+"   ·   "+d.UsbId+
                (devices.Count(o=>o.UsbId==d.UsbId)>1?"   /   "+d.Key.Substring(0,5):"")).ToList();
            list.Insert(0,L.T("Автовыбор   ·   Отдельные педали VKB","Auto   ·   Standalone VKB pedals"));
            int initial=Array.FindIndex(devices,d=>d.Key==cfg.PreferredDevice)+1;
            bool absent=initial==0 && cfg.PreferredDevice!="";
            if(absent){initial=list.Count;list.Add(L.T("Выбранное устройство отключено","Selected device disconnected"));}
            choice.ItemsSource=list;
            var surface=Box(card,28,69,324,359,Ink.Black,11,Ink.Border);
            surface.Background=StudioSurface();
            var art=Place(card,new HardwareArt(),35,76,310,296);
            var title=Text(card,"",380,159,432,18,Ink.Paper,true);
            var meta=Text(card,"",380,191,432,14,Ink.Hot,true,true);
            var axes=Text(card,"",380,219,432,14,Ink.Soft,false,false,TextAlignment.Left,44);
            Text(card,L.T("Назначение","Device type"),380,273,222,14,Ink.Soft);
            Text(card,L.T("Входная ось","Input axis"),622,273,190,14,Ink.Soft);
            var role=roleChoice=Combo(card,380,298,226,L.T("Общий контроллер можно использовать и для педалей","A shared controller can also handle pedals"));
            role.ItemsSource=new[]{L.T("Педали","Pedals"),L.T("Джойстик / РУД / панель","Stick / throttle / panel")};
            var axis=axisChoice=Combo(card,622,298,190,L.T("Ось можно поменять и после подключения","You can change the axis later"));
            var help=Text(card,"",380,357,432,14,Ink.Soft,false,false,TextAlignment.Left,70);
            var modelLabel=Text(card,L.T("Модель педалей","Pedal model"),380,393,164,14,Ink.Soft);
            var model=modelChoice=Combo(card,555,384,257,L.T("Меняет иллюстрацию педалей. Ось и калибровка сохраняются.","Changes the image only. Keeps the axis and calibration."));
            model.ItemsSource=new[]{L.T("Авто","Auto"),"T-Rudder Mk.IV","T-Rudder Mk.V"};
            Box(card,28,448,784,1,Ink.Border);
            Click(card,L.T("Отмена","Cancel"),28,466,120,38,Dismiss);
            PedalDevice chosen=null;
            browseModels=Click(card,IconText("M2,8 V2 H8 M14,2 H20 V8 M20,14 V20 H14 M8,20 H2 V14",L.T("Все модели","All models"),15),95,374,190,38,
                delegate{ShowGallery(card,art.Family);},false,true,L.T("Все модели","All models"));
            surface.Cursor=System.Windows.Input.Cursors.Hand;
            surface.MouseLeftButtonUp+=delegate{ShowGallery(card,art.Family);};
            surface.ToolTip=L.T("Рассмотреть модели VKB","Browse VKB models");
            var apply=applyDevice=Click(card,L.T("Применить","Apply"),588,466,224,38,delegate{
                if(choice.SelectedIndex>devices.Length || choice.SelectedIndex<0)return;
                if(chosen!=null && model.Visibility==Visibility.Visible)
                {
                    if(model.SelectedIndex<=0)cfg.PedalVersions.Remove(chosen.Key);
                    else cfg.PedalVersions[chosen.Key]=model.SelectedIndex==2;
                }
                SelectInput(chosen,choice.SelectedIndex==0,role.SelectedIndex==1,
                    axis.SelectedIndex>0?chosen.Axes[axis.SelectedIndex-1]:"");
            },true);
            Action preview=delegate{
                bool pedals=chosen!=null && chosen.Axes.Length!=0 && role.SelectedIndex==0;
                modelLabel.Visibility=model.Visibility=pedals?Visibility.Visible:Visibility.Collapsed;
                string family=pedals?
                    (model.SelectedIndex==2 || (model.SelectedIndex<=0 && chosen.MkV)?"pedals5":"pedals"):
                    Family(chosen);
                if(art.Family!=family && animate)Motion.Reveal(art,0,6,190);
                art.Family=family;
            };
            model.SelectionChanged+=delegate{preview();};
            Action setAxes=delegate{
                bool stick=role.SelectedIndex==1;
                string[] ids=chosen==null?new string[0]:chosen.Axes;
                string current=chosen==null?"":cfg.AxisFor(chosen,stick);
                axis.ItemsSource=new[]{ids.Length==0?"—":L.T("Найти по движению","Detect by motion")}.Concat(ids).ToArray();
                axis.SelectedIndex=Array.IndexOf(ids,current)+1;
                axis.IsEnabled=ids.Length>0;
                help.Text=chosen==null?(choice.SelectedIndex==0?
                    L.T("Автопоиск ждёт отдельные педали. Для джойстика, РУД или общего BlackBox выберите устройство в списке.","Auto detects standalone pedals. Select a stick, throttle or shared BlackBox from the list."):
                    L.T("Подключите контроллер и обновите список или выберите другой источник.","Connect the controller and refresh, or pick another device.")):
                    ids.Length==0?L.T("Устройство без осей. На вкладке «Диагностика» можно проверить кнопки и переключатель POV.","This device has no axes. Test its buttons and POV hat in Diagnostics."):
                    stick?L.T("Отклик и калибровка сохраняются отдельно для каждой оси. Для тяги выберите «Рычаг без центра» в «Калибровке».","Response and calibration are saved per axis. For throttles, select “Uncentered lever” in Calibration."):
                    !chosen.Dedicated?L.T("Выберите ось педалей или найдите её по движению.","Select the pedal axis or detect it by motion."):
                    L.T("Проверьте ось по движению педалей.","Move the pedals to check the axis.");
                preview();
            };
            role.SelectionChanged+=delegate{setAxes();};
            choice.SelectionChanged+=delegate{
                int i=choice.SelectedIndex;
                if(i<0)return;
                var active=cfg.PreferredDevice=="" && reading.Frame.Connected?
                    devices.FirstOrDefault(d=>d.Dedicated && d.Key==reading.Frame.DeviceKey):null;
                chosen=i==0?active??PedalInput.Choose(devices,""):i>devices.Length?null:devices[i-1];
                choice.ToolTip=list[i];
                apply.IsEnabled=i<=devices.Length;
                bool panel=chosen!=null && chosen.Axes.Length==0;
                role.IsEnabled=i>0 && chosen!=null && !panel;
                role.SelectedIndex=panel || (role.IsEnabled && (chosen.Key==cfg.BoundDevice?cfg.Stick:!chosen.Dedicated))?1:0;
                bool mkV;
                model.SelectedIndex=chosen!=null && cfg.PedalVersions.TryGetValue(chosen.Key,out mkV)?(mkV?2:1):0;
                title.Text=chosen==null?L.T("Ожидание устройства","Waiting for device"):chosen.Name;
                title.ToolTip=title.Text;
                meta.Text=chosen==null?"USB HID":chosen.UsbId+"   ·   "+(chosen.Dedicated?L.T("Педали","Pedals"):L.T("Контроллер","Controller"));
                axes.Text=chosen==null?L.T("Подключите VKB по USB","Connect VKB via USB"):panel?L.T("Кнопки и POV","Buttons & POV"):String.Join("   ",chosen.Axes);
                axes.ToolTip=axes.Text;
                setAxes();
            };
            choice.SelectedIndex=initial;
        }

        internal void SelectInput(PedalDevice device,bool automatic,bool stick,string axis)
        {
            if(wizard!=null || (device==null && !automatic))return;
            engine.Stop();
            Dismiss();
            cfg.PreferredDevice=automatic?"":device.Key;
            awaitMotion=null;
            if(device!=null)
            {
                cfg.Bind(device,stick && !automatic);
                if(device.Axes.Contains(axis))cfg.Axis=axis;
                DefaultMode(device);
                if(axis=="" && device.Axes.Length>0)awaitMotion=device.Key;
            }
            axesKey=null;homeAxesKey=null;
            ResetDiagnostics();SyncControls();Changed();SaveNow();
            reading=engine.Last;
            UpdateLocks();
            Go(device!=null && device.Axes.Length==0?2:awaitMotion!=null?1:0);
            Refresh();
        }

        internal void ShowAxisMotion()
        {
            if(wizard!=null || !reading.Frame.Connected || reading.Frame.Axes.Length==0)return;
            engine.Stop();
            var card=Dialog(L.T("Поиск оси","Detect axis"),332);
            Text(card,cfg.Stick?L.T("Переместите одну ось от упора до упора. Не трогайте остальные органы управления.","Move one axis through its full range. Keep other controls still."):
                L.T("Нажмите по очереди левую и правую педаль до упора. Не двигайте джойстик и рычаги.","Fully press each pedal in turn. Keep the stick and levers still."),28,65,452,15,Ink.Soft,false,false,TextAlignment.Left,64);
            motionTitle=Text(card,"",28,132,452,18,Ink.Paper,true);
            Box(card,28,171,452,5,Ink.Grey,2);
            motionBar=Box(card,28,171,0,5,Ink.Hot,2);
            motionDetails=Text(card,"",28,192,452,14,Ink.Soft,false,false,TextAlignment.Left,52);
            Click(card,L.T("Отмена","Cancel"),28,262,103,42,Dismiss);
            Click(card,L.T("Сначала","Restart"),141,262,107,42,ShowAxisMotion,false,true);
            applyMotion=Click(card,L.T("Выбрать","Select"),258,262,222,42,delegate{
                var id=motionScan.Candidate;
                if(id=="" || motionDevice!=engine.Last.Frame.DeviceKey)return;
                Dismiss();ChooseAxis(id);UpdateCalibration();
            },true);
            motionDevice=reading.Frame.DeviceKey;
            motionSequence=-1;
            motionScan=new AxisMotion();
            UpdateAxisMotion();
        }
        void UpdateAxisMotion()
        {
            if(motionScan==null || motionSequence==reading.Frame.Sequence)return;
            motionSequence=reading.Frame.Sequence;
            motionScan.Observe(reading.Frame.Axes);
            string hit=motionScan.Candidate;
            applyMotion.IsEnabled=hit!="";
            applyMotion.Content=hit==""?L.T("Выбрать","Select"):L.T("Выбрать ","Select ")+hit;
            motionBar.Width=452*motionScan.Progress;
            motionTitle.Text=motionScan.Ambiguous?L.T("Двигаются несколько осей","Multiple axes moving"):hit==""?L.T("Ожидаем движение…","Waiting for motion…"):L.T("Найдена ось ","Detected axis ")+hit;
            motionDetails.Text=motionScan.Ambiguous?L.T("Повторите поиск только с одной осью или укажите её вручную.","Move just one axis and retry, or select it manually."):
                hit==""?L.T("Для распознавания нужен ход не менее 35 %.","Move at least 35% of the full range."):L.T("Проверьте полный ход и подтвердите выбор.","Check the full range and confirm.");
        }
    }
}
