using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Only the AI's automatic, land-based decision. YiGu's service siege
    // veto runs in CheckForSettlementSallyOut, before this method is reached.
    // Neither the player's siege options nor any battle action is patched.
    internal static class Sortie53
    {
        private static MethodInfo target;
        private static string owner;

        private static bool HasHooks()
        {
            if(target==null || String.IsNullOrEmpty(owner))return false;
            var info=Harmony.GetPatchInfo(target);
            return info!=null && info.Prefixes.Any(x=>x.owner==owner && x.PatchMethod.DeclaringType==typeof(Sortie53)) &&
                info.Postfixes.Any(x=>x.owner==owner && x.PatchMethod.DeclaringType==typeof(Sortie53));
        }
        internal static bool Ready
        {
            get{try{return HasHooks();}catch(Exception){return false;}}
        }
        internal static bool Install(Harmony h)
        {
            if(h==null)return false;
            try
            {
                var method=typeof(SallyOutsCampaignBehavior).GetMethod("CheckSallyOut",
                    BindingFlags.Instance|BindingFlags.NonPublic,null,
                    new[]{typeof(Settlement),typeof(bool),typeof(bool).MakeByRefType()},null);
                if(method==null || method.ReturnType!=typeof(void) || !method.GetParameters()[2].IsOut)return false;
                if(Ready)return h.Id==owner;
                target=method;owner=h.Id;
                var info=Harmony.GetPatchInfo(method);
                // Never layer a partial installation over another one, or take
                // over a method that a newer YiGu version explicitly handles.
                if(info!=null && info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Any(p=>
                    p.PatchMethod.DeclaringType==typeof(Sortie53) ||
                    String.Equals(p.PatchMethod.Module.Assembly.GetName().Name,"YiGu.ThreeKingdoms",StringComparison.OrdinalIgnoreCase)))
                    return false;
                h.Patch(method,new HarmonyMethod(typeof(Sortie53),"Before"),new HarmonyMethod(typeof(Sortie53),"After"));
                return Ready;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Automatic sortie hook unavailable: "+e);return false;}
        }

        private static int Decision(Settlement site,out MusterBehavior actor)
        {
            actor=MusterBehavior.Live;
            if(actor==null || Campaign.Current==null || site==null || !site.IsFortification || site.Town==null ||
                !site.IsActive || !site.IsUnderSiege || Clan.PlayerClan==null || site.OwnerClan!=Clan.PlayerClan ||
                site.Party==null || site.Party.MapEvent!=null)return 0;
            var siege=site.SiegeEvent;
            var hero=Hero.MainHero;
            var main=MobileParty.MainParty;
            if(siege==null || siege.BesiegedSettlement!=site || siege.BesiegerCamp==null || siege.IsBlockadeActive ||
                hero==null || hero.CurrentSettlement==site || hero.MapFaction!=site.MapFaction ||
                main==null || main.CurrentSettlement==site || PlayerSiege.PlayerSiegeEvent==siege ||
                main.MapEvent!=null && main.MapEvent.MapEventSettlement==site)return 0;
            var fort=site.Town.GarrisonParty;
            var foe=siege.BesiegerCamp.LeaderParty;
            if(fort==null || !fort.IsActive || !fort.IsGarrison || fort.CurrentSettlement!=site ||
                fort.GarrisonPartyComponent==null || fort.GarrisonPartyComponent.Settlement!=site ||
                fort.MapEvent!=null || fort.IsCurrentlyAtSea || fort.IsTargetingPort ||
                foe==null || foe==main || !foe.IsActive || foe.SiegeEvent!=siege ||
                foe.MapEvent!=null || foe.IsCurrentlyAtSea)return 0;
            if(site.HasInvolvedPartyForEventType(main.Party,MapEvent.BattleTypes.SallyOut) ||
                siege.BesiegerCamp.HasInvolvedPartyForEventType(main.Party,MapEvent.BattleTypes.SallyOut))return 0;
            return actor.SortieDecision53(site);
        }
        private static bool Before(Settlement __0,bool __1,ref bool __2,out MusterBehavior __state)
        {
            __state=null;
            if(__1 || !Ready)return true;
            try
            {
                MusterBehavior actor;
                int answer=Decision(__0,out actor);
                // Native out parameter means the sortie really happened. Orders
                // granting leave still require the entire native strength check.
                if(answer==1){__2=false;return false;}
                if(answer==2)__state=actor;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Automatic sortie left to native rules: "+e);}
            return true;
        }
        internal static bool Confirmed(Settlement site,MapEvent fortBattle,MapEvent foeBattle)
        {
            return site!=null && fortBattle!=null && fortBattle==foeBattle && fortBattle.IsSallyOut &&
                !fortBattle.IsFinalized && fortBattle.MapEventSettlement==site;
        }
        private static void After(Settlement __0,bool __1,bool __2,MusterBehavior __state)
        {
            if(__1 || !__2 || __state==null || __state!=MusterBehavior.Live)return;
            try
            {
                var siege=__0.SiegeEvent;
                if(siege==null || siege.BesiegerCamp==null || __0.OwnerClan!=Clan.PlayerClan)return;
                var foe=siege.BesiegerCamp.LeaderParty;
                var fort=__0.Town.GarrisonParty;
                if(fort!=null && foe!=null && Confirmed(__0,fort.MapEvent,foe.MapEvent))
                    __state.SortieStarted53(__0);
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Automatic sortie receipt: "+e);}
        }
    }
}
