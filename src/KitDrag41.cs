using System;
using System.Collections.Generic;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Coordinates are relative to the actual RosterSheet, not the display.
    // A gesture owns the exact row that received the press, never its successor.
    internal sealed class KitGesture41
    {
        private static readonly int[] Armor={5,9,6,8,7};
        private int index;
        private float startX,startY;
        private RosterChoiceVM source,blocked;
        internal bool Tracking {get{return source!=null;}}
        internal bool Pending {get{return Tracking || blocked!=null;}}
        internal bool Dragging {get;private set;}
        internal float X {get;private set;}
        internal float Y {get;private set;}
        internal string Icon {get{return Dragging?source.PortraitId??"":"";}}
        internal bool Ignore(RosterChoiceVM row)
        {
            return row!=null && (row==blocked || (Dragging && row==source));
        }
        internal void Cancel()
        {
            if(source!=null)blocked=source;
            source=null;Dragging=false;
        }
        private static int Slot(float x,float y)
        {
            if(y<182 || y>=182+5*129)return -1;
            int i=(int)((y-182)/129);
            if(y>=182+i*129+120)return -1;
            if(x>=45 && x<256)return Armor[i];
            return x>=766 && x<977 && i<4?i:-1;
        }
        private static float Offset(float pointer,int extent,int size)
        {
            float pos=Math.Max(0,Math.Min(extent,pointer));
            return pos+12+size<=extent?pos+12:pos-size-12;
        }
        internal void Sample(IList<RosterChoiceVM> rows,float x,float y,bool pressed,bool down,bool released,
            Action<RosterChoiceVM,int> drop)
        {
            if(pressed || (!Tracking && !down && !released))blocked=null;
            if(float.IsNaN(x)||float.IsNaN(y)||float.IsInfinity(x)||float.IsInfinity(y))
            {Cancel();return;}
            if(pressed)
            {
                source=null;Dragging=false;
                if(released || !down || x<1042 || x>=1748 || y<239 || y>=239+8*79)return;
                index=(int)((y-239)/79);
                if(rows==null || index>=rows.Count)return;
                source=rows[index];startX=x;startY=y;
                return;
            }
            if(!Tracking)return;
            if((!down && !released) || rows==null || index>=rows.Count || rows[index]!=source)
            {Cancel();return;}
            float dx=x-startX,dy=y-startY;
            if(!Dragging && dx*dx+dy*dy>=100)Dragging=true;
            if(released)
            {
                var row=source;
                int slot=Dragging?Slot(x,y):-1;
                if(Dragging)blocked=row;
                source=null;Dragging=false;
                // Clear the gesture before the callback can rebuild the list.
                if(slot>=0)drop(row,slot);
            }
            else if(Dragging)
            {
                X=Offset(x,RosterVM.WindowWidth,96);
                Y=Offset(y,RosterVM.WindowHeight,62);
            }
        }
    }

    public sealed partial class RosterVM
    {
        private readonly KitGesture41 kitGesture41=new KitGesture41();
        private Action<RosterChoiceVM,int> kitDrop41;
        internal bool KitPointer41 {get{return kitGesture41.Pending;}}
        [DataSourceProperty] public bool KitDragging {get{return kitGesture41.Dragging;}}
        [DataSourceProperty] public float KitX {get{return kitGesture41.X;}}
        [DataSourceProperty] public float KitY {get{return kitGesture41.Y;}}
        [DataSourceProperty] public string KitIcon {get{return kitGesture41.Icon;}}

        private bool IgnoreKitClick41(RosterChoiceVM row){return kitGesture41.Ignore(row);}
        private void ResetDrag41()
        {
            bool visible=KitDragging;
            kitGesture41.Cancel();
            if(visible)Notify("KitDragging","KitIcon");
        }
        internal void CancelKitDrag41(){ResetDrag41();}
        internal void TrackKit41(float x,float y,bool pressed,bool down,bool released)
        {
            if(!KitOpen41){ResetDrag41();return;}
            bool visible=KitDragging;
            float oldX=KitX,oldY=KitY;
            if(kitDrop41==null)kitDrop41=DropKit41;
            kitGesture41.Sample(KitBag41,x,y,pressed,down,released,kitDrop41);
            if(visible!=KitDragging)Notify("KitIcon","KitX","KitY","KitDragging");
            else if(KitDragging && (KitX!=oldX || KitY!=oldY))Notify("KitX","KitY");
        }
    }
}
