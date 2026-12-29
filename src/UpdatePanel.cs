using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        const string RefreshIcon="M18,8 A8,8 0 0 0 4,5 L2,8 M2,2 V8 H8 M2,12 A8,8 0 0 0 16,15 L18,12 M18,18 V12 H12";
        Button updateButton,updateAction,versionButton;
        TextBlock updateName,updateDetails,transfer;
        Border updateBar;
        Canvas updateCard;
        readonly bool installed=ReleasePlan.Installed();
        enum UpdateState {Idle, Checking, Current, Available, Downloading, Ready, Error, Installing}
        UpdateState stage;
        ReleasePlan plan;
        ReleaseFile artifact;
        string localUpdate, failure;
        long bytes;
        double rate;
        DateTime nextCheck;
        bool backgroundChecks;
        CancellationTokenSource download;
        CancellationTokenSource ending=new CancellationTokenSource();
        readonly ReleaseHttp http=new ReleaseHttp();
        bool UpdateBusy {get{return wizard!=null || engine.Active || installer!=null;}}
        static string MB(double value) {return (value/1048576).ToString("F1")+" МБ";}
        void InitUpdates(bool live)
        {
            backgroundChecks=live;
            nextCheck=DateTime.UtcNow.AddSeconds(15);
            updateButton=Click(this,IconText(RefreshIcon,"Обновления"),798,80,152,38,ShowUpdates,false,true,"Проверить обновления T-Rudder Control");
            Box(this,961,88,1,23,Ink.Grey);
            var ver=versionButton=Click(this,"v"+ReleasePlan.Current,971,80,99,38,ShowUpdates,false,true,"О программе и обновления");
            ver.FontFamily=new FontFamily("Cascadia Mono, Consolas");
            ver.FontSize=13;
        }
        void TickUpdates()
        {
            if(updateCard!=null && stage==UpdateState.Ready && installed && updateAction.IsEnabled==UpdateBusy)
                PaintUpdate();
            if(backgroundChecks && DateTime.UtcNow>=nextCheck && !disposed)
            {
                nextCheck=DateTime.UtcNow.AddHours(6);
                if(stage==UpdateState.Idle || stage==UpdateState.Current || stage==UpdateState.Error || stage==UpdateState.Available)
                    CheckRelease();
            }
        }
        internal void ShowUpdates()
        {
            if(wizard!=null){Notice("Завершите или отмените калибровку");return;}
            var c=Dialog("Обновления",376);
            updateCard=c;
            Text(c,"T-Rudder Control   ·   "+ReleasePlan.Current+"   ·   "+(installed?"Установленная версия":"Переносимая версия"),28,63,455,14,Ink.Soft);
            Box(c,28,101,452,1,Ink.Grey);
            updateName=Text(c,"",28,120,454,18,Ink.Paper,true);
            updateDetails=Text(c,"",28,157,454,14,Ink.Soft,false,false,TextAlignment.Left,68);
            Box(c,28,234,452,4,Ink.Grey,2);
            updateBar=Box(c,28,234,0,4,Ink.Hot,2);
            transfer=Text(c,"",28,249,453,13,Ink.Soft);
            Click(c,"Закрыть",26,302,103,42,Dismiss);
            Click(c,"Релизы ↗",131,302,106,42,delegate{OpenLink(ReleasePlan.Releases+"/latest");},false,true);
            updateAction=Click(c,"Проверить",247,302,233,42,UpdateAction,true);
            PaintUpdate();
        }
        void OpenLink(string url)
        {
            try {Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
            catch(Exception){ Notice("Не удалось открыть ссылку"); }
        }
        void PaintUpdate()
        {
            bool found=stage==UpdateState.Available || stage==UpdateState.Ready;
            updateButton.Foreground=Ink.B(found?Ink.Hot:Ink.Soft);
            updateButton.Content=IconText(RefreshIcon,found?"Новая версия":stage==UpdateState.Downloading?"Загрузка…":"Обновления");
            if(updateCard==null || !shade.Children.Contains(updateCard.Parent as UIElement)) return;
            string name="Проверка версий",detail="Автоматическая проверка через GitHub при запуске и затем каждые шесть часов. Скачивание начинается только по вашей команде.";
            string caption="Проверить",info="Канал обновлений   ·   Стабильный";
            bool enabled=true;
            switch(stage)
            {
                case UpdateState.Checking:
                    name="Проверяем GitHub Releases…";caption="Проверка…";enabled=false;break;
                case UpdateState.Current:
                    name="У вас актуальная версия";
                    detail="Проверка завершена. Подпись манифеста подтверждена. Следующая проверка пройдёт автоматически.";
                    caption="Проверить ещё раз";break;
                case UpdateState.Available:
                    name="Доступна версия "+plan.Version;
                    detail=installed?"После загрузки вы сможете установить обновление с перезапуском. Профили сохранятся.":"Скачайте проверенный EXE. Чтобы перейти на новую версию, закройте текущую и замените файл. Профили сохранятся.";
                    caption="Скачать  ·  "+MB(artifact.size);info="Подпись манифеста подтверждена";break;
                case UpdateState.Downloading:
                    name="Загружаем версию "+plan.Version;
                    detail="После загрузки сверим размер файла и контрольную сумму SHA-256 с подписанным манифестом.";
                    caption="Отменить";info=MB(bytes)+" из "+MB(artifact.size)+"   ·   "+MB(rate)+"/с";break;
                case UpdateState.Ready:
                    name="Версия "+plan.Version+" готова";
                    detail=installed?(UpdateBusy?"Завершите калибровку или установку драйвера и отключите вывод в игру, чтобы обновиться.":"Программа сохранит настройки, закроется и запустится снова после установки."):"Откройте папку, закройте текущую версию и замените старую программу скачанным EXE. Ваши профили сохранятся.";
                    caption=installed?"Обновить и перезапустить":"Открыть папку";
                    enabled=!installed || !UpdateBusy;info="Подпись, размер и SHA-256 проверены";break;
                case UpdateState.Error:
                    name="Обновление не завершено";detail=failure;caption="Повторить проверку";break;
                case UpdateState.Installing:
                    name="Начинаем установку…";detail="После установки программа запустится снова.";caption="Установка…";enabled=false;break;
            }
            updateAction.Content=caption;updateAction.IsEnabled=enabled;
            updateName.Text=name;updateDetails.Text=detail;transfer.Text=info;
            updateBar.Width=stage==UpdateState.Ready || stage==UpdateState.Current ? 452 :
                stage==UpdateState.Downloading?Math.Min(452,452.0*bytes/artifact.size):0;
        }
        void UpdateAction()
        {
            if(stage==UpdateState.Downloading){ if(download!=null)download.Cancel();return;}
            if(stage==UpdateState.Available){StartDownload();return;}
            if(stage==UpdateState.Ready){ApplyUpdate();return;}
            if(stage==UpdateState.Checking || stage==UpdateState.Installing) return;
            CheckRelease();
        }
        void UpdateFailed(Exception ex)
        {
            stage=UpdateState.Error;
            if(ex is CryptographicException || ex is InvalidDataException || ex is FormatException || ex is ArgumentException)
                failure="Не удалось проверить подлинность или целостность обновления. Установка отменена.";
            else if(ex is UnauthorizedAccessException)
                failure="Нет доступа к папке обновлений. Проверьте права на запись.";
            else failure="Не удалось получить или открыть файлы обновления. Проверьте подключение к GitHub и повторите попытку.";
            if(!disposed)PaintUpdate();
        }
        async void CheckRelease()
        {
            try
            {
                nextCheck=DateTime.UtcNow.AddHours(6);
                stage=UpdateState.Checking;PaintUpdate();
                var raw=await http.ManifestAsync(ending.Token);
                if(disposed)return;
                plan=ReleasePlan.Parse(raw);
                artifact=installed?plan.Installer:plan.Portable;
                stage=plan.Newer?UpdateState.Available:UpdateState.Current;
                PaintUpdate();
            }
            catch(Exception e){if(!disposed)UpdateFailed(e);}
        }
        async void StartDownload()
        {
            if(disposed || plan==null || !plan.Newer || stage!=UpdateState.Available)return;
            using(var cancel=CancellationTokenSource.CreateLinkedTokenSource(ending.Token,CancellationToken.None))
            {
                download=cancel;
                string pending=null;
                bool ownPending=false;
                try
                {
                    stage=UpdateState.Downloading;bytes=0;rate=0;PaintUpdate();
                    string cache=Path.Combine(Path.GetDirectoryName(file),"updates",Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(cache);
                    pending=Path.Combine(cache,artifact.name+".part");
                    var target=Path.Combine(cache,artifact.name);
                    await http.DownloadAsync(new Uri(artifact.url),artifact.size,pending,delegate(long count,double speed){
                        if(disposed)return;
                        Dispatcher.BeginInvoke(new Action(delegate{
                            if(!disposed && stage==UpdateState.Downloading && download==cancel)
                              {bytes=count;rate=speed;PaintUpdate();}
                        }));
                    },cancel.Token);
                    ownPending=true;
                    await Task.Run(delegate{using(artifact.OpenVerified(pending)){}});
                    cancel.Token.ThrowIfCancellationRequested();
                    File.Move(pending,target);ownPending=false;
                    localUpdate=target;stage=UpdateState.Ready;
                }
                catch(Exception e)
                {
                    if(cancel.IsCancellationRequested)stage=UpdateState.Available;
                    else UpdateFailed(e);
                }
                finally
                {
                    download=null;
                    if(ownPending)try {File.Delete(pending);}catch(Exception){}
                    if(!disposed)PaintUpdate();
                }
            }
        }
        void ApplyUpdate()
        {
            if(plan==null || !plan.Newer || stage!=UpdateState.Ready || (installed && UpdateBusy))return;
            try
            {
                using(artifact.OpenVerified(localUpdate))
                {
                    if(!installed)
                    {
                        Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
                          "/select,\""+localUpdate+"\""){UseShellExecute=false});
                        return;
                    }
                    if(dirty) SaveNow();
                    if(dirty || !ReleasePlan.Installed() || UpdateBusy)
                    {updateDetails.Text="Не удалось сохранить профиль или приложение занято.";return;}
                    using(var current=Process.GetCurrentProcess())
                    using(var child=Process.Start(new ProcessStartInfo(localUpdate,"/S /UPDATE /PID="+current.Id){
                        UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(localUpdate)}))
                    {
                        if(child==null) throw new IOException();
                    }
                }
                stage=UpdateState.Installing;PaintUpdate();
                Application.Current.Shutdown();
            }
            catch(Exception e){UpdateFailed(e);}
        }
        void DisposeUpdates()
        {
            ending.Cancel();http.Dispose();ending.Dispose();
        }
    }
}
