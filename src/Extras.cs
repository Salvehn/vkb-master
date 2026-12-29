using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.Collections.Generic;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        internal Plot timeline;
        internal ButtonGrid buttonGrid;
        TextBlock diagTitle,diagRightTitle,buttonRange,pressedList,lastButton,hatValue;
        Canvas signalLegend,buttonLegend;
        Border buttonInfo;
        Button previousButtons,nextButtons;
        TextBlock diagRate,diagFrame,diagAxis,diagDevice;
        internal TextBlock diagUsb,axisPageLabel,diagControls;
        internal Button axisPrevious,axisNext;
        internal Button diagToggle;
        bool showButtons;
        internal int axisPage;
        Canvas axisPager;
        int diagAxisCount=-1;
        string focusAxis,plottedAxis;
        readonly Canvas[] axisRows=new Canvas[3];
        Border noAxes;
        Button clearHistory;
        TextBlock[] axisName=new TextBlock[3],axisRaw=new TextBlock[3],axisInfo=new TextBlock[3];
        Border[] bars=new Border[3];
        Dictionary<string,int[]> spans=new Dictionary<string,int[]>();
        void Diagnostics()
        {
            var c=pages[2];
            var left=Panel(c,0,0,660,568);
            var right=Panel(c,676,0,364,568);
            diagTitle=Row(left,L.T("Сигнал в реальном времени","Live signal"),24,16,427,32,20,Ink.Paper,true);
            diagToggle=Click(left,L.T("Кнопки","Buttons"),526,15,108,34,delegate{showButtons=!showButtons;UpdateDiag();});
            diagAxis=Row(left,"",467,16,167,32,14,Ink.Hot,true,true,TextAlignment.Right);
            timeline=Place(left,new Plot{Timeline=true},20,67,618,292);
            signalLegend=Place(left,new Canvas(),0,369,465,38);
            for(int i=0;i<3;i++) Box(signalLegend,67+i*8,18,5,2,"#CAD4E0");
            Row(signalLegend,L.T("Вход","Input"),100,0,99,38,14,Ink.Soft);
            Box(signalLegend,208,17.5,25,3,Ink.Hot,2);
            Row(signalLegend,L.T("Выход","Output"),244,0,150,38,14,Ink.Soft);
            clearHistory=Click(left,L.T("Очистить","Clear"),493,369,141,38,delegate{
                if(buttonGrid.Visibility==Visibility.Visible)
                {
                    buttonGrid.Reset(reading.Frame.Recent);
                    buttonGrid.Update(reading.Frame.Buttons);
                    ShowPanelControls();
                }
                else {spans.Clear();timeline.Clear();}
            });
            Box(left,24,433,610,1,Ink.Grey);
            Text(left,L.T("Частота отчётов USB","USB report rate"),24,459,300,14,Ink.Soft);
            diagRate=Row(left,"",24,484,252,36,25,Ink.Paper,true,true);
            Text(left,L.T("Получено отчётов","Reports received"),346,459,288,14,Ink.Soft);
            diagFrame=Row(left,"",346,484,288,36,25,Ink.Paper,true,true);
            diagRightTitle=Row(right,L.T("Оси устройства","Device axes"),24,16,180,32,20,Ink.Paper,true);
            axisPager=Place(right,new Canvas{Visibility=Visibility.Collapsed},212,16,126,32);
            axisPrevious=Click(axisPager,Icon("M8,1 L2,7 8,13",13),0,0,32,32,delegate{ChangeAxisPage(-1);},
                false,false,L.T("Предыдущие оси","Previous axes"));
            axisPageLabel=Row(axisPager,"",32,0,62,32,13,Ink.Soft,true,true,TextAlignment.Center);
            axisNext=Click(axisPager,Icon("M2,1 L8,7 2,13",13),94,0,32,32,delegate{ChangeAxisPage(1);},
                false,false,L.T("Следующие оси","Next axes"));
            diagControls=Text(right,L.T("Данные до обработки","Raw input"),24,52,314,14,Ink.Soft);
            for(int i=0;i<3;i++)
            {
                var row=axisRows[i]=Place(right,new Canvas(),24,97+i*113,314,88);
                axisName[i]=Row(row,"",0,0,148,26,17,Ink.Paper,true,true);
                axisRaw[i]=Row(row,"",156,0,158,26,16,Ink.Paper,true,true,TextAlignment.Right);
                Box(row,0,37,314,6,Ink.Grey,3);
                bars[i]=Box(row,0,37,0,6,Ink.Hot,3);
                axisInfo[i]=Text(row,"",0,54,314,14,Ink.Soft);
            }
            noAxes=Box(right,24,97,314,302,Ink.Black,8);
            var empty=new Canvas();
            noAxes.Child=empty;
            Row(empty,L.T("Ожидание подключения","Waiting for device"),16,98,282,32,16,Ink.Paper,true,false,TextAlignment.Center);
            Text(empty,L.T("Подключите устройство VKB по USB и выберите его в разделе «Устройства».","Connect your VKB device by USB and select it in Devices."),27,140,260,14,Ink.Soft,false,false,TextAlignment.Center,66);
            PanelDiagnostics(left,right);
            Box(right,24,433,314,1,Ink.Grey);
            Text(right,L.T("Идентификатор USB","USB ID"),24,459,314,14,Ink.Soft);
            diagUsb=Row(right,"",24,484,314,36,19,Ink.Paper,true,true);
            diagDevice=Row(right,"",24,520,314,24,14,Ink.Soft);
        }
        void PanelDiagnostics(Canvas left,Canvas right)
        {
            buttonGrid=Place(left,new ButtonGrid{Visibility=Visibility.Collapsed},24,92,610,260);
            buttonLegend=Place(left,new Canvas{Visibility=Visibility.Collapsed},24,51,610,356);
            buttonRange=Row(buttonLegend,"",0,0,460,30,14,Ink.Soft);
            previousButtons=Click(buttonLegend,Icon("M8,1 L2,7 8,13",13),540,0,31,30,
                delegate{buttonGrid.Move(-1); ShowPanelControls();},false,false,L.T("Предыдущий диапазон HID","Previous HID range"));
            nextButtons=Click(buttonLegend,Icon("M2,1 L8,7 2,13",13),579,0,31,30,
                delegate{buttonGrid.Move(1); ShowPanelControls();},false,false,L.T("Следующий диапазон HID","Next HID range"));
            Box(buttonLegend,0,332,10,10,Ink.Hot,3);
            Row(buttonLegend,L.T("Нажата","Pressed"),19,318,90,38,14,Ink.Soft);
            Box(buttonLegend,115,332,10,10,"#1D3734",3,Ink.Mint);
            Row(buttonLegend,L.T("Отпущена","Released"),134,318,102,38,14,Ink.Soft);
            Box(buttonLegend,246,332,10,10,Ink.Black,3,Ink.Grey);
            Row(buttonLegend,L.T("Нет данных","No data"),265,318,145,38,14,Ink.Soft);

            buttonInfo=Box(right,24,97,314,302,Ink.Black,8);
            buttonInfo.Visibility=Visibility.Collapsed;
            var info=new Canvas();
            buttonInfo.Child=info;
            Row(info,L.T("Нажаты сейчас","Held now"),20,15,274,24,14,Ink.Soft);
            pressedList=Row(info,"",20,41,274,30,18,Ink.Hot,true,true);
            Box(info,20,87,274,1,Ink.Grey);
            Row(info,L.T("Последнее нажатие","Last press"),20,102,180,30,14,Ink.Soft);
            lastButton=Row(info,"",202,102,92,30,16,Ink.Paper,true,true,TextAlignment.Right);
            Row(info,L.T("Хатка (POV 1)","Hat (POV 1)"),20,140,180,30,14,Ink.Soft);
            hatValue=Row(info,"",202,140,92,30,16,Ink.Paper,true,true,TextAlignment.Right);
            Box(info,20,185,274,1,Ink.Grey);
            Text(info,L.T("Нажмите кнопку. Сетка покажет её номер HID и при необходимости сменит диапазон.","Press a button. The grid switches pages as needed to show its HID number."),
                20,200,274,14,Ink.Soft,false,false,TextAlignment.Left,92);
        }
        void ShowPanelControls()
        {
            diagAxis.Text=L.T("Нажато   ","Held   ")+buttonGrid.DownCount;
            diagAxis.ToolTip=null;
            buttonRange.Text=L.T("Диапазон номеров HID   ","HID button IDs   ")+buttonGrid.Range;
            previousButtons.IsEnabled=buttonGrid.HasPrevious;
            nextButtons.IsEnabled=buttonGrid.HasNext;
            previousButtons.Visibility=nextButtons.Visibility=buttonGrid.HasPrevious || buttonGrid.HasNext?
                Visibility.Visible:Visibility.Collapsed;
            diagControls.Text=L.T("Разных кнопок за сеанс   ","Buttons used this session   ")+buttonGrid.SeenCount;
            diagControls.ToolTip=null;
            pressedList.Text=buttonGrid.Pressed;
            pressedList.ToolTip=pressedList.Text;
            lastButton.Text=buttonGrid.Last>0?buttonGrid.Last.ToString(L.Culture):"—";
            string hat=reading.Frame.Hat;
            hatValue.Text=String.IsNullOrEmpty(hat)?"—":StickArt.HatLabel(hat);
            hatValue.Foreground=Ink.B(String.IsNullOrEmpty(hat)?Ink.Muted:Ink.Hot);
        }
        internal void ResetDiagnostics()
        {
            showButtons=false;
            axisPage=0;
            diagAxisCount=-1;
            focusAxis=plottedAxis=null;
            spans.Clear();
            timeline.Update(false,0,0);
            buttonGrid.Reset();
        }
        void ChangeAxisPage(int delta)
        {
            var axes=reading.Frame.Axes;
            axisPage+=delta;
            ShowAxisPage(axes);
        }
        void ShowStickControls(PedalFrame frame)
        {
            if(!cfg.Stick || !frame.Connected)
            {
                diagControls.Text=L.T("Данные до обработки","Raw input");
                diagControls.ToolTip=null;
                return;
            }
            var pressed=frame.Buttons;
            string hat=String.IsNullOrEmpty(frame.Hat)?"—":StickArt.HatLabel(frame.Hat);
            string prefix="POV 1   "+hat+L.T("     ·     Кнопки   ","     ·     Buttons   ");
            string numbers=pressed==null || pressed.Length==0?"—":String.Join(", ",pressed);
            diagControls.ToolTip=prefix+numbers;
            if(pressed!=null && pressed.Length>3)
                numbers=String.Join(", ",pressed.Take(3))+"  +"+(pressed.Length-3);
            diagControls.Text=prefix+numbers;
        }
        void ShowAxisPage(AxisSample[] axes)
        {
            int rows=axisRows.Length;
            int total=Math.Max(1,(axes.Length+rows-1)/rows);
            axisPage=Math.Max(0,Math.Min(axisPage,total-1));
            axisPager.Visibility=total>1?Visibility.Visible:Visibility.Collapsed;
            axisPrevious.IsEnabled=axisPage>0;
            axisNext.IsEnabled=axisPage+1<total;
            axisPageLabel.Text=(axisPage+1)+" / "+total;
            for(int i=0;i<rows;i++)
            {
                int index=axisPage*rows+i;
                axisRows[i].Visibility=index<axes.Length?Visibility.Visible:Visibility.Collapsed;
                if(index>=axes.Length) continue;
                var a=axes[index];
                bool chosen=a.Id==cfg.Axis;
                string label=String.IsNullOrEmpty(a.Name)?a.Id:a.Name;
                axisName[i].Text=label+(chosen && label.Length<=7?L.T(" · вход"," · input"):"");
                axisName[i].ToolTip=label+(chosen?L.T(" · входная ось"," · input axis"):"");
                axisName[i].Foreground=bars[i].Background=Ink.B(chosen?Ink.Hot:Ink.Soft);
                axisRaw[i].Text=a.Value+" / "+a.Maximum;
                axisRaw[i].ToolTip=axisRaw[i].Text;
                double extent=(double)a.Maximum-a.Minimum;
                double fraction=extent>0?(a.Value-(double)a.Minimum)/extent:0;
                bars[i].Width=314*Math.Max(0,Math.Min(1,fraction));
                int[] range;
                axisInfo[i].Text=spans.TryGetValue(a.Id,out range)?L.T("За сеанс     ","Session     ")+range[0]+"  …  "+range[1]:"—";
            }
        }
        void UpdateDiag()
        {
            var axes=reading.Frame.Axes;
            var device=reading.Frame.Device;
            bool mixed=reading.Frame.Connected && cfg.Stick && device!=null && device.Axes.Length>0;
            bool panel=IsPanel || (mixed && showButtons);
            if(IsPanel || mixed)buttonGrid.Read(reading.Frame);
            // Capture extrema independently of the visible tab and page.
            foreach(var a in axes)
            {
                int[] range;
                if(!spans.TryGetValue(a.Id,out range)) spans[a.Id]=range=new[]{a.Value,a.Value};
                range[0]=Math.Min(a.Value,range[0]);range[1]=Math.Max(a.Value,range[1]);
            }
            string live=reading.Axis!=null && reading.Axis.Id==cfg.Axis?cfg.Axis:null;
            if(plottedAxis!=null && live!=plottedAxis) timeline.Update(false,0,0);
            if(live!=null) timeline.Update(true,reading.Input,reading.Output);
            plottedAxis=live;
            if(selected!=2) { focusAxis=null; return; }
            diagToggle.Visibility=mixed?Visibility.Visible:Visibility.Collapsed;
            diagToggle.Content=panel?L.T("Оси","Axes"):L.T("Кнопки","Buttons");
            SetLeft((Border)diagAxis.Parent,mixed?340:467);
            if(focusAxis!=cfg.Axis || diagAxisCount!=axes.Length)
            {
                int index=Array.FindIndex(axes,a=>a.Id==cfg.Axis);
                axisPage=Math.Max(0,index)/axisRows.Length;
                focusAxis=cfg.Axis;
                diagAxisCount=axes.Length;
            }
            timeline.Visibility=signalLegend.Visibility=panel?Visibility.Collapsed:Visibility.Visible;
            buttonGrid.Visibility=buttonLegend.Visibility=buttonInfo.Visibility=panel?Visibility.Visible:Visibility.Collapsed;
            diagTitle.Text=panel?L.T("Проверка кнопок","Button test"):L.T("Сигнал в реальном времени","Live signal");
            diagRightTitle.Text=panel?(mixed?L.T("Кнопки и POV","Buttons, POV"):L.T("Панель VKB","VKB panel")):L.T("Оси устройства","Device axes");
            clearHistory.IsEnabled=panel?buttonGrid.SeenCount>0:axes.Length>0;
            noAxes.Visibility=!panel && axes.Length==0?Visibility.Visible:Visibility.Collapsed;
            if(panel) ShowPanelControls();
            else
            {
                diagAxis.Text=live==null?"":L.T("Ось ","Axis ")+cfg.Axis+", %";
                diagAxis.ToolTip=diagAxis.Text;
                ShowStickControls(reading.Frame);
            }
            diagRate.Text=reading.Frame.Hertz>0?reading.Frame.Hertz.ToString("F1",L.Culture)+L.T(" Гц"," Hz"):"—";
            diagFrame.Text=reading.Frame.Sequence.ToString(L.Culture);
            string usb=reading.Frame.UsbId;
            diagUsb.Text=String.IsNullOrEmpty(usb)?"—":usb;
            diagDevice.Text=reading.Frame.Connected?reading.Frame.DeviceName:"";
            diagDevice.ToolTip=diagDevice.Text;
            if(panel)
            {
                axisPager.Visibility=Visibility.Collapsed;
                foreach(var row in axisRows)row.Visibility=Visibility.Collapsed;
            }
            else ShowAxisPage(axes);
        }

        TextBlock originalAxis,vStatus,outNote,gameAction,gameBind,virtualGuide;
        readonly TextBlock[] gameValues=new TextBlock[4];
        ComboBox vId,vAxis;
        Button csv,install,toggle;
        Process installer;
        Func<string> setupMessage;
        bool driverFound;
        const string Release="https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0";
        static TextBlock Step(Canvas panel,int n,double y,string content,double width)
        {
            Inside(Box(panel,26,y,26,26,"#333A43",13),n.ToString(L.Culture),13,Ink.Paper,true,true);
            return Text(panel,content,66,y+2,width-94,15,Ink.Paper,false,false,TextAlignment.Left,54);
        }
        void Game()
        {
            var c=pages[3];
            var left=Panel(c,0,0,512,568);
            var right=Panel(c,528,0,512,568);
            Row(left,L.T("Штатный ввод VKB","Direct VKB input"),26,16,458,32,20,Ink.Paper,true);
            originalAxis=Row(left,"",26,50,458,26,14,Ink.Mint,true);
            Box(left,26,94,458,1,Ink.Grey);
            gameAction=Step(left,1,114,"",512);
            gameBind=Step(left,2,176,"",512);
            Step(left,3,238,L.T("Перенесите настройки вручную, если игра позволяет задать мёртвую зону и кривую.","Copy these values by hand if the game supports dead zones and response curves."),512);
            string[] labels={L.T("Центр","Center"),L.T("Края","Edge"),L.T("Кривизна","Curve"),L.T("Инверсия","Invert")};
            for(int i=0;i<4;i++)
            {
                double x=26+i*117;
                Box(left,x,309,107,70,Ink.Black,7);
                Row(left,labels[i],x,319,107,20,13,Ink.Soft,false,false,TextAlignment.Center);
                gameValues[i]=Row(left,"",x,343,107,26,16,Ink.Paper,true,true,TextAlignment.Center);
            }
            Text(left,L.T("При прямом подключении игра получает исходный сигнал. В CSV сохраняются точки кривой без временного сглаживания.","With direct input, the game gets the raw signal. The CSV contains curve points before smoothing."),26,401,458,14,Ink.Soft,false,false,TextAlignment.Left,78);
            csv=Click(left,L.T("Сохранить кривую в CSV","Save curve as CSV"),26,498,458,42,ExportCurve);
            Row(right,L.T("Виртуальная ось vJoy","vJoy virtual axis"),26,16,458,32,20,Ink.Paper,true);
            vStatus=Row(right,"",26,50,458,26,14,Ink.Soft,true);
            Box(right,26,94,458,1,Ink.Grey);
            virtualGuide=Text(right,"",26,116,458,15,Ink.Paper,false,false,TextAlignment.Left,64);
            Text(right,L.T("Номер устройства","Device ID"),26,187,216,14,Ink.Soft);
            Text(right,L.T("Выходная ось","Output axis"),268,187,216,14,Ink.Soft);
            vId=Combo(right,26,215,216,L.T("Номер виртуального джойстика","Virtual joystick ID"));
            vAxis=Combo(right,268,215,216,L.T("Ось виртуального джойстика","Virtual joystick axis"));
            vId.ItemsSource=Enumerable.Range(1,16).Select(n=>L.T("vJoy №","vJoy #")+n).ToList();vId.SelectedIndex=cfg.OutId-1;
            vAxis.ItemsSource=new[]{"X","Y","Z","Rx","Ry","Rz"};vAxis.SelectedItem=cfg.OutAxis;
            vId.SelectionChanged+=delegate{cfg.OutId=vId.SelectedIndex+1;Changed();};
            vAxis.SelectionChanged+=delegate{cfg.OutAxis=(string)vAxis.SelectedItem;Changed();};
            toggle=Click(right,L.T("Включить вывод","Enable output"),26,271,458,42,delegate
            {
                setupMessage=null;
                if(engine.Active) engine.Stop();
                else if(reading.Axis==null || reading.Axis.Id!=cfg.Axis){Notice(L.T("Подключите устройство VKB и выберите входную ось.","Connect a VKB device and select an input axis."));return;}
                else engine.Connect(cfg.OutId,cfg.OutAxis);
                driverFound=engine.Available;UpdateGame();
            },true);
            outNote=Text(right,"",26,336,458,14,Ink.Soft,false,false,TextAlignment.Left,86);
            Box(right,26,432,458,1,Ink.Grey);
            install=Click(right,L.T("Установить vJoy","Install vJoy"),26,498,458,42,delegate{
                Confirm(L.T("Установить vJoy 2.2.2.0?","Install vJoy 2.2.2.0?"),L.T("Откроется установщик Brunner Elektronik AG. Windows запросит права администратора. Оставьте стандартную папку и компонент Configure vJoy. Драйвер VKB сохранится.","Windows will request admin rights for the Brunner Elektronik AG installer. Keep the default folder and Configure vJoy. The VKB driver stays in place."),L.T("Установить","Install"),InstallDriver);
            });
            Click(right,L.T("Лицензия vJoy","vJoy license"),26,446,224,38,License,false,true);
            Box(right,254.5,455,1,20,Ink.Grey);
            Click(right,ExternalLink(L.T("Страница проекта","Project page")),260,446,224,38,delegate{
                try {Process.Start(new ProcessStartInfo(Release){UseShellExecute=true});}
                catch(Exception){Notice(L.T("Не удалось открыть браузер","Could not open browser"));}
            },false,true,L.T("Страница проекта vJoy","vJoy project page"));
            driverFound=engine.Available;
        }
        void UpdateGame()
        {
            if(vStatus==null) return;
            bool live=reading.Axis!=null && reading.Axis.Id==cfg.Axis;
            originalAxis.Foreground=Ink.B(live?Ink.Mint:Ink.Muted);
            string device=reading.Frame.DeviceName;
            originalAxis.Text=live?L.T("Подключено   ·   ","Connected   ·   ")+cfg.Axis+"   /   "+device:
                reading.Frame.Connected?L.T("Выберите ось в «Калибровке»   ·   ","Select axis in Calibration   ·   ")+device:reading.Frame.Status;
            originalAxis.ToolTip=originalAxis.Text;
            gameAction.Text=!live?L.T("Подключите джойстик или педали VKB и выберите входную ось в «Калибровке».","Connect a VKB stick or pedals. Select an input axis in Calibration."):
                cfg.Stick?L.T("В настройках управления игры выберите действие для оси ","In the game controls, choose an action for axis ")+cfg.Axis+L.T(" контроллера VKB."," on your VKB."):
                L.T("В игре откройте настройки управления и найдите ось рыскания (Rudder / Yaw).","Open the game controls and find the Rudder or Yaw axis.");
            gameBind.Text=!live?L.T("В игре выберите нужное действие и назначьте ему ось устройства VKB.","Choose an action in the game and bind it to a VKB axis."):
                cfg.Stick?L.T("Для привязки переместите только ось ","To bind, move only axis ")+cfg.Axis+L.T(" по всему диапазону."," through its range."):
                L.T("Назначьте ось ","Bind VKB axis ")+cfg.Axis+L.T(" педалей VKB. Проведите педали от упора до упора."," by moving the pedals from stop to stop.");
            virtualGuide.Text=!live?L.T("Выберите входную ось VKB и выходную ось vJoy. Для передачи сигнала оставьте приложение открытым.","Select a VKB input axis and a vJoy output axis. Keep the app open to send input."):
                cfg.Stick?L.T("В vJoy передаётся только ось ","vJoy receives only axis ")+cfg.Axis+L.T(" с настройками профиля. Остальные оси и кнопки назначьте в игре напрямую. Не закрывайте приложение."," with your profile applied. Bind other axes and buttons directly in the game. Keep this app open."):
                L.T("Для оси ","Axis ")+cfg.Axis+L.T(" применяются калибровка, кривая и сглаживание. Оставьте приложение открытым или сверните его."," uses calibration, the response curve and smoothing. Keep the app open or minimized.");
            var p=cfg.Response;
            gameValues[0].Text=p.Dead.ToString("0.#",L.Culture)+L.T(" %","%");
            gameValues[1].Text=p.Edge.ToString("0.#",L.Culture)+L.T(" %","%");
            gameValues[2].Text=p.Expo.ToString("+0;−0;0",L.Culture)+L.T(" %","%");
            gameValues[3].Text=p.Inverted?L.T("Вкл.","On"):L.T("Выкл.","Off");
            csv.IsEnabled=live;
            if(installer!=null && installer.HasExited)
            {
                using(var check=new VirtualOutput()) driverFound=check.Available;
                setupMessage=()=>driverFound?L.T("vJoy найден. Включите вывод.","vJoy found. Enable output."):L.T("vJoy не найден. Проверьте установку.","vJoy missing. Check installation.");
                installer.Dispose();installer=null;
            }
            bool active=engine.Active;
            vStatus.Text=setupMessage!=null?setupMessage():engine.Status;
            vStatus.Foreground=Ink.B(active?Ink.Mint:Ink.Soft);
            vId.IsEnabled=vAxis.IsEnabled=!active;
            toggle.Content=active?L.T("Отключить вывод","Disable output"):L.T("Включить вывод","Enable output");
            toggle.IsEnabled=(live || active) && installer==null && driverFound;
            install.IsEnabled=installer==null && !driverFound && !active;
            install.Content=driverFound?L.T("vJoy установлен","vJoy installed"):installer==null?L.T("Установить vJoy","Install vJoy"):L.T("Установка…","Installing…");
            outNote.Text=driverFound?
                L.T("В Configure vJoy включите ось ","In Configure vJoy, enable ")+cfg.OutAxis+L.T(" устройства №"," on device #")+cfg.OutId+". "+
                (live?L.T("В игре замените привязку VKB ","In the game, remap VKB ")+cfg.Axis+L.T(" на vJoy "," to vJoy ")+cfg.OutAxis+L.T(" и задайте линейный отклик."," and use linear response."):
                    L.T("После подключения VKB включите вывод и назначьте в игре ось vJoy.","Connect VKB, enable output and bind the vJoy axis in the game.")):
                L.T("Установка по желанию. vJoy создаёт отдельный джойстик и сохраняет штатный USB-драйвер VKB. Для передачи профиля выберите в игре ось vJoy.","vJoy is optional. It adds a joystick and keeps the VKB USB driver. Select the vJoy axis in the game to use your profile.");
        }
        void InstallDriver()
        {
            if(installer!=null || engine.Active || driverFound) return;
            try { installer=DriverPackage.Install();setupMessage=()=>L.T("Ожидание установщика…","Waiting for setup…"); }
            catch(System.ComponentModel.Win32Exception e) { setupMessage=()=>e.NativeErrorCode==1223?L.T("Установка отменена","Install canceled"):L.T("Ошибка установки Windows ","Windows setup error ")+e.NativeErrorCode; }
            catch(Exception) {setupMessage=()=>L.T("Не удалось проверить или запустить установщик","Could not verify or start the installer");}
            UpdateGame();
        }
        void License()
        {
            var p=Dialog("vJoy 2.2.2.0",570);
            using(var sr=new StreamReader(typeof(Dashboard).Assembly.GetManifestResourceStream("vjoy-license.txt")))
            {
                var viewer=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                    Content=new TextBlock {Text=sr.ReadToEnd(),Foreground=Ink.B(Ink.Soft),FontSize=13,TextWrapping=TextWrapping.Wrap}};
                Place(p,viewer,28,63,452,420);
            }
            Click(p,L.T("Закрыть","Close"),328,506,152,40,Dismiss);
        }
        void ExportCurve()
        {
            var a=reading.Axis;
            if(a==null) return;
            var dlg=new Microsoft.Win32.SaveFileDialog{Title=L.T("Сохранить точки кривой","Save curve points"),Filter="CSV (*.csv)|*.csv",FileName="VKB-Master-"+a.Id+".csv"};
            if(dlg.ShowDialog()!=true)return;
            try { File.WriteAllText(dlg.FileName,cfg.CurveCsv(a),new UTF8Encoding(true)); Notice(L.T("Кривая сохранена в CSV","Curve saved to CSV")); }
            catch(Exception) { Notice(L.T("Не удалось записать CSV","Could not write CSV")); }
        }
    }
}
