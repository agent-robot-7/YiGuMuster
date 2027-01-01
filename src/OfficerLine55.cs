using System;
using System.Collections.Generic;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        // Freeze the four local ranks before any man in this batch changes troop
        // type. A soldier can hold several nested offices, but never follows a
        // junior in his own file. Camp generals and their deputies have no seat
        // in this chain, even when the deputy used to lead a file.
        internal Dictionary<int,string[]> OfficerLines55(IEnumerable<Person> eligible)
        {
            var lines=new Dictionary<int,string[]>();
            if(eligible==null || Lock40 || Commands40.Count==0)return lines;
            var resolved=new Dictionary<Command40.Office,Person>();
            foreach(var p in eligible)
            {
                var u=CorpsOf(p);
                Command40 c;
                if(u==null || !Commands40.TryGetValue(u,out c) || !Assigned40(c,p) || IsDeputy51(p))continue;
                int slot=c.Seats[p.No].Slot;
                List<string> kinds=null;
                for(int level=Command40.Width.Length-1;level>=0;level--)
                {
                    int key=Command40.Key(slot,level);
                    Command40.Office office;
                    if(!c.Posts.TryGetValue(key,out office) || office.Chief==0)continue;
                    if(office.Chief==p.No)break;
                    Person leader;
                    if(!resolved.TryGetValue(office,out leader))
                    {
                        leader=LocalOfficer55(c,key,office);
                        resolved.Add(office,leader);
                    }
                    if(leader==p)break;
                    if(leader==null || !SamePlace55(p,leader) || String.IsNullOrEmpty(leader.Kind))continue;
                    if(kinds==null)kinds=new List<string>(Command40.Width.Length);
                    kinds.Add(leader.Kind);
                }
                if(kinds==null)continue;
                kinds.Reverse();
                lines[p.No]=kinds.ToArray();
            }
            return lines;
        }

        private static bool SamePlace55(Person a,Person b)
        {
            return March.Location(a)==March.Location(b) && March.Owner(a)==March.Owner(b);
        }

        private Person LocalOfficer55(Command40 c,int key,Command40.Office office)
        {
            if(office.Chief<=0 || office.Chief>All.Count)return null;
            var chief=All[office.Chief-1];
            if(!Assigned40(c,chief) || !c.Holds(key,chief.No) || IsDeputy51(chief))return null;
            if(!chief.Wounded)return chief;
            // Only the recorded substitute may lead while the chief is wounded.
            // Do not elect a new acting officer as a side effect of promotion.
            if(office.Acting<=0 || office.Acting>All.Count)return null;
            var acting=All[office.Acting-1];
            return !acting.Wounded && Assigned40(c,acting) && c.Holds(key,acting.No) &&
                !IsDeputy51(acting) && SamePlace55(acting,chief)?acting:null;
        }
    }
}
