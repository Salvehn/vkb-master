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
        Button updateButton,updateAction;
        TextBlock updateName,updateDetails,transfer;
        Border updateBar;
        Canvas updateCard;
        readonly bool installed=ReleasePlan.Installed();
        enum UpdateState {Idle, Checking, Current, Available, Downloading, Ready, Error, Installing}
        UpdateState stage;
        ReleasePlan plan;
        ReleaseFile artifact;
        string localUpdate;
        Func<string> failure;
        long bytes;
        double rate;
        DateTime nextCheck;
        bool backgroundChecks;
        CancellationTokenSource download;
        CancellationTokenSource ending=new CancellationTokenSource();
        readonly ReleaseHttp http=new ReleaseHttp();
        bool UpdateBusy {get{return wizard!=null || engine.Active || installer!=null;}}
        static string MB(double value) {return (value/1048576).ToString("F1",L.Culture)+L.T(" МБ"," MB");}
        void InitUpdates(bool live)
        {
            backgroundChecks=live;
            nextCheck=DateTime.UtcNow.AddSeconds(15);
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
            if(wizard!=null){Notice(L.T("Завершите или отмените калибровку","Finish or cancel calibration"));return;}
            var c=Dialog(L.T("Обновления","Updates"),376);
            updateCard=c;
            Text(c,"VKB Master   ·   "+ReleasePlan.Current+"   ·   "+(installed?L.T("Установленная версия","Installed version"):L.T("Переносимая версия","Portable version")),28,63,455,14,Ink.Soft);
            Box(c,28,101,452,1,Ink.Grey);
            updateName=Text(c,"",28,120,454,18,Ink.Paper,true);
            updateDetails=Text(c,"",28,157,454,14,Ink.Soft,false,false,TextAlignment.Left,68);
            Box(c,28,234,452,4,Ink.Grey,2);
            updateBar=Box(c,28,234,0,4,Ink.Hot,2);
            transfer=Text(c,"",28,249,453,13,Ink.Soft);
            Click(c,L.T("Закрыть","Close"),28,302,103,42,Dismiss);
            Click(c,ExternalLink(L.T("Релизы","Releases")),139,302,100,42,delegate{OpenLink(ReleasePlan.Releases+"/latest");},false,true,L.T("Релизы на GitHub","GitHub releases"));
            updateAction=Click(c,L.T("Проверить","Check"),247,302,233,42,UpdateAction,true);
            PaintUpdate();
        }
        void OpenLink(string url)
        {
            try {Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
            catch(Exception){ Notice(L.T("Не удалось открыть ссылку","Couldn’t open the link")); }
        }
        void PaintUpdate()
        {
            bool found=stage==UpdateState.Available || stage==UpdateState.Ready;
            updateButton.Foreground=Ink.B(found?Ink.Hot:Ink.Soft);
            updateButton.Content=IconText(RefreshIcon,found?L.T("Новая версия","New version"):stage==UpdateState.Downloading?L.T("Загрузка…","Downloading…"):L.T("Обновления","Updates"));
            if(updateCard==null || !shade.Children.Contains(updateCard.Parent as UIElement)) return;
            string name=L.T("Проверка версий","Update check"),detail=L.T("Автоматическая проверка через GitHub при запуске и затем каждые шесть часов. Скачивание начинается только по вашей команде.","VKB Master checks GitHub at startup and every six hours. Downloads start only when you choose.");
            string caption=L.T("Проверить","Check"),info=L.T("Канал обновлений   ·   Стабильный","Update channel   ·   Stable");
            bool enabled=true;
            switch(stage)
            {
                case UpdateState.Checking:
                    name=L.T("Проверяем GitHub Releases…","Checking GitHub releases…");caption=L.T("Проверка…","Checking…");enabled=false;break;
                case UpdateState.Current:
                    name=L.T("У вас актуальная версия","You’re up to date");
                    detail=L.T("Проверка завершена. Подпись манифеста подтверждена. Следующая проверка пройдёт автоматически.","Manifest signature verified. The next check is automatic.");
                    caption=L.T("Проверить ещё раз","Check again");break;
                case UpdateState.Available:
                    name=L.T("Доступна версия ","New version ")+plan.Version;
                    detail=installed?L.T("После загрузки вы сможете установить обновление с перезапуском. Профили сохранятся.","After downloading, choose “Update and restart”. Your profiles will be kept."):L.T("Скачайте проверенный EXE. Чтобы перейти на новую версию, закройте текущую и замените файл. Профили сохранятся.","Download the verified EXE. Close the app and replace the old EXE. Your profiles will be kept.");
                    caption=L.T("Скачать  ·  ","Download  ·  ")+MB(artifact.size);info=L.T("Подпись манифеста подтверждена","Manifest signature verified");break;
                case UpdateState.Downloading:
                    name=L.T("Загружаем версию ","Downloading ")+plan.Version;
                    detail=L.T("После загрузки сверим размер файла и контрольную сумму SHA-256 с подписанным манифестом.","We’ll check the file size and SHA-256 against the signed manifest.");
                    caption=L.T("Отменить","Cancel");info=MB(bytes)+L.T(" из "," of ")+MB(artifact.size)+"   ·   "+MB(rate)+L.T("/с","/s");break;
                case UpdateState.Ready:
                    name=String.Format(L.Culture,L.T("Версия {0} готова","Version {0} ready"),plan.Version);
                    detail=installed?(UpdateBusy?L.T("Завершите калибровку или установку драйвера и отключите вывод в игру, чтобы обновиться.","Finish calibration or driver setup and stop game output before updating."):L.T("Программа сохранит настройки, закроется и запустится снова после установки.","The app will save settings, close and restart after installation.")):L.T("Откройте папку, закройте текущую версию и замените старую программу скачанным EXE. Ваши профили сохранятся.","Open the folder, close the app and replace the old EXE with the download. Your profiles will be kept.");
                    caption=installed?L.T("Обновить и перезапустить","Update and restart"):L.T("Открыть папку","Open folder");
                    enabled=!installed || !UpdateBusy;info=L.T("Подпись, размер и SHA-256 проверены","Signature, size and SHA-256 verified");break;
                case UpdateState.Error:
                    name=L.T("Обновление не завершено","Update incomplete");detail=failure();caption=L.T("Повторить проверку","Retry");break;
                case UpdateState.Installing:
                    name=L.T("Начинаем установку…","Starting setup…");detail=L.T("После установки программа запустится снова.","The app will restart after setup.");caption=L.T("Установка…","Installing…");enabled=false;break;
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
                failure=()=>L.T("Не удалось проверить подлинность или целостность обновления. Установка отменена.","Update verification failed. Installation canceled.");
            else if(ex is UnauthorizedAccessException)
                failure=()=>L.T("Нет доступа к папке обновлений. Проверьте права на запись.","Can’t write to the update folder. Check permissions.");
            else failure=()=>L.T("Не удалось получить или открыть файлы обновления. Проверьте подключение к GitHub и повторите попытку.","Couldn’t download or open the update. Check your connection to GitHub and try again.");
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
                    {updateDetails.Text=L.T("Не удалось сохранить профиль или приложение занято.","Couldn’t save the profile or the app is busy.");return;}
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
