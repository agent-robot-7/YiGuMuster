using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal sealed class UnitKind
    {
        internal string Id, Label, Culture;
        internal string[] Surnames, Given;
        internal bool Female, Mounted, Ranged;
        internal int Tier;
    }

    internal sealed class Group
    {
        internal UnitKind Kind;
        internal int Count, Wounded;
        internal readonly List<string> Arrivals = new List<string>();
        internal readonly List<string> UnitSignals = new List<string>();
        internal readonly List<string> CaptiveSources = new List<string>();
        internal readonly List<string> NamedHires = new List<string>();
        // Receipts describe an observed increase. They never create an extra soldier.
        internal readonly List<string> Received = new List<string>();
        // Linked by position, since unrelated grants can have the same troop type.
        private Dictionary<int,IncidentStory> events;
        internal void Receive(IncidentStory story,int count)
        {
            if(count<=0)return;
            if(events==null)events=new Dictionary<int,IncidentStory>();
            for(int i=0;i<count;i++)
            {
                events.Add(Received.Count,story);
                Received.Add(story.Source);
            }
        }
        internal int Captives, Deaths, Desertions;
        internal readonly List<Person> Fallen = new List<Person>();
        internal readonly HashSet<Person> Injured = new HashSet<Person>();
        internal int Hired { get { return Math.Max(Arrivals.Count+Captives,UnitSignals.Count); } }
        internal string PlaceOfLoss;
        internal string Source(int n, bool initial)
        {
            IncidentStory unused;
            return Source(n,initial,out unused);
        }
        internal string Source(int n, bool initial,out IncidentStory story)
        {
            story=null;
            if (n < Arrivals.Count) return Arrivals[n];
            int offset=n-Arrivals.Count;
            if (offset < Captives) return offset<CaptiveSources.Count ? CaptiveSources[offset] : "收编降俘";
            offset-=Captives;
            if(Arrivals.Count==0)
            {
                if(offset<NamedHires.Count)return NamedHires[offset];
                offset-=NamedHires.Count;
            }
            if(offset<Received.Count)
            {
                if(events!=null)events.TryGetValue(offset,out story);
                return Received[offset];
            }
            if (n < UnitSignals.Count) return UnitSignals[n];
            return initial ? "初次造册时已在队（来源未记录）" : "编入主队（来源未记录）";
        }
    }

    internal sealed class Promotion
    {
        internal string From, To;
        internal int Count;
    }

    internal sealed class Roll
    {
        internal readonly Dictionary<string,Group> Groups = new Dictionary<string,Group>();
        internal readonly List<Promotion> Changes = new List<Promotion>();
        // Only used while matching this battle's roster against the map roster.
        internal PendingLosses Casualties;
        internal int Day;
        internal string Date;
        internal Group Get(UnitKind kind)
        {
            Group g;
            if (!Groups.TryGetValue(kind.Id, out g)) Groups.Add(kind.Id, g = new Group {Kind = kind});
            return g;
        }
        internal void Change(UnitKind from, UnitKind to, int n)
        {
            if (n <= 0 || from.Id == to.Id) return;
            Get(from); Get(to);
            Changes.Add(new Promotion { From=from.Id, To=to.Id, Count=n });
        }
    }

    internal sealed partial class Person
    {
        internal int No, JoinedDay, LeftDay = -1;
        internal string Name, Origin, Bio, Initial, Kind, Unit, Joined, Source, Exit = "";
        private bool wounded;
        internal bool ObserveWounds;
        internal bool Wounded
        {
            get { return wounded; }
            set
            {
                if(ObserveWounds && value && !wounded)Wounds++;
                wounded=value;
            }
        }
        internal void InitialWound(bool value){wounded=value;}
        internal readonly List<string> History = new List<string>();
        internal int Kills, EstimatedKills;
        internal string HeroId="";
        internal Career Career;
        internal int Battles;
        internal string CompanionStatus
        {
            get { return Exit!=Commission.Granted?"":Career==null?"待核对":Career.Status(Wounded); }
        }
        internal string Service
        {
            get
            {
                if(Exit!=Commission.Granted)return "战历 "+Battles+" 场";
                if(Career==null)return "未确认同伴身份，保留原军籍";
                return "册封前 "+BeforeTotal+" 杀 · 册封后 "+
                    (Kills-Career.Before)+" 杀";
            }
        }
        internal string Post="", PostName="", PostOwner="";
        internal bool Stationed { get { return Exit.Length==0 && Post.Length!=0; } }
        internal bool Active { get { return Exit.Length==0 && Post.Length==0 && !Detached; } }
        internal string State { get { return Detached?"分队":Stationed ? "驻军" : Active ? (Wounded ? "负伤" : "在队") : Exit; } }
        internal int Days(int today) {
            int end=Career!=null?(Career.End<0?today:Career.End):(Exit.Length==0?today:LeftDay);
            return Math.Max(0,end-JoinedDay);
        }
        internal string Number { get { return No.ToString("D4"); } }
        internal void Note(string date, string text) { History.Add(date + " · " + text); }
    }

    // Game rosters store aggregate counts. Individual biographies are independent
    // of the transient battle-agent IDs, and never replace CharacterObjects.
    internal sealed partial class Book
    {
        internal readonly int Seed;
        internal readonly List<Person> All = new List<Person>();
        internal readonly Dictionary<string,List<Person>> Active = new Dictionary<string,List<Person>>();
        internal readonly HashSet<string> Names = new HashSet<string>();
        internal readonly HashSet<string> UsedStories = new HashSet<string>();
        internal bool Initialized;
        internal Book(int seed) { Seed=seed; }
        internal List<Person> Members(string id)
        {
            List<Person> list;
            if (!Active.TryGetValue(id,out list)) Active.Add(id, list = new List<Person>());
            return list;
        }
        internal void Register(Person person)
        {
            person.ObserveWounds=true;
            All.Add(person);
            Names.Add(person.Name);
            UsedStories.Add(person.Bio);
            if (person.Active) Members(person.Kind).Add(person);
            else if(person.Detached) Column(person.ColumnId).Add(person);
            else if(person.Stationed) At(person.Post).Add(person);
            else if(person.Exit=="被俘" && person.CaptorId.Length!=0) TrackPrisoner(person);
        }
        private Person Hire(Group g, Roll roll, int index, string source=null)
        {
            var k=g.Kind;
            IncidentStory story=null;
            var p=new Person { No=All.Count+1, Kind=k.Id, Unit=k.Label, Initial=k.Label,
                Joined=roll.Date, JoinedDay=roll.Day, Source=source??g.Source(index,!Initialized,out story) };
            Stories.Compose(p, k, this,story);
            p.Note(roll.Date, p.Source + " · " + p.Initial);
            if(story!=null)p.Note(roll.Date,story.Account);
            Register(p);
            // An existing injury at first registration is not a new wound.
            p.ObserveWounds=false;
            return p;
        }

        private static int Amount(Dictionary<string,int> counts,string key)
        {
            int n;
            return counts.TryGetValue(key,out n) ? n : 0;
        }

        // Run only after the roster transaction. Simultaneous upgrades are
        // evaluated as one flow so A -> B -> C does not invent a second recruit.
        internal void Reconcile(Roll roll,Transfer transfer=null)
        {
            int oldLimit=All.Count;
            var flow=new Dictionary<string,int>();
            foreach (var move in roll.Changes)
            {
                flow[move.From]=Amount(flow,move.From)-move.Count;
                flow[move.To]=Amount(flow,move.To)+move.Count;
            }

            var outbound=PrepareTransfer(transfer,roll,flow);
            foreach (var pair in roll.Groups.OrderBy(x => x.Key,StringComparer.Ordinal))
            {
                var g=pair.Value;
                int existing=Members(pair.Key).Count;
                int net=g.Count-existing-Amount(flow,pair.Key)+Amount(outbound,pair.Key);
                // Counts are authoritative. Only explicit recruitment can account
                // for a same-troop departure and replacement within one update.
                int needed=Math.Max(net, g.Hired);
                for (int i=0;i<needed;i++) Hire(g,roll,i);
            }

            // Preserve named soldiers through successive upgrades. Prefer healthy
            // members, then seniority; the game doesn't identify which man advanced.
            var pending=roll.Changes.OrderBy(c => roll.Groups[c.From].Kind.Tier)
                .Select(c=>new Promotion {From=c.From,To=c.To,Count=c.Count}).ToList();
            bool progressed;
            do
            {
                progressed=false;
                foreach (var move in pending)
                {
                    if (move.Count<=0) continue;
                    var from=Members(move.From);
                    var to=Members(move.To);
                    if (from.Count==0) continue;
                    var selected=from.OrderBy(p=>p.Wounded).ThenBy(p=>p.No).Take(move.Count).ToList();
                    var taken=new HashSet<Person>(selected);
                    from.RemoveAll(taken.Contains);
                    var unit=roll.Groups[move.To].Kind;
                    foreach (var p in selected)
                    {
                        p.Note(roll.Date,"晋升 · "+p.Unit+" → "+unit.Label);
                        p.Kind=unit.Id; p.Unit=unit.Label; to.Add(p);
                    }
                    move.Count-=selected.Count;
                    progressed=true;
                }
            } while (progressed && pending.Any(c=>c.Count>0));

            if(transfer!=null) FinishTransfer(transfer,roll,outbound,oldLimit);
            foreach (string key in Active.Keys.ToArray())
            {
                Group group;
                roll.Groups.TryGetValue(key,out group);
                var men=Members(key);
                int target=group==null ? 0 : group.Count;
                if (men.Count<target)
                {
                    int needed=target-men.Count;
                    for(int i=0;i<needed;i++) Hire(group,roll,i);
                }
                if (men.Count>target)
                {
                    int deaths=group==null ? 0 : group.Deaths;
                    int deserters=group==null ? 0 : group.Desertions;
                    // A recorded death takes precedence. A transfer, garrison
                    // deposit or unexplained loss is never labelled a death.
                    int missing=men.Count-target;
                    int existingWounded=men.Count(p=>p.Wounded);
                    int woundLoss=Math.Max(0,existingWounded-(group==null?0:group.Wounded));
                    var rng=new Random(unchecked(Seed ^ roll.Day ^ men[0].No ^ All.Count));
                    for(int i=0;i<missing;i++)
                    {
                        bool died=deaths>0;
                        bool takeInjured=!died && woundLoss>0;
                        // If a departure and a replacement share the same
                        // snapshot, preserve the incoming soldier's new record.
                        int index=-1;
                        if(died && i<group.Fallen.Count) index=men.IndexOf(group.Fallen[i]);
                        int best=index>=0?10:-1;
                        if(index<0) index=rng.Next(men.Count);
                        for(int j=0,start=index;j<men.Count && best<10;j++)
                        {
                            int at=(start+j)%men.Count;
                            int score=(men[at].No<=oldLimit?2:0)+(men[at].Wounded==takeInjured?1:0);
                            if(died && group.Injured.Contains(men[at])) score-=4;
                            if(score>best) { best=score;index=at; }
                            if(best==3) break;
                        }
                        var p=men[index]; men.RemoveAt(index);
                        if (p.Wounded) woundLoss--;
                        p.LeftDay=roll.Day; p.Wounded=false; p.Squad=false;
                        if(died && roll.Casualties!=null)roll.Casualties.Match(p,true);
                        if(died) { p.Exit="阵亡"; deaths--; }
                        else if(deserters>0) { p.Exit="逃亡"; deserters--; }
                        else p.Exit="离队";
                        p.Note(roll.Date,p.Exit+(died && !String.IsNullOrEmpty(group.PlaceOfLoss) ?
                            " · "+group.PlaceOfLoss : "")+" · "+p.Unit);
                        string by;
                        if(died && roll.Casualties!=null && group.Deaths>=group.Fallen.Count &&
                            roll.Casualties.Slayers.TryGetValue(p,out by))
                            LastBlow.Write(p,roll.Date,by);
                    }
                }
                if (target==0) { Active.Remove(key); continue; }
                int change=Math.Min(group.Wounded,target)-men.Count(p=>p.Wounded);
                if(change>0 && group.Injured.Count>0)
                {
                    foreach(var p in men.Where(p=>!p.Wounded && group.Injured.Contains(p)).Take(change))
                    {
                        p.Wounded=true; change--;
                        if(roll.Casualties!=null)roll.Casualties.Match(p,false);
                        p.Note(roll.Date,"登记负伤");
                    }
                }
                foreach (var p in men)
                {
                    p.Unit=group.Kind.Label;
                    if(change==0 || p.Wounded==(change>0)) continue;
                    p.Wounded=change>0;
                    if(p.Wounded && roll.Casualties!=null)roll.Casualties.Match(p,false);
                    change+=p.Wounded ? -1 : 1;
                    p.Note(roll.Date,p.Wounded ? "登记负伤" : "伤愈归列");
                }
            }
            for(int i=oldLimit;i<All.Count;i++)All[i].ObserveWounds=true;
            roll.Casualties=null;
            Initialized=true;
        }
    }
}
