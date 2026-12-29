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
            if(compactStatus)label=f.Connected?"Подключено":"Нет связи";
            connection.Text=label;
            deviceButton.ToolTip=f.Connected?f.DeviceName+"  ·  "+f.UsbId+"\nВыбрать устройство и ось":f.Status+"\nВыбрать устройство VKB";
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
            var card=deviceCard=Dialog("Устройства VKB",220);
            Text(card,"Ищем игровые контроллеры USB…",28,75,452,15,Ink.Soft);
            Click(card,"Отмена",340,148,140,42,Dismiss);
            try
            {
                var devices=await Task.Run(()=>PedalInput.Discover());
                if(!disposed && deviceCard==card)DeviceList(devices);
            }
            catch(Exception)
            {
                if(!disposed && deviceCard==card){Dismiss();Notice("Не удалось прочитать список устройств VKB");}
            }
        }

        internal void DeviceList(PedalDevice[] devices)
        {
            var card=deviceCard=Dialog("Устройства VKB",524,840);
            Click(card,IconText(RefreshIcon,"Обновить",16),676,16,136,36,ShowDevices,false,true,"Обновить список");
            Text(card,"Источник сигнала",380,69,432,14,Ink.Soft);
            var choice=deviceChoice=Combo(card,380,95,432,"Выберите контроллер VKB");
            var list=devices.Select(d=>d.Name+"   ·   "+d.UsbId+
                (devices.Count(o=>o.UsbId==d.UsbId)>1?"   /   "+d.Key.Substring(0,5):"")).ToList();
            list.Insert(0,"Автовыбор   ·   Отдельные педали VKB");
            int initial=Array.FindIndex(devices,d=>d.Key==cfg.PreferredDevice)+1;
            bool absent=initial==0 && cfg.PreferredDevice!="";
            if(absent){initial=list.Count;list.Add("Выбранное устройство отключено");}
            choice.ItemsSource=list;
            var surface=Box(card,28,69,324,359,Ink.Black,11,Ink.Border);
            surface.Background=StudioSurface();
            var art=Place(card,new HardwareArt(),35,76,310,296);
            var title=Text(card,"",380,159,432,18,Ink.Paper,true);
            var meta=Text(card,"",380,191,432,14,Ink.Hot,true,true);
            var axes=Text(card,"",380,219,432,14,Ink.Soft,false,false,TextAlignment.Left,44);
            Text(card,"Назначение",380,273,222,14,Ink.Soft);
            Text(card,"Входная ось",622,273,190,14,Ink.Soft);
            var role=roleChoice=Combo(card,380,298,226,"Общий контроллер можно использовать и для педалей");
            role.ItemsSource=new[]{"Педали","Джойстик / РУД / панель"};
            var axis=axisChoice=Combo(card,622,298,190,"Ось можно поменять и после подключения");
            var help=Text(card,"",380,357,432,14,Ink.Soft,false,false,TextAlignment.Left,70);
            var modelLabel=Text(card,"Модель педалей",380,393,164,14,Ink.Soft);
            var model=modelChoice=Combo(card,555,384,257,"Меняет иллюстрацию педалей. Ось и калибровка сохраняются.");
            model.ItemsSource=new[]{"Авто","T-Rudder Mk.IV","T-Rudder Mk.V"};
            Box(card,28,448,784,1,Ink.Border);
            Click(card,"Отмена",28,466,120,38,Dismiss);
            PedalDevice chosen=null;
            browseModels=Click(card,IconText("M2,8 V2 H8 M14,2 H20 V8 M20,14 V20 H14 M8,20 H2 V14","Все модели",15),95,374,190,38,
                delegate{ShowGallery(card,art.Family);},false,true,"Все модели");
            surface.Cursor=System.Windows.Input.Cursors.Hand;
            surface.MouseLeftButtonUp+=delegate{ShowGallery(card,art.Family);};
            surface.ToolTip="Рассмотреть модели VKB";
            var apply=applyDevice=Click(card,"Применить",588,466,224,38,delegate{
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
                axis.ItemsSource=new[]{ids.Length==0?"—":"Найти по движению"}.Concat(ids).ToArray();
                axis.SelectedIndex=Array.IndexOf(ids,current)+1;
                axis.IsEnabled=ids.Length>0;
                help.Text=chosen==null?(choice.SelectedIndex==0?
                    "Автопоиск ждёт отдельные педали. Для джойстика, РУД или общего BlackBox выберите устройство в списке.":
                    "Подключите контроллер и обновите список или выберите другой источник."):
                    ids.Length==0?"Устройство без осей. На вкладке «Диагностика» можно проверить кнопки и переключатель POV.":
                    stick?"Отклик и калибровка сохраняются отдельно для каждой оси. Для тяги выберите «Рычаг без центра» в «Калибровке».":
                    !chosen.Dedicated?"Выберите ось педалей или найдите её по движению.":
                    "Проверьте ось по движению педалей.";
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
                title.Text=chosen==null?"Ожидание устройства":chosen.Name;
                title.ToolTip=title.Text;
                meta.Text=chosen==null?"USB HID":chosen.UsbId+"   ·   "+(chosen.Dedicated?"Педали":"Контроллер");
                axes.Text=chosen==null?"Подключите VKB по USB":panel?"Кнопки и POV":String.Join("   ",chosen.Axes);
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
            var card=Dialog("Поиск оси",332);
            Text(card,cfg.Stick?"Переместите одну ось от упора до упора. Не трогайте остальные органы управления.":
                "Нажмите по очереди левую и правую педаль до упора. Не двигайте джойстик и рычаги.",28,65,452,15,Ink.Soft,false,false,TextAlignment.Left,64);
            motionTitle=Text(card,"",28,132,452,18,Ink.Paper,true);
            Box(card,28,171,452,5,Ink.Grey,2);
            motionBar=Box(card,28,171,0,5,Ink.Hot,2);
            motionDetails=Text(card,"",28,192,452,14,Ink.Soft,false,false,TextAlignment.Left,52);
            Click(card,"Отмена",28,262,103,42,Dismiss);
            Click(card,"Сначала",141,262,107,42,ShowAxisMotion,false,true);
            applyMotion=Click(card,"Выбрать",258,262,222,42,delegate{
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
            applyMotion.Content=hit==""?"Выбрать":"Выбрать "+hit;
            motionBar.Width=452*motionScan.Progress;
            motionTitle.Text=motionScan.Ambiguous?"Двигаются несколько осей":hit==""?"Ожидаем движение…":"Найдена ось "+hit;
            motionDetails.Text=motionScan.Ambiguous?"Повторите поиск только с одной осью или укажите её вручную.":
                hit==""?"Для распознавания нужен ход не менее 35 %.":"Проверьте полный ход и подтвердите выбор.";
        }
    }
}
