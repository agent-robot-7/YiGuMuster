using System;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;

namespace YiGuMuster
{
    // A levy is a series of normal, synchronous purchases from individual
    // notables. Never infer a purchase from an AI party's growth between ticks.
    internal static class LevyPurchase55
    {
        private static readonly Type native=typeof(RecruitmentCampaignBehavior);
        private static readonly MethodInfo entry=AccessTools.Method(native,"OnBeforeSettlementEntered",
            new[]{typeof(MobileParty),typeof(Settlement),typeof(Hero)});
        private static readonly MethodInfo hourly=AccessTools.Method(native,"HourlyTickParty",new[]{typeof(MobileParty)});
        private static readonly MethodInfo recruit=AccessTools.Method(native,"GetRecruitVolunteerFromIndividual",
            new[]{typeof(MobileParty),typeof(CharacterObject),typeof(Hero),typeof(int)});
        private static readonly MethodInfo apply=AccessTools.Method(native,"ApplyInternal");
        private static readonly MethodInfo guard=AccessTools.Method(typeof(LevyPurchase55),"CanRecruitFreely");
        private static string owner;
        private static int buying;

        private static bool Guarded(MethodInfo target)
        {
            var info=Harmony.GetPatchInfo(target);
            return info!=null && info.Prefixes.Count==1 && info.Prefixes[0].owner==owner &&
                info.Prefixes[0].PatchMethod==guard && info.Transpilers.Count==0 &&
                info.Postfixes.Count==0 && info.Finalizers.Count==0;
        }
        internal static bool Ready
        {
            get
            {
                try{return owner!=null && Guarded(entry) && Guarded(hourly);}
                catch(Exception){return false;}
            }
        }
        internal static bool Install(Harmony h)
        {
            try
            {
                if(h==null || entry==null || hourly==null || recruit==null || apply==null ||
                    entry.ReturnType!=typeof(void) || hourly.ReturnType!=typeof(void) ||
                    recruit.ReturnType!=typeof(void) || recruit.IsStatic)return false;
                if(Ready)return owner==h.Id;
                foreach(var target in new[]{entry,hourly})
                {
                    var info=Harmony.GetPatchInfo(target);
                    if(info!=null && info.Owners.Count!=0)return false;
                }
                // No patches on CheckRecruiting or ApplyInternal. YiGu owns
                // faction eligibility and post-purchase troop conversion there.
                h.Patch(entry,prefix:new HarmonyMethod(guard));
                h.Patch(hourly,prefix:new HarmonyMethod(guard));
                owner=h.Id;
                return Ready;
            }
            catch(Exception){return false;}
        }
        private static bool CanRecruitFreely(MobileParty __0)
        {
            try
            {
                var live=MusterBehavior.Live;
                return live==null || !Independent(__0) || !live.HasLevy55(__0) || !Ready;
            }
            catch(Exception){return true;}
        }
        private static bool Independent(MobileParty p)
        {
            if(p==null || !p.IsLordParty || !p.IsActive || p.IsMainParty || p.Army!=null ||
                p.AttachedTo!=null || p.IsDisbanding || p.IsCurrentlyUsedByAQuest ||
                Clan.PlayerClan==null || p.ActualClan!=Clan.PlayerClan)return false;
            var h=p.LeaderHero;
            return h!=null && h!=Hero.MainHero && h.Clan==Clan.PlayerClan && h.IsAlive && h.IsActive &&
                !h.IsChild && !h.IsPrisoner && h.PartyBelongedTo==p;
        }

        // Predict the exact unit that YiGu will leave in the party. Use its
        // own decision only when its corresponding postfix is actually active.
        internal static CharacterObject Effective(CharacterObject raw,MobileParty party,Settlement site=null)
        {
            if(raw==null || party==null)return raw;
            try
            {
                var info=Harmony.GetPatchInfo(apply);
                if(info==null)return raw;
                const string prefix="YiGu.ThreeKingdoms.Modules.TKModels.Patches.TribalRecruitment";
                foreach(var patch in info.Postfixes)
                {
                    Type t=patch.PatchMethod.DeclaringType;
                    if(t==null || t.FullName!=prefix+"Patch")continue;
                    // At preview time a temporary commander is still in the main
                    // party. YiGu skips the main party in Target(), yet a newly
                    // raised lord party already follows the proclaimed kingdom.
                    if(party.IsMainParty)
                    {
                        var clan=Clan.PlayerClan;
                        if(clan==null || clan.Kingdom==null || site==null || site.MapFaction!=clan.Kingdom)return raw;
                        var rules=t.Assembly.GetType("YiGu.ThreeKingdoms.Utils.Lz201EmpireTroops",true);
                        var active=AccessTools.Method(rules,"ActiveLine",new[]{typeof(IFaction)});
                        var line=active.Invoke(null,new object[]{clan.Kingdom});
                        if(line==null)return raw;
                        var unit=AccessTools.Method(rules,"Equivalent",new[]{typeof(CharacterObject),active.ReturnType});
                        return (CharacterObject)unit.Invoke(null,new object[]{raw,line})??raw;
                    }
                    MethodInfo target=AccessTools.Method(t.Assembly.GetType(prefix,true),"Target",
                        new[]{typeof(MobileParty),typeof(CharacterObject),typeof(Settlement)});
                    if(target==null || !target.IsStatic || target.ReturnType!=typeof(CharacterObject))return null;
                    return (CharacterObject)target.Invoke(null,new object[]{party,raw,site??party.CurrentSettlement})??raw;
                }
                return raw;
            }
            catch(Exception){return null;}
        }

        internal static int SlotLimit(int unlocked,int length)
        {
            return Math.Max(0,Math.Min(6,Math.Min(unlocked,length)));
        }
        // 1 = one verified recruit, 0 = no eligible stock, -1 = funds,
        // -2 = unavailable, -3 = inconsistent transaction (never retry).
        internal static int TryOne(MobileParty p,Settlement site,Func<CharacterObject,bool> accept,int budget,
            out CharacterObject troop,out int paid,out string reason,out int before)
        {
            troop=null;paid=before=0;reason="分队或募兵地点已不符合军令";
            if(Interlocked.CompareExchange(ref buying,1,0)!=0){reason="前一笔募兵尚未结清";return -3;}
            try
            {
                var game=Campaign.Current;
                var live=MusterBehavior.Live;
                if(!Ready || game==null || (game.SaveHandler!=null && game.SaveHandler.IsSaving) ||
                    live==null || accept==null || !Independent(p) || !live.HasLevy55(p) ||
                    site==null || p.CurrentSettlement!=site || !site.IsActive || (!site.IsVillage && !site.IsTown) ||
                    site.MapFaction==null || site.MapFaction!=p.MapFaction || site.IsUnderSiege ||
                    site.IsUnderRaid || site.IsRaided || (site.IsTown && (site.InRebelliousState || site.IsStarving)) ||
                    site.Party==null || site.Party.MapEvent!=null || p.Party==null || p.Party.IsStarving ||
                    p.IsCurrentlyAtSea || p.IsInRaftState || p.IsTransitionInProgress || p.MapEvent!=null ||
                    p.SiegeEvent!=null || p.LeaderHero.IsWounded || Hero.MainHero==null ||
                    Hero.MainHero.IsPrisoner || !Hero.MainHero.IsAlive || Hero.MainHero.MapFaction!=p.MapFaction)return -2;
                var captain=p.LeaderHero;
                var roster=p.MemberRoster;
                int seat=roster.FindIndexOfTroop(captain.CharacterObject);
                if(seat<0 || roster.GetElementNumber(seat)<=roster.GetElementWoundedNumber(seat))return -2;
                if(p.Party.NumberOfAllMembers>=p.Party.PartySizeLimit){reason="分队已经满员";return -2;}
                if(p.IsWageLimitExceeded()){reason="分队军饷已达上限";return -2;}
                var behavior=game.GetCampaignBehavior<RecruitmentCampaignBehavior>();
                if(behavior==null){reason="当地募兵事务尚未就绪";return -2;}
                var wages=game.Models.PartyWageModel;
                bool shortGold=false,shortWage=false;
                foreach(var source in site.Notables)
                {
                    if(source==null || !source.IsAlive || source.IsPrisoner || source.CurrentSettlement!=site ||
                        !source.CanHaveRecruits || source.VolunteerTypes==null)continue;
                    int end=SlotLimit(game.Models.VolunteerModel.MaximumIndexHeroCanRecruitFromHero(captain,source,-101),
                        source.VolunteerTypes.Length);
                    for(int i=0;i<end;i++)
                    {
                        var raw=source.VolunteerTypes[i];
                        if(raw==null || raw.IsHero || String.IsNullOrWhiteSpace(raw.StringId))continue;
                        var actual=Effective(raw,p,site);
                        if(actual==null || actual.IsHero || String.IsNullOrWhiteSpace(actual.StringId) || !accept(actual))continue;
                        int wage=Math.Max(wages.GetCharacterWage(raw),wages.GetCharacterWage(actual));
                        if(wage<0 || p.GetAvailableWageBudget()<wage){shortWage=true;continue;}
                        int price=wages.GetTroopRecruitmentCost(raw,captain,false).RoundedResultNumber;
                        if(price<0){reason="无法核定募资";return -2;}
                        if(price>Hero.MainHero.Gold || price>budget){shortGold=true;continue;}
                        troop=actual;
                        int slot=i;
                        return Commit(Hero.MainHero,captain,roster,source,slot,raw,actual,price,budget,
                            delegate{recruit.Invoke(behavior,new object[]{p,raw,source,slot});},out paid,out reason,out before);
                    }
                }
                if(shortGold){reason="剩余募资或主公钱粮不足";return -1;}
                if(shortWage){reason="分队所余军饷不足";return -2;}
                reason="当地暂无主将可招的指定兵源";return 0;
            }
            catch(Exception){reason="募兵核验中断，已停止招募";return -3;}
            finally{Interlocked.Exchange(ref buying,0);}
        }

        private static bool Matches(TroopRoster roster,TroopRosterElement[] prior,int total,CharacterObject gain,int before)
        {
            if(roster.TotalManCount!=total+(gain==null?0:1))return false;
            if(gain!=null && roster.GetTroopCount(gain)!=before+1)return false;
            foreach(var e in prior)
            {
                int index=roster.FindIndexOfTroop(e.Character);
                if(index<0 || roster.GetElementNumber(index)!=e.Number+(gain==e.Character?1:0) ||
                    roster.GetElementWoundedNumber(index)!=e.WoundedNumber)return false;
            }
            return gain==null || before!=0 || roster.GetElementWoundedNumber(roster.FindIndexOfTroop(gain))==0;
        }

        internal static int Commit(Hero payer,Hero captain,TroopRoster roster,Hero source,int slot,
            CharacterObject raw,CharacterObject expected,int price,int budget,Action purchase,
            out int paid,out string reason,out int before)
        {
            paid=before=0;reason="募兵账目不符，已停止招募";
            if(payer==null || captain==null || payer==captain || source==null || raw==null || expected==null ||
                roster==null || purchase==null || price<0 || captain.Gold>Int32.MaxValue-price ||
                source.VolunteerTypes==null || slot<0 || slot>=source.VolunteerTypes.Length)return -3;
            if(source.VolunteerTypes[slot]!=raw){reason="该兵已被招走";return 0;}
            int gold=payer.Gold, purse=captain.Gold,total=roster.TotalManCount;
            if(gold<price || budget<price){reason="剩余募资或主公钱粮不足";return -1;}
            before=roster.GetTroopCount(expected);
            var prior=new TroopRosterElement[roster.Count];
            for(int i=0;i<prior.Length;i++)prior[i]=roster.GetElementCopyAtIndex(i);
            var slots=(CharacterObject[])source.VolunteerTypes.Clone();

            // The native volunteer action always charges the party leader.
            // Advance exactly that fee before it runs, even for a penniless leader.
            payer.ChangeHeroGold(-price);
            captain.ChangeHeroGold(price);
            paid=price;
            try{purchase();}
            catch(Exception){/* An event listener can throw after the purchase. Verify the state below. */}

            if(payer.Gold!=gold-price || (captain.Gold!=purse && captain.Gold!=purse+price) ||
                source.VolunteerTypes==null || source.VolunteerTypes.Length!=slots.Length)return -3;
            for(int i=0;i<slots.Length;i++)if(i!=slot && slots[i]!=source.VolunteerTypes[i])return -3;
            var left=source.VolunteerTypes[slot];
            if(left==null && captain.Gold==purse && Matches(roster,prior,total,expected,before))
            {
                reason="";return 1;
            }
            // Only undo our own advance and this slot on a provably empty
            // transaction. Never delete or invent a troop after another mod acts.
            if((left==null || left==raw) && Matches(roster,prior,total,null,before))
            {
                if(captain.Gold!=purse)captain.ChangeHeroGold(-price);
                source.VolunteerTypes[slot]=raw;
                payer.ChangeHeroGold(price);
                paid=0;reason="招募未成，募资已退回";
            }
            return -3;
        }
    }
}
