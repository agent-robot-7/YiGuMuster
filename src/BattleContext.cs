using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using Kind = TaleWorlds.CampaignSystem.MapEvents.MapEvent.BattleTypes;
using Side = TaleWorlds.Core.BattleSideEnum;

namespace YiGuMuster
{
    // Capture the combatant's own perspective. A companion in a separate
    // party can fight in a battle where PlayerSide is None.
    internal sealed partial class BattleContext
    {
        private Kind kind;
        private Side side=Side.None;
        private bool naval,ambush,reinforced,near;
        private string enemy="",location="";
        private Target target;
        private Settlement initialSite;
        internal bool DefendingFort { get {return !ambush && kind==Kind.Siege && side==Side.Defender;} }

        internal enum Target { None, Caravan, Villagers, RescueVillage, RaidVillage, ContestedVillage }

        private static string Name(TextObject name)
        {
            if(name==null)return "";
            string s=name.ToString().Replace('\r',' ').Replace('\n',' ').Trim();
            if(s.Length<=20)return s;
            int i=Char.IsHighSurrogate(s[18])?18:19;
            return s.Substring(0,i)+"…";
        }

        // A field battle can be associated with a nearby village even if
        // nobody is raiding it. Never turn proximity into a siege or raid.
        internal static string Nearest(CampaignVec2 at)
        {
            if(Campaign.Current==null || !at.IsNonZero() || !at.ToVec2().IsValid)return "";
            Settlement best=null;
            float distance=Single.MaxValue;
            var sites=Settlement.All;
            if(sites==null)return "";
            foreach(var s in sites)
            {
                if(s==null || !s.IsVisible || (!s.IsFortification && !s.IsVillage))continue;
                float d=at.DistanceSquared(s.Position);
                if(d>=0 && d<distance){best=s; distance=d;}
            }
            return best==null?"":Name(best.Name);
        }

        private static bool Includes(MapEventSide group,PartyBase party)
        {
            if(party==null || group==null)return false;
            if(group.LeaderParty==party)return true;
            if(group.Parties!=null)
                foreach(var e in group.Parties)if(e!=null && e.Party==party)return true;
            return false;
        }

        private static string Opponent(PartyBase party)
        {
            if(party==null)return "";
            if(party.LeaderHero!=null)
            {
                string commander=Name(party.LeaderHero.Name);
                if(commander.Length>0)return commander;
            }
            if(!party.IsSettlement)return Name(party.Name);
            if(party.Settlement.IsHideout)return "匪众";
            string faction=party.MapFaction==null?"":Name(party.MapFaction.Name);
            return faction+(party.Settlement.IsVillage?"民兵":"守军");
        }

        internal static BattleContext Capture(MapEvent battle,PartyBase party)
        {
            var c=new BattleContext();
            if(battle==null)return c;
            c.kind=battle.EventType;
            c.ambush=battle.IsSiegeAmbush;
            c.naval=battle.IsNavalMapEvent && battle.Position.IsNonZero();
            c.initialSite=battle.MapEventSettlement;
            c.near=battle.IsFieldBattle;
            // Names and positions are best effort. An unavailable party name
            // must never prevent posting a death or a kill to the ledger.
            try
            {
                var atk=battle.AttackerSide;
                var def=battle.DefenderSide;
                if(party!=null && party.MapEvent==battle)c.side=party.Side;
                if(c.side==Side.None)
                    c.side=Includes(atk,party)?Side.Attacker:Includes(def,party)?Side.Defender:Side.None;

                if(c.initialSite==null && (battle.IsSiegeOutside || battle.IsSallyOut || c.ambush ||
                    battle.IsSiegeAssault || battle.IsBlockade || battle.IsBlockadeSallyOut))
                {
                    foreach(var team in new[]{def,atk})
                    {
                        if(team==null || team.LeaderParty==null)continue;
                        var leader=team.LeaderParty;
                        c.initialSite=leader.Settlement;
                        if(c.initialSite==null && leader.IsMobile)
                            c.initialSite=leader.MobileParty.BesiegedSettlement;
                        if(c.initialSite!=null)break;
                    }
                }
                if(c.side!=Side.None && atk!=null && def!=null)
                {
                    var ours=c.side==Side.Attacker?atk:def;
                    var other=c.side==Side.Attacker?def:atk;
                    c.reinforced=ours.LeaderParty!=null && ours.LeaderParty!=party &&
                        (ours.TroopCasualties>0 || other.TroopCasualties>0 ||
                         ours.ShipCasualties>0 || other.ShipCasualties>0 ||
                         (battle.WonRounds!=null && battle.WonRounds.Count>0));
                    var protectedParty=def.LeaderParty;
                    if(battle.IsFieldBattle && protectedParty!=null && protectedParty.IsMobile)
                    {
                        if(protectedParty.MobileParty.IsCaravan)c.target=Target.Caravan;
                        else if(protectedParty.MobileParty.IsVillager)c.target=Target.Villagers;
                    }
                    c.enemy=Opponent(other.LeaderParty);
                    c.enemyId=other.LeaderParty==null || other.LeaderParty.LeaderHero==null?"":other.LeaderParty.LeaderHero.StringId;
                    c.ourCommander=ours.LeaderParty==null?"":Opponent(ours.LeaderParty);
                    // A settlement can head the defender roster even when a
                    // named commander and multiple field parties defend it.
                    if(other.LeaderParty!=null && other.Parties!=null && other.Parties.Count>1 &&
                        Campaign.Current!=null && Campaign.Current.Models!=null)
                    {
                        var model=Campaign.Current.Models.EncounterModel;
                        var foe=c.side==Side.Attacker?Side.Defender:Side.Attacker;
                        var commander=model==null?null:model.GetLeaderOfMapEvent(battle,foe);
                        string name=commander==null?"":Name(commander.Name);
                        if(name.Length>0){c.enemy=name;c.enemyId=commander.StringId;}
                    }
                    if(ours.LeaderParty!=null && ours.Parties!=null && ours.Parties.Count>1 &&
                        Campaign.Current!=null && Campaign.Current.Models!=null)
                    {
                        var model=Campaign.Current.Models.EncounterModel;
                        var commander=model==null?null:model.GetLeaderOfMapEvent(battle,c.side);
                        if(commander!=null)c.ourCommander=Name(commander.Name);
                    }
                }
            }
            catch(Exception e){TaleWorlds.Library.Debug.Print("[YiGuMuster] Battle sides: "+e.Message);}
            try
            {
                if(c.initialSite!=null)c.location=Name(c.initialSite.Name);
                if(c.location.Length==0)
                {
                    c.location=Nearest(battle.Position);
                    c.near=true;
                }
            }
            catch(Exception e){TaleWorlds.Library.Debug.Print("[YiGuMuster] Battle site: "+e.Message);}
            return c;
        }

        // Some raids are finalized, then restarted as field battles with a
        // settlement override *after* MapEventStarted. Either side may now be
        // the attacker. Match the original raider instead of guessing.
        private Target FieldTarget(MapEvent battle,Settlement site)
        {
            if(battle==null || kind!=Kind.FieldBattle || site==null || !site.IsVillage ||
               (!battle.WasEverInLootingPhase && site==initialSite))return target;
            var raider=site.LastAttackerParty;
            if(raider!=null && side!=Side.None)
            {
                if(Includes(battle.GetMapEventSide(side),raider.Party))return Target.RaidVillage;
                if(Includes(battle.GetMapEventSide(side==Side.Attacker?Side.Defender:Side.Attacker),raider.Party))
                    return Target.RescueVillage;
            }
            return Target.ContestedVillage;
        }

        internal static string Action(Kind kind,Side side,bool ambush,bool naval,bool reinforced,Target target)
        {
            bool attack=side==Side.Attacker;
            bool unknown=side!=Side.Attacker && side!=Side.Defender;
            if(ambush)return unknown?"围城伏击战":attack?"出城袭营":"抵御袭营";
            switch(kind)
            {
                case Kind.Siege:return unknown?"城池攻防战":attack?"攻城战":"守城战";
                case Kind.SallyOut:return unknown?"城外突围战":attack?"出城突围":"拦截突围";
                case Kind.SiegeOutside:return unknown?"城外会战":attack?"驰援解围":"阻击援军";
                case Kind.BlockadeBattle:return unknown?"港口封锁战":attack?"驰援港口":"封锁港口";
                case Kind.BlockadeSallyOutBattle:return unknown?"港口突围战":attack?"出港突围":"拦截出港";
                case Kind.Raid:return unknown?"村落争夺战":attack?"劫掠村庄":"守村御敌";
                case Kind.IsForcingVolunteers:return unknown?"征兵冲突":attack?"强征兵员":"抵御强征";
                case Kind.IsForcingSupplies:return unknown?"征粮冲突":attack?"强征物资":"保卫物资";
                case Kind.Hideout:return unknown?"匪巢交战":attack?"清剿匪巢":"防守据点";
                case Kind.FieldBattle:
                    if(target==Target.RaidVillage)return "劫掠村庄";
                    if(target==Target.RescueVillage)return "驰援村庄";
                    if(target==Target.ContestedVillage)return "村落争夺战";
                    if(target==Target.Caravan)return unknown?"商队遇袭":attack?"截击商队":"救援商队";
                    if(target==Target.Villagers)return unknown?"村民遇袭":attack?"袭击村民":"救援村民";
                    if(naval)return unknown?"水战":attack?"水上进击":"水上迎敌";
                    if(reinforced)return "驰援友军";
                    return unknown?"野外遭遇战":attack?"野战进击":"迎击敌袭";
                default:return "遭遇战";
            }
        }

        internal static string Outcome(BattleState state,Side side,Side retreat)
        {
            if(state==BattleState.DefenderPullBack)return "守军后撤";
            if(side==Side.Attacker || side==Side.Defender)
            {
                if(state==BattleState.AttackerVictory || state==BattleState.DefenderVictory)
                    return (state==BattleState.AttackerVictory)==(side==Side.Attacker)?"胜利":"战败";
                if(retreat==Side.Attacker || retreat==Side.Defender)
                    return retreat==side?"我方撤退":"敌军撤退";
            }
            return "胜负未明";
        }

        internal string Describe(MapEvent battle,bool live,bool simulated,BattleContext withdrawn=null)
        {
            string place=location;
            Target objective=target;
            if(battle!=null)
            {
                try
                {
                    var site=battle.MapEventSettlement;
                    if(site!=null && site!=initialSite)
                    {
                        string revised=Name(site.Name);
                        if(revised.Length>0)place=revised;
                    }
                    objective=FieldTarget(battle,site);
                }
                catch(Exception e){TaleWorlds.Library.Debug.Print("[YiGuMuster] Battle detail: "+e.Message);}
                simulated|=battle.IsPlayerSimulation;
            }
            string label=Action(kind,side,ambush,naval,reinforced,objective);
            bool village=objective==Target.RescueVillage || objective==Target.ContestedVillage ||
                objective==Target.RaidVillage;
            if(place.Length!=0)label=place+(near && !village?"附近":"")+" · "+label;
            if(enemy.Length!=0)label+=" · 对阵"+enemy;
            // The native mission can confirm a player retreat while the map
            // event still has neither a winner nor a retreating side. Never
            // overwrite a campaign decision or infer from casualties alone.
            if(live && battle!=null && battle.BattleState==BattleState.None &&
                battle.RetreatingSide==Side.None && withdrawn!=null &&
                (withdrawn==this || (side!=Side.None && withdrawn.side==side)))
                label+=" · 我方撤退";
            else label+=" · "+Outcome(battle==null?BattleState.None:battle.BattleState,side,
                battle!=null && battle.EndedByRetreat?battle.RetreatingSide:Side.None);
            if(simulated)label+=live?" · 实战兼自动":" · 自动战斗";
            return label;
        }
    }
}
