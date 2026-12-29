using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace YiGuMuster
{
    // One ledger per MapEvent. The runtime supplies an agent object for a
    // live kill, or only the attacker's kind for auto-resolved combat.
    internal sealed class BattleLedger
    {
        private sealed class Identity:IEqualityComparer<object>
        {
            public new bool Equals(object a,object b) {return ReferenceEquals(a,b);}
            public int GetHashCode(object a) {return RuntimeHelpers.GetHashCode(a);}
        }
        private sealed class Scores {internal int Live, Estimated, PriorMissions, Auto;}
        private readonly HashSet<Person> present=new HashSet<Person>(), fought=new HashSet<Person>();
        internal bool Contact {get;private set;}
        internal void Accompany(Person p)
        {
            if(!finished && p!=null)present.Add(p);
        }
        internal void HeroAction(Person p,bool kill,bool simulated)
        {
            if(finished || p==null || p.Exit!=Commission.Granted || p.Career==null)return;
            present.Add(p);fought.Add(p);
            if(simulated || kill)Contact=true;
            if(!kill)return;
            Scores tally;
            if(!totals.TryGetValue(p,out tally))totals.Add(p,tally=new Scores());
            if(simulated)tally.Auto++;else tally.Live++;
        }
        private readonly Book book;
        private readonly Random random;
        private readonly Dictionary<object,Person> binding=new Dictionary<object,Person>(new Identity());
        private readonly Dictionary<string,List<Person>> kinds=new Dictionary<string,List<Person>>();
        private readonly HashSet<Person> taken=new HashSet<Person>();
        private readonly Dictionary<Person,Scores> totals=new Dictionary<Person,Scores>();
        private readonly HashSet<Person> dead=new HashSet<Person>(), injured=new HashSet<Person>();
        private bool finished;

        internal BattleLedger(Book book,int seed)
        {
            this.book=book;
            random=new Random(seed);
        }
        private List<Person> Pool(string kind)
        {
            List<Person> pool;
            if(!kinds.TryGetValue(kind,out pool))
            {
                List<Person> men;
                pool=book.Active.TryGetValue(kind,out men)?
                    men.Where(p=>p.Active && !p.Wounded).ToList():new List<Person>();
                // Stable identities per agent during this encounter. Randomize
                // the order so the oldest recruits are not always the first hit.
                for(int i=pool.Count-1;i>0;i--)
                {
                    int j=random.Next(i+1);
                    var tmp=pool[j];pool[j]=pool[i];pool[i]=tmp;
                }
                kinds.Add(kind,pool);
            }
            return pool;
        }
        // A retreat and re-entry can share a MapEvent but create new Agents.
        // Carry the campaign totals and casualties across that boundary.
        internal void BeginMission()
        {
            binding.Clear();
            taken.Clear();
            foreach(var score in totals.Values) score.PriorMissions=score.Live;
        }
        internal Person Bind(object agent,string kind)
        {
            if(finished || agent==null) return null;
            Person p;
            if(binding.TryGetValue(agent,out p)) return p.Kind==kind?p:null;
            foreach(var member in Pool(kind))
            {
                if(dead.Contains(member) || injured.Contains(member) || !taken.Add(member)) continue;
                present.Add(member);fought.Add(member);
                binding.Add(agent,member);return member;
            }
            return null;
        }
        internal void Lost(object agent,string kind,bool died)
        {
            var p=Bind(agent,kind);
            if(p==null) return;
            Contact=true;
            if(died) {dead.Add(p);injured.Remove(p);}
            else if(!dead.Contains(p)) injured.Add(p);
        }
        internal void Tally(object agent,string kind)
        {
            if(finished) return;
            Person p=Bind(agent,kind);
            bool estimated=p==null;
            if(estimated)
            {
                // Never borrow candidates from a different unit, a garrison,
                // or the pre-battle wounded. Draw independently per true death.
                var choices=Pool(kind);
                if(choices.Count==0) return;
                p=choices[random.Next(choices.Count)];
                if(dead.Contains(p)||injured.Contains(p))
                {
                    var available=choices.Where(x=>!dead.Contains(x)&&!injured.Contains(x)).ToList();
                    if(available.Count==0) return;
                    p=available[random.Next(available.Count)];
                }
            }
            Contact=true;
            present.Add(p);
            Scores tally;
            if(!totals.TryGetValue(p,out tally)) totals.Add(p,tally=new Scores());
            if(estimated) tally.Estimated++; else tally.Live++;
        }
        // Read the same uncommitted tally that will go into the service record.
        // Never draw a new identity, count a simulation or alter totals on HUD ticks.
        internal int LiveKills(Person p)
        {
            Scores score;
            return !finished && p!=null && totals.TryGetValue(p,out score) ? score.Live-score.PriorMissions : 0;
        }
        internal void Commit(Roll roll,string date,string place,Func<Person,string> specific=null)
        {
            if(finished) return;
            finished=true;
            var shared=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(var p in present)
            {
                string where=(specific==null?null:specific(p))??place;
                if(String.IsNullOrEmpty(where))continue;
                p.Battles++;
                string text=(fought.Contains(p)?"参战 · ":p.Stationed?"随驻军 · ":"随军 · ")+where;
                Scores score;
                if(totals.TryGetValue(p,out score))
                {
                    p.Kills+=score.Live+score.Auto; p.EstimatedKills+=score.Estimated;
                    if(score.Live!=0)text+=" · 实战击杀 "+score.Live;
                    if(score.Auto!=0){p.Career.Auto+=score.Auto;text+=" · 自动击杀 "+score.Auto;}
                    if(score.Estimated!=0)text+=" · 估算击杀 "+score.Estimated;
                }
                string line;
                if(!shared.TryGetValue(text,out line))shared.Add(text,line=date+" · "+text);
                p.History.Add(line);
            }
            Group g;
            foreach(var p in dead)
                if(roll.Groups.TryGetValue(p.Kind,out g)) g.Fallen.Add(p);
            foreach(var p in injured)
                if(roll.Groups.TryGetValue(p.Kind,out g)) g.Injured.Add(p);
        }
    }
}
