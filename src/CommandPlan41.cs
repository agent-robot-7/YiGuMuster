using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // A confirmation belongs to one roster state. Only real appointments and
    // seats are saved, using the 4.0 command archive.
    internal sealed class CommandPlan41
    {
        internal readonly CorpsUnit Camp;
        internal readonly int Pending,Open,Members;
        internal readonly List<KeyValuePair<int,Person>> Nominations;
        internal int Remaining {get{return Open-Nominations.Count;}}
        internal bool Available {get{return Pending!=0 || Nominations.Count!=0;}}
        internal readonly List<Person> Recruits;
        private readonly object[] snapshot;
        private bool used;

        internal CommandPlan41(CorpsUnit camp,List<Person> recruits,Command40 preview,
            List<KeyValuePair<int,Person>> nominees,object[] state)
        {
            Camp=camp;Recruits=recruits;Pending=recruits.Count;Members=preview.Seats.Count;
            Open=preview.Posts.Values.Count(x=>x.Chief==0);
            Nominations=nominees;snapshot=state;
        }

        internal bool Accept(CommandPlan41 current)
        {
            if(used)return false;
            used=true;
            return current!=null && Camp==current.Camp && Open==current.Open && Pending==current.Pending &&
                Members==current.Members && snapshot.SequenceEqual(current.snapshot) &&
                Recruits.SequenceEqual(current.Recruits) && Nominations.SequenceEqual(current.Nominations);
        }
    }

    internal sealed partial class Book
    {
        internal CommandPlan41 Plan41(CorpsUnit u)
        {
            if(u==null || !Corps.Contains(u))return null;
            Command40 current;
            Commands40.TryGetValue(u,out current);
            var board=new Command40{Camp=u};
            // Capture values as well as references. For example, a soldier can
            // leave and rejoin between two battles with an unchanged military ID.
            var state=new List<object>{u.Name,u.Terms.Count,Reports.Count,current};
            foreach(var p in CorpsMembers(u))
                state.Add(new{Soldier=p,Term=u.Last[p.No],p.No,p.Name,p.Kind,p.Unit,p.Exit,p.Wounded,
                    p.CombatCount,p.TotalKills,p.JoinedDay,Location=March.Location(p),Owner=March.Owner(p),
                    p.DueHour,p.Marching});
            if(current!=null)
            {
                // Project cleanup without running AuditCommand40, which also
                // writes personal histories and can transfer acting duties.
                foreach(var item in current.Seats.OrderBy(x=>x.Key))
                {
                    var seat=item.Value;
                    state.Add(new{item.Key,seat.Slot,seat.Term});
                    if(Assigned40(current,All[item.Key-1]))board.Add(seat.Slot,seat.Term);
                }
                foreach(var item in current.Posts.OrderBy(x=>x.Key))
                {
                    var office=item.Value;
                    state.Add(new{item.Key,office.Chief,office.Acting,office.Former});
                    if(!Group40(board,item.Key).Any())continue;
                    int chief=board.Holds(item.Key,office.Chief)?office.Chief:0;
                    board.Posts.Add(item.Key,new Command40.Office{Chief=chief});
                }
            }
            // Match Arrange40 exactly: fill holes first, keep every occupied
            // number, and open a new office only at its full strength.
            var pending=Pending40(u);
            int slot=0;
            foreach(var p in pending)
            {
                while(board.BySlot.ContainsKey(slot))slot++;
                board.Add(slot,u.Last[p.No]);
                for(int rank=0;rank<Command40.Width.Length;rank++)
                {
                    int key=Command40.Key(slot,rank);
                    if((slot+1)%Command40.Width[rank]==0 && !board.Posts.ContainsKey(key))
                        board.Posts.Add(key,new Command40.Office());
                }
                slot++;
            }
            return new CommandPlan41(u,pending,board,Nominations40(board),state.ToArray());
        }

        internal string ApplyPlan41(CommandPlan41 plan,string date)
        {
            if(Lock40 || plan==null)return "当前无法核对军籍，未更动编制。";
            var current=Plan41(plan.Camp);
            if(!plan.Accept(current))return "名册或人选已变，请重新核对。未更动编制。";
            if(!current.Available)return current.Open==0?"本营编制及军职均无须变更。":"暂无健康人选，军职留缺。";
            if(current.Pending>0)Arrange40(current.Camp,current.Recruits,date);
            else AuditCommand40(date);
            if(current.Nominations.Count>0)FillPosts40(Commands40[current.Camp],current.Nominations,date);
            return "编入 "+current.Pending+" 人，补任 "+current.Nominations.Count+" 职"+
                (current.Remaining>0?"，尚缺 "+current.Remaining+" 职。":"。");
        }
    }
}
