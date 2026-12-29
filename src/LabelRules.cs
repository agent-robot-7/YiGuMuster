using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // Parade bodies are Yigu's SimpleAgentOrigin instances. There is no
    // persistent body ID. Choose the field soldiers in military-record order.
    internal sealed class ParadeRoll
    {
        private readonly Dictionary<string,Queue<Person>> ready=new Dictionary<string,Queue<Person>>();
        internal ParadeRoll(Book book)
        {
            foreach(var group in book.Active)
                ready.Add(group.Key,new Queue<Person>(group.Value
                    .Where(p=>p.Active && !p.Wounded).OrderBy(p=>p.No)));
        }
        internal Person Next(string kind)
        {
            Queue<Person> queue;
            return kind!=null && ready.TryGetValue(kind,out queue) && queue.Count!=0 ? queue.Dequeue() : null;
        }
    }

    internal struct LabelBox
    {
        internal float X,Y,W,H;
        internal bool Expanded;

        internal bool Near(LabelBox other,float gap)
        {
            return X<other.X+other.W+gap && other.X<X+W+gap &&
                Y<other.Y+other.H+gap && other.Y<Y+H+gap;
        }
    }

    internal static class LabelRules
    {
        internal const int MaxBattle=12,MaxParade=8;
        internal const float ParadeRadius=14f,BattleRadius=25f,DetailRadius=6f;

        internal static string Title(Person p,bool detail)
        {
            if(!detail) return p.Name;
            string unit=p.Unit??"";
            if(unit.Length>12) unit=unit.Substring(0,11)+"…";
            return p.Name+"  ·  "+unit;
        }
        internal static string BattleTitle(Person p,int kills)
        {
            return p.Name+"   本场 "+kills+" 杀";
        }
        internal static string Caption(Person p,int today)
        {
            return "在册 "+p.Days(today)+" 天     累计击杀 "+p.TotalKills+"     高阶斩杀 "+p.EliteTotal;
        }
        internal static bool Show(bool parade,bool alt,bool combatMode,bool blocked)
        {
            return !blocked && (parade || (alt && combatMode));
        }
        internal static bool InRange(bool parade,float d2)
        {
            float reach=parade?ParadeRadius:BattleRadius;
            return d2>=0 && d2<=reach*reach;
        }
        internal static bool InFront(float x,float y,float w,float width,float height)
        {
            return w>0 && !Single.IsInfinity(w) && x>=0 && y>=0 && x<width && y<height;
        }
        internal static float Priority(float x,float y,float width,float height,float d2,bool previous,bool focused)
        {
            if(focused) return -1000;
            float dx=(x-width*.5f)/height,dy=(y-height*.43f)/height;
            return d2+95*(dx*dx+dy*dy)-(previous?1.5f:0f);
        }
        // WorldToScreen returns real pixels. Use the same scale and the same
        // geometry for collision testing as for the Gauntlet layer itself.
        internal static bool Place(float x,float y,float width,float height,float scale,
            bool parade,bool expand,int chars,LabelBox[] drawn,int count,out LabelBox box)
        {
            box=new LabelBox();
            if(!(scale>0) || !(width>0) || !(height>0) || !InFront(x,y,1,width,height)) return false;
            float compact=parade ? Math.Min(260,Math.Max(80,chars*23+24)) :
                Math.Min(290,Math.Max(174,chars*23+140));
            float w=scale*(expand?382:compact);
            float h=scale*(expand?66:34);
            float left=x-w*.5f,top=y-h-4*scale;
            float pad=scale*10;
            if(left<pad || left+w>width-pad || top<(parade?92:35)*scale || top+h>height-75*scale) return false;
            if(!parade && left<width*.5f+17*scale && left+w>width*.5f-17*scale &&
                top<height*.5f+17*scale && top+h>height*.5f-17*scale) return false;
            box=new LabelBox{X=left,Y=top,W=w,H=h,Expanded=expand};
            for(int i=0;i<count;i++) if(box.Near(drawn[i],4*scale)) return false;
            return true;
        }
    }
}
