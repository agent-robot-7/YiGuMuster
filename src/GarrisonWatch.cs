using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using Debug=TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        internal bool DisbandReady;
        private sealed class Visit
        {
            internal Settlement Town;
            internal MobileParty Guard;
            internal Roll Stock;
            internal readonly Dictionary<MobileParty,GarrisonLink> Entries=new Dictionary<MobileParty,GarrisonLink>();
        }
        // Event-local references only. The underlying save remains the 3.1 format.
        private readonly Dictionary<MobileParty,Visit> visits=new Dictionary<MobileParty,Visit>();
        private readonly Dictionary<string,MobileParty> postGuards=new Dictionary<string,MobileParty>();
        private void RegisterGarrisonWatch()
        {
            CampaignEvents.BeforeSettlementEnteredEvent.AddNonSerializedListener(this,BeforeVisit);
            CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this,AfterVisit);
            CampaignEvents.OnTroopGivenToSettlementEvent.AddNonSerializedListener(this,FieldDonation);
            CampaignEvents.OnSettlementOwnerChangedEvent.AddNonSerializedListener(this,FortOwnerChanged);
        }
        private void RememberGuard(Settlement town)
        {
            if(town==null || town.Town==null || String.IsNullOrEmpty(town.StringId))return;
            var guard=town.Town.GarrisonParty;
            if(guard!=null && book.Posts.ContainsKey(town.StringId))postGuards[town.StringId]=guard;
            else postGuards.Remove(town.StringId);
        }
        private void RememberGuards()
        {
            foreach(string id in book.Posts.Keys)
                try{RememberGuard(Settlement.Find(id));}catch(Exception e){GarrisonError(e);}
        }
        private static void GarrisonError(Exception e){Debug.Print("[YiGuMuster] Garrison observer: "+e);}
        private void FortOwnerChanged(Settlement town,bool open,Hero recipient,Hero former,Hero captor,
            ChangeOwnerOfSettlementAction.ChangeOwnerOfSettlementDetail detail)
        {
            if(!live || failed || town==null || town.Town==null || !book.Posts.ContainsKey(town.StringId))return;
            try
            {
                string id=town.StringId, next=Owner(town);
                var guard=town.Town.GarrisonParty;
                MobileParty previous;
                string prior=former!=null && former.Clan!=null?former.Clan.StringId:book.Posts[id].Select(p=>p.PostOwner).FirstOrDefault();
                if(String.IsNullOrEmpty(prior) || String.IsNullOrEmpty(next))return;
                bool retained=detail!=ChangeOwnerOfSettlementAction.ChangeOwnerOfSettlementDetail.BySiege &&
                    detail!=ChangeOwnerOfSettlementAction.ChangeOwnerOfSettlementDetail.ByRebellion &&
                    postGuards.TryGetValue(id,out previous) && ReferenceEquals(guard,previous) &&
                    guard!=null && guard.IsActive && guard.MemberRoster!=null;
                var stock=retained?Inventory(guard.MemberRoster):null;
                book.ReassignPost(id,prior,next,stock,ColumnClock(),retained,town.OwnerClan==Clan.PlayerClan);
                RememberGuard(town);
            }
            catch(Exception e){GarrisonError(e);}
        }
        internal static Roll Inventory(TroopRoster roster)
        {
            var result=new Roll();
            if(roster==null)return result;
            for(int i=0;i<roster.Count;i++)
            {
                var troop=roster.GetCharacterAtIndex(i);
                if(!Regular(troop) || roster.GetElementNumber(i)<=0)continue;
                Group group;
                if(!result.Groups.TryGetValue(troop.StringId,out group))
                    group=result.Get(new UnitKind{Id=troop.StringId});
                group.Count+=roster.GetElementNumber(i);
                group.Wounded+=roster.GetElementWoundedNumber(i);
            }
            return result;
        }
        private GarrisonLink Identify(MobileParty party,Settlement town,bool taking,bool dissolving)
        {
            if(!live || failed || party==null || party==MobileParty.MainParty || party.MemberRoster==null ||
                String.IsNullOrEmpty(party.StringId) || town==null || !town.IsFortification || town.Town==null ||
                String.IsNullOrEmpty(town.StringId) || town.OwnerClan==null)return null;
            if(taking?!book.Posts.ContainsKey(town.StringId):!book.Columns.ContainsKey(party.StringId))return null;
            string id,name,leader;
            if(!TryColumn(party,out id,out name,out leader))
            {
                List<Person> members;
                if(!dissolving || party.LeaderHero!=null || Clan.PlayerClan==null ||
                    (party.ActualClan!=null && party.ActualClan!=Clan.PlayerClan) ||
                    !book.Columns.TryGetValue(party.StringId,out members) || members.Count==0)return null;
                id=party.StringId;name=members[0].ColumnName;leader=members[0].ColumnLeader;
            }
            return new GarrisonLink{Site=town.StringId,SiteName=Intake.Text(town.Name),Owner=Owner(town),
                ColumnId=id,ColumnName=name,Leader=leader,Taking=taking,Disband=dissolving};
        }
        // The game's donation event is raised after BOTH rosters have changed.
        // TakeTroopsFromGarrison does not publish a donation event.
        private void FieldDonation(Hero giver,Settlement site,TroopRoster receipt)
        {
            if(!live || failed || giver==null || giver==Hero.MainHero || receipt==null || book.Columns.Count==0)return;
            try
            {
                var party=giver.PartyBelongedTo;
                if(party==null || party.LeaderHero!=giver || party.IsDisbanding)return;
                var change=Identify(party,site,false,false);
                if(change==null)return;
                var guard=site.Town.GarrisonParty;
                if(guard==null || guard.MemberRoster==null)return;
                change.AfterPost=Inventory(guard.MemberRoster);
                change.AfterField=Inventory(party.MemberRoster);
                if(change.Receipt(Inventory(receipt)))
                {
                    book.FollowGarrison(change,ColumnClock());
                    RememberGuard(site);
                }
            }
            catch(Exception e){GarrisonError(e);}
        }
        private void BeforeVisit(MobileParty leader,Settlement site,Hero hero)
        {
            if(leader==null)return;
            visits.Remove(leader);
            if(!live || failed || site==null || site.Town==null || book.Posts.Count==0 ||
                !book.Posts.ContainsKey(site.StringId) || leader.IsDisbanding)return;
            try
            {
                var guard=site.Town.GarrisonParty;
                if(guard==null || guard.MemberRoster==null)return;
                var visit=new Visit{Town=site,Guard=guard};
                var parties=new List<MobileParty>{leader};
                if(leader.Army!=null && leader.Army.LeaderParty==leader && leader.AttachedParties!=null)
                    parties.AddRange(leader.AttachedParties);
                foreach(var party in parties)
                {
                    var leg=Identify(party,site,true,false);
                    if(leg==null || party.IsDisbanding)continue;
                    leg.BeforeField=Inventory(party.MemberRoster);
                    visit.Entries[party]=leg;
                }
                if(visit.Entries.Count==0)return;
                visit.Stock=Inventory(guard.MemberRoster);
                visits[leader]=visit;
            }
            catch(Exception e){GarrisonError(e);}
        }
        private void AfterVisit(MobileParty leader,Settlement site,Hero hero)
        {
            Visit visit;
            if(leader==null || !visits.TryGetValue(leader,out visit))return;
            visits.Remove(leader);
            try
            {
                if(!live || failed || !ReferenceEquals(site,visit.Town) || site.Town==null ||
                    !ReferenceEquals(site.Town.GarrisonParty,visit.Guard) || visit.Guard.MemberRoster==null)return;
                var final=Inventory(visit.Guard.MemberRoster);
                var remaining=visit.Stock;
                var now=ColumnClock();
                foreach(var pair in visit.Entries.OrderBy(x=>x.Value.ColumnId,StringComparer.Ordinal))
                {
                    var leg=pair.Value;
                    string id,name,leaderId;
                    if(!TryColumn(pair.Key,out id,out name,out leaderId) || id!=leg.ColumnId ||
                        leaderId!=leg.Leader || leg.Owner!=Owner(site) || pair.Key.MemberRoster==null)continue;
                    leg.AfterField=Inventory(pair.Key.MemberRoster);
                    remaining=leg.Allocate(remaining,final);
                    if(leg.AfterPost!=null)book.FollowGarrison(leg,now);
                }
                RememberGuard(site);
            }
            catch(Exception e){GarrisonError(e);}
        }

        // Disbanding skips entry events and transfers a whole roster in one call.
        // Observe the fortification merge only, never the village militia conversion.
        private sealed class MergeWatch
        {
            internal MusterBehavior Observer;
            internal GarrisonLink Link;
            internal MobileParty OldGuard;
        }
        internal static bool InstallDisbandWatch(Harmony h)
        {
            try
            {
                var type=typeof(Campaign).Assembly.GetType(
                    "TaleWorlds.CampaignSystem.CampaignBehaviors.DisbandPartyCampaignBehavior",true);
                var method=AccessTools.DeclaredMethod(type,"MergeDisbandPartyToFortification",new[]{typeof(MobileParty),typeof(Settlement)});
                if(method==null || method.ReturnType!=typeof(void))return false;
                h.Patch(method,new HarmonyMethod(typeof(MusterBehavior),"BeginFortMerge"),
                    new HarmonyMethod(typeof(MusterBehavior),"EndFortMerge"));
                return true;
            }
            catch(Exception e){GarrisonError(e);return false;}
        }
        private static void BeginFortMerge(MobileParty __0,Settlement __1,out MergeWatch __state)
        {
            __state=null;
            try
            {
                var observer=Live;
                if(observer==null || observer.book.Columns.Count==0)return;
                var leg=observer.Identify(__0,__1,false,true);
                if(leg==null || __0.MapFaction!=__1.MapFaction)return;
                var guard=__1.Town.GarrisonParty;
                leg.BeforeField=Inventory(__0.MemberRoster);
                leg.BeforePost=Inventory(guard==null?null:guard.MemberRoster);
                __state=new MergeWatch{Observer=observer,Link=leg,OldGuard=guard};
            }
            catch(Exception e){GarrisonError(e);}
        }
        private static void EndFortMerge(MobileParty __0,Settlement __1,MergeWatch __state)
        {
            try
            {
                if(__state==null || __state.Observer!=Live || !Live.live || Live.failed ||
                    __1.Town==null || __state.Link.Owner!=Owner(__1))return;
                var guard=__1.Town.GarrisonParty;
                if(guard==null || guard.MemberRoster==null || (__state.OldGuard!=null && __state.OldGuard!=guard))return;
                var leg=__state.Link;
                leg.AfterField=Inventory(__0.MemberRoster);
                leg.AfterPost=Inventory(guard.MemberRoster);
                Live.book.FollowGarrison(leg,ColumnClock());
                Live.RememberGuard(__1);
            }
            catch(Exception e){GarrisonError(e);}
        }
    }
}
