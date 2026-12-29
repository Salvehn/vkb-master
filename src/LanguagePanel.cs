using System;
using System.Windows;
using System.Windows.Controls;

namespace Rudder
{
    public sealed partial class Dashboard
    {
        internal void ShowLanguages()
        {
            if(wizard!=null || shade.Visibility==Visibility.Visible)return;
            var card=Dialog(L.T("Язык интерфейса","Interface language"),322);
            Text(card,L.T("Язык Windows","Windows language")+"   ·   "+L.AutomaticName,28,63,454,14,Ink.Soft);
            string[] codes={"auto","en","ru"};
            string[] choices={L.T("Автоматически","Automatic"),"English","Русский"};
            for(int i=0;i<codes.Length;i++)
            {
                string choice=codes[i];
                bool current=choice==cfg.Language;
                var b=Click(card,choices[i],28,99+i*49,454,42,delegate{SelectLanguage(choice);},false,false,choices[i]);
                if(current)
                {
                    b.BorderBrush=Ink.B("#79503C");b.Background=Ink.B("#3D2D27");b.Foreground=Ink.B(Ink.Hot);
                    var check=Icon("M1,8 L6,13 L16,2",15,1.8);
                    check.Stroke=Ink.B(Ink.Hot);
                    check.IsHitTestVisible=false;
                    Place(card,check,448,112+i*49,15,15);
                }
            }
            Click(card,L.T("Отмена","Cancel"),342,254,140,40,Dismiss);
        }

        void SelectLanguage(string choice)
        {
            Dismiss();
            if(choice==cfg.Language)return;
            string previous=cfg.Language;
            cfg.Language=choice;
            try {cfg.Write(file);}
            catch(Exception)
            {
                cfg.Language=previous;
                Notice(L.T("Не удалось сохранить язык","Could not save your language"),5500);
                return;
            }
            dirty=false;
            bool russian=L.Russian;
            L.Apply(choice);
            if(russian==L.Russian)return;

            // Replace only the UI. Keep the HID reader, active vJoy output, update
            // transfer, window and profile objects alive across the language change.
            int page=selected;
            StopDrawing();
            Children.Clear();
            Desktop.Children.RemoveAt(0);
            Desktop.Children.Insert(0,TitleBar());
            SetWindowState(maximised);
            axesKey=homeAxesKey=null;
            selected=-1;
            BuildPages();
            if(Desktop.ActualWidth>0 && Desktop.ActualHeight>Caption)
                FitPanel(Desktop.ActualWidth,Desktop.ActualHeight-Caption);
            saveState=L.T("Профиль сохранён","Profile saved");
            noticeUntil=0;
            SyncProfiles();
            Go(page);
            PaintUpdate();
            Refresh();
            languageButton.Focus();
        }
    }
}
