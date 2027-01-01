using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

namespace YiGuMuster
{
    // Transient sightings only. Do not update player fog, inspect AI targets
    // or enumerate the entire party/settlement lists to draw conclusions.
    internal static class FieldScan53
    {
        private sealed class Point
        {
            internal IFaction Side;
            internal CampaignVec2 Origin;
            internal float Squared;
            internal string From;
            internal int Own;
            internal bool Sea;
        }
        private static string Short(string text,int limit)
        {
            string value=Intake.Clean(text).Replace("<","").Replace(">","").Replace("{","").Replace("}","");
            return value.Length<=limit?value:value.Substring(0,Char.IsHighSurrogate(value[limit-1])?limit-1:limit);
        }
        private static int Soldiers(MobileParty p)
        {
            if(p==null || !p.IsActive || p.Party==null || p.MemberRoster==null)return 0;
            int n=Math.Max(0,p.Party.NumberOfHealthyMembers);
            // Attached parties move as one map marker. Outlying parties that
            // happen to belong to the same army are separate observations.
            if(p.AttachedParties!=null)foreach(var other in p.AttachedParties)
                if(other!=null && other!=p && other.IsActive && other.AttachedTo==p &&
                    other.Party!=null && other.MemberRoster!=null && other.CurrentSettlement==null)
                    n+=Math.Max(0,other.Party.NumberOfHealthyMembers);
            return n;
        }
        private static Point Observe(Eye53 eye)
        {
            var fort=eye.Fort;
            if(fort!=null && (fort.Town==null || fort.IsUnderSiege))return null;
            var party=eye.Party;
            if(party==null && (fort==null || eye.Leader==null))return null;
            if(party!=null && (party.MapEvent!=null && party.MapEvent.IsPlayerMapEvent ||
                party.AttachedParties!=null && party.AttachedParties.Contains(MobileParty.MainParty)))return null;
            var point=new Point{Origin=fort==null?party.Position:fort.GatePosition,
                Side=fort==null?party.MapFaction:fort.MapFaction,Own=Soldiers(party),
                Sea=fort==null && party.IsCurrentlyAtSea,From=Short(eye.Office,5)+Short(eye.Name,10)};
            if(point.Side==null || !point.Origin.IsNonZero() || !point.Origin.ToVec2().IsValid)return null;
            var model=Campaign.Current.Models.MapVisibilityModel;
            // A governor without a garrison gets only the local day/night base.
            float radius=party==null?model.GetPartySeeingRangeBase(null):party.SeeingRange;
            radius=Math.Min(radius,model.MaximumSeeingRange());
            if(!(radius>0) || Single.IsInfinity(radius))return null;
            point.Squared=radius*radius;
            return point;
        }
        private static bool Seen(Point point,MobileParty p,float d2)
        {
            if(!(d2>=0 && d2<point.Squared) || !p.Position.IsNonZero() || !p.Position.ToVec2().IsValid)return false;
            // Same terrain and size penalty as the campaign map; IsVisible and
            // IsSpotted are the player's flags, not this observer's visibility.
            float ratio=Campaign.Current.Models.MapVisibilityModel.GetPartySpottingRatioForMainPartySeeingRange(p);
            return ratio>0 && d2<=point.Squared*ratio*ratio;
        }
        private static string Nearby(CampaignVec2 where,bool sea)
        {
            var area=Settlement.StartFindingLocatablesAroundPosition(where.ToVec2(),14f);
            Settlement site,best=null;float sq=196f;
            while((site=Settlement.FindNextLocatable(ref area))!=null)
            {
                if(!site.IsVisible || !site.IsActive || !site.IsVillage && !site.IsFortification)continue;
                float d2=where.DistanceSquared(site.Position);
                if(d2<sq){best=site;sq=d2;}
            }
            string name=best==null?"":Short(Intake.Text(best.Name),12);
            return name==""?(sea?"海上":"郊野"):name+(sea?"近海":"附近");
        }
        private static bool AllyEngaged(Point point,MobileParty enemy,MapEvent battle,out string allyName)
        {
            allyName="";
            if(battle==null || !battle.IsFieldBattle || enemy.Party.Side==BattleSideEnum.None)return false;
            var other=battle.GetMapEventSide(battle.GetOtherSide(enemy.Party.Side));
            if(other==null || other.Parties==null)return false;
            bool engaged=false;
            foreach(var entry in other.Parties)
            {
                var t=entry==null?null:entry.Party;
                if(t==null || !t.IsMobile || t.MapFaction!=point.Side)continue;
                var ally=t.MobileParty;
                if(ally==null || !ally.IsActive || ally.CurrentSettlement!=null || ally.IsCurrentlyAtSea!=point.Sea ||
                    !Seen(point,ally,point.Origin.DistanceSquared(ally.Position)))continue;
                engaged=true;
                if(!ally.IsLordParty || ally.LeaderHero==null || ally.AttachedTo!=null)continue;
                allyName=Short(Intake.Text(ally.LeaderHero.Name),10);
                if(allyName!="")break;
            }
            return engaged;
        }
        private static Finding53 Sight(Point point,MobileParty p,out object incident)
        {
            incident=null;
            if(!p.IsActive || p.IsMainParty || p.IsDisbanding || p.IsCurrentlyUsedByAQuest ||
                p.CurrentSettlement!=null || p.AttachedTo!=null || p.IsGarrison || p.IsMilitia ||
                p.IsVillager || p.IsCaravan || p.IsInRaftState || p.IsTransitionInProgress ||
                p.IsCurrentlyAtSea!=point.Sea || p.Party==null || p.MemberRoster==null ||
                String.IsNullOrWhiteSpace(p.StringId) || p.StringId.Length>300 || p.StringId.Any(Char.IsControl))return null;
            var battle=p.MapEvent;
            if(battle!=null && (battle.IsPlayerMapEvent || battle.IsFinalized || battle.IsHideoutBattle))return null;
            var faction=p.MapFaction;
            if(faction==null || faction==point.Side || !point.Side.IsAtWarWith(faction))return null;
            float d2=point.Origin.DistanceSquared(p.Position);
            if(!Seen(point,p,d2))return null;
            var siege=p.BesiegedSettlement;
            var site=battle==null?null:battle.MapEventSettlement;
            var fort=siege ?? (site!=null && (battle.IsSiegeAssault || battle.IsSallyOut ||
                battle.IsSiegeOutside || battle.IsBlockade || battle.IsBlockadeSallyOut)?site:null);
            if(fort!=null && (fort.OwnerClan==Clan.PlayerClan || fort==MobileParty.MainParty.CurrentSettlement ||
                fort.SiegeEvent!=null && fort.SiegeEvent==MobileParty.MainParty.SiegeEvent))return null;
            int n=Soldiers(p);
            if(n<=0)return null;
            var leader=p.LeaderHero;
            string name=leader==null?"":Short(Intake.Text(leader.Name),10);
            bool general=p.IsLordParty && name!="";
            string unit=general?name+"所部":p.IsBandit?"贼众":"敌军";
            int granularity=n<50?5:n<200?10:n<1000?50:100;
            int size=Math.Max(1,(n+granularity/2)/granularity)*granularity;
            var found=new Finding53{Id=p.RandomValue.ToString(CultureInfo.InvariantCulture)+"/"+p.StringId,
                From=point.From,Own=point.Own,Size=size};
            string strength=n<5?"不足五人":"约"+size+"人";
            string opening=unit+strength+"，";
            if(battle!=null && battle.IsRaid && site!=null && site.IsVillage &&
                p.Party.Side==BattleSideEnum.Attacker && point.Origin.DistanceSquared(site.Position)<=point.Squared)
            {
                incident=battle;found.Area=Short(Intake.Text(site.Name),12);
                found.Kind=4;found.Rank=site.MapFaction==point.Side?3:2;found.Subject="村庄遇袭";
                found.Body=opening+"正在劫掠"+found.Area+"，村民危急。";
            }
            else if(siege!=null && siege.IsFortification && siege.IsUnderSiege &&
                point.Origin.DistanceSquared(siege.GatePosition)<=point.Squared)
            {
                incident=siege;found.Area=Short(Intake.Text(siege.Name),12);
                found.Kind=5;found.Rank=siege.MapFaction==point.Side?3:2;found.Subject="邻城被围";
                found.Body=opening+"已列阵"+found.Area+"城下。所报仅为眼前一部。";
            }
            else
            {
                string allyName;
                bool ally=AllyEngaged(point,p,battle,out allyName);
                bool host=n>=200 || p.AttachedParties!=null && p.AttachedParties.Count!=0;
                bool near=battle==null && p.IsMoving && n>=100 && point.Own>0 && n>=2L*point.Own &&
                    d2<=point.Squared*.25f && TaleWorlds.Library.Vec2.DotProduct(
                        point.Origin.ToVec2()-p.Position.ToVec2(),p.Bearing)>0f;
                if(!ally && !general && !host && !near)return null;
                found.Area=Nearby(p.Position,point.Sea);
                if(ally)
                {
                    incident=battle;found.Kind=3;found.Rank=3;found.Subject="友军接战";
                    found.Body=opening+"正与"+(allyName==""?"我方人马":"我军"+allyName+"所部")+"交战，战况尚无定论。";
                }
                else if(near)
                {
                    found.Kind=6;found.Rank=3;found.Subject="强敌逼近";
                    found.Body=opening+"正朝我处而来，人数至少是我部两倍。";
                }
                else
                {
                    found.Kind=host?2:1;found.Rank=host?2:1;found.Subject=host?"大股敌军":"发现敌将";
                    found.Body=opening+(battle!=null?"正与人交锋。":p.IsMoving?"正行军过境。":"暂驻此地。");
                }
            }
            return found.Area==""?null:found;
        }
        // Recheck with this party's own eyes. Neither a second witness nor a stale
        // map position can keep a chase alive through fog of war.
        internal static MobileParty Contact54(MobileParty observer,string target)
        {
            if(observer==null || observer.CurrentSettlement!=null || String.IsNullOrEmpty(target))return null;
            try
            {
                var point=Observe(new Eye53{Party=observer});
                if(point==null)return null;
                var query=MobileParty.StartFindingLocatablesAroundPosition(point.Origin.ToVec2(),(float)Math.Sqrt(point.Squared));
                MobileParty p;
                while((p=MobileParty.FindNextLocatable(ref query))!=null)
                {
                    if(p==observer || p.Party==null || p.RandomValue<=0 ||
                        p.RandomValue.ToString(CultureInfo.InvariantCulture)+"/"+p.StringId!=target)continue;
                    object incident;
                    var seen=Sight(point,p,out incident);
                    if(seen!=null && seen.Id==target)return p;
                }
            }
            catch(Exception){ }
            return null;
        }
        internal static List<Finding53> Scan(Book book,List<Finding53> threats=null)
        {
            var sightings=new Dictionary<object,Finding53>();
            foreach(var officer in Eye53.List(book))
            {
                try
                {
                    if(officer.Fort==null && officer.Party!=null && officer.Party.MapEvent!=null)continue;
                    var point=Observe(officer);
                    if(point==null)continue;
                    var query=MobileParty.StartFindingLocatablesAroundPosition(point.Origin.ToVec2(),(float)Math.Sqrt(point.Squared));
                    MobileParty p;
                    while((p=MobileParty.FindNextLocatable(ref query))!=null)
                    {
                        try
                        {
                            object incident;var f=Sight(point,p,out incident);
                            if(f==null)continue;
                            if(officer.Fort==null && officer.Party!=null && officer.Party.Army==null &&
                                officer.Id.StartsWith("p/",StringComparison.Ordinal) && p.RandomValue>0)
                            {
                                f.Party=officer.Id.Substring(2);
                                if(f.Kind==3 || f.Kind==4)f.Battle=FieldActions54.BattleId(p)??"";
                                if(f.Kind==6 && threats!=null)threats.Add(f);
                            }
                            // Report a single commander's visible column at each
                            // engagement, never the unseen total of the siege.
                            object key=incident??p;Finding53 previous;
                            if(!sightings.TryGetValue(key,out previous) || previous.Rank<f.Rank ||
                                previous.Rank==f.Rank && (previous.Size<f.Size ||
                                previous.Size==f.Size && previous.Party=="" && f.Party!=""))sightings[key]=f;
                        }
                        catch(Exception){ /* Ignore a party being retired or missing terrain data. */ }
                    }
                }
                catch(Exception){ /* A post with no valid local sight cannot report. */ }
            }
            return sightings.Values.ToList();
        }
    }
}
