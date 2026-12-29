using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace Rudder
{
    static class LanguageTests
    {
        static void Assert(bool ok,string message)
        {
            if(!ok)throw new Exception("Localization: "+message);
        }
        static void Choose(Dashboard d,string option)
        {
            d.languageButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(d.shade.Visibility==Visibility.Visible && !d.languageButton.IsEnabled,"language modal");
            var card=(Canvas)((Border)d.shade.Children[0]).Child;
            var button=card.Children.OfType<Button>().Single(b=>b.Content as string==option);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(d.shade.Visibility==Visibility.Collapsed && d.languageButton.IsEnabled,"language selection");
        }
        public static void Verify()
        {
            var ru=CultureInfo.GetCultureInfo("ru-RU");
            var other=CultureInfo.GetCultureInfo("fr-FR");
            Assert(L.Resolve("auto",ru).Name=="ru-RU" && L.Resolve("auto",other).Name=="en-US" &&
                   L.Resolve("en",ru).Name=="en-US" && L.Resolve("ru",other).Name=="ru-RU","Windows UI language and overrides");
            var test=new Config {Language="unknown"};
            test.Validate();Assert(test.Language=="auto","unknown preference");
            var file=Path.GetFullPath("language-"+Guid.NewGuid().ToString("N")+"/profiles.json");
            var pedals=new PedalDevice("localized","VKBsim T-Rudder Mk.V",0xF107,new[]{"Z"});
            var axis=new AxisSample("Z","Z",0,2047,1329);
            using(var d=new Dashboard(file,false))
            {
                d.cfg.Selected.Name="Custom name";
                d.cfg.Selected.Expo=32;
                var engine=d.engine;
                for(int n=1;n<4;n++){
                    engine.Process(new PedalFrame(true,pedals.Name,"",n,new[]{axis},0,125,pedals,null,""),n*50,50);
                    d.Refresh();
                }
                d.ShowLanguages();Check.Render(d,"langru");d.Dismiss();
                d.Go(1);d.Refresh();
                Choose(d,"English");
                Assert(!L.Russian && d.selected==1 && d.engine==engine && d.cfg.Selected.Expo==32 &&
                    d.cfg.Selected.Name=="Custom name" && d.cfg.Axis=="Z","switch keeps state");
                Assert(d.cfg.CurveCsv(axis).Contains("0.00,") && StickArt.HatLabel("СВ")=="NE","translated units and POV");
                Assert(AutomationProperties.GetName(d.deviceButton)=="Devices","English header");
                Check.Render(d,"encal");
                d.Go(0);d.Refresh();Check.Render(d,"enhome");
                IconTests.Verify(d);
                d.ShowLanguages();Check.Render(d,"langen");d.Dismiss();
                d.DeviceList(new[]{pedals});Check.Render(d,"endevices");d.Dismiss();
                d.ShowUpdates();Check.Render(d,"enupdates");d.Dismiss();
                d.Go(2);d.Refresh();Check.Render(d,"endiagnostics");
                d.Go(3);d.Refresh();Check.Render(d,"engame");
                Assert(!engine.Status.Any(c=>c>='А' && c<='я'),"vJoy status uses current language");
                Choose(d,"Русский");
                Assert(L.Russian && d.selected==3 && d.cfg.CurveCsv(axis).Contains("0,00;"),"restore Russian");
                Choose(d,"English");
            }
            L.Apply("ru");
            using(var restarted=new Dashboard(file,false))
            {
                Assert(!L.Russian && restarted.cfg.Language=="en" && restarted.cfg.Selected.Name=="Custom name","preference persists");
                Choose(restarted,"Automatic");
                Assert(L.Russian && restarted.cfg.Language=="auto","return to automatic on Russian test host");
            }
            string notice;
            Assert(Config.Read(file,out notice).Language=="auto","automatic mode saved");
            File.Delete(file); File.Delete(file+".bak"); Directory.Delete(Path.GetDirectoryName(file),false);
            Console.WriteLine("PASS auto, manual EN/RU, live switching, persistence, CSV and localized controls");
        }
    }
}
