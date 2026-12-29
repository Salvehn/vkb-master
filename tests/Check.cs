using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Shell;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using System.Threading;
using System.Security.Cryptography;

namespace Rudder
{
    internal static class Check
    {
        static void Assert(bool b,string msg){if(!b)throw new Exception(msg);}
        internal static BitmapSource Render(Dashboard c,string id,double scale=1,double width=Dashboard.W,double height=Dashboard.H+Dashboard.Caption)
        {
            double k=id=="home"?1.25:scale;
            var size=new Size(width,height);
            c.Desktop.Measure(size);c.Desktop.Arrange(new Rect(size));c.Desktop.UpdateLayout();
            var img=new RenderTargetBitmap((int)(k*size.Width),(int)(k*size.Height),96*k,96*k,PixelFormats.Pbgra32);
            img.Render(c.Desktop);
            Save(img,id);
            return img;
        }
        internal static void Save(BitmapSource img,string id)
        {
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(img));
            using(var buf=new MemoryStream())
            using(var sha=SHA256.Create())
            {
                enc.Save(buf);byte[] bytes=buf.ToArray();
                string code=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").Substring(0,12);
                string name=Path.GetFullPath(id+"-"+Guid.NewGuid().ToString("N")+"-"+code+".png");
                File.WriteAllBytes(name,bytes); Console.WriteLine("IMAGE "+name);
            }
        }
        static void CheckCaption(Dashboard dash)
        {
            var chrome=Dashboard.CreateChrome();
            Assert(chrome.CaptionHeight+chrome.ResizeBorderThickness.Top==Dashboard.Caption,"caption boundary");
            var actions=dash.titleActions.Children.OfType<Button>().ToArray();
            Assert(actions.Length==6 && actions.All(WindowChrome.GetIsHitTestVisibleInChrome),"caption hit testing");
            var updates=actions.Single(b=>AutomationProperties.GetName(b)=="Обновления");
            var version=dash.Children.OfType<Canvas>().SelectMany(c=>c.Children.OfType<Border>()).Select(b=>b.Child).OfType<TextBlock>()
                .Single(t=>t.Text=="v"+ReleasePlan.Current);
            Assert(!version.IsHitTestVisible,"passive version");
            foreach(var size in new[]{new Size(830,600),new Size(1920,1080),new Size(1100,784)})
            {
                bool expanded=size.Width>1100;
                dash.SetWindowState(expanded);
                Assert(AutomationProperties.GetName(dash.maximise)==(expanded?"Восстановить":"Развернуть"),"maximize label");
                var grid=dash.Desktop;
                grid.Measure(size);grid.Arrange(new Rect(size));grid.UpdateLayout();
                double last=0;
                foreach(var b in actions)
                {
                    var p=b.TranslatePoint(new Point(),grid);
                    Assert(p.X>last && p.Y>=Dashboard.Edge && p.Y+b.ActualHeight<=Dashboard.Caption,"title button bounds");
                    last=p.X+b.ActualWidth;
                }
                Assert(Math.Abs(grid.ActualWidth-last-13)<1,"caption right inset");
            }
            updates.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(!updates.IsEnabled && dash.shade.Visibility==Visibility.Visible && dash.close.IsEnabled,"caption modal state");
            dash.Dismiss();
            Assert(updates.IsEnabled,"updates re-enabled");
            Console.WriteLine("PASS title controls, modal state and passive version at three window sizes");
        }
        static void Fake(Dashboard board,int count,int value)
        {
            var f=new PedalFrame(true,"VKBsim T-Rudder","Подключено",count,
                new AxisSample[]{new AxisSample("Rx","Rx",0,2047,value),new AxisSample("Ry","Ry",0,1023,0),
                new AxisSample("Rz","Rz",0,1023,0)},0,12.5);
            board.engine.Process(f,count*32,32); board.Refresh();
        }
        static void Offline(Dashboard b)
        {
            b.engine.Process(new PedalFrame(false,"VKBsim T-Rudder","Подключите педали по USB",0,null,-1,0),0,100);
            b.Refresh();
        }
        static void Press(Panel p,string label)
        {
            var target=p.Children.OfType<Button>().Single(b=>b.Content as string==label);
            Assert(target.IsEnabled,"button disabled "+label);
            target.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        [STAThread]
        static void Main()
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
            Thread.CurrentThread.CurrentUICulture=Thread.CurrentThread.CurrentCulture;
            RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
            UpdateTests.Run();
            DeviceTests.Verify();
            AxisMotionTests.Verify();
            MultiInputTests.Verify();
            LeverTests.Verify();
            DeviceUiTests.Verify();
            LanguageTests.Verify();
            ModelTests.Verify();
            Test.RunHttp();
            var path=Path.GetFullPath("test-"+Guid.NewGuid().ToString("N")+"/profiles.json");
            var suite=typeof(Check).Assembly.GetType("Rudder.SignalTests");
            if(suite!=null) Console.WriteLine("Signal checks = "+suite.GetMethod("Run").Invoke(null,null));
            using(var r=new DriverPackage.PreparedInstaller()) Assert(r.Image.Length==5302312,"vJoy bundle");
            using(var dash=new Dashboard(path,false))
            {
                Console.WriteLine("WPF offscreen, no window");
                dash.Refresh();
                Assert(!dash.engine.Active,"unauthorized output");
                using(var input=new PedalInput())
                {
                    input.Start(); Thread.Sleep(1250);
                    var f=input.Latest;
                    Console.WriteLine("USB: "+f.DeviceName+" "+f.Connected+" "+f.Sequence+" reports, "+f.Hertz+" Hz");
                    foreach(var a in f.Axes) Console.WriteLine(a.Name+" "+a.Value+" ["+a.Minimum+" .. "+a.Maximum+"]");
                    if(f.Connected && f.Device!=null && f.Device.Product==0x011F && f.Device.Dedicated && !f.Device.MkV &&
                       f.Axes.Any(a=>a.Id=="Rx" && a.Minimum==0 && a.Maximum==2047)) {
                        dash.engine.Process(f,0,500);dash.Refresh();
                        dash.engine.Process(f,500,500);dash.Refresh();
                        Assert(dash.reading.Axis!=null && dash.reading.Axis.Id=="Rx","real Rx binding");
                        input.SelectDevice(f.DeviceKey);
                        Assert(SpinWait.SpinUntil(()=>input.Latest.Connected && input.Latest.DeviceKey==f.DeviceKey &&
                            input.Latest.Sequence>f.Sequence,3000),"real pedal pin and reopen");
                        input.SelectDevice("unavailable-test-path");
                        Thread.Sleep(150);
                        Assert(!input.Latest.Connected && input.Latest.Axes.Length==0,"missing pin stays offline");
                        input.SelectDevice("");
                        Assert(SpinWait.SpinUntil(()=>input.Latest.Connected && input.Latest.DeviceKey==f.DeviceKey,3000),
                            "real pedal auto-select after cancellation");
                        Console.WriteLine("PASS physical VKB pin, cancellation, missing device and USB rescan");
                        dash.Refresh();dash.Refresh();
                    }
                    else Fake(dash,1,1024);
                    Render(dash,"home");
                    IconTests.Verify(dash);
                    LayoutTests.Verify(dash);
                    CheckCaption(dash);
                    StepTests.Verify(dash);
                    var originalName=dash.cfg.Selected.Name;
                    dash.ProfileDialog(false);
                    var edit=(Canvas)((Border)dash.shade.Children[0]).Child;
                    edit.Children.OfType<TextBox>().Single().Text="Истребитель, профиль № 123";
                    Press(edit,"Сохранить");
                    Render(dash,"wide",1,1500,860);
                    dash.ProfileDialog(false);
                    edit=(Canvas)((Border)dash.shade.Children[0]).Child;
                    Render(dash,"edit",1,1000,820);
                    edit.Children.OfType<TextBox>().Single().Text=originalName;
                    Press(edit,"Сохранить");
                    dash.ShowUpdates();Render(dash,"updates");dash.Dismiss();
                    dash.Go(1);dash.Refresh();Render(dash,"calibration");
                    IconTests.Verify(dash,13);
                    dash.ShowUpdates();dash.Refresh();
                    Assert(!dash.profiles.IsEnabled && !dash.source.IsEnabled,"modal focus lock");dash.Dismiss();
                    dash.Go(3);dash.Refresh();Render(dash,"game");
                    IconTests.Verify(dash,13);
                    dash.Confirm("Сбросить отклик?","Для профиля «Основной» будут восстановлены исходные параметры. Калибровка сохранится.","Сбросить",delegate{});
                    Render(dash,"confirmation",1,1320,784);dash.Dismiss();
                }
                dash.Go(0);
                for(int pos=0;pos<=32;pos++){
                    var image=PedalArt.Shot(pos);
                    Assert(image.IsFrozen && image.PixelWidth==905 && image.PixelHeight==495,"instrument frames");
                    var mkV=PedalArt.Shot(pos,true);
                    Assert(mkV!=image && mkV.IsFrozen && mkV.PixelWidth==905 && mkV.PixelHeight==495,"Mk.V instrument frames");
                    Fake(dash,1+pos,Math.Min(2047,pos*64));
                    dash.Measure(new Size(Dashboard.W,Dashboard.H));dash.Arrange(new Rect(0,0,Dashboard.W,Dashboard.H));dash.UpdateLayout();
                }
                for(int i=1;i<=250;i++) Fake(dash,i,1024+(int)(900*Math.Sin(i*.062)*Math.Cos(i*.021)));
                dash.Go(2);dash.Refresh();
                dash.timeline.Clear();
                for(int i=0;i<=250;i++) {
                    double x=.89*Math.Sin(i*.062)*Math.Cos(i*.021);
                    dash.timeline.Record(true,x,dash.cfg.Selected.Response(x),i*32);
                }
                Render(dash,"diagnostics");
                dash.Go(1);dash.Refresh();dash.StartCalibration();
                Render(dash,"wizard");
                Assert(dash.wizard!=null,"wizard not started");
                dash.ShowUpdates();Assert(dash.shade.Visibility==Visibility.Collapsed,"wizard blocks updates");
                dash.Go(0);Assert(dash.selected==1,"wizard lock");
                Offline(dash);Assert(dash.wizard==null,"wizard disconnect");
                Fake(dash,4,1024); dash.StartCalibration();
                int seq=5;
                foreach(int v in new[]{1024,79,1995,1024}) for(int j=0;j<20;j++)
                {
                    dash.wizard.Feed(new AxisSample("Rx","Rx",0,2047,v),seq,seq*80L);seq++;
                }
                Assert(dash.wizard.Step==4,"review");
                dash.Refresh();Render(dash,"review");dash.ApplyCalibration();
                Assert(dash.cfg.Cal["Rx"].Left==79 && dash.selected==0,"save");
                dash.controls[2].Value=66;
                Fake(dash,85,1800);Render(dash,"movement");
                dash.ProfileDialog(true);
                Render(dash,"profile");
                var dialog=(Canvas)((Border)dash.shade.Children[0]).Child;
                var text=dialog.Children.OfType<TextBox>().Single();
                text.Text="Проверка";
                Press(dialog,"Создать");
                Assert(dash.cfg.Selected.Name=="Проверка" && dash.cfg.Selected.Expo==66,"duplicate profile");
                dash.controls[2].Value=-50;dash.profiles.SelectedIndex=0;
                Assert(dash.cfg.Selected.Expo==66,"separate profiles");
                dash.Go(1);dash.Refresh();
                dash.source.SelectedItem="Rz";
                Assert(dash.cfg.Axis=="Rz","axis switch");
                dash.Go(0);Offline(dash);
                Render(dash,"offline",1,830,600);
                dash.Go(2);dash.Refresh();Render(dash,"nosignal");dash.Go(0);
                Assert(dash.reading.Axis==null && !dash.engine.Active,"offline");
                MotionTests.Verify(dash);
            }
            string error;var copy=Config.Read(path,out error);
            Assert(error=="" && copy.Profiles.Last().Name=="Проверка" && copy.Selected.Expo==66 &&
                copy.Cal["Rx"].Right==1995 && copy.Axis=="Rz","settings roundtrip");
            File.Delete(path);File.Delete(path+".bak"); Directory.Delete(Path.GetDirectoryName(path),false);
            Console.WriteLine("PASS dashboard, profiles, wizard, disconnect, CSV/driver integrity and USB probe");
        }
    }
}
