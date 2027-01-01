using System;
using System.Globalization;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

namespace YiGuMuster
{
    // Issue exactly one native movement decision. Never refresh it in Status:
    // the lord's own AI may change its mind on the very next campaign tick.
    internal static class FieldActions54
    {
        private const MobileParty.NavigationType Land=MobileParty.NavigationType.Default;
        private static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        private const int Chase=March54.Chase,Evade=March54.Evade,Support=March54.Help,
            Return=March54.Rally,Rest=March54.Shelter,Rescue=March54.Village;

        private static bool Pursuit(int action)
        {
            return action==Chase || action==Support || action==Rescue;
        }
        private static string Key(MobileParty p)
        {
            if(p==null || p.Party==null || p.RandomValue<=0 || String.IsNullOrWhiteSpace(p.StringId))return "";
            return p.RandomValue.ToString(Inv)+"/"+p.StringId;
        }
        private static string Stamp(PartyBase party)
        {
            if(party==null)return "";
            string id=party.Id;
            if(String.IsNullOrWhiteSpace(id) || id.Length>300)return "";
            return party.RandomValue.ToString(Inv)+"/"+id.Length.ToString(Inv)+"/"+id;
        }
        // A stale report about a relief fight cannot be used to attack the
        // same lord in a subsequent battle. Store strings only, no references.
        internal static string BattleId(MobileParty enemy)
        {
            try
            {
                var battle=enemy==null?null:enemy.MapEvent;
                if(battle==null || battle.IsFinalized || !battle.IsFieldBattle && !battle.IsRaid)return "";
                var site=battle.MapEventSettlement;
                if(battle.IsRaid && (site==null || !site.IsVillage || String.IsNullOrWhiteSpace(site.StringId)))return "";
                string a=Stamp(battle.GetLeaderParty(BattleSideEnum.Attacker));
                string b=Stamp(battle.GetLeaderParty(BattleSideEnum.Defender)??(battle.IsRaid?site.Party:null));
                if(a=="" || b=="")return "";
                double time=battle.BattleStartTime.ToHours;
                if(!(time>=0) || Double.IsInfinity(time))return "";
                string id=(battle.IsRaid?"v/":"b/")+time.ToString("R",Inv)+"/"+
                    a+"/"+b+"/"+(site==null?"":site.StringId);
                return id.Length<=1024 && !id.Any(Char.IsControl)?id:"";
            }
            catch(Exception){return "";}
        }
        private static string PointKey(CampaignVec2 v)
        {
            return "x/"+v.X.ToString("R",Inv)+"/"+v.Y.ToString("R",Inv);
        }
        private static bool Reached(CampaignVec2 here,string destination)
        {
            string[] xy=(destination??"").Split('/');
            float x,y;
            return xy.Length==3 && xy[0]=="x" && Single.TryParse(xy[1],NumberStyles.Float,Inv,out x) &&
                Single.TryParse(xy[2],NumberStyles.Float,Inv,out y) &&
                here.DistanceSquared(new TaleWorlds.Library.Vec2(x,y))<=1f;
        }
        private static string GateKey(Settlement site)
        {
            return site==null || String.IsNullOrWhiteSpace(site.StringId)?"":"s/"+site.StringId;
        }
        private static bool CanWrite()
        {
            var game=Campaign.Current;
            return game!=null && (game.SaveHandler==null || !game.SaveHandler.IsSaving);
        }
        private static MobileParty Find(March54 o)
        {
            if(o==null || o.Action<Chase || o.Action>Rescue || String.IsNullOrWhiteSpace(o.Party) ||
                Campaign.Current==null || Clan.PlayerClan==null || Hero.MainHero==null ||
                MobileParty.MainParty==null || Hero.MainHero.MapFaction==null)return null;
            MobileParty result=null;
            foreach(var p in MobileParty.AllLordParties)
            {
                if(p==null || p==MobileParty.MainParty || p.Party==null || !p.IsLordParty ||
                    !p.IsActive || p.IsDisbanding || p.ActualClan!=Clan.PlayerClan ||
                    p.MapFaction!=Hero.MainHero.MapFaction)continue;
                var h=p.LeaderHero;
                if(h==null || h==Hero.MainHero || h.Clan!=Clan.PlayerClan || !h.IsActive || !h.IsAlive ||
                    h.IsChild || h.IsPrisoner || h.PartyBelongedToAsPrisoner!=null || h.PartyBelongedTo!=p ||
                    Relief53.Identity(p,h)!=o.Party)continue;
                if(result!=null)return null;
                result=p;
            }
            return result;
        }
        private static bool Free(MobileParty p)
        {
            if(!Relief53.Available(p) || p.CurrentSettlement!=null || p.SiegeEvent!=null ||
                p.ForceAiNoPathMode || !p.Position.IsOnLand || !p.Position.IsValid())return false;
            int seat=p.MemberRoster.FindIndexOfTroop(p.LeaderHero.CharacterObject);
            return seat>=0 && p.MemberRoster.GetElementNumber(seat)>p.MemberRoster.GetElementWoundedNumber(seat);
        }
        private static bool Route(MobileParty p,MobileParty target,out float distance)
        {
            distance=-1;
            if(target==null || !target.IsActive || target.IsCurrentlyAtSea || target.IsInRaftState ||
                target.IsTransitionInProgress || target.StartTransitionNextFrameToExitFromPort ||
                !target.Position.IsOnLand || !target.Position.IsValid())return false;
            float ratio;
            distance=Campaign.Current.Models.MapDistanceModel.GetDistance(p,target,Land,out ratio);
            return distance>=0f && distance<=96000f;
        }
        private static bool Safe(MobileParty p,Settlement s)
        {
            return s!=null && s.IsActive && s.IsVisible && s.Town!=null && s.IsFortification &&
                s.MapFaction==p.MapFaction && !s.IsUnderSiege && !s.InRebelliousState && !s.IsStarving &&
                s.Party!=null && s.Party.MapEvent==null && GateKey(s)!="" && s.GatePosition.IsOnLand &&
                s.GatePosition.IsValid();
        }
        // Do not send a retreating column straight through the enemy just
        // because the closest friendly gate lies behind that enemy.
        internal static bool Away(CampaignVec2 start,CampaignVec2 enemy,CampaignVec2 goal)
        {
            float dx=goal.X-start.X,dy=goal.Y-start.Y;
            return goal.IsOnLand && goal.ToVec2().IsValid && goal.IsNonZero() &&
                dx*dx+dy*dy>0.25f && dx*(enemy.X-start.X)+dy*(enemy.Y-start.Y)<=0f &&
                goal.DistanceSquared(enemy)>start.DistanceSquared(enemy);
        }
        private static Settlement Nearest(MobileParty p,MobileParty danger)
        {
            Settlement best=null;
            float limit=danger==null?96000f:Math.Max(24f,2f*p.SeeingRange);
            var forts=Town.AllTowns.Concat(Town.AllCastles).Where(t=>t!=null && t.Settlement!=null &&
                t.Settlement.MapFaction==p.MapFaction).Select(t=>t.Settlement)
                .OrderBy(s=>p.Position.DistanceSquared(s.GatePosition));
            foreach(var s in forts)
            {
                float straight=p.Position.Distance(s.GatePosition);
                if(straight>limit)break;
                if(!Safe(p,s) || danger!=null && !Away(p.Position,danger.Position,s.GatePosition))continue;
                float ratio;
                float d=Campaign.Current.Models.MapDistanceModel.GetDistance(p,s,false,Land,out ratio);
                if(!(d>=0f && d<=limit) || danger!=null && d>straight*1.6f+2f)continue;
                limit=d;best=s;
            }
            return best;
        }
        private static bool Ally(MobileParty p,PartyBase body)
        {
            if(body==null || !body.IsMobile || body.MapFaction!=p.MapFaction)return false;
            var t=body.MobileParty;
            if(t==null || !t.IsActive || t.IsCurrentlyAtSea || t.CurrentSettlement!=null)return false;
            var model=Campaign.Current.Models.MapVisibilityModel;
            float radius=Math.Min(p.SeeingRange,model.MaximumSeeingRange());
            float ratio=model.GetPartySpottingRatioForMainPartySeeingRange(t);
            float d2=p.Position.DistanceSquared(t.Position);
            return radius>0 && ratio>0 && d2<radius*radius && d2<=radius*radius*ratio*ratio;
        }
        private static bool CanJoin(MobileParty p,MobileParty enemy,March54 o)
        {
            var fight=enemy.MapEvent;
            if(o.Action==Chase)return fight==null && enemy.SiegeEvent==null;
            if(fight==null || fight.IsFinalized || fight.IsPlayerMapEvent || fight.IsNavalMapEvent ||
                fight.BattleState!=BattleState.None || String.IsNullOrEmpty(o.Destination) ||
                BattleId(enemy)!=o.Destination || enemy.Party.Side==BattleSideEnum.None)return false;
            var side=fight.GetOtherSide(enemy.Party.Side);
            if(!fight.CanPartyJoinBattle(p.Party,side))return false;
            if(o.Action==Support)
                return fight.IsFieldBattle && fight.GetMapEventSide(side).Parties.Any(x=>x!=null && Ally(p,x.Party));
            var site=fight.MapEventSettlement;
            float sight=Math.Min(p.SeeingRange,Campaign.Current.Models.MapVisibilityModel.MaximumSeeingRange());
            return o.Action==Rescue && fight.IsRaid && side==BattleSideEnum.Defender && site!=null &&
                site.IsVillage && site.IsActive && site.MapFaction==p.MapFaction && site.IsUnderRaid &&
                site.Party.MapEvent==fight && sight>0 && p.Position.DistanceSquared(site.Position)<=sight*sight;
        }
        private static bool Rally(MobileParty p,out float distance)
        {
            distance=-1;
            var main=MobileParty.MainParty;
            return main!=null && main!=p && main.Party!=null && main.MapFaction==p.MapFaction &&
                !Hero.MainHero.IsPrisoner && Hero.MainHero.PartyBelongedTo==main && main.MapEvent==null &&
                main.SiegeEvent==null && main.AttachedTo==null && Key(main)!="" && Route(p,main,out distance);
        }

        // Require both the original order kind and its exact objective before
        // undoing anything. A newly assigned target or unrelated short-term
        // reaction belongs to the game, even if our courier is still en route.
        internal static bool Matches(MobileParty p,March54 o)
        {
            if(p==null || o==null || String.IsNullOrEmpty(o.Destination) ||
                p.DesiredAiNavigationType!=Land || p.IsTargetingPort)return false;
            if(Pursuit(o.Action))return p.DefaultBehavior==AiBehavior.EngageParty &&
                !String.IsNullOrEmpty(o.Target) && Key(p.TargetParty)==o.Target &&
                (o.Action!=Chase || o.Destination=="p/"+o.Target);
            if(o.Action==Return)return p.DefaultBehavior==AiBehavior.EscortParty && p.TargetParty!=null &&
                p.TargetParty==MobileParty.MainParty && "m/"+Key(p.TargetParty)==o.Destination;
            if(o.Action==Evade && p.DefaultBehavior==AiBehavior.GoToPoint)
                return p.TargetPosition.IsOnLand && PointKey(p.TargetPosition)==o.Destination;
            return (o.Action==Rest || o.Action==Evade) && p.DefaultBehavior==AiBehavior.GoToSettlement &&
                GateKey(p.TargetSettlement)==o.Destination;
        }
        private static bool Issue(MobileParty p,March54 o,MobileParty target,Settlement gate,CampaignVec2 point)
        {
            if(Matches(p,o))return false; // do not adopt an existing native order
            if(Pursuit(o.Action))SetPartyAiAction.GetActionForEngagingParty(p,target,Land,false);
            else if(o.Action==Return)SetPartyAiAction.GetActionForEscortingParty(p,target,Land,false,false);
            else if(gate!=null)SetPartyAiAction.GetActionForVisitingSettlement(p,gate,Land,false,false);
            else p.SetMoveGoToPoint(point,Land);
            return Matches(p,o);
        }
        internal static bool Send(March54 order,out string note)
        {
            note="此时无法传令。";
            try
            {
                if(!CanWrite() || Hero.MainHero==null || Hero.MainHero.IsPrisoner ||
                    MobileParty.MainParty==null || !MobileParty.MainParty.IsActive ||
                    Hero.MainHero.PartyBelongedTo!=MobileParty.MainParty)return false;
                var p=Find(order);
                if(p==null){note="原部已换将、解散或调离本家。";return false;}
                if(!Free(p) || !Relief53.CanRedirect(p.DefaultBehavior,p.ShortTermBehavior) ||
                    !Relief53.CanRedirect(p.ShortTermBehavior,AiBehavior.None) || p.TargetParty!=null)
                {note="该部正在接战、避敌或另有军务。";return false;}
                int n=p.Party.NumberOfHealthyMembers;
                MobileParty target=null;Settlement gate=null;
                var point=CampaignVec2.Zero;
                float distance;
                string reply;
                if(Pursuit(order.Action) || order.Action==Evade)
                {
                    target=FieldScan53.Contact54(p,order.Target);
                    if(target==null || target==p || target==MobileParty.MainParty || target.MapFaction==null ||
                        !p.MapFaction.IsAtWarWith(target.MapFaction))
                    {note="该部已看不到原敌，或敌我关系有变。";return false;}
                }
                if(Pursuit(order.Action))
                {
                    if(!CanJoin(p,target,order))
                    {note=order.Action==Chase?"敌军已卷入别战，暂不追击。":"原战事已变，或该部无从参战。";return false;}
                    if(!Route(p,target,out distance)){note="无陆路可至敌前。";return false;}
                    if(order.Action==Chase)order.Destination="p/"+order.Target;
                    reply=order.Action==Chase?"已奉命追击。":order.Action==Support?"已动身接应友军。":"已动身救援遇袭村庄。";
                }
                else if(order.Action==Return)
                {
                    if(!Rally(p,out distance)){note="主队正忙或无陆路可会合。";return false;}
                    if(distance<=3f){note="该部已在主队附近。";return false;}
                    target=MobileParty.MainParty;order.Destination="m/"+Key(target);
                    reply="已奉命向主队靠拢。";
                }
                else
                {
                    gate=Nearest(p,target);
                    if(gate!=null)
                    {
                        order.Destination=GateKey(gate);
                        reply=(order.Action==Evade?"已奉命避敌，转往":"已奉命前往")+Intake.Text(gate.Name)+"整补。";
                    }
                    else
                    {
                        if(order.Action!=Evade){note="附近无可经陆路抵达的友城。";return false;}
                        p.Ai.CalculateFleePosition(out point,target,target.Position.ToVec2()-p.Position.ToVec2());
                        if(!Away(p.Position,target.Position,point) || !point.IsValid())
                        {note="未寻得可避敌的陆路。";return false;}
                        order.Destination=PointKey(point);reply="已奉命绕开眼前敌军。";
                    }
                }
                if(!Issue(p,order,target,gate,point)){note="该部已有相同去向，或未能领命。";return false;}
                order.Own=n;note=reply;return true;
            }
            catch(Exception e){TaleWorlds.Library.Debug.Print("[YiGuMuster] field order: "+e);return false;}
        }

        private static bool InFight(MobileParty p,March54 o)
        {
            if(!Pursuit(o.Action) || p.Party.Side==BattleSideEnum.None || String.IsNullOrEmpty(o.Target))return false;
            var other=p.MapEvent.GetMapEventSide(p.Party.OpponentSide);
            return other!=null && other.Parties.Any(x=>x!=null && x.Party!=null && x.Party.IsMobile &&
                Key(x.Party.MobileParty)==o.Target && (o.Action==Chase || !String.IsNullOrEmpty(o.Destination) &&
                BattleId(x.Party.MobileParty)==o.Destination));
        }
        internal static int Status(March54 order,out string note)
        {
            note="未能核实原部去向。";
            try
            {
                var p=Find(order);
                if(p==null){note="原部已换将、解散或调离本家。";return 2;}
                int action=order.Action;
                if(p.MapEvent!=null)
                {
                    if(InFight(p,order)){note="已与所报敌军接战，胜负待报。";return 1;}
                    note="途中另遇战事。";return 3;
                }
                if((action==Evade || action==Rest) && p.CurrentSettlement!=null &&
                    GateKey(p.CurrentSettlement)==order.Destination && p.CurrentSettlement.MapFaction==p.MapFaction)
                {note="已抵"+Intake.Text(p.CurrentSettlement.Name)+"。";return 1;}
                if(!Free(p)){note="该部另有军务，行令中断。";return 2;}
                if(action==Evade && (p.DefaultBehavior==AiBehavior.Hold || Matches(p,order)) &&
                    Reached(p.Position,order.Destination))
                {note="已抵避敌地点。";return 1;}
                if(!Matches(p,order)){note="该部已自行改道。";return 2;}
                if(Pursuit(action))
                {
                    var enemy=FieldScan53.Contact54(p,order.Target);
                    if(enemy==null || enemy!=p.TargetParty)
                    {note="原敌已离开视野。";return 4;}
                    if(!CanJoin(p,enemy,order)){note="战局已变，原令中止。";return 2;}
                }
                else if(action==Return)
                {
                    float distance;
                    if(!Rally(p,out distance)){note="主队已无法会合。";return 2;}
                    if(distance<=3f){note="已抵主队附近。";return 1;}
                }
                else if(p.DefaultBehavior==AiBehavior.GoToSettlement && !Safe(p,p.TargetSettlement))
                {note="原定城池已无法接应。";return 2;}
                note="正在奉命行军。";return 0;
            }
            catch(Exception){return 2;}
        }
        private static bool Release(MobileParty p,March54 order)
        {
            if(!Matches(p,order))return false;
            var current=p.ShortTermBehavior;
            if(current==AiBehavior.GoToSettlement && p.ShortTermTargetSettlement!=p.TargetSettlement)return false;
            if(!Relief53.CanRedirect(current,AiBehavior.None) &&
                !(current==AiBehavior.EngageParty && Pursuit(order.Action) && p.ShortTermTargetParty==p.TargetParty) &&
                !(current==AiBehavior.EscortParty && order.Action==Return && p.ShortTermTargetParty==p.TargetParty))
                return false;
            p.SetMoveModeHold();
            p.Ai.RethinkAtNextHourlyTick=true;
            return p.DefaultBehavior==AiBehavior.Hold;
        }
        internal static bool Cancel(March54 order)
        {
            try
            {
                if(!CanWrite())return false;
                var p=Find(order);
                return Free(p) && Release(p,order);
            }
            catch(Exception){return false;}
        }
    }
}
