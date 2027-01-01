using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class WarRow
    {
        // Runtime origin survives removal of a dead soldier from their party.
        internal string CommandSource40="";
    }

    internal sealed partial class Book
    {
        internal void SettleCommand40(WarReport r)
        {
            if(r==null || Commands40.Count==0)return;
            int report=Reports.LastIndexOf(r)+1;
            if(report<=settledCommand40)return;
            settledCommand40=report;
            var rows=new Dictionary<int,WarRow>();
            foreach(var row in r.Rows)
                if(row.No>0 && row.No<=All.Count && !row.Inferred && (row.Fought || row.Dead || row.Wounded))
                    rows[row.No]=row;
            foreach(var c in Commands40.Values)
            {
                // A captain may also command a file. Only count the widest
                // command he actually led, and never his own personal kills.
                var seen=new HashSet<int>();
                var deputy=SoldierDeputy51(c.Camp);
                foreach(var entry in c.Posts.OrderByDescending(x=>x.Key%4))
                {
                    int key=entry.Key;
                    var office=entry.Value;
                    int no=office.Chief;
                    WarRow captain;
                    if(office.Acting!=0 && (!rows.TryGetValue(no,out captain) || !captain.Fought))no=office.Acting;
                    if(no==0 || seen.Contains(no) || !rows.TryGetValue(no,out captain) || !captain.Fought)continue;
                    string source=Source40(captain);
                    if(source=="")continue;
                    int others=0,lost=0;
                    long kills=0;
                    for(int i=key/4;i<key/4+Command40.Width[key%4];i++)
                    {
                        int n;WarRow row;
                        if(!c.BySlot.TryGetValue(i,out n) || n==no || (deputy!=null && n==deputy.No) || !rows.TryGetValue(n,out row) ||
                            Source40(row)!=source || c.Seats[n].Term.Until>=0)continue;
                        others++;kills+=row.TotalKills;
                        if(row.Dead)lost++;
                    }
                    if(others==0 || c.Seats[no].Term.Until>=0)continue;
                    seen.Add(no);
                    var p=All[no-1];
                    CommandScore40 s;
                    if(!CommandScores40.TryGetValue(no,out s))CommandScores40.Add(no,s=new CommandScore40());
                    s.Battles++;s.Kills+=kills;s.Loss+=lost;
                    if(!captain.Dead && lost==0)s.Safe++;
                    if(captain.TotalKills>0 && kills>0)s.Front++;
                    p.Note(r.Date,"领兵 · "+Command40.Label(key)+" · 部属参战 "+others+" 人 · 斩敌 "+kills+" 人 · 阵亡 "+lost+" 人");
                    if(s.Battles==1)Award40(p,"将才初显",r.Date);
                    if(s.Front==3 && captain.TotalKills>0 && kills>0)Award40(p,"以身作则",r.Date);
                    if(s.Safe==10 && !captain.Dead && lost==0)Award40(p,"爱兵如子",r.Date);
                    if(s.Battles==30)Award40(p,"一军之胆",r.Date);
                }
            }
            AuditCommand40(r.Date);
        }
        private string Source40(WarRow r)
        {
            return !String.IsNullOrEmpty(r.CommandSource40)?r.CommandSource40:March.Location(All[r.No-1]);
        }

        internal void WriteCommand40(BinaryWriter w)
        {
            w.Write(1);w.Write(Seed);w.Write(settledCommand40);w.Write(Commands40.Count);
            for(int index=0;index<Corps.Count;index++)
            {
                var u=Corps[index];Command40 c;
                if(!Commands40.TryGetValue(u,out c))continue;
                w.Write(index);w.Write(c.Seats.Count);
                for(int i=0;i<u.Terms.Count;i++)
                {
                    var t=u.Terms[i];Command40.Seat seat;
                    if(!c.Seats.TryGetValue(t.No,out seat) || seat.Term!=t)continue;
                    w.Write(i);w.Write(t.No);w.Write(seat.Slot);
                }
                w.Write(c.Posts.Count);
                foreach(var pair in c.Posts.OrderBy(x=>x.Key))
                {
                    w.Write(pair.Key);w.Write(pair.Value.Chief);w.Write(pair.Value.Acting);w.Write(pair.Value.Former);
                }
            }
            w.Write(CommandScores40.Count);
            foreach(var pair in CommandScores40.OrderBy(x=>x.Key))
            {
                var s=pair.Value;
                w.Write(pair.Key);w.Write(s.Battles);w.Write(s.Safe);w.Write(s.Front);
                w.Write(s.Kills);w.Write(s.Loss);
            }
            w.Write(4040);
        }

        internal void ReadCommand40(BinaryReader r)
        {
            try{LoadCommand40(r);}
            catch(EndOfStreamException ex){throw new InvalidDataException("Truncated command section",ex);}
        }

        private void LoadCommand40(BinaryReader r)
        {
            int version=r.ReadInt32(),seed=r.ReadInt32(),settled=r.ReadInt32(),count=r.ReadInt32();
            if(version!=1 || seed!=Seed || settled<0 || settled>Reports.Count || count<0 || count>Corps.Count)
                throw new InvalidDataException("Command header");
            var incoming=new Dictionary<CorpsUnit,Command40>();
            var assigned=new HashSet<int>();
            for(int i=0;i<count;i++)
            {
                int index=r.ReadInt32(),people=r.ReadInt32();
                if(index<0 || index>=Corps.Count || incoming.ContainsKey(Corps[index]) ||
                    people<0 || people>Corps[index].Last.Count)throw new InvalidDataException("Command camp");
                var u=Corps[index];var c=new Command40{Camp=u};
                for(int j=0;j<people;j++)
                {
                    int t=r.ReadInt32(),no=r.ReadInt32(),slot=r.ReadInt32();
                    if(t<0 || t>=u.Terms.Count || no<=0 || no>All.Count || All[no-1].No!=no || u.Terms[t].No!=no ||
                        u.Terms[t].Until>=0 || u.Last[no]!=u.Terms[t] || !assigned.Add(no) ||
                        slot<0 || slot>=SlotLimit42(u) || c.BySlot.ContainsKey(slot) ||
                        CorpsOf(All[no-1])!=u || !Regular40(All[no-1]))
                        throw new InvalidDataException("Command member");
                    c.Add(slot,u.Terms[t]);
                }
                int posts=r.ReadInt32();
                if(posts<0 || posts>people*4)throw new InvalidDataException("Command posts");
                for(int j=0;j<posts;j++)
                {
                    int key=r.ReadInt32(),chief=r.ReadInt32(),acting=r.ReadInt32(),former=r.ReadInt32();
                    if(key<0 || key/4>=u.Last.Count || Command40.Key(key/4,key%4)!=key ||
                        Command40.Width[key%4]>u.Last.Count || key/4+Command40.Width[key%4]>SlotLimit42(u) ||
                        c.Posts.ContainsKey(key) ||
                        !Group40(c,key).Any() || (chief!=0 && !c.Holds(key,chief)) ||
                        (acting!=0 && (chief==0 || chief==acting || !c.Holds(key,acting))) ||
                        (former!=0 && !u.Last.ContainsKey(former)))
                        throw new InvalidDataException("Command appointment");
                    c.Posts.Add(key,new Command40.Office{Chief=chief,Acting=acting,Former=former});
                }
                incoming.Add(u,c);
            }
            var scores=new Dictionary<int,CommandScore40>();
            int n=r.ReadInt32();
            if(n<0 || n>All.Count)throw new InvalidDataException("Command scores");
            for(int i=0;i<n;i++)
            {
                int no=r.ReadInt32();
                var s=new CommandScore40{Battles=r.ReadInt32(),Safe=r.ReadInt32(),Front=r.ReadInt32(),Kills=r.ReadInt64(),Loss=r.ReadInt64()};
                if(no<=0 || no>All.Count || All[no-1].No!=no || scores.ContainsKey(no) || s.Battles<1 || s.Battles>settled ||
                    s.Front<0 || s.Safe<0 || s.Front>s.Battles || s.Safe>s.Battles || s.Kills<0 ||
                    s.Loss<0 || s.Loss>99L*s.Battles)throw new InvalidDataException("Command score");
                scores.Add(no,s);
            }
            if(r.ReadInt32()!=4040)throw new InvalidDataException("Command end");
            ValidateDeputySeats51(incoming);
            Commands40.Clear();CommandScores40.Clear();
            foreach(var pair in incoming)Commands40.Add(pair.Key,pair.Value);
            foreach(var pair in scores)CommandScores40.Add(pair.Key,pair.Value);
            settledCommand40=settled;
        }
    }
}
