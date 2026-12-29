using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using Shapes=System.Windows.Shapes;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        public const int Caption=64;
        public readonly Grid Desktop;
        internal Button minimise, maximise, close,languageButton;
        bool maximised;
        internal Canvas titleActions;
        const string ExpandIcon="M2,2 H14 V14 H2 Z";
        const string RestoreIcon="M1,5 H11 V15 H1 Z M5,5 V1 H15 V11 H11";
        const string CloseIcon="M2,2 L14,14 M2,14 L14,2";
        internal const double Edge=6;

        // Let the system handle drag, caption double-click, the Alt+Space menu
        // and edge resizing. The button areas opt back into client hit testing.
        internal static WindowChrome CreateChrome()
        {
            return new WindowChrome {
                CaptionHeight=Caption-Edge,
                ResizeBorderThickness=new Thickness(Edge),
                CornerRadius=new CornerRadius(0),
                GlassFrameThickness=new Thickness(0),
                UseAeroCaptionButtons=false
            };
        }
        static UIElement Glyph(string path)
        {
            return Icon(path,14,1.35);
        }
        static Button FrameAction(Canvas c,string name,string path,int x,Action<Window> command)
        {
            Button b=Click(c,Glyph(path),x,12,43,40,delegate{
                var window=Window.GetWindow(c);
                if(window!=null)command(window);
            },false,true,name);
            b.Foreground=Ink.B("#D4DBE6");
            b.Cursor=System.Windows.Input.Cursors.Arrow;
            b.Focusable=false;
            WindowChrome.SetIsHitTestVisibleInChrome(b,true);
            return b;
        }
        internal void SetWindowState(bool large)
        {
            maximised=large;
            string action=large?L.T("Восстановить","Restore"):L.T("Развернуть","Maximize");
            maximise.ToolTip=action;
            AutomationProperties.SetName(maximise,action);
            maximise.Content=Glyph(large?RestoreIcon:ExpandIcon);
            // Keep the entire client area inside Windows' invisible resize border.
            Desktop.Margin=large?new Thickness(SystemParameters.WindowResizeBorderThickness.Left+
                SystemParameters.WindowNonClientFrameThickness.Left):new Thickness(0);
        }
        Grid TitleBar()
        {
            var header=new Grid{Background=Ink.B("#13171E")};
            header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(523)});
            var brand=new Canvas{ClipToBounds=true,IsHitTestVisible=false};
            header.Children.Add(brand);
            Place(brand,new Shapes.Path{Data=Geometry.Parse(Logo),Fill=Ink.B(Ink.Hot),Stretch=Stretch.Uniform},29,18,36,28);
            Row(brand,"VKB Master",76,0,151,Caption,24,Ink.Paper,true);
            var divider=Box(brand,235,20,1,24,Ink.Grey);
            var status=Place(brand,new Canvas(),256,0,332,Caption);
            ledHalo=Box(status,0,24,16,16,"#1C3031",8);
            led=Box(status,4,28,8,8,Ink.Muted,4);
            connection=Row(status,"",24,0,300,Caption,14,Ink.Mint,true);
            brand.SizeChanged+=delegate {
                double w=brand.ActualWidth;
                divider.Visibility=w>=445?Visibility.Visible:Visibility.Collapsed;
                double x=w>=445?256:221;
                SetLeft(status,x);
                status.Width=Math.Max(0,w-x-4);
                ((Border)connection.Parent).Width=Math.Max(0,status.Width-24);
                compactStatus=w<535;
                connection.Visibility=status.Width<125?Visibility.Hidden:Visibility.Visible;
                RefreshDeviceTitle();
            };
            var group=titleActions=new Canvas{Height=Caption};
            Grid.SetColumn(group,1);header.Children.Add(group);
            const string plug="M6,1 V6 M14,1 V6 M0,6 H20 M3,6 V10 A7,7 0 0 0 17,10 V6 M10,17 V21";
            string devices=L.T("Устройства","Devices"),updates=L.T("Обновления","Updates");
            deviceButton=Click(group,IconText(plug,devices),0,13,142,38,ShowDevices,false,true,devices);
            WindowChrome.SetIsHitTestVisibleInChrome(deviceButton,true);
            updateButton=Click(group,IconText(RefreshIcon,updates),148,13,154,38,ShowUpdates,false,true,updates);
            WindowChrome.SetIsHitTestVisibleInChrome(updateButton,true);
            const string globe="M10,0 A10,10 0 1 1 10,20 A10,10 0 1 1 10,0 M0,10 H20 M10,0 C4,4 4,16 10,20 C16,16 16,4 10,0";
            languageButton=Click(group,Icon(globe,18,1.45),308,13,40,38,ShowLanguages,false,true,L.T("Язык / Language","Language / Язык"));
            WindowChrome.SetIsHitTestVisibleInChrome(languageButton,true);
            Box(group,362,21,1,22,Ink.Grey);
            minimise=FrameAction(group,L.T("Свернуть","Minimize"),"M1,7 H15",375,SystemCommands.MinimizeWindow);
            maximise=FrameAction(group,L.T("Развернуть","Maximize"),ExpandIcon,421,delegate(Window w){
                if(w.WindowState==WindowState.Maximized) SystemCommands.RestoreWindow(w);
                else SystemCommands.MaximizeWindow(w);
            });
            close=FrameAction(group,L.T("Закрыть","Close"),CloseIcon,467,SystemCommands.CloseWindow);
            close.Tag="CloseWindow";
            var separator=new Border{VerticalAlignment=VerticalAlignment.Bottom,Height=1,Background=Ink.B("#2A303A"),IsHitTestVisible=false};
            Grid.SetColumnSpan(separator,2);header.Children.Add(separator);
            return header;
        }
        Grid BuildDesktop()
        {
            var desktop=new Grid{Resources=Resources,Background=Ink.B(Ink.Back)};
            desktop.RowDefinitions.Add(new RowDefinition{Height=new GridLength(Caption)});
            desktop.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            desktop.Children.Add(TitleBar());

            // Fixed-size window controls stay at the right edge, even if a wide
            // screen leaves unused space beside the scaled instrument panel.
            var body=new Viewbox {Child=this, Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Top};
            Grid.SetRow(body,1);desktop.Children.Add(body);
            desktop.SizeChanged+=delegate{
                if(desktop.ActualWidth<=0 || desktop.ActualHeight<=Caption)return;
                FitPanel(desktop.ActualWidth,desktop.ActualHeight-Caption);
            };
            return desktop;
        }
    }
}
