using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        // One person can start a new file. Its remaining places are addressable
        // without inventing additional members or changing the archive layout.
        private static int SlotLimit42(CorpsUnit u){return (u.Last.Count+4)/5*5;}

        internal static void OpenFullPosts42(Command40 c,int slot)
        {
            // A move can occupy the LAST place before an earlier hole fills.
            // Check actual strength, including parent units, on every addition.
            for(int level=0;level<Command40.Width.Length;level++)
            {
                int key=Command40.Key(slot,level),width=Command40.Width[level];
                if(c.Posts.ContainsKey(key) || c.Seats.Count<width)continue;
                int i=key/4,end=i+width;
                while(i<end && c.BySlot.ContainsKey(i))i++;
                if(i==end)c.Posts.Add(key,new Command40.Office());
            }
        }

        private sealed class Review42
        {
            internal CorpsUnit Camp;
            internal int Revision;
            internal object[] State;
            internal readonly HashSet<int> Chiefs=new HashSet<int>(),Acting=new HashSet<int>();
        }
        private readonly ConditionalWeakTable<Command40,Review42> reviews42=new ConditionalWeakTable<Command40,Review42>();
        private int revision42;
        private bool changing42;
        private const string Recheck42="营册或军职已变，请重新核对。";

        private object[] State42(CorpsUnit u)
        {
            Command40 c;
            Commands40.TryGetValue(u,out c);
            var state=new List<object>{revision42,Reports.Count,u,u.Terms.Count,u.Name,u.ChiefId,u.DeputyId,c};
            foreach(var pair in u.Last)
            {
                var p=All[pair.Key-1];var t=pair.Value;var m=p.Marching;
                state.Add(new{p,t,t.No,t.From,t.Until,p.Name,p.Kind,p.Unit,p.Exit,p.Wounded,p.CombatCount,
                    p.TotalKills,p.JoinedDay,Camp=CorpsOf(p),Location=March.Location(p),Owner=March.Owner(p),
                    p.DueHour,m,To=m==null?null:m.To,Due=m==null?0:m.Due,Notes=p.History.Count});
            }
            if(c!=null)
            {
                foreach(var pair in c.Seats)state.Add(new{pair.Key,pair.Value.Term,pair.Value.Slot});
                foreach(var pair in c.Posts)state.Add(new{pair.Key,pair.Value.Chief,pair.Value.Acting,pair.Value.Former});
            }
            return state.ToArray();
        }

        private Command40 Project42(CorpsUnit camp)
        {
            var board=new Command40{Camp=camp};
            Command40 live;
            if(Commands40.TryGetValue(camp,out live))
            {
                foreach(var s in live.Seats)
                    if(Assigned40(live,All[s.Key-1]))board.Add(s.Value.Slot,s.Value.Term);
                foreach(var pair in live.Posts)
                {
                    int key=pair.Key;
                    if(!Group40(board,key).Any())continue;
                    var o=pair.Value;
                    bool keep=o.Chief==0 || board.Holds(key,o.Chief);
                    board.Posts.Add(key,new Command40.Office{
                        Chief=keep?o.Chief:0,Former=keep?o.Former:o.Chief,Acting=keep?o.Acting:0});
                }
            }
            int slot=0;
            foreach(var p in Pending40(camp))
            {
                while(board.BySlot.ContainsKey(slot))slot++;
                board.Add(slot,camp.Last[p.No]);
                OpenFullPosts42(board,slot++);
            }
            foreach(var pair in board.Posts)
            {
                var o=pair.Value;
                var deputy=o.Chief!=0 && All[o.Chief-1].Wounded?Leader40(board,pair.Key,o):null;
                o.Acting=deputy==null?0:deputy.No;
            }
            return board;
        }

        internal Command40 Preview42(CorpsUnit camp)
        {
            if(camp==null || !Corps.Contains(camp))return null;
            var view=Project42(camp);
            var check=new Review42{Camp=camp,Revision=revision42,State=State42(camp)};
            foreach(var o in view.Posts.Values)
            {
                if(o.Chief!=0)check.Chiefs.Add(o.Chief);
                if(o.Acting!=0)check.Acting.Add(o.Acting);
            }
            reviews42.Add(view,check);
            return view;
        }

        private bool Reviewable42(Command40 view)
        {
            Review42 check;
            return !Lock40 && !changing42 && view!=null && reviews42.TryGetValue(view,out check) &&
                check.Camp==view.Camp && check.Revision==revision42;
        }
        private bool Unchanged42(Command40 view)
        {
            Review42 check;
            if(!Reviewable42(view) || !reviews42.TryGetValue(view,out check) || !Corps.Contains(view.Camp) ||
                !check.State.SequenceEqual(State42(view.Camp)))return false;
            // Validate even the caller's mutable copy. No edited projection or
            // stale callback can create a soldier, a new rank or a second seat.
            var fresh=Project42(view.Camp);
            if(fresh.Seats.Count!=view.Seats.Count || fresh.BySlot.Count!=view.BySlot.Count ||
                fresh.Posts.Count!=view.Posts.Count)return false;
            foreach(var s in fresh.Seats)
            {
                Command40.Seat actual;int no;
                if(!view.Seats.TryGetValue(s.Key,out actual) || actual==null || actual.Slot!=s.Value.Slot ||
                    actual.Term!=s.Value.Term || !view.BySlot.TryGetValue(actual.Slot,out no) || no!=s.Key)return false;
            }
            foreach(var pair in fresh.Posts)
            {
                Command40.Office actual;var o=pair.Value;
                if(!view.Posts.TryGetValue(pair.Key,out actual) || actual==null || actual.Chief!=o.Chief ||
                    actual.Acting!=o.Acting || actual.Former!=o.Former)return false;
            }
            return true;
        }

        // Four direct lookups suffice even for a captain holding several jobs.
        private static string Conflict42(Command40 c,int no,int targetSlot)
        {
            int from=c.Seats[no].Slot;
            for(int i=0;i<Command40.Width.Length;i++)
            {
                Command40.Office post;
                int key=Command40.Key(from,i);
                if(key!=Command40.Key(targetSlot,i) && c.Posts.TryGetValue(key,out post) && post.Chief==no)
                    return "须先卸任"+Command40.Label(key)+Command40.Rank[i]+"。";
            }
            return null;
        }

        private string Appointment42(Command40 view,int key,Person who,out int destination)
        {
            destination=-1;Command40.Office post;Review42 check;
            if(!Reviewable42(view) || !view.Posts.TryGetValue(key,out post) || post==null ||
                !reviews42.TryGetValue(view,out check))return Recheck42;
            if(who==null)return post.Chief==0?"此职尚未任命。":null;
            if(!Known40(who) || !Assigned40(view,who))return "请选择本营在籍军士。";
            if(IsDeputy51(who))return "现任副将，请先卸任。";
            if(post.Chief==who.No)return "已在此职。";
            if(view.Holds(key,who.No))return null;
            int start=key/4;
            string blocked=Conflict42(view,who.No,start);
            if(blocked!=null)return blocked;
            // Prefer a vacancy, then an ordinary member, then an acting deputy.
            // A direct appointment never moves an unrelated incumbent.
            int ordinary=-1,deputy=-1;
            for(int s=start;s<start+Command40.Width[key%4];s++)
            {
                int no;
                if(!view.BySlot.TryGetValue(s,out no)){destination=s;return null;}
                if(check.Chiefs.Contains(no) || IsDeputy51(All[no-1]))continue;
                if(check.Acting.Contains(no))deputy=s;else ordinary=s;
            }
            destination=ordinary>=0?ordinary:deputy;
            return destination<0?"本部已无可调军士，请先调整任职。":null;
        }
        internal string CanAppoint42(Command40 preview,int key,Person who)
        {
            int slot;
            return Appointment42(preview,key,who,out slot);
        }

        private string Movement42(Command40 view,Person who,int key,Person swap,out int destination)
        {
            destination=-1;
            if(!Reviewable42(view) || !Known40(who) || !Assigned40(view,who) || key<0 ||
                key%20!=0 || key/4>=SlotLimit42(view.Camp))return Recheck42;
            if(IsDeputy51(who) || (swap!=null && IsDeputy51(swap)))return "现任副将，请先卸任。";
            if(view.Holds(key,who.No))return "已在该伍。";
            int start=key/4;
            string blocked=Conflict42(view,who.No,start);
            if(blocked!=null)return who.Name+" "+blocked;
            if(swap!=null)
            {
                if(!Known40(swap) || !Assigned40(view,swap) || !view.Holds(key,swap.No))return "请从目标伍中选择互换人选。";
                blocked=Conflict42(view,swap.No,view.Seats[who.No].Slot);
                if(blocked!=null)return swap.Name+" "+blocked;
                destination=view.Seats[swap.No].Slot;
                return null;
            }
            bool present=false;
            for(int i=start;i<start+5;i++)
            {
                if(view.BySlot.ContainsKey(i))present=true;
                else if(destination<0)destination=i;
            }
            if(!present)return "目标伍暂无成员。";
            return destination<0?"该伍已满，请选一人互换。":null;
        }
        internal string CanMove42(Command40 preview,Person who,int targetKey,Person swap)
        {
            int slot;
            return Movement42(preview,who,targetKey,swap,out slot);
        }

        internal string Appoint42(Command40 preview,int key,Person who,int expected,string date,out Func<bool> undo)
        {
            undo=null;
            if(!Unchanged42(preview))return Recheck42;
            int slot;
            string error=Appointment42(preview,key,who,out slot);
            if(error!=null)return error;
            if(preview.Posts[key].Chief!=expected)return Recheck42;
            return Commit42(preview,who,slot,key,expected,date,out undo);
        }
        internal string Move42(Command40 preview,Person who,int targetKey,Person swap,string date,out Func<bool> undo)
        {
            undo=null;
            if(!Unchanged42(preview))return Recheck42;
            int slot;
            string error=Movement42(preview,who,targetKey,swap,out slot);
            return error??Commit42(preview,who,slot,-1,0,date,out undo);
        }

        private static void CopySeats42(Command40 src,Command40 dest)
        {
            dest.Seats.Clear();dest.BySlot.Clear();
            foreach(var s in src.Seats.Values)dest.Add(s.Slot,s.Term);
        }
        private static Command40 Clone42(Command40 src)
        {
            if(src==null)return null;
            var copy=new Command40{Camp=src.Camp};
            CopySeats42(src,copy);
            foreach(var pair in src.Posts)
            {
                var o=pair.Value;
                copy.Posts.Add(pair.Key,new Command40.Office{Chief=o.Chief,Acting=o.Acting,Former=o.Former});
            }
            return copy;
        }
        private static int Shift42(Command40 board,int no,int destination)
        {
            int from=board.Seats[no].Slot,other;
            if(board.BySlot.TryGetValue(destination,out other))
            {
                board.Seats[other].Slot=from;board.BySlot[from]=other;
            }
            else board.BySlot.Remove(from);
            board.Seats[no].Slot=destination;board.BySlot[destination]=no;
            OpenFullPosts42(board,destination);
            for(int i=0;i<Command40.Width.Length;i++)
            {
                int key=Command40.Key(from,i);
                if(!board.Posts.ContainsKey(key))continue;
                bool occupied=false;
                for(int j=key/4;j<key/4+Command40.Width[i];j++)
                    if(board.BySlot.ContainsKey(j)){occupied=true;break;}
                if(!occupied)board.Posts.Remove(key);
            }
            return other;
        }
        private void Restore42(CorpsUnit camp,Command40 before,Dictionary<Person,int> counts)
        {
            if(before==null)Commands40.Remove(camp);
            else
            {
                var target=Commands40[camp];
                CopySeats42(before,target);target.Posts.Clear();
                foreach(var pair in before.Posts)target.Posts.Add(pair.Key,pair.Value);
            }
            foreach(var pair in counts)
            {
                var log=pair.Key.History;
                if(log.Count>pair.Value)log.RemoveRange(pair.Value,log.Count-pair.Value);
            }
        }

        private string Commit42(Command40 view,Person who,int dest,int job,int expected,string date,out Func<bool> undo)
        {
            undo=null;
            var camp=view.Camp;
            var staged=Clone42(view);
            int other=dest<0?0:Shift42(staged,who.No,dest);
            Command40 live;
            Commands40.TryGetValue(camp,out live);
            var saved=Clone42(live);
            var counts=camp.Last.Keys.Select(n=>All[n-1]).ToDictionary(p=>p,p=>p.History.Count);
            changing42=true;
            try
            {
                if(live==null)Commands40.Add(camp,live=new Command40{Camp=camp});
                // Discharge a former member before inserting their successor,
                // including a soldier returning under a different service term.
                foreach(var pair in live.Posts)
                {
                    var office=pair.Value;
                    if(!staged.Posts.ContainsKey(pair.Key) ||
                        (office.Chief!=0 && !Assigned40(live,All[office.Chief-1])))
                        AuditOffice40(live,pair.Key,office,date);
                }
                foreach(var s in staged.Seats.Values)
                {
                    var p=All[s.Term.No-1];
                    int after=Command40.Key(s.Slot,0);
                    if(!Assigned40(live,p))p.Note(date,"编伍 · "+camp.Name+" · "+Command40.Label(after));
                    else
                    {
                        int before=Command40.Key(live.Seats[p.No].Slot,0);
                        if(before!=after)p.Note(date,"编伍 · "+camp.Name+" · "+Command40.Label(before)+" 调入 "+Command40.Label(after));
                    }
                }
                CopySeats42(staged,live);
                foreach(int key in live.Posts.Keys.Where(k=>!staged.Posts.ContainsKey(k)).ToArray())live.Posts.Remove(key);
                foreach(int key in staged.Posts.Keys)
                    if(!live.Posts.ContainsKey(key))live.Posts.Add(key,new Command40.Office());
                if(job>=0)
                {
                    Appoint40(live,job,who,expected,date);
                    if(live.Posts[job].Chief!=(who==null?0:who.No))
                    {Restore42(camp,saved,counts);return Recheck42;}
                }
                foreach(var pair in live.Posts)AuditOffice40(live,pair.Key,pair.Value,date);
                revision42++;
                int revision=revision42;
                var afterState=State42(camp);
                var tails=counts.Where(x=>x.Key.History.Count!=x.Value)
                    .ToDictionary(x=>x.Key,x=>x.Key.History.Skip(x.Value).ToArray());
                bool used=false;
                undo=()=>{
                    if(used || Lock40 || changing42 || revision42!=revision || !Corps.Contains(camp))return false;
                    used=true;
                    if(!afterState.SequenceEqual(State42(camp)) ||
                        tails.Any(t=>!t.Value.SequenceEqual(t.Key.History.Skip(counts[t.Key]))))return false;
                    Restore42(camp,saved,counts);revision42++;return true;
                };
                if(job>=0)return who==null?"已卸任"+OfficeName42(job)+"。":who.Name+" 出任"+OfficeName42(job)+"。";
                return other==0?who.Name+" 调入"+Command40.Label(Command40.Key(dest,0))+"。":
                    who.Name+" 与"+All[other-1].Name+" 已互换。";
            }
            catch
            {
                Restore42(camp,saved,counts);undo=null;throw;
            }
            finally{changing42=false;}
        }
        private static string OfficeName42(int key){return Command40.Label(key)+Command40.Rank[key%4];}
    }
}
