using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace YiGuMuster
{
    // A relief order is one vanilla AI decision. The lord can evade a threat,
    // change course or decline to fight. Checking a reply never reissues it.
    internal static class Relief53
    {
        internal sealed class Option
        {
            internal string Id,Name,Detail;
            internal float Distance;
        }

        private static bool Ours(Settlement site)
        {
            return site!=null && site.IsFortification && site.Town!=null && Campaign.Current!=null &&
                Clan.PlayerClan!=null && site.OwnerClan==Clan.PlayerClan && Hero.MainHero!=null &&
                site.MapFaction!=null && site.MapFaction==Hero.MainHero.MapFaction;
        }
        private static bool UnderAttack(Settlement site)
        {
            return site.IsUnderSiege && site.SiegeEvent.BesiegedSettlement==site &&
                site.SiegeEvent.BesiegerCamp!=null && !site.SiegeEvent.ReadyToBeRemoved;
        }

        // Both random values are native save fields. Recreating a party with
        // the same StringId or replacing a commander invalidates the old order.
        internal static string Identity(MobileParty p,Hero hero)
        {
            string key=HeroBinding.Key(hero);
            if(key==null || p==null || p.Party==null || String.IsNullOrWhiteSpace(p.StringId) || p.RandomValue<=0)return null;
            var inv=CultureInfo.InvariantCulture;
            string id=p.RandomValue.ToString(inv)+"/"+p.StringId.Length.ToString(inv)+"/"+p.StringId+"/"+key;
            return id.Length<=512 && !id.Any(Char.IsControl)?id:null;
        }
        private static string PartyKey(MobileParty p)
        {
            if(p==null || p==MobileParty.MainParty || !p.IsActive || !p.IsLordParty ||
                p.ActualClan!=Clan.PlayerClan || p.Party==null || p.MapFaction!=Hero.MainHero.MapFaction)return null;
            var leader=p.LeaderHero;
            if(leader==null || leader==Hero.MainHero || leader.CompanionOf!=Clan.PlayerClan ||
                !leader.IsAlive || leader.IsDisabled || leader.IsPrisoner || leader.PartyBelongedTo!=p)return null;
            return Identity(p,leader);
        }
        private static MobileParty Find(string id)
        {
            if(String.IsNullOrWhiteSpace(id))return null;
            MobileParty found=null;
            foreach(var p in MobileParty.AllLordParties)
            {
                if(PartyKey(p)!=id)continue;
                if(found!=null)return null;
                found=p;
            }
            return found;
        }

        internal static bool Available(MobileParty p)
        {
            return p!=null && p.Party!=null && p.Army==null && p.AttachedTo==null &&
                (p.AttachedParties==null || p.AttachedParties.Count==0) &&
                p.MapEvent==null && p.BesiegerCamp==null && !p.IsDisbanding &&
                !p.IsCurrentlyUsedByAQuest && !p.IsDisorganized && !p.IsCurrentlyAtSea &&
                !p.IsInRaftState && !p.IsTransitionInProgress && !p.StartTransitionNextFrameToExitFromPort &&
                p.HasLandNavigationCapability && p.Ai!=null && !p.Ai.IsDisabled && !p.Ai.DoNotMakeNewDecisions &&
                (p.CurrentSettlement==null || !p.CurrentSettlement.IsUnderSiege) &&
                p.LeaderHero!=null && !p.LeaderHero.IsWounded && p.MemberRoster!=null && p.Party.NumberOfHealthyMembers>1;
        }
        internal static bool CanRedirect(AiBehavior goal,AiBehavior immediate)
        {
            if(MobileParty.IsFleeBehavior(immediate) || immediate==AiBehavior.EngageParty)return false;
            return goal==AiBehavior.Hold || goal==AiBehavior.None || goal==AiBehavior.GoToSettlement ||
                goal==AiBehavior.GoToPoint || goal==AiBehavior.PatrolAroundPoint;
        }
        private static float Route(MobileParty p,Settlement site)
        {
            float ratio;
            return Campaign.Current.Models.MapDistanceModel.GetDistance(p,site,false,MobileParty.NavigationType.Default,out ratio);
        }
        private static Option Inspect(MobileParty p,Settlement site,string id)
        {
            if(id==null || !Available(p) || !CanRedirect(p.DefaultBehavior,p.ShortTermBehavior) ||
                p.CurrentSettlement==site || !site.SiegeEvent.CanPartyJoinSide(p.Party,TaleWorlds.Core.BattleSideEnum.Defender))return null;
            float distance=Route(p,site);
            if(!(distance>=0 && distance<=96000f))return null;
            int ready=p.Party.NumberOfHealthyMembers;
            // The same nominal land speed as roster transfers. Routing and
            // engagements remain entirely under the game's control.
            int hours=Math.Max(1,(int)Math.Ceiling(distance/4.0));
            return new Option{Id=id,Name=Intake.Text(p.LeaderHero.Name)+"所部",Distance=distance,
                Detail="可战 "+ready+" 人    陆路约 "+(hours<24?hours+" 小时":Math.Ceiling(hours/24.0)+" 日")};
        }
        internal static IEnumerable<Option> Options(Settlement s)
        {
            var rows=new List<Option>();
            try
            {
                if(!Ours(s) || !UnderAttack(s))return rows;
                foreach(var p in MobileParty.AllLordParties)
                {
                    try
                    {
                        var row=Inspect(p,s,PartyKey(p));
                        if(row!=null)rows.Add(row);
                    }
                    catch(Exception){ /* A transitioning or incomplete party is not a dispatch target. */ }
                }
            }
            catch(Exception){return new Option[0];}
            return rows.GroupBy(x=>x.Id).Where(g=>g.Count()==1).Select(g=>g.First()).OrderBy(x=>x.Distance)
                .ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
        }

        private static bool March(MobileParty p,Settlement site)
        {
            SetPartyAiAction.GetActionForDefendingSettlement(p,site,MobileParty.NavigationType.Default,false,false);
            return p.DefaultBehavior==AiBehavior.DefendSettlement && p.TargetSettlement==site && !p.IsTargetingPort;
        }
        internal static bool Send(Settlement s,string id,out string note)
        {
            note="军情有变，未调援军。";
            try
            {
                if(!Ours(s) || !UnderAttack(s) || Hero.MainHero.IsPrisoner ||
                    (Campaign.Current.SaveHandler!=null && Campaign.Current.SaveHandler.IsSaving))return false;
                var p=Find(id);
                if(p==null){note="原部已换将、解散或调离本家。";return false;}
                var row=Inspect(p,s,id);
                if(row==null){note="该部已另有军务，或无陆路可达。";return false;}
                int ready=p.Party.NumberOfHealthyMembers;
                note="驰援军令未获核实。";
                if(!March(p,s))return false;
                note=row.Name+"已奉命驰援，共 "+ready+" 人可战。";
                return true;
            }
            catch(Exception e){TaleWorlds.Library.Debug.Print("[YiGuMuster] relief: "+e);return false;}
        }

        private static bool InBattle(MobileParty p,Settlement site)
        {
            var battle=p.MapEvent;
            if(battle==null)return false;
            if(battle.MapEventSettlement==site && (battle.IsSiegeAssault || battle.IsSallyOut || battle.IsSiegeOutside))
                return true;
            // A relief fight may be a field battle with no MapEventSettlement.
            // Only the opposing side's actual besiegers count.
            if(p.Party.MapEventSide==null || !site.IsUnderSiege)return false;
            var opposite=battle.GetMapEventSide(p.Party.OpponentSide);
            return opposite!=null && opposite.Parties.Any(x=>x.Party!=null && x.Party.IsMobile &&
                x.Party.MobileParty!=null && x.Party.MobileParty.BesiegedSettlement==site);
        }
        internal static int Status(Settlement s,string id,out string note)
        {
            note="援军去向未能核实。";
            try
            {
                if(!Ours(s)){note="城池已非本家所辖，驰援中止。";return 2;}
                var p=Find(id);
                if(p==null){note="原部已换将、解散或调离本家。";return 2;}
                string name=Intake.Text(p.LeaderHero.Name)+"所部";
                if(p.CurrentSettlement==s){note=name+"已入城。";return 1;}
                if(InBattle(p,s)){note=name+"已投入解围战。";return 1;}
                if(!UnderAttack(s)){note="围城已止，未见援军入城。";return 2;}
                if(p.MapEvent!=null){note=name+"途中遭遇别战，驰援中断。";return 2;}
                if(!Available(p) || p.TargetSettlement!=s || p.DefaultBehavior!=AiBehavior.DefendSettlement ||
                    p.IsTargetingPort)
                {note=name+"已改道或无法继续驰援。";return 2;}
                if(p.CurrentSettlement==null && p.Position.DistanceSquared(s.GatePosition)<=4f)
                {
                    float left=Route(p,s);
                    if(left>=0f && left<=2f){note=name+"已抵城下，尚未入城。";return 1;}
                }
                note=name+"正奉命驰援。";return 0;
            }
            catch(Exception){return 2;}
        }
    }
}
