using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        private bool recallsPaused,processingOrders;
        internal static long RecallHour(){return Campaign.Current==null?0L:(long)Math.Floor(CampaignTime.Now.ToHours);}

        // Same ownership rules as the settlement's Manage Garrison option.
        // Allied garrisons with donation privileges are not withdrawal sources.
        private static string RecallGate(Person p,Settlement site,MobileParty main,bool arrival)
        {
            var hero=Hero.MainHero;
            if(hero==null || main==null || !main.IsActive || hero.IsPrisoner || hero.PartyBelongedTo!=main)
                return "主角暂时无法带队";
            if(site==null || !site.IsFortification || site.Town==null || Clan.PlayerClan==null ||
                site.OwnerClan!=Clan.PlayerClan || site.MapFaction!=hero.MapFaction ||
                (!String.IsNullOrEmpty(p.PostOwner) && p.PostOwner!=Owner(site)))
                return "仅可调回本家族城镇或城堡的驻军";
            if(site.IsUnderSiege || site.Party.MapEvent!=null)return "驻地正在交战或被围";
            var post=site.Town.GarrisonParty;
            if(post==null || post==main || !post.IsActive || !post.IsGarrison ||
                post.GarrisonPartyComponent==null || post.GarrisonPartyComponent.Settlement!=site ||
                post.MapEvent!=null || post.MemberRoster==null)
                return "驻军暂不可调动";
            if(main.MapEvent!=null || main.SiegeEvent!=null ||
                (main.CurrentSettlement!=null && main.CurrentSettlement.IsUnderSiege))
                return "主队正在战斗或参与围城";
            if(main.IsCurrentlyAtSea)return "主队须在陆地上接兵";
            if(arrival && main.Party.NumberOfAllMembers>=main.Party.PartySizeLimit)
                return "主队已满，腾出名额后自动归队";
            return null;
        }

        internal static RecallPlan QuoteRecall(Person p){return QuoteForGroup(p,null);}
        internal static RecallPlan QuoteForGroup(Person p,System.Collections.Generic.Dictionary<string,RecallPlan> distances)
        {
            var owner=Live;
            if(owner==null || !owner.live || owner.failed || owner.recallsPaused || !owner.book.AtPost(p))
                return RecallPlan.Refused("无法核对驻军，请重新打开名册。");
            try
            {
                var site=Settlement.Find(p.Post);
                var main=MobileParty.MainParty;
                var reason=RecallGate(p,site,main,false);
                if(reason!=null)return RecallPlan.Refused(reason);
                RecallPlan cached;
                if(distances!=null && distances.TryGetValue(p.Post,out cached))return cached;
                float ratio;
                float distance=main.CurrentSettlement==site?0f:
                    Campaign.Current.Models.MapDistanceModel.GetDistance(main,site,false,MobileParty.NavigationType.Default,out ratio);
                var result=RecallPlan.Route(distance,RecallHour());
                if(distances!=null)distances[p.Post]=result;
                return result;
            }
            catch(Exception ex)
            {
                Debug.Print("[YiGuMuster] Recall plan: "+ex);
                return RecallPlan.Refused("无法核对驻军或计算陆路距离。");
            }
        }
        private string ReceiveSoldier(Person p)
        {
            var site=Settlement.Find(p.Post);
            var main=MobileParty.MainParty;
            var reason=RecallGate(p,site,main,true);
            if(reason!=null)return reason;
            var garrison=site.Town.GarrisonParty;
            var troop=CharacterObject.Find(p.Kind);
            if(!Regular(troop))return "兵种已不可用";
            int i=garrison.MemberRoster.FindIndexOfTroop(troop);
            if(i<0)return "驻军中找不到该兵种";
            int hurt=garrison.MemberRoster.GetElementWoundedNumber(i);
            int healthy=garrison.MemberRoster.GetElementNumber(i)-hurt;
            int known=book.Posts[p.Post].Count(t=>t.Kind==p.Kind && t.Wounded==p.Wounded);
            if(known>(p.Wounded?hurt:healthy))return "驻军人数或伤情待核对";
            bool uncertain;
            var error=RecallTransfer.Move(garrison.MemberRoster,main.MemberRoster,troop,p.Wounded,out uncertain);
            if(uncertain)
            {
                recallsPaused=true;
                Message("调兵后人数无法核实，已暂停调令。请不要覆盖旧档，退出后读回原档。",Colors.Red);
                return "人数无法核实，调令已暂停";
            }
            return error;
        }
        // Called on campaign time, not wall time. Do not mutate a roster
        // while a party screen, battle, interaction or previous transfer owns it.
        private void ProcessRecalls()
        {
            if(!live || failed || processingOrders || recallsPaused || (book.Posts.Count==0 && book.Marching.Count==0) ||
                window!=null || currentBattle!=null || pendingTransfer!=null || Mission.Current!=null)return;
            processingOrders=true;
            try
            {
                long now=RecallHour();
                var due=book.Orders().Where(p=>p.DueHour<=now).OrderBy(p=>p.DueHour).ThenBy(p=>p.No).ToList();
                // Do not reconcile every garrison and field party each hour of a long journey.
                if(due.Count==0 && !book.Marching.Any(p=>!p.OnMarch || p.Marching.Due<=now ||
                    now%24==0))return;
                if(Campaign.Current==null || (Campaign.Current.SaveHandler!=null && Campaign.Current.SaveHandler.IsSaving))return;
                var main=MobileParty.MainParty;
                if(main==null || main.MapEvent!=null || Game.Current==null || Game.Current.GameStateManager==null)return;
                var states=Game.Current.GameStateManager;
                var map=states.ActiveState as MapState;
                if(map==null || map.MapConversationActive || states.ActiveStateDisabledByUser ||
                    InformationManager.IsAnyInquiryActive())return;
                Capture(true);
                CheckPosts();
                int arrivals=0,deferred=0;
                string first="",hold="";
                foreach(var p in due)
                {
                    if(recallsPaused || failed)break;
                    if(!book.AtPost(p) || !p.Ordered)continue;
                    var old=p.WaitReason;
                    if(book.TryArrive(p,now,Date,ReceiveSoldier))
                    {
                        dirty=true;
                        if(arrivals++==0)first=p.Name+"（"+p.Unit+"）";
                    }
                    else if(!recallsPaused && old!=p.WaitReason && p.WaitReason.Length>0)
                    {
                        if(deferred++==0)hold=p.Name+" 暂缓归队 · "+p.WaitReason;
                    }
                }
                if(deferred>0)Message(deferred==1?hold:deferred+" 人暂缓归队，可在「调令」查看详情。",Colors.Yellow);
                if(arrivals>0)
                {
                    Capture(true);
                    Message(first+(arrivals>1?" 等 "+arrivals+" 人":"")+" 已奉调归队。",Colors.Cyan);
                }
                if(book.Marching.Count>0)ProcessMarches(now);
            }
            catch(Exception ex){Warn(ex);}
            finally {processingOrders=false;}
        }
    }
}
