using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Rudder
{
    // Descriptor examples are fixtures. Product IDs other than TinyBox are synthetic.
    internal static class DeviceUiTests
    {
        static void Assert(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException("VKB UI: "+detail);
        }
        static void Click(Button b)
        {
            Assert(b!=null && b.IsEnabled,"expected enabled button");
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        static void Data(Dashboard d,PedalDevice device,int seq,string moved="X",int raw=1460)
        {
            var axes=device.Axes.Select(id=>new AxisSample(id,id,0,2047,id==moved?raw:id=="Y"?519:1024)).ToArray();
            var f=new PedalFrame(true,device.Name,"Подключено",seq,axes,0,125,device,new[]{1,3,7,25,48},"СВ");
            d.engine.Process(f,seq*50,50);
            d.Refresh();
        }
        public static void Verify()
        {
            var ids=new[]{"X","Y","Z","Rx","Ry","Rz","Slider","Dial"};
            var pedals=new PedalDevice("tiny","VKBsim Tiny BOX",0x011D,new[]{"X","Rx","Ry"});
            var evo=new PedalDevice("evo","VKBsim Gladiator NXT EVO",0xF101,ids);
            var throttle=new PedalDevice("throttle","VKBsim STECS Mk.II",0xF102,ids);
            var shared=new PedalDevice("shared","VKBsim Gunfighter IV",0xF103,ids);
            var panel=new PedalDevice("panel","VKBsim GNX SEM",0xF104,new string[0]);
            var fsm=new PedalDevice("fsm","VKBsim GNX FSM-GA",0xF105,new string[0]);
            var thq=new PedalDevice("thq","VKBsim GNX THQ",0xF106,new[]{"X","Slider","Slider2"});
            var devices=new[]{pedals,evo,throttle,shared,panel,fsm,thq};
            Assert(devices.Select(Dashboard.Family).SequenceEqual(new[]{"pedals","gladiator","stecs","gunfighter","sem","fsm","gnx"}),
                "match each family, including GNX THQ without misreading NXT");
            var file=Path.GetFullPath("vkb-ui-"+Guid.NewGuid().ToString("N")+"/profiles.json");
            using(var d=new Dashboard(file,false))
            {
                d.Refresh();
                d.DeviceList(new PedalDevice[0]);
                Assert(d.deviceChoice.SelectedIndex==0 && !d.axisChoice.IsEnabled,"no device");
                Check.Render(d,"nodevices");
                d.Dismiss();
                Data(d,pedals,1);Data(d,pedals,2);
                Assert(d.reading.Axis.Id=="X" && d.cfg.BoundDevice==pedals.Key,"auto TinyBox");
                d.DeviceList(devices);
                Check.Render(d,"pedalmenu");
                d.deviceChoice.SelectedIndex=2;
                Assert(d.roleChoice.SelectedIndex==1 && d.axisChoice.SelectedIndex==1,"default to stick X");
                Check.Render(d,"devices",1.25);
                Click(d.browseModels);
                Assert(d.galleryArt.Family=="gladiator","gallery opens on current device");
                foreach(var family in Dashboard.Series)
                {
                    Click(d.galleryChoices[Array.IndexOf(Dashboard.Series,family)]);
                    var art=HardwareArt.Shot(family);
                    Assert(d.galleryArt.Family==family && art.IsFrozen && art.PixelWidth>=896,"embedded product render");
                    Check.Render(d,"gallery"+family);
                    int views=0;
                    foreach(var angle in d.galleryAngles)
                    {
                        Click(angle);
                        int n=d.galleryArt.Angle;
                        views|=1<<n;
                        if(n==0)continue;
                        var alternate=HardwareArt.Shot(family+(n==1?"_a":"_b"));
                        Assert(art!=alternate && alternate.PixelWidth==896 && alternate.IsFrozen,"alternate gallery view");
                    }
                    Assert(views==7,"all three distinct angles");
                }
                d.Dismiss();
                Assert(d.deviceChoice.SelectedIndex==2 && d.axisChoice.SelectedIndex==1 &&
                    d.shade.Visibility==Visibility.Visible && d.galleryArt==null,"preserve pending device choice");
                Click(d.applyDevice);
                Assert(d.reading.Axis==null && d.cfg.PreferredDevice==evo.Key,"clear stale TinyBox reading");
                Data(d,evo,3);
                Assert(d.cfg.Stick && d.reading.Axis.Id=="X" && d.homeAxis.Items.Count==8,"stick live");
                d.controls[2].Value=20;
                Data(d,evo,4);
                System.Threading.Thread.Sleep(365);d.Refresh();d.Refresh();
                Check.Render(d,"joystick",1.25);
                IconTests.Verify(d);
                d.Go(2);d.Refresh();
                Assert(d.axisPage==0 && d.axisNext.IsEnabled,"axis pages");
                Click(d.axisNext);Click(d.axisNext);
                Assert(d.axisPage==2 && !d.axisNext.IsEnabled,"last axis page");
                Check.Render(d,"stickdiag");
                IconTests.Verify(d,13);
                Click(d.diagToggle);
                Assert(d.buttonGrid.DownCount==5 && d.timeline.Visibility==Visibility.Collapsed,"stick button test");
                Check.Render(d,"stickbuttons");
                Click(d.diagToggle);
                Assert(d.timeline.Visibility==Visibility.Visible && d.axisPage==2,"return to axes");
                d.Go(0);
                d.homeAxis.SelectedItem="Rz";
                Data(d,evo,5);
                Assert(d.reading.Axis.Id=="Rz" && d.cfg.Response.Expo==0,"switch to separate Rz profile");
                d.homeAxis.SelectedItem="X";Data(d,evo,6);
                Assert(d.cfg.Response.Expo==20,"restore X profile");
                d.DeviceList(devices);d.deviceChoice.SelectedIndex=3;
                Check.Render(d,"stecsmenu");Click(d.applyDevice);
                Data(d,throttle,7);
                Assert(d.cfg.Lever && d.cfg.Stick,"throttle two-stop default");
                Check.Render(d,"throttle");
                Assert(d.curve.Lever && d.timeline.Lever && d.cfg.CurveCsv(d.reading.Axis).Contains("0,00;0;0,00;0,00"),"lever full travel scale");
                d.homeAxis.SelectedItem="Y";Data(d,throttle,7);
                Assert(d.cfg.Lever,"independent second lever");
                d.Go(1);d.Refresh();d.calMode.SelectedIndex=0;
                Assert(!d.cfg.Lever,"override throttle mode for a spring-loaded thumbstick");
                d.source.SelectedItem="X";Data(d,throttle,7);
                Assert(d.cfg.Lever,"retained X lever mode");
                d.Go(1);d.Refresh();
                Check.Render(d,"lever");
                d.StartCalibration();d.Refresh();
                Assert(d.wizard!=null && d.wizard.Lever && !d.deviceButton.IsEnabled,"lever calibration lock");
                Check.Render(d,"leverwizard");
                d.engine.Process(new PedalFrame(false,"","Отключено",0,null,-1,0),400,50);d.Refresh();
                Assert(d.wizard==null && d.deviceButton.IsEnabled,"unplug unlocks wizard");
                d.DeviceList(devices);d.deviceChoice.SelectedIndex=4;d.roleChoice.SelectedIndex=0;
                Assert(d.axisChoice.SelectedIndex==0,"explicit search on shared controller");
                Check.Render(d,"gunfightermenu");Click(d.applyDevice);
                Data(d,shared,9,"Rz",64);
                Assert(d.applyMotion!=null && !d.applyMotion.IsEnabled,"wait for movement");
                Data(d,shared,10,"Rz",1930);
                Check.Render(d,"axisdetect");
                Click(d.applyMotion);Data(d,shared,11,"Rz",1024);
                Assert(!d.cfg.Stick && d.cfg.Axis=="Rz" && d.reading.Axis.Id=="Rz","motion confirmation");
                d.DeviceList(devices);
                d.deviceChoice.SelectedIndex=7;Check.Render(d,"thqmenu");
                d.deviceChoice.SelectedIndex=6;Check.Render(d,"fsmmenu");
                d.deviceChoice.SelectedIndex=5;
                Assert(!d.axisChoice.IsEnabled && !d.roleChoice.IsEnabled,"panel has no axis");
                Check.Render(d,"gnxmenu");Click(d.applyDevice);
                Data(d,panel,12);
                Assert(d.selected==2 && d.reading.Axis==null && d.cfg.Axis=="" && d.reading.Frame.Buttons.Contains(48),"panel");
                Check.Render(d,"panel");
                d.engine.Process(new PedalFrame(true,panel.Name,"",13,null,-1,125,panel,new[]{48,72,128},"З"),640,40);d.Refresh();
                Assert(d.buttonGrid.Last==128 && d.buttonGrid.SeenCount==7 && d.buttonGrid.HasPrevious &&
                    d.buttonGrid.Range=="65–128","panel history and second page");
                d.buttonGrid.Move(-1);d.Refresh();
                Assert(d.buttonGrid.HasNext && d.buttonGrid.Range=="1–64","user-selected button range");
                Check.Render(d,"panelhistory");
                d.Go(1);d.Refresh();d.StartCalibration();
                Assert(d.wizard==null && d.selected==2,"don't calibrate panel");
                d.DeviceList(devices);d.deviceChoice.SelectedIndex=0;Click(d.applyDevice);
                Data(d,pedals,13);Data(d,pedals,14);
                Assert(!d.cfg.Stick && d.cfg.PreferredDevice=="" && d.reading.Axis.Id=="X" &&
                    d.selected==0 && d.profiles.IsEnabled && d.buttonGrid.SeenCount==0,"back to pedals");
            }
            File.Delete(file);File.Delete(file+".bak");Directory.Delete(Path.GetDirectoryName(file),false);
            Console.WriteLine("PASS offscreen device chooser, stick, eight axes, throttle, shared controller, panel and return to auto");
        }
    }
}
