using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace YiGuMuster
{
    internal struct FieldBonus50
    {
        internal int Stat,Amount,Guard,Spirit,Health,Shock;
        internal static FieldBonus50 From(Leader50 l,CommandTraits50 t,int level,bool siege,bool attack)
        {
            int strength=t.Tactics+(level==1?1:0)+(siege && attack && t.Has("陷阵之志")?2:0);
            return new FieldBonus50{
                Stat=level==0?-1:l.Spec,Amount=level==0 || l.Spec<0?0:Math.Min(6,strength),
                Spirit=Math.Min(7,t.Spirit+(level==3 || level==5?2:0)+(level==0?t.Valor/40:0)),
                Guard=Math.Min(4,t.Guard+(level==2?1:0)+(siege && !attack && t.Has("固若金汤")?1:0)),
                Health=level>3?0:Math.Min(3,level+1),
                Shock=t.Has("临危不乱") || t.Has("断后之将")?1:3};
        }
        internal void Combine(FieldBonus50 other)
        {
            if(Amount<other.Amount){Stat=other.Stat;Amount=other.Amount;}
            Guard=Math.Max(Guard,other.Guard);Spirit=Math.Max(Spirit,other.Spirit);
            Health=Math.Max(Health,other.Health);
        }
        internal int Plus(int i){return i==Stat?Amount:0;}
    }

    // The campaign model is owned by YiGu. Use the public per-agent stat
    // channel, preserving unrelated model/perk changes and the current weapon.
    // A native rebuild invalidates an old delta, so never subtract it blindly.
    internal sealed class Driven50
    {
        private struct Entry
        {
            internal float Before,After;
            internal bool Used;
        }
        private static readonly DrivenProperty[] Fields={
            DrivenProperty.AttributeRiding,DrivenProperty.MaxSpeedMultiplier,DrivenProperty.CombatMaxSpeedMultiplier,
            DrivenProperty.SwingSpeedMultiplier,DrivenProperty.ThrustOrRangedReadySpeedMultiplier,
            DrivenProperty.ReloadSpeed,DrivenProperty.WeaponInaccuracy,DrivenProperty.ArmorTorso,
            DrivenProperty.MountSpeed,DrivenProperty.MountManeuver};
        private readonly Entry[] deltas=new Entry[Fields.Length];
        private AgentDrivenProperties host;
        private bool changed;
        private void Write(int i,float add,float factor=0)
        {
            float raw=host.GetStat(Fields[i]);
            if(Single.IsNaN(raw) || Single.IsInfinity(raw)){deltas[i].Used=false;return;}
            var old=deltas[i];
            float basis=old.Used && old.After==raw?old.Before:raw;
            float after=add==0 && factor==0?basis:Math.Max(0,basis*(1f+factor)+add);
            if(raw!=after){host.SetStat(Fields[i],after);changed=true;}
            deltas[i]=new Entry{Before=basis,After=after,Used=after!=basis};
        }
        private void Begin(AgentDrivenProperties props)
        {
            changed=false;
            if(host==props)return;
            host=props;Array.Clear(deltas,0,deltas.Length);
        }
        internal bool Apply(AgentDrivenProperties props,int riding,int run,int weapon,int skill,int armor)
        {
            if(props==null)return false;
            Begin(props);
            Write(0,riding);
            Write(1,0,run*.00065f);Write(2,0,run*.0005f);
            bool melee=weapon>=0 && weapon<=2;
            Write(3,0,melee?skill*.0007f:0);
            Write(4,0,melee?skill*.0007f:weapon==5?skill*.00065f:weapon==3?skill*.0005f:0);
            Write(5,0,weapon==4?skill*.001f:0);
            Write(6,0,weapon>=3 && weapon<=5?-skill*.0015f:0);
            Write(7,armor);
            return changed;
        }
        internal bool Horse(AgentDrivenProperties props,int riding,int basis)
        {
            if(props==null)return false;
            Begin(props);
            Write(8,0,riding*.002f/(1f+.002f*basis));
            Write(9,0,riding*.0004f/(1f+.0004f*basis));
            return changed;
        }
    }
    internal sealed partial class Book
    {
        // First available commander is the immediate superior. A leader of
        // two nested formations never receives his own or a junior's bonus.
        internal IEnumerable<KeyValuePair<Leader50,int>> Chain50(Person p)
        {
            var u=CorpsOf(p);
            if(u==null || !Regular40(p))yield break;
            Command40 c;
            var deputy=SoldierDeputy51(u);
            if(deputy!=p && Commands40.TryGetValue(u,out c) && Assigned40(c,p))
            {
                int slot=c.Seats[p.No].Slot,baseLevel=-1;
                for(int i=0;i<4;i++)
                {
                    Command40.Office o;
                    if(c.Posts.TryGetValue(Command40.Key(slot,i),out o) && (o.Chief==p.No || o.Acting==p.No))baseLevel=i;
                }
                for(int i=baseLevel+1;i<4;i++)
                {
                    int key=Command40.Key(slot,i);
                    Command40.Office o;
                    if(!c.Posts.TryGetValue(key,out o) || o.Chief==0)continue;
                    int n=o.Acting!=0 && All[o.Chief-1].Wounded?o.Acting:o.Chief;
                    var leader=All[n-1];
                    if(leader.Wounded || !Assigned40(c,leader) || March.Location(leader)!=March.Location(p))continue;
                    var l=Officer50(leader);
                    if(l!=null)yield return new KeyValuePair<Leader50,int>(l,i);
                }
            }
            for(int k=-2;k<=-1;k++)
            {
                if(k==-2 && deputy!=null && (!Regular40(deputy) || deputy.Wounded || March.Location(deputy)!=March.Location(p)))continue;
                var general=At50(u,k);
                if(general!=null && general.Death<0 && general.No!=p.No)yield return new KeyValuePair<Leader50,int>(general,Level50(k));
            }
        }
        internal bool Serves50(Person p,Person commander)
        {return p!=null && commander!=null && Chain50(p).Any(x=>x.Key.No==commander.No);}
    }
    internal sealed class Battlefield50
    {
        private sealed class Fighter
        {
            internal Agent Body;
            internal Person Record;
            internal bool Boosted;
            internal int BaseRiding;
            internal readonly int[] Gain51=new int[8];
            internal bool Trained51;
            internal float LastLimit;
            internal int Surplus;
            internal string Chief="";
            internal KeyValuePair<Leader50,int>[] Officers;
            internal readonly Driven50 Effects=new Driven50();
        }
        private readonly Dictionary<Agent,Fighter> fighters=new Dictionary<Agent,Fighter>();
        private readonly Dictionary<string,Agent> staff=new Dictionary<string,Agent>();
        private readonly Dictionary<Leader50,CommandTraits50> ratings=new Dictionary<Leader50,CommandTraits50>();
        private readonly Dictionary<Agent,Driven50> mounts=new Dictionary<Agent,Driven50>();
        private readonly HashSet<Agent> riding=new HashSet<Agent>();
        private readonly HashSet<string> fallen=new HashSet<string>();
        private readonly Book book;
        private float wait;
        internal Battlefield50(Book b){book=b;}
        internal Person Who(Agent a)
        {
            Fighter f;
            return a!=null && fighters.TryGetValue(a,out f)?f.Record:null;
        }
        internal void Add(Agent a,Person p,string heroId=null)
        {
            if(book==null || book.Lock40 || a==null || a.Mission==null || a.Mission.DoesMissionRequireCivilianEquipment ||
               a.Mission.CombatType!=Mission.MissionCombatType.Combat || GameNetwork.IsMultiplayerOrReplay)return;
            var leader=p==null?book.General50(heroId,""):book.Officer50(p);
            if(leader!=null)staff[leader.Id]=a;
            if(p==null || !book.Known40(p) || fighters.ContainsKey(a))return;
            var f=new Fighter{Body=a,Record=p,Officers=book.Chain50(p).ToArray()};
            if(!a.IsHero && p.Exit!=Commission.Granted)f.BaseRiding=Math.Max(0,book.Basis50(p,6));
            for(int i=0;i<8;i++)
            {
                f.Gain51[i]=p.Additional51(i,p.Earned51(i)>0?book.Basis50(p,i):0);
                if(f.Gain51[i]>0)f.Trained51=true;
            }
            fighters.Add(a,f);
            wait=0;
        }
        internal void Forget(Agent a,bool casualty)
        {
            if(a==null)return;
            foreach(var key in staff.Where(x=>x.Value==a).Select(x=>x.Key).ToArray())
            {
                if(casualty)fallen.Add(key);
                staff.Remove(key);
            }
            fighters.Remove(a);mounts.Remove(a);wait=0;
        }
        private static void Spirit(Agent agent,int n)
        {
            var ai=agent.CommonAIComponent;
            if(n!=0 && ai!=null && ai.Morale>0)ai.Morale=Math.Min(100f,Math.Max(1f,ai.Morale+n));
        }
        private static void Limit(Fighter f,int hp)
        {
            var a=f.Body;
            float cap=a.HealthLimit;
            if(cap<=0 || cap>=10000 || cap<a.Health)return;
            if(cap!=f.LastLimit)f.Surplus=0;
            if(hp==f.Surplus)return;
            float next=cap-f.Surplus+hp;
            if(next<=0)return;
            bool full=!f.Boosted && a.Health>=cap-.01f;
            a.HealthLimit=next;f.Surplus=hp;f.LastLimit=next;
            if(full || a.Health>next)a.Health=next;
        }
        private FieldBonus50 Command(Fighter f,Mission mission)
        {
            var bonus=new FieldBonus50{Stat=-1};string first="";
            foreach(var pair in f.Officers)
            {
                Agent a;var l=pair.Key;
                if(!staff.TryGetValue(l.Id,out a) || a==f.Body || !a.IsActive() || a.Health<=0 ||
                    a.Team!=f.Body.Team || a.Origin==null || f.Body.Origin==null ||
                    !ReferenceEquals(a.Origin.BattleCombatant,f.Body.Origin.BattleCombatant) ||
                    a.IsRunningAway || a.IsRetreating())continue;
                if(first=="")first=l.Id;
                CommandTraits50 t;
                if(!ratings.TryGetValue(l,out t))ratings.Add(l,t=book.Ratings50(l));
                bonus.Combine(FieldBonus50.From(l,t,pair.Value,mission.IsSiegeBattle,a.Team!=null && a.Team.Side==BattleSideEnum.Attacker));
            }
            if(book.Morale50 && f.Chief!="" && fallen.Contains(f.Chief) && first!=f.Chief)
            {
                var l=book.Leaders50[f.Chief];
                int hit=FieldBonus50.From(l,ratings[l],0,false,false).Shock;
                Spirit(f.Body,first==""?-hit:-1);
            }
            f.Chief=first;
            if(book.Training40 || f.Surplus>0)Limit(f,book.Training40?bonus.Health:0);
            if(!f.Boosted && first!="")
            {
                if(book.Morale50)Spirit(f.Body,bonus.Spirit);
                f.Boosted=true;
            }
            return book.Presence50?bonus:default(FieldBonus50);
        }
        private void Apply(Fighter f,Mission mission)
        {
            var a=f.Body;var p=f.Record;
            if(a==null || !a.IsActive() || a.Health<=0 || a.Mission!=mission || a.IsHero || a.IsPlayerControlled ||
                a.Origin==null || a.Origin.Troop==null || a.Origin.Troop.StringId!=p.Kind)return;
            var order=Command(f,mission);
            if(!book.Skills50 && !book.Presence50)return;
            var held=a.WieldedWeapon;
            var weapon=held.IsEmpty?null:held.CurrentUsageItem;
            int index=weapon==null?-1:Drill50.Index(weapon.RelevantSkill);
            int use=index<0 || index>=6?0:order.Plus(index)+(book.Skills50?f.Gain51[index]:0);
            int ride=order.Plus(6)+(book.Skills50?f.Gain51[6]:0);
            int run=order.Plus(7)+(book.Skills50?f.Gain51[7]:0);
            var mount=a.MountAgent;
            if(f.Effects.Apply(a.AgentDrivenProperties,ride,mount==null?run:0,index,use,order.Guard))
                a.UpdateCustomDrivenProperties();
            if(mount==null || !mount.IsActive() || mount.RiderAgent!=a || ride==0)return;
            Driven50 horse;
            riding.Add(mount);
            if(!mounts.TryGetValue(mount,out horse))mounts.Add(mount,horse=new Driven50());
            if(horse.Horse(mount.AgentDrivenProperties,ride,f.BaseRiding))mount.UpdateCustomDrivenProperties();
        }
        internal void Tick(Mission mission,float dt)
        {
            wait-=dt;
            if(wait>0 || book.Lock40 || mission==null || mission.IsMissionEnding || mission.MissionEnded)return;
            wait=.33f;riding.Clear();
            foreach(var f in fighters.Values)
            {
                if(f.Officers.Length==0 && (!book.Skills50 || !f.Trained51))continue;
                Apply(f,mission);
            }
            if(mounts.Count!=riding.Count)
                foreach(var pair in mounts.Where(x=>!riding.Contains(x.Key)).ToArray())
                {
                    var a=pair.Key;
                    if(a.IsActive() && pair.Value.Horse(a.AgentDrivenProperties,0,0))a.UpdateCustomDrivenProperties();
                    mounts.Remove(a);
                }
        }
        internal void Clear(){fighters.Clear();staff.Clear();mounts.Clear();ratings.Clear();fallen.Clear();riding.Clear();}
    }
}
