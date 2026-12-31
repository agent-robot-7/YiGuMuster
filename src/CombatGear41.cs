using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using Debug=TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    // A mission-only checklist. Agent identity comes from BattleLedger.Bind,
    // never troop counts, names, the herald toggle or the currently drawn labels.
    internal sealed class CombatGear41
    {
        private sealed class Check
        {
            internal Person Owner;
            internal Arm40[] Kit;
            internal string Spawn;
        }
        private readonly Book book;
        private readonly Dictionary<int,Arm40[]> issued;
        private readonly Dictionary<Agent,Check> pending=new Dictionary<Agent,Check>();
        private readonly HashSet<int> spawned=new HashSet<int>();
        internal CombatGear41(Book source)
        {
            book=source;
            issued=book==null?new Dictionary<int,Arm40[]>():book.Gear40.Where(g=>g!=null && Arm40.ValidSlot(g.Slot))
                .GroupBy(g=>g.Owner).ToDictionary(g=>g.Key,g=>g.ToArray());
        }
        internal bool Waiting {get{return pending.Count!=0;}}
        internal void Forget(Agent agent){if(agent!=null)pending.Remove(agent);}
        internal void Clear(){pending.Clear();spawned.Clear();}
        internal void DeploymentLog()
        {
            if(issued.Count==0 || book.Lock40)return;
            // A personal item can be missing simply because its owner stayed
            // in reserve. This line describes the opening wave only.
            var awaiting=issued.Keys.Where(n=>!spawned.Contains(n) && n>0 && n<=book.All.Count &&
                book.All[n-1].Active && !book.All[n-1].Wounded).OrderBy(n=>n).ToList();
            if(awaiting.Count!=0)
                Debug.Print("[YiGuMuster] Kit: awaiting deployment "+awaiting.Count+" "+
                    String.Join(", ",awaiting.Take(12).Select(n=>"#"+book.All[n-1].Number)));
        }

        // Do not gate clothing on health boosts or on the arrival of the first
        // tick in Battle mode. Deployment and reinforcements both run this once.
        internal void Build(Agent a,Person p)
        {
            Arm40[] kit;
            if(a==null || p==null || pending.ContainsKey(a))return;
            if(!issued.TryGetValue(p.No,out kit) && Livery50.Scheme(book,p)==0)return;
            if(book.Lock40 || !book.Known40(p) || !p.Active || !a.IsHuman || a.IsHero ||
                a.Mission==null || a.Mission.DoesMissionRequireCivilianEquipment ||
                a.Mission.CombatType!=Mission.MissionCombatType.Combat)
            {
                Debug.Print("[YiGuMuster] Kit #"+p.Number+" skipped: ineligible scene or roster");
                return;
            }
            bool coloured=false;
            try{coloured=Livery50.Prepare(book,a,p);}
            catch(Exception ex){Debug.Print("[YiGuMuster] Colours: "+ex.Message);}
            if(kit==null)
            {
                if(coloured)Stock40.Refresh41(a,a.SpawnEquipment);
                return;
            }
            var check=new Check{Owner=p,Kit=kit,Spawn="failed"};
            spawned.Add(p.No);
            pending.Add(a,check);
            var desired=Stock40.Prepare41(a,kit,false);
            if(coloured && desired==null)desired=a.SpawnEquipment;
            check.Spawn=desired==null?"unchanged":Stock40.Refresh41(a,desired)?"applied":"failed";
        }

        // Native visual refresh calls MissionEquipment.FillFrom and would reset
        // arrows, shield condition, reload and attachments, even for just a cape.
        // Compare against what that call would build, never write to live weapons.
        internal static bool Pristine(Equipment spawn,Func<EquipmentIndex,MissionWeapon> read)
        {
            for(int i=0;i<5;i++)
            {
                var expected=spawn[i];
                var current=read((EquipmentIndex)i);
                if(current.Item!=expected.Item || current.ItemModifier!=expected.ItemModifier)return false;
                // IsEmpty tests the current *usage*, which need not exist on
                // a banner or a modded weapon with an unresolved usage.
                if(current.Item==null)continue;
                var fresh=new MissionWeapon(expected.Item,expected.ItemModifier,current.Banner);
                if(current.RawDataForNetwork!=fresh.RawDataForNetwork || current.ReloadPhase!=0 ||
                    current.CurrentUsageIndex!=0 || current.AmmoWeapon.Item!=null ||
                    current.GetAttachedWeaponsCount()!=0)return false;
            }
            return true;
        }
        internal static bool MayRepair(MissionMode mode,bool started,bool deployed)
        {
            return !started && !deployed && mode==MissionMode.Deployment;
        }
        internal static string Verify(Equipment current,Equipment replacement,bool deploying,
            Func<EquipmentIndex,MissionWeapon> read,Func<Equipment,bool> refresh)
        {
            if(current==null)return "missing";
            if(replacement==null)return "checked";
            if(!deploying)return "late";
            if(!Pristine(current,read))return "in-use";
            return refresh(replacement)?"restored":"failed";
        }
        internal static string Trace(Equipment current,Arm40 g)
        {
            var e=current==null?default(EquipmentElement):current[g.Slot];
            string item=e.Item==null?"-":e.Item.StringId;
            string mod=e.ItemModifier==null?"":e.ItemModifier.StringId;
            bool ok=item==g.Item && mod==g.Modifier && e.CosmeticItem==null;
            return g.Slot+"="+g.Item+(g.Modifier.Length==0?"":"+"+g.Modifier)+
                (ok?" ok":" actual="+item+(mod.Length==0?"":"+"+mod)+
                    (e.CosmeticItem==null?"":" visual="+e.CosmeticItem.StringId));
        }
        internal void Inspect(Mission mission,bool started)
        {
            // Take the batch out before invoking any engine callbacks. A retry
            // is never enqueued by inspection, even when the renderer throws.
            var batch=pending.ToArray();
            pending.Clear();
            foreach(var pair in batch)
            {
                var a=pair.Key;var c=pair.Value;var p=c.Owner;
                try
                {
                    if(mission!=Mission.Current || mission.MissionEnded || mission.IsMissionEnding ||
                        mission.DoesMissionRequireCivilianEquipment || mission.CombatType!=Mission.MissionCombatType.Combat ||
                        book.Lock40)return;
                    if(!book.Known40(p) || !p.Active || a.Mission!=mission || !a.IsActive() || a.Health<=0 ||
                        a.IsHero || !a.IsHuman || a.Origin==null || a.Origin.Troop==null ||
                        a.Origin.Troop.StringId!=p.Kind || c.Kit.Any(g=>g.Owner!=p.No || !book.Gear40.Contains(g)))continue;
                    var target=Stock40.Prepare41(a,c.Kit,false);
                    bool beforeCombat=c.Spawn!="failed" && a.Equipment!=null &&
                        MayRepair(mission.Mode,started,mission.IsDeploymentFinished);
                    string status=Verify(a.SpawnEquipment,target,beforeCombat,i=>a.Equipment[i],
                        replacement=>Stock40.Refresh41(a,replacement));
                    Debug.Print("[YiGuMuster] Kit #"+p.Number+" "+p.Name+" agent="+a.Index+
                        " "+p.Kind+" "+mission.Mode+" "+c.Spawn+"/"+status+" "+
                        String.Join(", ",c.Kit.Select(g=>Trace(a.SpawnEquipment,g))));
                }
                catch(Exception error){Debug.Print("[YiGuMuster] Kit #"+p.Number+" check: "+error);}
            }
        }
    }
}
