using System;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace YiGuMuster
{
    // Only the one-use lord parties created here may be closed here. A normal
    // clan party stays a clan party even if given a valid recruitment order.
    internal static class LevyParty55
    {
        internal const int Grain=15;
        private const string Prefix="yg_muster_levy_";
        private const string Manual="请在家族「部队」中查看分队，到近前交谈处理。";

        internal static int Advance(Hero leader)
        {
            if(leader==null || Campaign.Current==null)return 0;
            int floor=Campaign.Current.Models.ClanFinanceModel.PartyGoldLowerThreshold;
            return Math.Max(0,floor-Math.Max(0,leader.Gold));
        }
        private static bool Free(MobileParty p)
        {
            return p!=null && p.IsActive && p.Party!=null && p.MemberRoster!=null && p.ItemRoster!=null &&
                !p.IsDisbanding && !p.IsCurrentlyUsedByAQuest && !p.IsDisorganized && p.MapEvent==null &&
                p.SiegeEvent==null && p.BesiegerCamp==null && p.Army==null && p.AttachedTo==null &&
                (p.AttachedParties==null || p.AttachedParties.Count==0) &&
                (p.CurrentSettlement==null || !p.CurrentSettlement.IsUnderSiege) &&
                !p.IsCurrentlyAtSea && !p.IsInRaftState && p.HasLandNavigationCapability &&
                !p.IsTransitionInProgress && !p.StartTransitionNextFrameToExitFromPort;
        }
        private static string Ready()
        {
            if(Campaign.Current==null || Campaign.Current.SaveHandler!=null && Campaign.Current.SaveHandler.IsSaving)
                return "请等存档结束后再试。";
            var main=MobileParty.MainParty;
            var player=Hero.MainHero;
            if(player==null || player.IsPrisoner || main==null || player.PartyBelongedTo!=main ||
                main.LeaderHero!=player || Clan.PlayerClan==null || Clan.PlayerClan.Leader!=player)
                return "须由家主亲自率领主队。";
            TextObject reason;
            if(!CampaignUIHelper.GetMapScreenActionIsEnabledWithReason(out reason))
                return reason==null?"请待交涉或战事结束再试。":reason.ToString();
            return Free(main)?null:"主队须在陆上，脱离战事、军团或整队后再试。";
        }
        internal static string CanRaise(Hero leader,int guards)
        {
            try
            {
                string note=Ready();
                if(note!=null)return note;
                var main=MobileParty.MainParty;
                var clan=Clan.PlayerClan;
                if(leader==null || leader==Hero.MainHero || leader.Clan!=clan ||
                    leader.PartyBelongedTo!=main || leader.IsPartyLeader || HeroBinding.Key(leader)==null ||
                    leader.CharacterObject==null || main.MemberRoster.GetTroopCount(leader.CharacterObject)!=1)
                    return "请选随主队同行的本家将领或同伴领兵。";
                if(!leader.IsActive || !leader.IsAlive || leader.IsChild || leader.IsDisabled || leader.IsWounded ||
                    leader.IsFugitive || leader.IsReleased || leader.IsPrisoner || leader.PartyBelongedToAsPrisoner!=null ||
                    leader.GovernorOf!=null || !leader.CanLeadParty() || !leader.CanBeGovernorOrHavePartyRole())
                    return "主将有伤或暂不能独自领兵。";
                if(main.GetHeroPartyRoles(leader).Count!=0)return "请先在家族中卸下主将在主队的职务。";
                if(clan.WarPartyComponents.Count>=clan.WarPartyLimit)return "家族分队已满，请先腾出一个名额。";
                if(main.CurrentSettlement!=null || leader.CurrentSettlement!=null ||
                    !NavigationHelper.IsPositionValidForNavigationType(main.Position,MobileParty.NavigationType.Default))
                    return "请先带主将出城，到野外陆地上分兵。";
                if(guards<1 || guards>main.MemberRoster.TotalRegulars-main.MemberRoster.TotalWoundedRegulars)
                    return "请从主队挑选可战护兵。";
                if(Hero.MainHero.Gold<Advance(leader))return "请备足分队军资。";
                if(DefaultItems.Grain==null || Count(main.ItemRoster,new EquipmentElement(DefaultItems.Grain))<Grain)
                    return "主队须备普通谷物 "+Grain+" 袋作行粮。";
                return null;
            }
            catch(Exception){return "暂不能核验分队名额或军资。";}
        }

        internal static bool Matches(MobileParty p,Hero leader,string identity)
        {
            return p!=null && leader!=null && !String.IsNullOrEmpty(identity) &&
                p.StringId!=null && p.StringId.StartsWith(Prefix,StringComparison.Ordinal) &&
                Relief53.Identity(p,leader)==identity;
        }
        private static bool Ours(MobileParty p,Hero h,string identity)
        {
            return Matches(p,h,identity) && p!=MobileParty.MainParty && p.IsActive && p.IsLordParty &&
                p.ActualClan==Clan.PlayerClan && p.MapFaction==Hero.MainHero.MapFaction &&
                p.Owner==h && p.LeaderHero==h && h!=Hero.MainHero && h.Clan==Clan.PlayerClan &&
                h.PartyBelongedTo==p && !h.IsPrisoner && h.PartyBelongedToAsPrisoner==null && h.IsAlive &&
                !h.IsDisabled && p.MemberRoster.GetTroopCount(h.CharacterObject)==1 &&
                MobileParty.MainParty.MemberRoster.GetTroopCount(h.CharacterObject)==0;
        }

        internal static bool Raise(Hero leader,int guards,out MobileParty party,out string note)
        {
            party=null;
            note=CanRaise(leader,guards);
            if(note!=null)return false;
            var main=MobileParty.MainParty;
            string stamp=Prefix+Guid.NewGuid().ToString("N");
            bool provisioned=false;
            try
            {
                var grain=new EquipmentElement(DefaultItems.Grain);
                int cash=Advance(leader);
                // The same two native operations as CreateNewClanMobileParty on
                // land. Supply a unique id so stale column orders cannot follow.
                main.AddElementToMemberRoster(leader.CharacterObject,-1,false);
                if(leader.PartyBelongedTo!=null || main.MemberRoster.GetTroopCount(leader.CharacterObject)!=0)
                    throw new InvalidOperationException();
                party=LordPartyComponent.CreateLordParty(stamp,leader,main.Position,0f,null,leader);
                if(party==null || !party.StringId.StartsWith(stamp,StringComparison.Ordinal) ||
                    !Ours(party,leader,Relief53.Identity(party,leader)))throw new InvalidOperationException();

                // The 1.4.8 constructor seeds a clan lord with 15..29 plain
                // grain. Remove the seed before sending the player's ration.
                if(!StripSeed(party.ItemRoster,grain))throw new InvalidOperationException();
                provisioned=true;
                if(!Free(party) || party.MemberRoster.TotalManCount!=1 || party.Ai==null ||
                    party.Ai.IsDisabled || party.Ai.DoNotMakeNewDecisions)
                    note="分队另有事务，未发募兵令。";
                else if(guards+1L>=party.Party.PartySizeLimit)note="请减少护兵，为新兵留出名额。";
                else if(!MoveStack(main.ItemRoster,party.ItemRoster,grain,Grain))note="行粮交接未成。";
                else
                {
                    if(!TransferAdvance(Hero.MainHero,leader,cash))throw new InvalidOperationException();
                    note="已分兵，拨付军资 "+cash+" 钱、谷物 "+Grain+" 袋。";
                    return true;
                }
            }
            catch(Exception){note="建队交接中断，请核对军资与主将去向。";}

            try
            {
                // A listener may throw after the engine has registered the party.
                // Never re-add a companion who already belongs to a live party.
                if(party==null && leader.PartyBelongedTo!=null && leader.PartyBelongedTo!=main &&
                    leader.PartyBelongedTo.StringId.StartsWith(stamp,StringComparison.Ordinal))
                    party=leader.PartyBelongedTo;
                if(party==null && leader.PartyBelongedTo==null && leader.IsActive && !leader.IsPrisoner &&
                    leader.Clan==Clan.PlayerClan && main.MemberRoster.GetTroopCount(leader.CharacterObject)==0)
                    AddHeroToPartyAction.Apply(leader,main,false);
                string ignored;
                if(party!=null && provisioned && Merge(party,Relief53.Identity(party,leader),out ignored))
                    party=null;
            }
            catch(Exception){ /* Leave any registered party in native control. */ }
            if(party!=null)note+=Manual;
            return false;
        }

        internal static bool TransferAdvance(Hero from,Hero to,int amount)
        {
            if(from==null || to==null || from==to)return false;
            if(amount==0)return true;
            int before=from.Gold,after=to.Gold;
            if(amount<0 || before<amount || Int32.MaxValue-after<amount)return false;
            try{GiveGoldAction.ApplyBetweenCharacters(from,to,amount,true);}
            catch(Exception){ /* The gold event fires after both purse changes. */ }
            return from.Gold==before-amount && to.Gold==after+amount;
        }

        // Only for a synchronous failed escort transfer, never on a later
        // return. Refund the exact recorded top-up, not the captain's purse.
        internal static bool Abort(MobileParty party,string identity,int advance,out string note)
        {
            var leader=party==null?null:party.LeaderHero;
            if(!Merge(party,identity,out note))return false;
            if(!TransferAdvance(leader,Hero.MainHero,advance))
                note="主将已归队，请核对其所持军资。";
            else note="主将已归队，行粮和预拨军资已退还。";
            return true;
        }

        internal static bool StripSeed(ItemRoster bag,EquipmentElement grain)
        {
            int seed=Count(bag,grain);
            return seed>=15 && seed<=29 && Change(bag,grain,seed,0);
        }
        private static int Count(ItemRoster bag,EquipmentElement item)
        {
            // Native item equality ignores quest flags and cosmetic skins.
            // Never merge two stacks the engine identifies only partially.
            if(item.Item==null || item.IsQuestItem)return -1;
            int amount=0;
            for(int i=0;i<bag.Count;i++)
            {
                var row=bag[i];
                var other=row.EquipmentElement;
                if(!other.IsEqualTo(item))continue;
                if(amount>0 || row.Amount<0 || other.IsQuestItem || other.CosmeticItem!=item.CosmeticItem)return -1;
                amount=row.Amount;
            }
            return amount;
        }
        private static bool Change(ItemRoster bag,EquipmentElement item,int from,int to)
        {
            if(Count(bag,item)!=from)return false;
            try{bag.AddToCounts(item,to-from);}
            catch(Exception){ /* Some roster listeners throw after committing. */ }
            return Count(bag,item)==to;
        }
        internal static bool MoveStack(ItemRoster source,ItemRoster dest,EquipmentElement item,int amount)
        {
            if(source==null || dest==null || source==dest || item.IsEmpty || amount<=0)return false;
            int before=Count(source,item),after=Count(dest,item);
            if(before<amount || after<0 || amount>Int32.MaxValue-after ||
                !Change(source,item,before,before-amount))return false;
            if(Change(dest,item,after,after+amount))return true;
            if(Count(dest,item)==after)Change(source,item,before-amount,before);
            return false;
        }

        internal static string CargoGate(int prisoners,int ships,bool trading,int taxes)
        {
            if(prisoners!=0)return "分队仍押有俘虏，请先接管或安置俘虏。"+Manual;
            if(ships!=0)return "分队仍有船只，请先安置船只。"+Manual;
            if(trading || taxes!=0)return "分队商账尚未结清，暂不撤编。"+Manual;
            return null;
        }
        private static string CargoGate(MobileParty p)
        {
            return CargoGate(p.PrisonRoster.TotalManCount,p.Ships.Count,p.IsPartyTradeActive,p.PartyTradeTaxGold);
        }
        internal static string Room(int count,int limit,int returning,int heroes,int regulars)
        {
            if(heroes!=1 || returning<0 || regulars!=returning)return "分队另有人员，暂不撤编。"+Manual;
            if(count<0 || (long)count+returning+1>limit)return "主队名额不足，请为归员和主将留出空位。";
            return null;
        }
        internal static string CanMerge(MobileParty party,string identity,int returning)
        {
            try
            {
                string note=Ready();
                if(note!=null)return note;
                var main=MobileParty.MainParty;
                if(party==null || !Ours(party,party.LeaderHero,identity))
                    return "募兵队主将或归属有变，未撤编。"+Manual;
                if(!Free(party) || party.Ai==null || party.Ai.IsDisabled || party.Ai.DoNotMakeNewDecisions ||
                    MobileParty.IsFleeBehavior(party.ShortTermBehavior) || party.ShortTermBehavior==AiBehavior.EngageParty)
                    return "募兵队身处战事、军团或另有军务，暂缓交接。";
                if(party.CurrentSettlement==null || party.CurrentSettlement!=main.CurrentSettlement)
                {
                    float ratio;
                    float d=Campaign.Current.Models.MapDistanceModel.GetDistance(party,main,
                        MobileParty.NavigationType.Default,out ratio);
                    if(!(d>=0f && d<=3f))return "请在陆上与募兵队会合。";
                }
                note=Room(main.Party.NumberOfAllMembers,main.Party.PartySizeLimit,returning,
                    party.MemberRoster.TotalHeroes,party.MemberRoster.TotalRegulars)??CargoGate(party);
                if(note!=null)return note;
                for(int i=0;i<party.ItemRoster.Count;i++)
                {
                    var line=party.ItemRoster[i];
                    int prior=Count(main.ItemRoster,line.EquipmentElement);
                    if(line.Amount<=0 || prior<0 || line.Amount>Int32.MaxValue-prior ||
                        Count(party.ItemRoster,line.EquipmentElement)!=line.Amount)
                        return "有任务物资或军械无法合并，暂不撤编。"+Manual;
                }
                return null;
            }
            catch(Exception){return "暂不能核实两队人马，未撤编。"+Manual;}
        }

        internal static bool Merge(MobileParty party,string identity,out string note)
        {
            note=CanMerge(party,identity,0);
            if(note!=null)return false;
            var main=MobileParty.MainParty;
            var leader=party.LeaderHero;
            try
            {
                // Transfer complete EquipmentElements (including modifiers).
                // Already delivered stacks never reappear on the next attempt.
                for(int i=party.ItemRoster.Count-1;i>=0;i--)
                {
                    var line=party.ItemRoster[i];
                    if(!MoveStack(party.ItemRoster,main.ItemRoster,line.EquipmentElement,line.Amount))
                    {note="军械粮草尚未交清，保留分队。"+Manual;return false;}
                }
                note=CanMerge(party,identity,0);
                if(note!=null)return false;
                if(party.ItemRoster.Count!=0){note="分队还有未交接的物资，暂不撤编。";return false;}

                // Native hero removal also clears leadership and party roles.
                // Never ask DestroyPartyAction to dispose of cargo or people.
                AddHeroToPartyAction.Apply(leader,main,false);
                if(leader.PartyBelongedTo!=main || main.MemberRoster.GetTroopCount(leader.CharacterObject)!=1)
                    throw new InvalidOperationException();
                if(party.IsActive)
                {
                    if(!Matches(party,leader,identity) || party==main || !party.IsLordParty ||
                        party.Owner!=leader || party.ActualClan!=Clan.PlayerClan || party.LeaderHero!=null ||
                        party.MemberRoster.TotalManCount!=0 || party.ItemRoster.Count!=0 ||
                        party.PartyTradeGold!=0 || CargoGate(party)!=null || !Free(party))
                        throw new InvalidOperationException();
                    DestroyPartyAction.ApplyForDisbanding(party,null);
                }
                if(party.IsActive)throw new InvalidOperationException();
                note="主将与所余物资已归队，募兵队撤编。";
                return true;
            }
            catch(Exception)
            {
                note="撤编交接中断，请核对主将与物资去向。"+Manual;
                return false;
            }
        }
    }
}
