using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace YiGuMuster
{
    // Evidence belongs to this map event, not to a reusable string name.
    internal sealed class Witness50
    {
        internal sealed class Presence
        {
            internal string Source;
            internal CharacterObject Unit;
            internal int[] Snapshot=null;
            internal int Kills,Officers;
            internal bool Confirmed=false; // For a resolved record without a live campaign object.
            internal string Attacker="",By="";
            internal bool Dead
            {
                get
                {
                    // Mission knock-outs can recover. The campaign decides a hero's fate.
                    if(Unit==null)return Confirmed;
                    try{return Unit.HeroObject!=null && Unit.HeroObject.IsDead;}
                    catch(Exception){return false;}
                }
            }
            internal int Read(int i)
            {
                if(Snapshot!=null)return Snapshot[i];
                try{return Unit==null?-1:Unit.GetSkillValue(Drill50.Skill(i));}
                catch(Exception){return -1;}
            }
        }
        internal readonly Dictionary<string,Presence> Generals=new Dictionary<string,Presence>();
        internal readonly Dictionary<int,string> Slayers=new Dictionary<int,string>();
        internal readonly Dictionary<int,HashSet<string>> Downed=new Dictionary<int,HashSet<string>>();
        internal readonly PrizeBook52 Orders52=new PrizeBook52();
        internal void General(CharacterObject unit,PartyBase party)
        {
            if(unit==null || !unit.IsHero || party==null)return;
            string key=HeroBinding.Key(unit.HeroObject)??unit.HeroObject.StringId;
            if(key==null)return;
            string source=party==PartyBase.MainParty?March.Main:party.MobileParty==null?"":"c/"+party.MobileParty.StringId;
            if(source.Length!=0 && !Generals.ContainsKey(key))Generals[key]=new Presence{Unit=unit,Source=source};
        }
        internal void Victory(string key,bool killed,bool general)
        {
            Presence leader;
            if(key==null || !Generals.TryGetValue(key,out leader))return;
            if(killed)leader.Kills++;
            if(general)leader.Officers++;
        }
        internal void Record(int no,string enemy,bool loss)
        {
            if(no<=0 || String.IsNullOrEmpty(enemy))return;
            if(loss){Slayers[no]=enemy;return;}
            HashSet<string> values;
            if(!Downed.TryGetValue(no,out values))Downed.Add(no,values=new HashSet<string>());
            values.Add(enemy);
        }
    }
    public sealed partial class MusterBehavior
    {
        internal void GeneralFought50(MapEvent battle,PartyBase party,CharacterObject unit)
        {
            try
            {
                Fight f;
                if(fights.TryGetValue(battle,out f) && !f.Done && unit!=null && unit.IsHero)
                    f.Witness.General(unit,party);
            }
            catch(Exception ex){TaleWorlds.Library.Debug.Print("[YiGuMuster] General: "+ex.Message);}
        }
        internal void LastStand50(MapEvent battle,CharacterObject actor,string by,CharacterObject enemy)
        {
            try
            {
                Fight f;Witness50.Presence witness;
                if(actor==null || !actor.IsHero || !fights.TryGetValue(battle,out f) || f.Done ||
                    !f.Witness.Generals.TryGetValue(HeroBinding.Key(actor.HeroObject)??actor.HeroObject.StringId,out witness))return;
                witness.By=by??"";
                witness.Attacker=enemy!=null && enemy.IsHero?HeroBinding.Key(enemy.HeroObject)??"":"";
            }
            catch(Exception ex){TaleWorlds.Library.Debug.Print("[YiGuMuster] General loss: "+ex.Message);}
        }
        internal void GeneralVictory50(MapEvent battle,CharacterObject actor,bool died,bool defeatedOfficer)
        {
            try
            {
                Fight f;
                if(actor!=null && actor.IsHero && fights.TryGetValue(battle,out f) && !f.Done)
                    f.Witness.Victory(HeroBinding.Key(actor.HeroObject)??actor.HeroObject.StringId,died,defeatedOfficer);
            }
            catch(Exception ex){TaleWorlds.Library.Debug.Print("[YiGuMuster] Command: "+ex.Message);}
        }
        internal void Duel50(MapEvent battle,Person p,CharacterObject enemy,bool loss)
        {
            try
            {
                Fight f;
                if(p!=null && enemy!=null && enemy.IsHero && fights.TryGetValue(battle,out f) && !f.Done)
                    f.Witness.Record(p.No,HeroBinding.Key(enemy.HeroObject),loss);
            }
            catch(Exception ex){TaleWorlds.Library.Debug.Print("[YiGuMuster] Duel: "+ex.Message);}
        }
    }
    internal sealed partial class WarReport
    {
        internal Witness50 Witness;
        internal readonly List<After50> Commanders50=new List<After50>();
        internal readonly List<string> Standards50=new List<string>();
    }
    internal sealed class After50
    {
        internal int Camp,Post,Men,Loss,Points,Best;
        internal int[] Served51;
        internal string Progress51="";
        internal string Id="";
        internal long Kills;
        internal bool Dead;
    }
    internal sealed partial class Book
    {
        internal Func<Person,int,int> Basis50=Template50;
        internal static int Template50(Person p,int i)
        {
            try
            {
                if(p==null || Campaign.Current==null || String.IsNullOrEmpty(p.Kind))return -1;
                var unit=CharacterObject.Find(p.Kind);
                var ability=Career51.Skill(i);
                return unit==null || unit.IsHero || ability==null?-1:unit.GetSkillValue(ability);
            }
            catch(Exception){return -1;}
        }
        internal int Total50(Person p,int i)
        {
            int baseValue=Basis50(p,i);
            return baseValue<0?-1:baseValue+p.Additional51(i,baseValue);
        }
        internal static bool Within50(CorpsTerm t,int report)
        {return t.From<=report && (t.Until<0 || t.Until>report);}
        internal static bool Actual50(WarRow row){return row!=null && row.Fought && !row.Inferred;}
        private sealed class Detail50
        {
            internal Leader50 Leader;
            internal int Key,Skill;
            internal bool Acting51;
            internal readonly Dictionary<int,int> FilePractice51=new Dictionary<int,int>();
            internal WarRow Captain;
            internal Witness50.Presence General;
            internal string Source;
            internal CommandTraits50 Rating;
            internal readonly List<WarRow> Squad=new List<WarRow>();
            internal int Level {get{return Level50(Key);}}
        }
        private IEnumerable<Detail50> Groups50(CorpsUnit u,Dictionary<int,WarRow> field,
            Dictionary<int,WarRow> present,Witness50 witness)
        {
            Command40 c;
            Commands40.TryGetValue(u,out c);
            var levels=new Dictionary<int,int>();
            var listing=new List<Detail50>();
            foreach(int k in Appointments50(u).OrderByDescending(Level50))
            {
                var l=At50(u,k,true);
                if(l==null || l.Death>=0)continue;
                bool acting51=false;
                WarRow captain;
                present.TryGetValue(l.No,out captain);
                Witness50.Presence external=null;
                if(k<0 && witness!=null && (k!=-2 || !DeputyToken51(u.DeputyId)))
                    witness.Generals.TryGetValue(k==-1?u.ChiefId:u.DeputyId,out external);
                if(k>=0 && captain==null && c.Posts[k].Acting>0)
                {
                    int acting=c.Posts[k].Acting;
                    if(present.TryGetValue(acting,out captain)){l=Officer50(All[acting-1],true);acting51=true;}
                }
                if(captain==null && external==null)continue;
                if(l.No>0 && levels.ContainsKey(l.No))continue;
                string source=external==null?Source40(captain):external.Source;
                if(source=="")continue;
                if(l.No>0)levels[l.No]=Level50(k);
                var group=new Detail50{Acting51=acting51,Leader=l,Key=k,Source=source,Captain=captain,General=external,Rating=Ratings50(l)};
                group.Skill=l.Spec<0 || group.Level==0 || acting51?-1:external!=null?external.Read(l.Spec):l.No<=0?-1:Total50(All[l.No-1],l.Spec);
                listing.Add(group);
            }
            var fileCoaches=new Dictionary<int,int>();
            foreach(var group in listing.OrderBy(x=>x.Level))
            {
                foreach(var pair in field)
                {
                    int otherLevel;
                    if(pair.Key==group.Leader.No || Source40(pair.Value)!=group.Source ||
                        (levels.TryGetValue(pair.Key,out otherLevel) && otherLevel>=group.Level) ||
                        (group.Key>=0 && !c.Holds(group.Key,pair.Key)))continue;
                    group.Squad.Add(pair.Value);
                    if(group.Level==0 && !group.Captain.Dead)
                        fileCoaches[pair.Key]=1+group.Rating.Drill/25;
                    int bonus;
                    if(group.Level>0 && fileCoaches.TryGetValue(pair.Key,out bonus))group.FilePractice51[pair.Key]=bonus;
                }
                // A fallen officer is commemorated even if all other soldiers were held in reserve.
                if(group.Squad.Count!=0 || (group.Captain!=null && (group.Captain.Dead || group.Level>=1)) ||
                    (group.Leader.No==0 && group.General!=null && group.General.Dead))yield return group;
            }
        }
        private void Teach50(Detail50 g,WarRow row,Attachment50 bond,After50 result,string date)
        {
            int i=g.Leader.Spec;
            if(i<0 || g.Skill<0 || row.Dead)return;
            var p=All[row.No-1];
            if(p.Exit==Commission.Granted)return;
            int cap=Drill50.Ceiling(g.Skill,Basis50(p,i),g.Rating.Drill);
            int bonus;g.FilePractice51.TryGetValue(row.No,out bonus);
            int points=p.Training50.Train(i,cap,g.Rating.Pace(g.Level,i)+bonus);
            if(points==0)return;
            result.Points+=points;g.Leader.Points+=points;bond.Taught[i]+=points;
            int n=p.Training50.Gain[i];
            if(n==1 || n%5==0)p.Note(date,"演训 · 随"+OfficerName50(g.Leader)+"习"+Drill50.Label(i)+" · 已得 "+n+" 点");
        }
        private void Record50(Detail50 g,WarReport r,ReportHeading h,int report,int camp,
            HashSet<int> direct,HashSet<int> taught)
        {
            var l=g.Leader;var head=g.Captain;
            var a=new After50{Camp=camp,Id=l.Id,Post=g.Key,Men=g.Squad.Count,Loss=g.Squad.Count(x=>x.Dead),
                Kills=g.Squad.Sum(x=>(long)x.TotalKills),Dead=head!=null?head.Dead:l.No==0 && g.General!=null && g.General.Dead};
            a.Served51=g.Squad.Select(x=>x.No).OrderBy(n=>n).ToArray();
            r.Commanders50.Add(a);
            Advance51(g,r,a);
            if(a.Dead && l.Death<0)
            {
                l.Death=report;l.LastCamp=camp;l.LastPost=g.Key;
                if(l.No==0)
                {
                    l.LastKills=g.General.Kills;l.KillerId=g.General.Attacker;l.Killer=g.General.By;
                }
                else
                {
                    string killer;
                    if(r.Witness!=null && r.Witness.Slayers.TryGetValue(l.No,out killer))
                    {
                        l.KillerId=killer;l.Killer=LastBlow.Of(All[l.No-1]);
                    }
                    All[l.No-1].Note(r.Date,"殉职 · "+Corps[camp].Name+" "+Job50(g.Key)+" · 所部斩敌 "+a.Kills+" 人");
                }
            }
            if(a.Men==0)
            {
                if(l.No==0 && g.General!=null){l.PersonalKills+=g.General.Kills;l.Struck+=g.General.Officers;}
                return;
            }
            bool won=Victory50(h);
            l.Led++;l.Men+=a.Men;l.Lost+=a.Loss;l.Kills+=a.Kills;
            if(won)l.Won++;
            if(a.Loss==0 && !a.Dead){l.Steady++;l.Streak++;}else l.Streak=0;
            if(a.Loss*3>=a.Men)l.Hard++;
            if(won && h.Action.Contains("守城"))l.Defense++;
            if(won && h.Action.Contains("攻城") && a.Kills>0)l.Siege++;
            if(h.Result=="我方撤退" && a.Kills>0)l.Retreat++;
            if(head!=null)
            {
                l.Struck+=head.Officers.Length;
                if(head.TotalKills>0 && head.TotalKills>=g.Squad.Max(x=>x.TotalKills))l.First++;
            }
            else if(g.General!=null && l.No==0)
            {
                l.PersonalKills+=g.General.Kills;l.Struck+=g.General.Officers;
                if(g.General.Kills>0 && g.General.Kills>=g.Squad.Max(x=>x.TotalKills))l.First++;
            }
            int cavalry=0,archery=0;
            foreach(var row in g.Squad)
            {
                var p=All[row.No-1];var bond=l.Link(row.No,report);
                bond.Shared++;
                if(direct.Add(row.No))bond.Direct++;
                string category=UnitFacet.Lookup(p.Kind).Category??"";
                if(category.Contains("骑"))cavalry++;
                if(category.Contains("弓") || category.Contains("弩"))archery++;
                if(!a.Dead && !row.Dead && g.Skill>=0 && !taught.Contains(row.No) &&
                    p.Exit!=Commission.Granted && g.Leader.Spec>=0)
                {
                    int i=l.Spec;
                    int cap=Drill50.Ceiling(g.Skill,Basis50(p,i),g.Rating.Drill);
                    if(cap>p.Training50.Gain[i] && taught.Add(row.No))Teach50(g,row,bond,a,r.Date);
                }
            }
            if(cavalry*2>=a.Men)l.Riders++;
            if(archery*2>=a.Men)l.Archers++;
            a.Best=g.Squad.Where(x=>!x.Dead).OrderByDescending(x=>x.Officers.Length)
                .ThenByDescending(x=>x.TotalKills).ThenBy(x=>x.No).Select(x=>x.No).FirstOrDefault();
        }
        private void Avenge50(WarReport r,int index,Dictionary<int,WarRow> present)
        {
            if(r.Witness==null || r.Witness.Downed.Count==0)return;
            foreach(var l in Leaders50.Values)
            {
                if(l.Death<0 || l.Death>=index || l.KillerId.Length==0)continue;
                foreach(var pair in r.Witness.Downed)
                {
                    Attachment50 b;WarRow row;
                    if(!pair.Value.Contains(l.KillerId) || !l.Followers.TryGetValue(pair.Key,out b) || b.Avenged ||
                        !present.TryGetValue(pair.Key,out row) || row.Officers.Length==0)continue;
                    b.Avenged=true;
                    var p=All[pair.Key-1];
                    Award40(p,"雪刃报故",r.Date);
                    p.Note(r.Date,"雪恨 · 击败"+(l.Killer.Length>0?l.Killer:"故将之敌")+"，告慰故将"+OfficerName50(l));
                    if(l.No>0)All[l.No-1].Note(r.Date,"旧部"+p.Name+"为其雪恨");
                }
            }
        }
        private void Settle50(WarReport r,int index)
        {
            if(index<Settled50)return;
            var heading=new ReportHeading(r);
            var present=new Dictionary<int,WarRow>();
            foreach(var row in r.Rows)
                if(Actual50(row) && row.No>0 && row.No<=All.Count)present[row.No]=row;
            var direct=new HashSet<int>();var taught=new HashSet<int>();
            for(int i=0;i<Corps.Count;i++)
            {
                var u=Corps[i];
                var field=present.Where(x=>Serving50(u,x.Key,index)).ToDictionary(x=>x.Key,x=>x.Value);
                Collect50(u,r,heading,index,field.Values.ToList());
                foreach(var g in Groups50(u,field,present,r.Witness))
                    Record50(g,r,heading,index,i,direct,taught);
            }
            Avenge50(r,index,present);
            Settled50=index+1;
            r.Witness=null;
        }
        internal static bool Serving50(CorpsUnit u,int no,int report)
        {
            CorpsTerm t;
            if(!u.Last.TryGetValue(no,out t))return false;
            if(t.From<=report)return Within50(t,report);
            return u.Terms.Any(x=>x.No==no && Within50(x,report));
        }
    }
}
