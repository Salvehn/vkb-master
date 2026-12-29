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
            Row(left,"Сигнал в реальном времени",24,16,427,32,20,Ink.Paper,true);
            diagAxis=Row(left,"",467,16,167,32,14,Ink.Hot,true,true,TextAlignment.Right);
            timeline=Place(left,new Plot{Timeline=true},20,67,618,292);
            for(int i=0;i<3;i++) Box(left,67+i*8,387,5,2,"#CAD4E0");
            Row(left,"Вход",100,369,99,38,14,Ink.Soft);
            Box(left,208,386.5,25,3,Ink.Hot,2);
            Row(left,"Выход",244,369,150,38,14,Ink.Soft);
            clearHistory=Click(left,"Очистить",493,369,141,38,delegate{spans.Clear();timeline.Clear();});
            Box(left,24,433,610,1,Ink.Grey);
            Text(left,"Частота отчётов USB",24,459,300,14,Ink.Soft);
            diagRate=Row(left,"",24,484,252,36,25,Ink.Paper,true,true);
            Text(left,"Получено отчётов",346,459,288,14,Ink.Soft);
            diagFrame=Row(left,"",346,484,288,36,25,Ink.Paper,true,true);
            Row(right,"Оси устройства",24,16,314,32,20,Ink.Paper,true);
            Text(right,"Данные до обработки",24,52,314,14,Ink.Soft);
            for(int i=0;i<3;i++)
            {
                var row=axisRows[i]=Place(right,new Canvas(),24,97+i*113,314,88);
                axisName[i]=Row(row,"",0,0,120,26,17,Ink.Paper,true,true);
                axisRaw[i]=Row(row,"",128,0,186,26,16,Ink.Paper,true,true,TextAlignment.Right);
                Box(row,0,37,314,6,Ink.Grey,3);
                bars[i]=Box(row,0,37,0,6,Ink.Hot,3);
                axisInfo[i]=Text(row,"",0,54,314,14,Ink.Soft);
            }
            noAxes=Box(right,24,97,314,302,Ink.Black,8);
            var empty=new Canvas();
            noAxes.Child=empty;
            Row(empty,"Ожидание подключения",16,98,282,32,16,Ink.Paper,true,false,TextAlignment.Center);
            Text(empty,"После подключения педалей здесь появятся оси и их диапазоны.",27,140,260,14,Ink.Soft,false,false,TextAlignment.Center,66);
            Box(right,24,433,314,1,Ink.Grey);
            Text(right,"Идентификатор USB",24,459,314,14,Ink.Soft);
            Row(right,"231D  /  011F",24,484,314,36,19,Ink.Paper,true,true);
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
            clearHistory.IsEnabled=axes.Length>0;
            noAxes.Visibility=axes.Length==0?Visibility.Visible:Visibility.Collapsed;
            diagAxis.Text=reading.Axis==null?"":"Ось "+cfg.Axis+", %";
            diagRate.Text=reading.Frame.Hertz>0?reading.Frame.Hertz.ToString("F1")+" Гц":"—";
            diagFrame.Text=reading.Frame.Sequence.ToString();
            for(int i=0;i<3;i++)
            {
                axisRows[i].Visibility=i<axes.Length?Visibility.Visible:Visibility.Collapsed;
                if(i>=axes.Length) continue;
                var a=axes[i];
                bool chosen=a.Id==cfg.Axis;
                axisName[i].Text=a.Name+(chosen?" · вход":"");
                axisName[i].Foreground=bars[i].Background=Ink.B(chosen?Ink.Hot:Ink.Soft);
                axisRaw[i].Text=a.Value+" / "+a.Maximum;
                bars[i].Width=314.0*(a.Value-a.Minimum)/(a.Maximum-a.Minimum);
                axisInfo[i].Text="За сеанс     "+spans[a.Id][0]+"  …  "+spans[a.Id][1];
            }
        }

        TextBlock originalAxis,vStatus,outNote;
        readonly TextBlock[] gameValues=new TextBlock[4];
        ComboBox vId,vAxis;
        Button csv,install,toggle;
        Process installer;
        string setupMessage;
        bool driverFound;
        const string Release="https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0";
        static void Step(Canvas panel,int n,double y,string content,double width)
        {
            Inside(Box(panel,26,y,26,26,"#333A43",13),n.ToString(),13,Ink.Paper,true,true);
            Text(panel,content,66,y+2,width-94,15,Ink.Paper,false,false,TextAlignment.Left,54);
        }
        void Game()
        {
            var c=pages[3];
            var left=Panel(c,0,0,512,568);
            var right=Panel(c,528,0,512,568);
            Row(left,"Штатный ввод VKB",26,16,458,32,20,Ink.Paper,true);
            originalAxis=Row(left,"",26,50,458,26,14,Ink.Mint,true);
            Box(left,26,94,458,1,Ink.Grey);
            Step(left,1,114,"В игре откройте настройки управления и найдите ось рыскания (Rudder / Yaw).",512);
            Step(left,2,176,"Назначьте ось VKBsim T-Rudder. Проведите педали от упора до упора.",512);
            Step(left,3,238,"Перенесите настройки вручную, если игра позволяет задать мёртвую зону и кривую.",512);
            string[] labels={"Центр","Края","Кривизна","Инверсия"};
            for(int i=0;i<4;i++)
            {
                double x=26+i*117;
                Box(left,x,309,107,70,Ink.Black,7);
                Row(left,labels[i],x,319,107,20,13,Ink.Soft,false,false,TextAlignment.Center);
                gameValues[i]=Row(left,"",x,343,107,26,16,Ink.Paper,true,true,TextAlignment.Center);
            }
            Text(left,"При прямом подключении игра получает исходный сигнал. В CSV сохраняются точки кривой без временного сглаживания.",26,401,458,14,Ink.Soft,false,false,TextAlignment.Left,78);
            csv=Click(left,"Сохранить кривую в CSV",26,498,458,42,ExportCurve);
            Row(right,"Виртуальная ось vJoy",26,16,458,32,20,Ink.Paper,true);
            vStatus=Row(right,"",26,50,458,26,14,Ink.Soft,true);
            Box(right,26,94,458,1,Ink.Grey);
            Text(right,"Игра получает калибровку, кривую и сглаживание из активного профиля. Оставьте приложение открытым или сверните его.",26,116,458,15,Ink.Paper,false,false,TextAlignment.Left,64);
            Text(right,"Номер устройства",26,187,216,14,Ink.Soft);
            Text(right,"Выходная ось",268,187,216,14,Ink.Soft);
            vId=Combo(right,26,215,216,"Номер виртуального джойстика");
            vAxis=Combo(right,268,215,216,"Ось виртуального джойстика");
            vId.ItemsSource=Enumerable.Range(1,16).Select(n=>"vJoy №"+n).ToList();vId.SelectedIndex=cfg.OutId-1;
            vAxis.ItemsSource=new[]{"X","Y","Z","Rx","Ry","Rz"};vAxis.SelectedItem=cfg.OutAxis;
            vId.SelectionChanged+=delegate{cfg.OutId=vId.SelectedIndex+1;Changed();};
            vAxis.SelectionChanged+=delegate{cfg.OutAxis=(string)vAxis.SelectedItem;Changed();};
            toggle=Click(right,"Включить вывод",26,271,458,42,delegate
            {
                setupMessage=null;
                if(engine.Active) engine.Stop();
                else if(reading.Axis==null){Notice("Подключите педали и выберите входную ось.");return;}
                else engine.Connect(cfg.OutId,cfg.OutAxis);
                driverFound=engine.Available;UpdateGame();
            },true);
            outNote=Text(right,"",26,336,458,14,Ink.Soft,false,false,TextAlignment.Left,86);
            Box(right,26,432,458,1,Ink.Grey);
            install=Click(right,"Установить vJoy",26,498,458,42,delegate{
                Confirm("Установить vJoy 2.2.2.0?","Откроется установщик Brunner Elektronik AG. Windows запросит права администратора. Оставьте стандартную папку и компонент Configure vJoy. Драйвер VKB сохранится.","Установить",InstallDriver);
            });
            Click(right,"Лицензия vJoy",26,446,224,38,License,false,true);
            Box(right,254.5,455,1,20,Ink.Grey);
            Click(right,ExternalLink("Страница проекта"),260,446,224,38,delegate{
                try {Process.Start(new ProcessStartInfo(Release){UseShellExecute=true});}
                catch(Exception){Notice("Не удалось открыть браузер");}
            },false,true,"Страница проекта vJoy");
            driverFound=engine.Available;
        }
        void UpdateGame()
        {
            if(vStatus==null) return;
            bool live=reading.Axis!=null;
            originalAxis.Foreground=Ink.B(live?Ink.Mint:Ink.Muted);
            originalAxis.Text=live?"Подключено   ·   VKBsim T-Rudder   /   "+cfg.Axis:reading.Frame.Connected?"Выберите входную ось в разделе «Калибровка»":reading.Frame.Status;
            var p=cfg.Selected;
            gameValues[0].Text=p.Dead.ToString("0.#")+" %";
            gameValues[1].Text=p.Edge.ToString("0.#")+" %";
            gameValues[2].Text=p.Expo.ToString("+0;−0;0")+" %";
            gameValues[3].Text=p.Inverted?"Вкл.":"Выкл.";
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
                Place(p,viewer,28,63,452,420);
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
