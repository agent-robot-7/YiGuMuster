using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // Slots belong to a particular term, not to a name or a native troop stack.
    // Casualties leave holes. Replenishment never renumbers the survivors.
    internal sealed class Command40
    {
        internal static readonly int[] Width={5,10,50,100};
        internal static readonly string[] Rank={"伍长","什长","屯长","队率"};
        internal static readonly string[] Kind={"伍","什","屯","队"};
        internal static int Key(int slot,int level){return slot/Width[level]*Width[level]*4+level;}
        internal static string Label(int key){return "第"+(key/4/Width[key%4]+1)+Kind[key%4];}
        internal sealed class Seat
        {
            internal int Slot;
            internal CorpsTerm Term;
        }
        internal sealed class Office
        {
            internal int Chief,Acting,Former;
        }
        internal CorpsUnit Camp;
        internal readonly Dictionary<int,Seat> Seats=new Dictionary<int,Seat>();
        internal readonly Dictionary<int,int> BySlot=new Dictionary<int,int>();
        internal readonly Dictionary<int,Office> Posts=new Dictionary<int,Office>();
        internal void Add(int slot,CorpsTerm t)
        {
            Seats.Add(t.No,new Seat{Slot=slot,Term=t});
            BySlot.Add(slot,t.No);
        }
        internal bool Holds(int key,int no)
        {
            Seat seat;
            return Seats.TryGetValue(no,out seat) && Key(seat.Slot,key%4)==key;
        }
    }

    internal sealed class CommandScore40
    {
        internal int Battles,Safe,Front;
        internal long Kills,Loss;
    }

    internal sealed partial class Book
    {
        internal readonly Dictionary<CorpsUnit,Command40> Commands40=new Dictionary<CorpsUnit,Command40>();
        internal readonly Dictionary<int,CommandScore40> CommandScores40=new Dictionary<int,CommandScore40>();
        private int settledCommand40;
        internal static bool Regular40(Person p){return p!=null && (p.Active || p.Detached || p.Stationed);}
        internal static IEnumerable<Person> Recommend40(IEnumerable<Person> soldiers)
        {
            return soldiers.OrderBy(p=>p.Wounded).ThenByDescending(p=>p.CombatCount)
                .ThenByDescending(p=>p.TotalKills).ThenBy(p=>p.JoinedDay).ThenBy(p=>p.No);
        }
        internal bool Assigned40(Command40 c,Person p)
        {
            Command40.Seat seat;
            return Regular40(p) && CorpsOf(p)==c.Camp && c.Seats.TryGetValue(p.No,out seat) &&
                c.Camp.Last[p.No]==seat.Term && seat.Term.Until<0;
        }
        internal IEnumerable<Person> Group40(Command40 c,int key)
        {
            for(int i=key/4;i<key/4+Command40.Width[key%4];i++)
            {
                int no;
                if(c.BySlot.TryGetValue(i,out no) && Assigned40(c,All[no-1]))yield return All[no-1];
            }
        }
        internal List<Person> Pending40(CorpsUnit u)
        {
            Command40 c;
            Commands40.TryGetValue(u,out c);
            return CorpsMembers(u).Where(p=>Regular40(p) && (c==null || !Assigned40(c,p)))
                .OrderBy(p=>March.Location(p),StringComparer.Ordinal).ThenBy(p=>p.Kind,StringComparer.Ordinal)
                .ThenBy(p=>p.No).ToList();
        }
        internal string Arrange40(CorpsUnit u,List<Person> expected,string date)
        {
            if(!Corps.Contains(u) || expected.Count==0 || !Pending40(u).SequenceEqual(expected))
                return "名册有变，请重新核对。";
            AuditCommand40(date);
            Command40 c;
            if(!Commands40.TryGetValue(u,out c))Commands40.Add(u,c=new Command40{Camp=u});
            int next=0;
            foreach(var p in expected)
            {
                while(c.BySlot.ContainsKey(next))next++;
                c.Add(next,u.Last[p.No]);
                p.Note(date,"编伍 · "+u.Name+" · "+Command40.Label(Command40.Key(next,0)));
                for(int level=0;level<4;level++)
                {
                    int key=Command40.Key(next,level);
                    if((next+1)%Command40.Width[level]==0 && !c.Posts.ContainsKey(key))
                        c.Posts.Add(key,new Command40.Office());
                }
                next++;
            }
            return "编入 "+expected.Count+" 人，原有番号和军职保留。";
        }
        private string OfficerLine40(Command40 c,int key)
        {
            return c.Camp.Name+" · "+Command40.Label(key)+" · "+Command40.Rank[key%4];
        }
        internal string Appoint40(Command40 c,int key,Person who,int expected,string date)
        {
            Command40 current;
            Command40.Office office;
            if(!Commands40.TryGetValue(c.Camp,out current) || current!=c ||
                !c.Posts.TryGetValue(key,out office) || office.Chief!=expected ||
                (who!=null && (!Assigned40(c,who) || !c.Holds(key,who.No))))return "人选或军职已变，请重新核对。";
            int no=who==null?0:who.No;
            if(no==expected)return "军职未变。";
            string line=OfficerLine40(c,key);
            if(expected!=0){All[expected-1].Note(date,"卸任 · "+line);office.Former=expected;}
            office.Chief=no;
            if(who!=null)who.Note(date,"任职 · "+line+
                (office.Former!=0 && office.Former!=no?" · 接替"+All[office.Former-1].Name:""));
            AuditOffice40(c,key,office,date);
            return who==null?"已卸任，留缺待补。":who.Name+" 出任"+line+"。";
        }
        private void AuditOffice40(Command40 c,int key,Command40.Office office,string date)
        {
            var chief=office.Chief==0?null:All[office.Chief-1];
            if(chief!=null && (!Assigned40(c,chief) || !c.Holds(key,chief.No)))
            {
                chief.Note(date,"卸任 · "+OfficerLine40(c,key)+" · "+
                    (chief.Exit==Commission.Granted?"已册封":chief.Exit==""?"调离":"因"+chief.Exit));
                office.Former=office.Chief;office.Chief=0;chief=null;
            }
            int next=0;
            if(chief!=null && chief.Wounded)
            {
                var origin=March.Location(chief);
                var ready=Group40(c,key).Where(p=>!p.Wounded && March.Location(p)==origin);
                var deputy=ready.FirstOrDefault(p=>p.No==office.Acting) ?? Recommend40(ready).FirstOrDefault();
                if(deputy!=null)next=deputy.No;
            }
            if(next==office.Acting)return;
            if(office.Acting!=0)All[office.Acting-1].Note(date,"交还军职 · "+OfficerLine40(c,key));
            office.Acting=next;
            if(next!=0)All[next-1].Note(date,"代理 · "+OfficerLine40(c,key)+" · "+chief.Name+"养伤");
        }
        internal void AuditCommand40(string date)
        {
            foreach(var c in Commands40.Values)
            {
                foreach(var pair in c.Posts)AuditOffice40(c,pair.Key,pair.Value,date);
                foreach(var no in c.Seats.Keys.Where(n=>!Assigned40(c,All[n-1])).ToList())
                {
                    c.BySlot.Remove(c.Seats[no].Slot);c.Seats.Remove(no);
                }
                foreach(var key in c.Posts.Keys.Where(k=>!Group40(c,k).Any()).ToList())c.Posts.Remove(key);
            }
        }
        internal List<KeyValuePair<int,Person>> Nominations40(Command40 c)
        {
            var result=new List<KeyValuePair<int,Person>>();
            var used=new HashSet<int>(c.Posts.Values.Select(x=>x.Chief));
            foreach(int key in c.Posts.Keys.OrderByDescending(k=>k%4).ThenBy(k=>k))
            {
                if(c.Posts[key].Chief!=0)continue;
                var candidates=Recommend40(Group40(c,key).Where(p=>!p.Wounded)).ToList();
                var pick=candidates.FirstOrDefault(p=>!used.Contains(p.No)) ?? candidates.FirstOrDefault();
                if(pick==null)continue;
                result.Add(new KeyValuePair<int,Person>(key,pick));used.Add(pick.No);
            }
            return result;
        }
        internal string FillPosts40(Command40 c,List<KeyValuePair<int,Person>> list,string date)
        {
            Command40 current;
            if(!Commands40.TryGetValue(c.Camp,out current) || current!=c || !list.SequenceEqual(Nominations40(c)))
                return "人选有变，请重新核对。";
            foreach(var pair in list)Appoint40(c,pair.Key,pair.Value,0,date);
            return "已补任 "+list.Count+" 职，原军官留任。";
        }
        private Person Leader40(Command40 c,int key,Command40.Office office)
        {
            if(office.Chief==0)return null;
            var chief=All[office.Chief-1];
            if(!Assigned40(c,chief))return null;
            if(!chief.Wounded)return chief;
            string here=March.Location(chief);
            if(office.Acting>0)
            {
                var p=All[office.Acting-1];
                if(Assigned40(c,p) && !p.Wounded && March.Location(p)==here)return p;
            }
            return Recommend40(Group40(c,key).Where(p=>!p.Wounded && March.Location(p)==here)).FirstOrDefault();
        }
        // Return only the highest qualifying rank. No stacking of nested units.
        private int Rank40(Person p,bool benefit,out bool acting)
        {
            acting=false;
            var u=CorpsOf(p);Command40 c;
            if(u==null || !Commands40.TryGetValue(u,out c) || !Assigned40(c,p))return -1;
            for(int level=3;level>=0;level--)
            {
                int key=Command40.Key(c.Seats[p.No].Slot,level);
                Command40.Office office;
                if(!c.Posts.TryGetValue(key,out office))continue;
                if(!benefit && office.Chief==p.No)return level;
                var chief=Leader40(c,key,office);
                if(chief!=null && (benefit ? chief!=p && March.Location(chief)==March.Location(p) : chief==p))
                {acting=office.Chief!=chief.No;return level;}
            }
            return -1;
        }
        internal string Duty40(Person p)
        {
            bool acting;
            int level=Rank40(p,false,out acting);
            return level<0?"":(acting?"代":"")+Command40.Rank[level];
        }
        internal int CommandBonus40(Person p)
        {
            bool unused;
            return !Regular40(p) || p.Wounded?0:Math.Min(3,Rank40(p,true,out unused)+1);
        }
        internal int PupilLimit40(Person p)
        {
            if(p!=null && p.Exit==Commission.Granted)return 8;
            bool acting;int level=Rank40(p,false,out acting);
            return level<0?1:level==0?2:level==1?3:5;
        }
    }
}
