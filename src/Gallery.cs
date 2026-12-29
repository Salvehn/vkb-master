using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        internal Button browseModels;
        internal readonly Button[] galleryChoices=new Button[7];
        internal readonly Button[] galleryAngles=new Button[3];
        internal HardwareArt galleryArt;
        Action galleryBack;
        internal static readonly string[] Series={"pedals","gladiator","gunfighter","stecs","gnx","sem","fsm"};
        static readonly string[] Products={"T-Rudder Mk.IV","Gladiator NXT EVO","Gunfighter Mk.IV","STECS Standard Mk.II","GNX THQ","GNX SEM","GNX FSM-GA"};
        static readonly string[] Variants={"Педали руля направления","Рукоятка SCG Premium","Рукоятка MCG Ultimate","Раздельные рычаги тяги","Блок из трёх рычагов","Боковая панель","Панель автопилота"};
        static Brush StudioSurface()
        {
            return new RadialGradientBrush(Color.FromRgb(54,63,76),Color.FromRgb(17,21,28)){RadiusX=.68,RadiusY=.68};
        }
        void ShowGallery(Canvas origin,string family)
        {
            if(galleryBack!=null || deviceCard!=origin)return;
            var prior=(Border)origin.Parent;
            var card=Dialog("Модели VKB",604,864);
            galleryBack=delegate {
                shade.Children.Clear();
                shade.Children.Add(prior);
                SetLeft(prior,(shade.Width-prior.Width)/2);
                SetTop(prior,(Height-prior.Height)/2);
                AnimateDialog(origin);
                galleryArt=null;
                Array.Clear(galleryChoices,0,galleryChoices.Length);
                Array.Clear(galleryAngles,0,galleryAngles.Length);
                browseModels.Focus();
            };
            var surface=Box(card,28,68,500,506,Ink.Black,11,Ink.Border);
            surface.Background=StudioSurface();
            var art=galleryArt=Place(card,new HardwareArt(),32,74,492,438);
            // Sticks are shown from the left to keep the thumb controls visible.
            int[][] views={new[]{1,0,2},new[]{0,1,2},new[]{0,1,2},new[]{2,1,0},new[]{2,1,0},new[]{2,1,0},new[]{2,1,0}};
            string[] captions={"Слева","Спереди","Справа"};
            int current=0;
            Action<int> rotate=delegate(int side){
                art.Angle=views[current][side];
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
            Text(card,"Иллюстрации серий. Ваша комплектация может отличаться.",556,457,280,14,Ink.Soft,false,false,TextAlignment.Left,61);
            var index=Row(card,"",700,14,135,40,14,Ink.Muted,true,true,TextAlignment.Right);
            Action<int> show=delegate(int i){
                title.Text=Products[i]; variant.Text=Variants[i];
                index.Text=(i+1).ToString("00")+"  /  "+Series.Length.ToString("00");
                art.Family=Series[i];
                current=i;
                rotate(Array.IndexOf(views[i],0));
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
                galleryChoices[i]=Click(card,Products[i],556,151+42*i,280,38,delegate{show(slot);},false,true,Products[i]);
            }
            show(Math.Max(0,Array.IndexOf(Series,family)));
            Click(card,IconText("M9,1 L1,9 L9,17 M1,9 H17","К устройствам",15),556,532,280,42,Dismiss,false,false,"К устройствам");
        }
    }
}
