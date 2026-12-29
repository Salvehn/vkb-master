using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Rudder
{
    // A window onto HID usage numbers. A gap between IDs is not evidence that
    // the intervening buttons exist. Keep history only for observed usages.
    internal sealed class ButtonGrid : FrameworkElement
    {
        const int Columns=8, Rows=8, PerPage=Columns*Rows;
        readonly HashSet<int> seen=new HashSet<int>();
        readonly SortedSet<int> pages=new SortedSet<int> { 0 };
        int page;
        int[] down=new int[0];
        ButtonPress latest;
        internal int Last {get; private set;}
        internal int DownCount {get{return down.Length;}}
        internal int SeenCount {get{return seen.Count;}}
        internal string Pressed {get{return down.Length==0?"—":String.Join(", ",down);}}
        internal string Range {get{return (page*PerPage+1)+"–"+Math.Min(65535,(page+1)*PerPage);}}
        internal bool HasPrevious {get{return pages.Min<page;}}
        internal bool HasNext {get{return pages.Max>page;}}

        internal void Reset(ButtonPress[] history=null)
        {
            latest=history==null?null:history.LastOrDefault();
            pages.Clear(); pages.Add(0); page=Last=0;
            seen.Clear(); down=new int[0];
            InvalidateVisual();
        }

        internal void Move(int direction)
        {
            if(direction<0 && HasPrevious) page=pages.Last(p=>p<page);
            if(direction>0 && HasNext) page=pages.First(p=>p>page);
            InvalidateVisual();
        }

        void Remember(int id)
        {
            Last=id;
            seen.Add(id);
            page=(id-1)/PerPage;
            pages.Add(page);
        }

        internal void Read(PedalFrame frame)
        {
            Update(frame.Buttons);
            var log=frame.Recent;
            if(log==null || log.Length==0 || latest==log[log.Length-1])return;
            int first=latest==null?0:Array.LastIndexOf(log,latest)+1;
            for(int i=first;i<log.Length;i++)Remember(log[i].Id);
            latest=log[log.Length-1];
            InvalidateVisual();
        }

        internal void Update(int[] pressed)
        {
            // PedalFrame returns a snapshot sorted by one-based button number.
            if(down.SequenceEqual(pressed))return;
            foreach(int id in pressed)
            {
                if(Array.BinarySearch(down,id)>=0)continue;
                Remember(id);
            }
            down=pressed;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            const double gap=6;
            double w=(ActualWidth+gap)/Columns-gap,h=(ActualHeight+gap)/Rows-gap;
            if(w<=1 || h<=1)return;
            var faint=Ink.Line("#34404E");
            var observed=Ink.Line("#417565");
            for(int i=0;i<PerPage;i++)
            {
                int id=page*PerPage+i+1;
                if(id>65535)break;
                bool active=Array.BinarySearch(down,id)>=0,known=seen.Contains(id);
                double x=(i%Columns)*(w+gap), y=(i/Columns)*(h+gap);
                var cell=new Rect(x+.5,y+.5,w-1,h-1);
                dc.DrawRoundedRectangle(Ink.B(active?Ink.Hot:known?"#1D3734":Ink.Black),
                    active?null:known?observed:faint,cell,5,5);
                Ink.Text(dc,id.ToString(),x+w/2,y+h/2,active?Ink.Black:known?Ink.Mint:Ink.Muted,14);
            }
        }
    }
}
