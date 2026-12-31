using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace YiGuMuster
{
    internal sealed class Stock40:IStock40
    {
        private readonly ItemRoster bag;
        private readonly Func<Arm40,EquipmentElement> resolve;
        private readonly Func<IEnumerable<string>> getLocks;
        private CharacterObject wearer;
        private static readonly Lazy<MethodInfo> blockedItem=new Lazy<MethodInfo>(()=>
            AppDomain.CurrentDomain.GetAssemblies()
            .Select(a=>a.GetType("YiGu.ThreeKingdoms.Modules.ModConflictGuard.ForeignAssetBlock",false))
            .Where(t=>t!=null).Select(t=>t.GetMethod("IsBlocked",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic,
                null,new[]{typeof(ItemObject)},null)).FirstOrDefault(m=>m!=null));
        internal Stock40(ItemRoster items,Func<Arm40,EquipmentElement> resolver,Func<IEnumerable<string>> locks)
        {bag=items;resolve=resolver;getLocks=locks;}
        internal static bool Unlocked(Arm40 g,ICollection<string> locks)
        {
            return locks!=null && g.Item!="lz201_shenqi_zhongpingjian" && !locks.Contains(g.Item+g.Modifier);
        }
        private HashSet<string> Locks()
        {
            try{return new HashSet<string>(getLocks(),StringComparer.Ordinal);}
            catch{return null;}
        }
        internal static Stock40 Bag(Person p=null)
        {
            var main=MobileParty.MainParty;
            if(main==null || main.MapEvent!=null || main.ItemRoster==null)return null;
            var stock=new Stock40(main.ItemRoster,Resolve,()=>Campaign.Current.GetCampaignBehavior<IViewDataTracker>().GetInventoryLocks());
            if(p!=null)
            {
                stock.wearer=CharacterObject.Find(p.Kind);
                if(stock.wearer==null)return null;
            }
            return stock;
        }
        internal static EquipmentElement Resolve(Arm40 g)
        {
            try
            {
                var objects=MBObjectManager.Instance;
                var item=objects.GetObject<ItemObject>(g.Item);
                var quality=g.Modifier.Length==0?null:objects.GetObject<ItemModifier>(g.Modifier);
                if(item==null || !item.IsReady || item.IsCraftedByPlayer || item.StringId!=g.Item || (g.Modifier.Length!=0 &&
                    (quality==null || !quality.IsReady || quality.StringId!=g.Modifier)))return default(EquipmentElement);
                var e=new EquipmentElement(item,quality);
                if(!Fits(e,g.Slot) || (blockedItem.Value!=null && (bool)blockedItem.Value.Invoke(null,new object[]{item})))
                    return default(EquipmentElement);
                return e;
            }
            catch{return default(EquipmentElement);}
        }
        private static bool Fits(EquipmentElement e,int slot)
        {
            if(!Arm40.ValidSlot(slot) || e.Item==null || e.IsQuestItem || e.CosmeticItem!=null ||
                !Equipment.IsItemFitsToSlot((EquipmentIndex)slot,e.Item))return false;
            if(slot>3)return e.Item.HasArmorComponent;
            if(!e.Item.HasWeaponComponent)return false;
            switch(e.Item.ItemType)
            {
                case ItemObject.ItemTypeEnum.OneHandedWeapon:
                case ItemObject.ItemTypeEnum.TwoHandedWeapon:
                case ItemObject.ItemTypeEnum.Polearm:
                case ItemObject.ItemTypeEnum.Bow:
                case ItemObject.ItemTypeEnum.Crossbow:
                case ItemObject.ItemTypeEnum.Arrows:
                case ItemObject.ItemTypeEnum.Bolts:
                case ItemObject.ItemTypeEnum.Thrown:
                case ItemObject.ItemTypeEnum.Shield:return true;
                default:return false;
            }
        }
        private Arm40 Describe(EquipmentElement e,int slot)
        {
            try
            {
                if(!Fits(e,slot) || wearer==null || !Helpers.CharacterHelper.CanUseItem(wearer,e) ||
                    e.Item.IsCraftedByPlayer || !e.Item.IsTransferable ||
                    String.IsNullOrEmpty(e.Item.StringId) || (e.ItemModifier!=null && String.IsNullOrEmpty(e.ItemModifier.StringId)))return null;
                var g=new Arm40{Item=e.Item.StringId,Modifier=e.ItemModifier==null?"":e.ItemModifier.StringId,
                    Name=e.GetModifiedItemName().ToString(),Slot=slot};
                return e.IsEqualTo(resolve(g)) && !String.IsNullOrWhiteSpace(g.Name)?g:null;
            }
            catch{return null;}
        }
        internal IEnumerable<KeyValuePair<Arm40,int>> Available(int slot)
        {
            var locks=Locks();
            for(int i=0;i<bag.Count;i++)
            {
                var row=bag[i];
                if(row.Amount<=0)continue;
                var g=Describe(row.EquipmentElement,slot);
                if(g!=null && Unlocked(g,locks))yield return new KeyValuePair<Arm40,int>(g,row.Amount);
            }
        }
        public int Count(Arm40 g)
        {
            EquipmentElement e=resolve(g);
            if(e.Item==null || e.IsQuestItem || e.CosmeticItem!=null)return -1;
            int total=0;bool seen=false;
            for(int i=0;i<bag.Count;i++)
            {
                var other=bag[i].EquipmentElement;
                if(!other.IsEqualTo(e))continue;
                // Native equality omits cosmetic and quest flags. Never mix them.
                if(seen || other.IsQuestItem || other.CosmeticItem!=null)return -1;
                seen=true;total=bag[i].Amount;
            }
            return total;
        }
        public void Change(Arm40 g,int delta)
        {
            var e=resolve(g);
            if(e.Item==null || (delta<0 && (!Unlocked(g,Locks()) ||
                (resolve==(Func<Arm40,EquipmentElement>)Resolve && Describe(e,g.Slot)==null))))return;
            bag.AddToCounts(e,delta);
        }
        internal static bool ToHero(Hero hero,Arm40 g)
        {
            EquipmentElement e=Resolve(g);
            var kit=hero.BattleEquipment;
            if(kit==null || !Fits(e,g.Slot) || kit[g.Slot].IsEqualTo(e) || !hero.CanHeroEquipmentBeChanged() ||
                !Helpers.CharacterHelper.CanUseItem(hero.CharacterObject,e))return false;
            try{kit[g.Slot]=e;}
            catch(Exception ex){Debug.Print("[YiGuMuster] Companion item: "+ex);}
            return hero.BattleEquipment[g.Slot].IsEqualTo(e);
        }
        internal static Equipment Personal(Equipment original,IEnumerable<Arm40> entries,
            Func<Arm40,EquipmentElement> lookup,Func<EquipmentElement,int,bool> fits)
        {
            Equipment copy=null;
            foreach(var g in entries)
            {
                if(!Arm40.ValidSlot(g.Slot))continue;
                var e=lookup(g);
                // IsEqualTo ignores the cosmetic mesh, yet MissionScreen draws
                // it in preference to the base item. Compare both before skipping.
                var prior=original[g.Slot];
                if(e.Item==null || (prior.IsEqualTo(e) && prior.CosmeticItem==e.CosmeticItem) ||
                    !fits(e,g.Slot))continue;
                if(copy==null)copy=original.Clone(false);
                copy[g.Slot]=e;
            }
            return copy;
        }
        internal static Equipment Prepare41(Agent agent,IEnumerable<Arm40> entries,bool parade)
        {
            var original=agent.SpawnEquipment;
            if(original==null)return null;
            return Personal(original,entries,Resolve,(e,n)=>Fits(e,n) &&
                (!parade || ParadeGear41.Permits(original,e,n)) &&
                agent.Character!=null && Helpers.CharacterHelper.CanUseItem(agent.Character,e));
        }
        internal static bool Refresh41(Agent agent,Equipment personal)
        {
            var original=agent.SpawnEquipment;
            if(personal==null || original==null)return false;
            try{agent.UpdateSpawnEquipmentAndRefreshVisuals(personal);return true;}
            catch(Exception e)
            {
                Debug.Print("[YiGuMuster] Agent gear: "+e);
                agent.UpdateSpawnEquipmentAndRefreshVisuals(original);
                return false;
            }
        }
        internal static void Outfit(Agent agent,IEnumerable<Arm40> entries,bool parade=false)
        {
            var personal=Prepare41(agent,entries,parade);
            if(personal!=null)Refresh41(agent,personal);
        }
    }
    public sealed partial class MusterBehavior
    {
        internal void Benefits40(Agent agent,Person p)
        {
            if(book.Lock40 || !p.Active || agent==null || !agent.IsHuman || agent.IsHero || agent.Health<=0 ||
                agent.Mission==null || agent.Mission.DoesMissionRequireCivilianEquipment ||
                agent.Mission.CombatType!=Mission.MissionCombatType.Combat)return;
            // Command HP follows actual deployment and is withdrawn by Battlefield50.
            int n=0;
            if(p.Inspired40)n=1;
            float cap=agent.HealthLimit;
            if(n<1 || cap<=0 || cap>=10000 || agent.Health>cap)return;
            bool full=agent.Health>=cap-0.01f;
            agent.HealthLimit=cap+n;
            if(p.Inspired40)p.Bolstered40=true;
            if(full)agent.Health=cap+n;
        }
    }
}
