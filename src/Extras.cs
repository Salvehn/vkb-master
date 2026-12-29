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
        TextBlock diagRate,diagFrame,diagAxis;
        TextBlock[] axisName=new TextBlock[3],axisRaw=new TextBlock[3],axisInfo=new TextBlock[3];
        Border[] bars=new Border[3];
        Dictionary<string,int[]> spans=new Dictionary<string,int[]>();
        void Diagnostics()
        {
            var c=pages[2];
            var left=Panel(c,0,0,661,568);
            var right=Panel(c,677,0,363,568);
            Text(left,"Сигнал в реальном времени",24,18,427,20,Ink.Paper,true);
            diagAxis=Text(left,"",467,23,163,14,Ink.Hot,true,true,TextAlignment.Right);
            timeline=Place(left,new Plot{Timeline=true},19,67,615,292);
            for(int i=0;i<3;i++) Box(left,67+i*8,388,5,1.8,"#CAD4E0");
            Text(left,"Вход",100,378,99,14,Ink.Soft);
            Box(left,208,387,25,3,Ink.Hot,2);
            Text(left,"Выход",244,378,150,14,Ink.Soft);
            Click(left,"Очистить",490,369,141,37,delegate{spans.Clear();timeline.Clear();});
            Box(left,24,433,608,1,Ink.Grey);
            Text(left,"Частота отчётов USB",28,459,300,14,Ink.Soft);
            diagRate=Text(left,"",26,487,252,25,Ink.Paper,true,true);
            Text(left,"Получено отчётов",348,459,280,14,Ink.Soft);
            diagFrame=Text(left,"",346,487,275,25,Ink.Paper,true,true);
            Text(right,"Оси устройства",24,18,312,20,Ink.Paper,true);
            Text(right,"Данные до обработки",24,52,312,14,Ink.Soft);
            for(int i=0;i<3;i++)
            {
                double y=97+i*113;
                axisName[i]=Text(right,"",24,y,125,17,Ink.Paper,true,true);
                axisRaw[i]=Text(right,"",146,y,189,16,Ink.Paper,true,true,TextAlignment.Right);
                Box(right,24,y+37,310,6,Ink.Grey,3);
                bars[i]=Box(right,24,y+37,0,6,Ink.Hot,3);
                axisInfo[i]=Text(right,"",24,y+54,313,14,Ink.Soft);
            }
            Box(right,24,433,312,1,Ink.Grey);
            Text(right,"Идентификатор USB",24,459,312,14,Ink.Soft);
            Text(right,"231D  /  011F",24,491,311,19,Ink.Paper,true,true);
        }
        void UpdateDiag()
        {
            var axes=reading.Frame.Axes;
            if(!reading.Frame.Connected) spans.Clear();
            foreach(var a in axes)
            {
                int[] range;
                if(!spans.TryGetValue(a.Id,out range)) spans[a.Id]=range=new[]{a.Value,a.Value};
                range[0]=Math.Min(a.Value,range[0]);range[1]=Math.Max(a.Value,range[1]);
            }
            timeline.Update(reading.Axis!=null,reading.Input,reading.Output);
            if(selected!=2) return;
            diagAxis.Text="Ось "+cfg.Axis+"   /   %";
            diagRate.Text=reading.Frame.Hertz>0?reading.Frame.Hertz.ToString("F1")+" Гц":"—";
            diagFrame.Text=reading.Frame.Sequence.ToString();
            for(int i=0;i<3;i++)
            {
                var a=i<axes.Length?axes[i]:null;
                bool chosen=a!=null && a.Id==cfg.Axis;
                axisName[i].Text=a!=null?a.Name+(chosen?" · вход":""):"—";
                axisName[i].Foreground=bars[i].Background=Ink.B(chosen?Ink.Hot:Ink.Soft);
                axisRaw[i].Text=a!=null?a.Value+" / "+a.Maximum:"—";
                bars[i].Width=a==null?0:310.0*(a.Value-a.Minimum)/(a.Maximum-a.Minimum);
                axisInfo[i].Text=a!=null?"За сеанс     "+spans[a.Id][0]+"  …  "+spans[a.Id][1]:"Нет данных";
            }
        }

        TextBlock originalAxis,advice,vStatus,outNote;
        ComboBox vId,vAxis;
        Button csv,install,toggle;
        Process installer;
        string setupMessage;
        bool driverFound;
        const string Release="https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0";
        static void Step(Canvas panel,int n,double y,string content,double width)
        {
            Box(panel,26,y,26,26,"#333A43",13);
            Text(panel,n.ToString(),26,y+3,26,13,Ink.Paper,true,true,TextAlignment.Center);
            Text(panel,content,66,y-2,width-92,15,Ink.Paper,false,false,TextAlignment.Left,68);
        }
        void Game()
        {
            var c=pages[3];
            var left=Panel(c,0,0,512,568);
            var right=Panel(c,528,0,512,568);
            Text(left,"Штатный ввод VKB",25,21,461,21,Ink.Paper,true);
            originalAxis=Text(left,"",26,60,459,14,Ink.Mint,true);
            Step(left,1,116,"В игре откройте настройки управления и найдите ось рыскания (Rudder / Yaw).",512);
            Step(left,2,182,"Назначьте физическую ось VKBsim T-Rudder. Проведите педали от упора до упора.",512);
            Step(left,3,248,"Перенесите настройки вручную, если игра позволяет задать мёртвую зону и кривую.",512);
            Box(left,25,317,458,1,Ink.Grey);
            advice=Text(left,"",26,337,459,15,Ink.Paper,true,false,TextAlignment.Left,60);
            Text(left,"Игра читает педали напрямую. Профиль приложения не меняет этот сигнал. В CSV записаны точки кривой без временного сглаживания.",26,402,451,14,Ink.Soft,false,false,TextAlignment.Left,83);
            csv=Click(left,"Сохранить кривую в CSV",25,497,459,43,ExportCurve);
            Text(right,"Виртуальная ось vJoy",25,21,461,21,Ink.Paper,true);
            vStatus=Text(right,"",26,60,460,14,Ink.Soft,true);
            Text(right,"Игра получает калибровку, кривую и сглаживание из активного профиля. Оставьте приложение открытым или сверните его.",26,103,452,15,Ink.Paper,false,false,TextAlignment.Left,78);
            Text(right,"Номер устройства",26,200,209,14,Ink.Soft);
            Text(right,"Выходная ось",268,200,210,14,Ink.Soft);
            vId=Combo(right,26,229,215,"Номер виртуального джойстика");
            vAxis=Combo(right,268,229,216,"Ось виртуального джойстика");
            vId.ItemsSource=Enumerable.Range(1,16).Select(n=>"vJoy №"+n).ToList();vId.SelectedIndex=cfg.OutId-1;
            vAxis.ItemsSource=new[]{"X","Y","Z","Rx","Ry","Rz"};vAxis.SelectedItem=cfg.OutAxis;
            vId.SelectionChanged+=delegate{cfg.OutId=vId.SelectedIndex+1;Changed();};
            vAxis.SelectionChanged+=delegate{cfg.OutAxis=(string)vAxis.SelectedItem;Changed();};
            toggle=Click(right,"Включить вывод",26,286,458,43,delegate
            {
                setupMessage=null;
                if(engine.Active) engine.Stop();
                else if(reading.Axis==null){Notice("Подключите педали и выберите входную ось.");return;}
                else engine.Connect(cfg.OutId,cfg.OutAxis);
                driverFound=engine.Available;UpdateGame();
            },true);
            outNote=Text(right,"",26,349,456,14,Ink.Soft,false,false,TextAlignment.Left,89);
            Box(right,26,446,458,1,Ink.Grey);
            install=Click(right,"Установить vJoy",26,465,229,40,delegate{
                Confirm("Установить vJoy 2.2.2.0?","Откроется установщик Brunner Elektronik AG. Windows запросит права администратора. Оставьте стандартную папку и компонент Configure vJoy. Драйвер VKB сохранится.","Установить",InstallDriver);
            });
            Click(right,"Страница проекта ↗",265,465,217,40,delegate{
                try {Process.Start(new ProcessStartInfo(Release){UseShellExecute=true});}
                catch(Exception){Notice("Не удалось открыть браузер");}
            },false,true);
            Click(right,"Лицензия vJoy",25,510,151,35,License,false,true).FontSize=13;
            driverFound=engine.Available;
        }
        void UpdateGame()
        {
            if(vStatus==null) return;
            bool live=reading.Axis!=null;
            originalAxis.Foreground=Ink.B(live?Ink.Mint:Ink.Muted);
            originalAxis.Text=live?"Подключено   ·   VKBsim T-Rudder   /   "+cfg.Axis:reading.Frame.Connected?"Выберите входную ось в разделе «Калибровка»":reading.Frame.Status;
            var p=cfg.Selected;
            advice.Text="Центр   "+p.Dead.ToString("0.#")+" %      ·      Края   "+p.Edge.ToString("0.#")+" %      ·      Кривизна   "+p.Expo+" %\nИнверсия   "+(p.Inverted?"вкл.":"выкл.");
            csv.IsEnabled=live;
            if(installer!=null && installer.HasExited)
            {
                using(var check=new VirtualOutput()) driverFound=check.Available;
                setupMessage=driverFound?"vJoy найден. Включите вывод.":"vJoy не найден. Проверьте установку.";
                installer.Dispose();installer=null;
            }
            bool active=engine.Active;
            vStatus.Text=setupMessage??engine.Status;
            vStatus.Foreground=Ink.B(active?Ink.Mint:Ink.Soft);
            vId.IsEnabled=vAxis.IsEnabled=!active;
            toggle.Content=active?"Отключить вывод":"Включить вывод";
            toggle.IsEnabled=(live || active) && installer==null && driverFound;
            install.IsEnabled=installer==null && !driverFound && !active;
            install.Content=driverFound?"vJoy установлен":installer==null?"Установить vJoy":"Установка…";
            outNote.Text=driverFound?
                "В Configure vJoy включите ось "+cfg.OutAxis+" устройства №"+cfg.OutId+". В игре назначьте на рыскание только эту ось vJoy. Уберите привязку VKB и выставьте линейный отклик.":
                "Установка по желанию. vJoy создаёт отдельный джойстик и не заменяет штатный USB-драйвер. Для передачи профиля выберите в игре ось vJoy.";
        }
        void InstallDriver()
        {
            if(installer!=null || engine.Active || driverFound) return;
            try { installer=DriverPackage.Install();setupMessage="Ожидание установщика…"; }
            catch(System.ComponentModel.Win32Exception e) { setupMessage=e.NativeErrorCode==1223?"Установка отменена":"Ошибка установки Windows "+e.NativeErrorCode; }
            catch(Exception) {setupMessage="Не удалось проверить или запустить установщик";}
            UpdateGame();
        }
        void License()
        {
            var p=Dialog("vJoy 2.2.2.0",570);
            using(var sr=new StreamReader(typeof(Dashboard).Assembly.GetManifestResourceStream("vjoy-license.txt")))
            {
                var viewer=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                    Content=new TextBlock {Text=sr.ReadToEnd(),Foreground=Ink.B(Ink.Soft),FontSize=13,TextWrapping=TextWrapping.Wrap}};
                Place(p,viewer,26,63,454,420);
            }
            Click(p,"Закрыть",328,506,152,40,Dismiss);
        }
        void ExportCurve()
        {
            var a=reading.Axis;
            if(a==null) return;
            var dlg=new Microsoft.Win32.SaveFileDialog{Title="Сохранить точки кривой",Filter="CSV (*.csv)|*.csv",FileName="T-Rudder-"+a.Name+".csv"};
            if(dlg.ShowDialog()!=true)return;
            try { File.WriteAllText(dlg.FileName,cfg.CurveCsv(a),new UTF8Encoding(true)); Notice("Кривая сохранена в CSV"); }
            catch(Exception) { Notice("Не удалось записать CSV"); }
        }
    }
}
