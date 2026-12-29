using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        internal Button browseModels;
        internal readonly Button[] galleryChoices=new Button[Series.Length];
        internal readonly Button[] galleryAngles=new Button[3];
        internal HardwareArt galleryArt;
        internal static readonly string[] Series={"pedals","pedals5","gladiator","gunfighter","stecs","gnx","sem","fsm"};
        internal static readonly string[] Products={"T-Rudder Mk.IV","T-Rudder Mk.V","Gladiator NXT EVO","Gunfighter Mk.IV","STECS Standard Mk.II","GNX THQ","GNX SEM","GNX FSM-GA"};
        static Brush StudioSurface()
        {
            return new RadialGradientBrush(Color.FromRgb(54,63,76),Color.FromRgb(17,21,28)){RadiusX=.68,RadiusY=.68};
        }
        void ShowGallery(Canvas origin,string family)
        {
            if(returnToDialog!=null || deviceCard!=origin)return;
            var prior=(Border)origin.Parent;
            string[] variants={
                L.T("Педали руля направления","Rudder pedals"),
                L.T("Педали для BlackBox 3","Pedals for BlackBox 3"),
                L.T("Рукоятка SCG Premium","SCG Premium grip"),
                L.T("Рукоятка MCG Ultimate","MCG Ultimate grip"),
                L.T("Раздельные рычаги тяги","Split throttle"),
                L.T("Блок из трёх рычагов","Three-lever quadrant"),
                L.T("Боковая панель","Side panel"),
                L.T("Панель автопилота","Autopilot panel")
            };
            var card=Dialog(L.T("Модели VKB","VKB models"),604,864);
            returnToDialog=delegate {
                RestoreDialog(prior);
                galleryArt=null;
                Array.Clear(galleryChoices,0,galleryChoices.Length);
                Array.Clear(galleryAngles,0,galleryAngles.Length);
                browseModels.Focus();
            };
            var surface=Box(card,28,68,500,506,Ink.Black,11,Ink.Border);
            surface.Background=StudioSurface();
            var art=galleryArt=Place(card,new HardwareArt(),32,74,492,438);
            // The default SCG shot is from the left. The MCG and panels face right.
            int[] views=null;
            string[] captions={L.T("Слева","Left"),L.T("Спереди","Front"),L.T("Справа","Right")};
            Action<int> rotate=delegate(int side){
                art.Angle=views[side];
                if(animate)Motion.Reveal(art,0,4,160);
                for(int j=0;j<3;j++)
                {
                    galleryAngles[j].Background=Ink.B(j==side?"#323C49":"#1E252E");
                    galleryAngles[j].Foreground=Ink.B(j==side?Ink.Paper:Ink.Soft);
                    galleryAngles[j].BorderBrush=Ink.B(j==side?"#637488":"#303945");
                }
            };
            for(int i=0;i<3;i++)
            {
                int slot=i;
                galleryAngles[i]=Click(card,captions[i],82+134*i,518,124,36,delegate{rotate(slot);},false,false,captions[i]);
            }
            var title=Text(card,"",556,73,280,22,Ink.Paper,true);
            var variant=Text(card,"",556,110,280,14,Ink.Soft);
            Text(card,L.T("Ваша комплектация может отличаться.","Your setup may vary."),556,473,280,14,Ink.Soft,false,false,TextAlignment.Left,44);
            var index=Row(card,"",700,14,135,40,14,Ink.Muted,true,true,TextAlignment.Right);
            Action<int> show=delegate(int i){
                title.Text=Products[i]; variant.Text=variants[i];
                index.Text=(i+1).ToString("00",L.Culture)+"  /  "+Series.Length.ToString("00",L.Culture);
                art.Family=Series[i];
                views=Series[i].StartsWith("pedals")?new[]{1,0,2}:
                    Series[i]=="gladiator"?new[]{0,1,2}:new[]{2,1,0};
                rotate(Array.IndexOf(views,0));
                for(int j=0;j<Series.Length;j++)
                {
                    var item=galleryChoices[j];
                    item.Background=Ink.B(i==j?"#3D2D27":Ink.Clear);
                    item.BorderBrush=Ink.B(i==j?"#79503C":Ink.Clear);
                    item.Foreground=Ink.B(i==j?Ink.Hot:Ink.Soft);
                }
            };
            for(int i=0;i<Series.Length;i++)
            {
                int slot=i;
                galleryChoices[i]=Click(card,Products[i],556,143+40*i,280,36,delegate{show(slot);},false,true,Products[i]);
            }
            show(Math.Max(0,Array.IndexOf(Series,family)));
            var caption=IconText("M8,3 L2,9 L8,15 M2,9 H18",L.T("К устройствам","Back to devices"),16);
            // Compensate for the baseline of Segoe UI in the centred button.
            ((TextBlock)caption.Children[1]).Margin=new Thickness(8,0,0,4.5);
            Click(card,caption,556,532,280,42,Dismiss,false,false,L.T("К устройствам","Back to devices"));
        }
    }
}
