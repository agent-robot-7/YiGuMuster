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
        private sealed class Scores
        {
            internal int Live, Estimated, PriorMissions, Auto;
            internal List<string> Officers;
            internal void Defeat(string name)
            {
                if(String.IsNullOrWhiteSpace(name))return;
                if(Officers==null)Officers=new List<string>();
                Officers.Add(name);
            }
            internal readonly List<EliteKill> Elites=new List<EliteKill>();
            internal List<EliteKill> OtherVictims;
        }
        private readonly HashSet<Person> present=new HashSet<Person>(), fought=new HashSet<Person>();
        private readonly HashSet<Person> columnInferred=new HashSet<Person>();
        internal bool Contact {get;private set;}
        internal void Accompany(Person p)
        {
            if(!finished && p!=null)present.Add(p);
        }
        internal void ColumnResult(Person p,bool engaged,int kills,List<EliteKill> elites,
            bool died,bool hurt,bool inferred,string attacker,List<string> officers=null,List<EliteKill> otherVictims=null)
        {
            if(finished || !p.Detached)return;
            present.Add(p);
            if(engaged)fought.Add(p);
            if(kills>0 || officers!=null)
            {
                var score=new Scores{Live=kills,Officers=officers,OtherVictims=otherVictims};
                score.Elites.AddRange(elites);
                totals[p]=score;
            }
            if(died||hurt)Casualty(p,died);
            if(inferred)columnInferred.Add(p);
            if(died && !inferred && !String.IsNullOrEmpty(attacker))slayers[p]=attacker;
        }
        internal void HeroAction(Person p,bool kill,bool simulated,EliteKill victim=null,bool spawned=false,string officer=null)
        {
            if(finished || p==null || p.Exit!=Commission.Granted || p.Career==null)return;
            // A new appearance or a later simulation proves this hero lived
            // through an earlier withdrawal, even if it looked fatal then.
            if(spawned || simulated)slayers.Remove(p);
            present.Add(p);fought.Add(p);
            if(simulated || kill || officer!=null)Contact=true;
            if(!kill && officer==null)return;
            Scores tally;
            if(!totals.TryGetValue(p,out tally))totals.Add(p,tally=new Scores());
            tally.Defeat(officer);
            if(!kill)return;
            if(simulated)tally.Auto++;else tally.Live++;
            if(victim!=null)victim.Count(tally.Elites,ref tally.OtherVictims,false);
        }
        internal void HeroLoss(Person p,bool died)
        {
            if(finished || p==null || p.Exit!=Commission.Granted || p.Career==null)return;
            HeroAction(p,false,false);
            Casualty(p,died);
        }
        internal void HeroBlow(Person p,string by)
        {
            // The campaign decides whether the companion actually died. The
            // mission callback is evidence of the attacker only.
            if(!finished && p!=null && p.Exit==Commission.Granted && p.Career!=null &&
                fought.Contains(p) && !String.IsNullOrEmpty(by) && !slayers.ContainsKey(p))
                slayers.Add(p,by);
        }
        private readonly Book book;
        private readonly Random random;
        private readonly Dictionary<object,Person> binding=new Dictionary<object,Person>(new Identity());
        private readonly Dictionary<string,List<Person>> kinds=new Dictionary<string,List<Person>>();
        private readonly HashSet<Person> taken=new HashSet<Person>();
        private readonly Dictionary<Person,Scores> totals=new Dictionary<Person,Scores>();
        private readonly HashSet<Person> dead=new HashSet<Person>(), injured=new HashSet<Person>();
        private readonly Dictionary<Person,string> slayers=new Dictionary<Person,string>();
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
                // Preserve the random order of unselected soldiers. Within
                // the selected detachment the service number breaks ties.
                if(pool.Any(p=>p.Squad))pool=pool.OrderBy(p=>p.Squad?p.No:Int32.MaxValue).ToList();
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
        internal bool AlreadyBound(object agent){return agent!=null && binding.ContainsKey(agent);}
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
        internal void Lost(object agent,string kind,bool died,string by=null)
        {
            bool known=AlreadyBound(agent);
            var p=Bind(agent,kind);
            if(p==null) return;
            if(died && known && !dead.Contains(p) && !String.IsNullOrEmpty(by))
                slayers[p]=by;
            Casualty(p,died);
        }
        private void Casualty(Person p,bool died)
        {
            Contact=true;
            if(died) {dead.Add(p);injured.Remove(p);}
            else if(!dead.Contains(p)) injured.Add(p);
        }
        internal void Tally(object agent,string kind,EliteKill victim=null,string officer=null,bool kill=true)
        {
            if(finished || (!kill && officer==null)) return;
            Person p=Bind(agent,kind);
            bool estimated=p==null;
            if(estimated)
            {
                if(agent!=null && !kill)return;
                // Never borrow candidates from a different unit, a garrison,
                // or the pre-battle wounded. Draw once per finishing blow.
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
            // The same draw owns both the kill and the hero defeat. Do not
            // transfer a named feat to a different live agent if binding failed.
            bool creditOfficer=!estimated || agent==null;
            if(officer!=null && creditOfficer)
            {
                tally.Defeat(officer);fought.Add(p);
            }
            if(!kill)return;
            if(estimated) tally.Estimated++; else tally.Live++;
            // A single draw attributes both the kill and its victim's tier.
            if(victim!=null && (victim.Tier>=0 || creditOfficer))
                victim.Count(tally.Elites,ref tally.OtherVictims,estimated);
        }
        // Read the same uncommitted tally that will go into the service record.
        // Never draw a new identity, count a simulation or alter totals on HUD ticks.
        internal int LiveKills(Person p)
        {
            Scores score;
            return !finished && p!=null && totals.TryGetValue(p,out score) ? score.Live-score.PriorMissions : 0;
        }
        // Re-entering the same engagement resets the nameplate, not career milestones.
        internal int WitnessedKills40(Person p)
        {
            Scores score;
            return !finished && p!=null && totals.TryGetValue(p,out score)?score.Live:0;
        }
        internal void Commit(Roll roll,string date,string place,Func<Person,string> specific=null,
            BattleDetails details=null)
        {
            if(finished) return;
            finished=true;
            bool explicitBattle=details!=null;
            if(details==null)
            {
                details=new BattleDetails();
                details.Report.Day=roll.Day;
                details.Report.Own=true;
            }
            var report=details.Report;
            report.Date=date??"";
            report.Title=place??"";
            var shared=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(var p in present.OrderBy(x=>x.No))
            {
                string where=(specific==null?null:specific(p))??place;
                if(String.IsNullOrEmpty(where))continue;
                if(report.Title.Length==0)report.Title=where;
                var row=new WarRow {No=p.No,Unit=p.Unit??"",Fought=fought.Contains(p),CommandSource40=March.Location(p),
                    Dead=dead.Contains(p),Wounded=injured.Contains(p),
                    Inferred=columnInferred.Contains(p),
                    Away=p.Detached || (details.Away!=null && details.Away(p))};
                p.Battles++;
                string text=(fought.Contains(p)?"参战 · ":p.Stationed?"随驻军 · ":"随军 · ")+where;
                Scores score;
                if(totals.TryGetValue(p,out score))
                {
                    row.Kills=score.Live+score.Auto; row.Estimated=score.Estimated;
                    row.OtherVictims=score.OtherVictims;
                    if(row.TotalKills>0)text+=" · 击杀 "+row.TotalKills;
                    if(score.Auto!=0)p.Career.Auto+=score.Auto;
                    if(score.Officers!=null)
                    {
                        row.Officers=score.Officers.ToArray();
                        text+=" · "+row.OfficerLine;
                        if(report.Witness!=null)
                        {
                            report.Witness.Orders52.CopyTo(row);
                            if(row.Prizes52!=null)foreach(var award in row.Prizes52.Where(x=>!x.Ordinary))
                                text+=" · 奉令破"+award.Name+"，记 "+award.Total+" 功";
                        }
                    }

                    if(score.Elites.Count!=0)
                    {
                        row.Elites.AddRange(score.Elites);
                        text+=EliteKill.Summary(row.Elites);
                    }
                }
                if(report.Own)
                {
                    details.Losses.Register(p,row,details.KnownDeaths,details.KnownWounds);
                    if(!row.Dead)dead.Remove(p);
                    if(!row.Wounded)injured.Remove(p);
                }
                bool earns=row.Fought || row.TotalKills>0 || row.Officers.Length!=0;
                string prior=earns?p.Honors:"";
                foreach(var victim in row.Elites)victim.Accumulate(p.Elites);
                row.Credit(p,details.Defending!=null && details.Defending(p));
                if(earns)
                {
                    string final=p.Honors;
                    if(prior!=final)
                    {
                        var delimiter=new[]{" · "};
                        string awarded=String.Join("、",final.Split(delimiter,StringSplitOptions.RemoveEmptyEntries)
                            .Except(prior.Split(delimiter,StringSplitOptions.RemoveEmptyEntries)));
                        if(awarded.Length>0)text+=" · 获誉 "+awarded;
                    }
                }
                report.Rows.Add(row);
                if(!report.Own || !row.Away)
                {
                    if(row.Dead && !details.KnownDeaths)report.Dead++;
                    if(row.Wounded && !details.KnownWounds)report.Wounded++;
                }
                string line;
                if(!shared.TryGetValue(text,out line))shared.Add(text,line=date+" · "+text);
                p.History.Add(line);
                if(p.Detached)
                {
                    // Resolve only after the final party loss counts were checked.
                    // A detached stack must never consume the main party's quota.
                    if(row.Dead)
                    {
                        book.EndColumnService(p);
                        p.Exit="阵亡";p.LeftDay=report.Day;p.Squad=false;p.Wounded=false;
                        p.Note(date,"阵亡 · "+where+" · "+p.Unit);
                        string killer;
                        if(slayers.TryGetValue(p,out killer))LastBlow.Write(p,date,killer);
                    }
                    else if(row.Wounded && !p.Wounded)
                    {
                        p.Wounded=true;
                        p.Note(date,"负伤 · "+p.ColumnName+" · "+p.Unit);
                    }
                }
            }
            if(report.Rows.Count>0 || (explicitBattle && report.Own))
            {
                book.Reports.Add(report);
                if(report.Own)roll.Casualties=details.Losses;
            }
            Group g;
            foreach(var p in dead)
            {
                string by;
                if(p.Active && roll.Groups.TryGetValue(p.Kind,out g))
                {
                    g.Fallen.Add(p);
                    // If the campaign reversed one death in this stack, it
                    // supplies no evidence as to which apparent victim lived.
                    if(report.Own && slayers.TryGetValue(p,out by) && !details.Losses.Revised(p.Kind))
                        details.Losses.Slayers[p]=by;
                }
                else if(p.Exit==Commission.Granted && p.Career!=null && slayers.TryGetValue(p,out by))
                    p.Career.HeroBlow(p,date,report.Day,by);
            }
            foreach(var p in injured)
                if(p.Active && roll.Groups.TryGetValue(p.Kind,out g)) g.Injured.Add(p);
        }
    }
}
