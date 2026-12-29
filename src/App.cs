using System;
using System.IO;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Reflection;
[assembly:AssemblyTitle("T-Rudder Control")]
[assembly:AssemblyProduct("T-Rudder Control")]
[assembly:AssemblyDescription("Настройка педалей VKB T-Rudder Mk.IV")]
[assembly:AssemblyVersion("1.1.0.0")]
[assembly:AssemblyInformationalVersion("1.1.0")]

namespace Rudder
{
    internal static class App
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);

        [STAThread]
        static void Main()
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
            Thread.CurrentThread.CurrentUICulture=Thread.CurrentThread.CurrentCulture;
            bool first;
            using(var owner=new Mutex(true,@"Local\TRudder.Control.231D.011F",out first))
            {
                if(!first){ MessageBox.Show("T-Rudder Control уже запущен. Переключитесь на его окно.","T-Rudder Control");return; }
                var app=new Application();
                string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TRudderControl","profiles.json");
                using(var root=new Dashboard(path,true))
                {
                    var screen=SystemParameters.WorkArea;
                    double k=Math.Min(1,Math.Min((screen.Width-28)/Dashboard.W,(screen.Height-60)/Dashboard.H));
                    var window=new Window{
                        Title="T-Rudder Control   ·   VKB Mk.IV", Background=Ink.B(Ink.Back),Width=Dashboard.W*k+16,Height=Dashboard.H*k+39,
                        WindowStartupLocation=WindowStartupLocation.CenterScreen,MinWidth=Math.Min(830,screen.Width-12),
                        MinHeight=Math.Min(600,screen.Height-16),
                        Content=new Viewbox {Child=root,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.Both},
                    };
                    window.SourceInitialized+=delegate
                    {
                        try { int value=1;DwmSetWindowAttribute(new WindowInteropHelper(window).Handle,20,ref value,4); }
                        catch(EntryPointNotFoundException) {}
                    };
                    window.Closed+=delegate {root.Dispose();};
                    app.SessionEnding+=delegate {root.Dispose();};
                    app.Run(window);
                }
            }
        }
    }
}
