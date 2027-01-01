using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace YiGuMuster
{
    internal static class CombatHooks
    {
        private static void Log(Exception error)
        {
            Debug.Print("[YiGuMuster] Combat: " + error);
        }

        internal static bool Opposed(BattleSideEnum a, BattleSideEnum b)
        {
            return (a == BattleSideEnum.Attacker && b == BattleSideEnum.Defender)
                || (a == BattleSideEnum.Defender && b == BattleSideEnum.Attacker);
        }

        private static HarmonyMethod Hook(string name)
        {
            return new HarmonyMethod(typeof(CombatHooks).GetMethod(name,
                BindingFlags.Static | BindingFlags.NonPublic));
        }

        internal static bool Install(Harmony h)
        {
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                MethodInfo simulate = typeof(MapEvent).GetMethod("SimulateSingleTroopHit", flags);
                MethodInfo killed = typeof(MapEventParty).GetMethod("OnTroopKilled", flags);
                MethodInfo score = typeof(MapEventParty).GetMethod("OnTroopScoreHit", flags);
                if (simulate == null || killed == null || score == null)
                    throw new MissingMethodException("Missing campaign simulation callbacks");
                h.Patch(killed, postfix: Hook("Killed"));
                h.Patch(score, postfix: Hook("Scored"));
                h.Patch(simulate, prefix: Hook("Begin"), finalizer: Hook("Finish"));
                return true;
            }
            catch (Exception e) { Log(e); return false; }
        }

        // A simulated fatal hit may only knock someone unconscious. Match the score
        // with an enemy death inside this exact hit, even if simulations nest.
        private struct Strike
        {
            internal MapEvent Battle;
            internal BattleSideEnum Attacker;
            internal PartyBase Source;
            internal CharacterObject Dead, Killer;
            internal string Officer;
            internal ColumnBattle AttackingColumn, DefendingColumn;
            internal int AttackerSeed, VictimSeed;
        }

        [ThreadStatic] private static Strike current;

        private static void Begin(MapEvent __instance, BattleSideEnum __0, out Strike __state)
        {
            __state = current;
            current = default(Strike);
            try
            {
                if (MusterBehavior.Live == null || Campaign.Current == null ||
                    __instance.IsFinalized || !MusterBehavior.Live.Simulating(__instance)) return;
                current.Battle = __instance;
                current.Attacker = __0;
            }
            catch (Exception e) { Log(e); }
        }

        private static void Killed(MapEventParty __instance, UniqueTroopDescriptor __0)
        {
            if (current.Battle == null) return;
            try
            {
                PartyBase enemy = __instance.Party;
                if (enemy != null && enemy.MapEvent == current.Battle &&
                    Opposed(current.Attacker, enemy.Side) &&
                    __instance.GetTroopState(__0) == RosterTroopState.Killed)
                {
                    current.Dead = __instance.GetTroop(__0);
                    var owner=MusterBehavior.Live;
                    if(owner!=null && MusterBehavior.Regular(current.Dead))
                    {
                        current.DefendingColumn=owner.ColumnFor(current.Battle,enemy);
                        current.VictimSeed=__0.UniqueSeed;
                    }
                }
            }
            catch (Exception e) { Log(e); }
        }

        internal static bool Confirmed(bool simulated,bool finishing,bool friendly,bool sameDeath,bool ourTroop)
        {
            return simulated && finishing && !friendly && sameDeath && ourTroop;
        }

        // ScoreHit's fatal flag also covers incapacitation. Only a confirmed
        // death increments the existing kill counter. Take the localized name
        // while the character still belongs to the mission or map event.
        internal static string OfficerName(CharacterObject origin,CharacterObject character)
        {
            try
            {
                var hero=(origin==null?null:origin.HeroObject)??(character==null?null:character.HeroObject);
                if(hero==null)return null;
                string name=Intake.Text(hero.Name);
                return String.IsNullOrWhiteSpace(name)?null:name.Replace('\r',' ').Replace('\n',' ').Trim();
            }
            catch(Exception e){Log(e);return null;}
        }

        private static void Scored(MapEventParty __instance, UniqueTroopDescriptor attackerTroopDesc,
            CharacterObject attackedTroop, bool isFatal, bool isTeamKill, bool isSimulatedHit)
        {
            if (current.Battle==null || !isSimulatedHit || isTeamKill) return;
            try
            {
                var owner=MusterBehavior.Live;
                var party=__instance.Party;
                if(owner==null || party==null || party.MapEvent!=current.Battle || party.Side!=current.Attacker)return;
                CharacterObject unit = __instance.GetTroop(attackerTroopDesc);
                if(attackedTroop!=null && attackedTroop.IsHero)owner.HeroHit(current.Battle,null,attackedTroop,false,true);
                if(unit!=null && unit.IsHero)owner.GeneralFought50(current.Battle,party,unit);
                bool named=owner.Tracked(unit)!=null;
                if(named)owner.HeroHit(current.Battle,party,unit,false,true);
                if(party!=PartyBase.MainParty && MusterBehavior.Regular(unit))
                {
                    current.AttackingColumn=owner.ColumnFor(current.Battle,party);
                    current.AttackerSeed=attackerTroopDesc.UniqueSeed;
                    if(current.AttackingColumn!=null)current.AttackingColumn.Act(unit.StringId,current.AttackerSeed);
                }
                bool ours=named || (party==PartyBase.MainParty && MusterBehavior.Regular(unit)) ||
                    current.AttackingColumn!=null || current.DefendingColumn!=null;
                if(!ours || !isFatal || attackedTroop==null)return;
                bool death=current.Dead!=null && attackedTroop==current.Dead;
                if(!death && (current.Dead!=null || !attackedTroop.IsHero || attackedTroop.HeroObject==null ||
                    !attackedTroop.HeroObject.IsWounded))return;
                string officer=OfficerName(attackedTroop,null);
                if(!Confirmed(isSimulatedHit,isFatal,isTeamKill,death,ours) && officer==null)return;
                current.Officer=officer;current.Killer=unit;current.Source=party;
            }
            catch (Exception e) { Log(e); }
        }

        // A void finalizer leaves the game's own exceptions untouched.
        private static void Finish(Strike __state, Exception __exception)
        {
            Strike hit = current;
            current = __state;
            if (__exception != null || hit.Killer == null || hit.Source==null) return;
            try
            {
                MusterBehavior owner = MusterBehavior.Live;
                if (owner == null || hit.Source.MapEvent!=hit.Battle)return;
                bool kill=hit.Dead!=null;
                var victim=kill?EliteKill.IdentifyVictim(hit.Dead):null;
                if(hit.Killer.IsHero)owner.HeroHit(hit.Battle,hit.Source,hit.Killer,kill,true,victim,hit.Officer);
                else if(hit.Source==PartyBase.MainParty)owner.Tally(hit.Battle,null,hit.Killer,victim,hit.Officer,kill);
                else if(hit.AttackingColumn!=null)hit.AttackingColumn.Act(hit.Killer.StringId,hit.AttackerSeed,kill,victim,hit.Officer);
                if(kill && hit.DefendingColumn!=null)
                    hit.DefendingColumn.LastHit(hit.Dead.StringId,hit.VictimSeed,LastBlow.Identify(hit.Killer,null));
            }
            catch (Exception e) { Log(e); }
        }

        internal static bool IsRecorded(Mission mission)
        {
            return mission!=null && mission.GetMissionBehavior<BattleRecorder>()!=null;
        }
        // In 1.4.8 BuildAgent initializes each AI component before OnAgentBuild.
        // Apply one change to that agent's current morale, never to the troop
        // template, team or morale model. Leave recovery and later losses alone.
        internal static void ApplySilver43(CommonAIComponent ai,Person person,int day)
        {
            if(ai==null || person==null || !(person.Active || person.Detached))return;
            int bonus=person.MoraleBonus43(day);
            if(bonus>0 && ai.Morale>0 && ai.Morale<100)ai.Morale=Math.Min(100f,ai.Morale+bonus);
        }
        internal static void Attach(Mission mission)
        {
            try
            {
                MusterBehavior owner = MusterBehavior.Live;
                if (owner == null || mission == null || Campaign.Current == null ||
                    GameNetwork.IsMultiplayerOrReplay || mission.GetMissionBehavior<BattleRecorder>() != null) return;
                MapEvent battle = MapEvent.PlayerMapEvent;
                if (battle == null || battle.IsFinalized) return;
                PartyBase main = PartyBase.MainParty;
                if (main != null && main.MapEvent == battle)
                {
                    owner.BeginMission(battle);
                    mission.AddMissionBehavior(new BattleRecorder(owner, battle, main));
                }
            }
            catch (Exception e) { Log(e); }
        }

        private sealed class BattleRecorder : MissionLogic
        {
            private readonly MusterBehavior owner;
            private readonly MapEvent battle;
            private readonly PartyBase main;
            private readonly Dictionary<Agent, CharacterObject> soldiers = new Dictionary<Agent, CharacterObject>();
            private readonly Dictionary<Agent, ColumnBattle> detached = new Dictionary<Agent, ColumnBattle>();
            private readonly HashSet<Agent> removed = new HashSet<Agent>();
            private readonly MusterSquad squad = new MusterSquad();
            private readonly Herald40 herald;
            private readonly FieldOrders52 field52;
            private readonly PrizeBook52 prizes52;
            private readonly Dictionary<Agent,Person> identified52=new Dictionary<Agent,Person>();
            private readonly CombatGear41 gear;
            private readonly Battlefield50 drills;
            private readonly ColoursField50 orders;
            private readonly MissionWithdrawal withdrawal=new MissionWithdrawal();
            private bool entered;

            internal BattleRecorder(MusterBehavior owner, MapEvent battle, PartyBase main)
            {
                this.owner = owner;
                this.battle = battle;
                this.main = main;
                herald=new Herald40(owner.HeraldBook40);
                prizes52=owner.Prizes52(battle);
                field52=new FieldOrders52(prizes52,herald,battle,main);
                gear=new CombatGear41(owner.HeraldBook40);
                drills=new Battlefield50(owner.HeraldBook40);
                orders=new ColoursField50(owner.HeraldBook40);
                owner.ObserveWithdrawal(battle,withdrawal);
            }

            private bool Current
            {
                get { return MusterBehavior.Live == owner && !battle.IsFinalized && main.MapEvent == battle; }
            }

            // Called on an accepted withdrawal, unlike the leave request
            // (which can be cancelled) and routine cleanup after a victory.
            public override void OnRetreatMission()
            {
                if(entered && Current && Mission!=null && !Mission.MissionEnded)
                    withdrawal.Retreat(Mission.MissionResult);
            }
            public override void OnMissionResultReady(MissionResult result)
            {
                withdrawal.Result(result);
            }
            public override void OnSurrenderMission()
            {
                withdrawal.Cancel();
            }

            public override void OnMissionTick(float dt)
            {
                if(gear.Waiting)
                {
                    try{if(Current)gear.Inspect(Mission,entered);else gear.Clear();}
                    catch(Exception e){gear.Clear();Log(e);}
                }
                if(!entered && Current && Mission.CombatType==Mission.MissionCombatType.Combat &&
                    (Mission.Mode==MissionMode.Battle || Mission.Mode==MissionMode.Stealth))
                {
                    entered=true;owner.Fighting(battle);
                    try{gear.DeploymentLog();}catch(Exception e){Log(e);}
                }
                if(entered && Current && (Mission.Mode==MissionMode.Battle || Mission.Mode==MissionMode.Stealth))
                    try{drills.Tick(Mission,dt);}catch(Exception e){drills.Clear();Log(e);}
                if(entered && Current && !owner.HeraldBook40.Lock40)
                    try{field52.Tick(Mission);}catch(Exception e){field52.Stop();Log(e);}
                if(entered && herald.Enabled)
                {
                    try
                    {
                        if(Current && !Mission.MissionEnded && !Mission.IsMissionEnding &&
                            (Mission.Mode==MissionMode.Battle || Mission.Mode==MissionMode.Stealth))
                        {
                            herald.Listen52();
                            if(!InformationManager.IsAnyInquiryActive())herald.Tick(dt);
                        }
                    }
                    catch(Exception e){herald.Stop();Log(e);}
                }
                try
                {
                    if(Current)orders.Handle(Mission,main,battle);
                    if(MusterSquad.Pressed() && Current) squad.Gather(Mission,main,battle);
                }
                catch(Exception e)
                {
                    Log(e);
                    MusterBehavior.Message("自选队集合中止，请核对各队人数。",Colors.Yellow);
                }
            }
            private void Silver43(Agent agent,Person person)
            {
                try
                {
                    if(person.SilverCost43==0 || owner.HeraldBook40.Lock40 ||
                        Mission.CombatType!=Mission.MissionCombatType.Combat || Mission.DoesMissionRequireCivilianEquipment)return;
                    ApplySilver43(agent.CommonAIComponent,person,MusterBehavior.Today);
                }
                catch(Exception e){Log(e);}
            }
            public override void OnAgentBuild(Agent agent, Banner banner)
            {
                try
                {
                    // Deployment and reinforcements both build agents. The player's team
                    // may also contain allied parties, so check the actual roster owner.
                    if (!Current || agent == null || !agent.IsHuman || agent.IsMount ||
                        agent.Origin == null ||
                        soldiers.ContainsKey(agent)) return;
                    CharacterObject troop = agent.Origin.Troop as CharacterObject;
                    var party=agent.Origin.BattleCombatant as PartyBase;
                    if(party==null||party.MapEvent!=battle)return;
                    if(agent.IsHero || (troop!=null&&troop.IsHero))
                    {
                        if(troop==null || !troop.IsHero)troop=agent.Character as CharacterObject;
                        if(party==main && troop!=null && troop==CharacterObject.PlayerCharacter)owner.AnnalDeployed(battle);
                        var companion=owner.Tracked(troop);
                        owner.GeneralFought50(battle,party,troop);
                        if(troop!=null)try{drills.Add(agent,companion,HeroBinding.Key(troop.HeroObject)??troop.HeroObject.StringId);}catch(Exception e){Log(e);}
                        if(companion==null)return;
                        owner.HeroHit(battle,party,troop,false,false);
                        soldiers.Add(agent,troop);
                        identified52[agent]=companion;
                        herald.Bind(agent,companion,troop);
                        return;
                    }
                    if(!MusterBehavior.Regular(troop))return;
                    if(party!=main)
                    {
                        var column=owner.ColumnFor(battle,party);
                        var member=column==null?null:column.Act(troop.StringId,agent.Origin.UniqueSeed);
                        if(member!=null)
                        {
                            detached.Add(agent,column);
                            soldiers.Add(agent,troop);
                            identified52[agent]=member;
                            Silver43(agent,member);
                            try{drills.Add(agent,member);}catch(Exception e){Log(e);}
                            herald.Bind(agent,member,troop);
                        }
                        return;
                    }
                    Person p=owner.Bind(battle, agent, troop);
                    soldiers.Add(agent, troop);
                    if(p!=null)
                    {
                        identified52[agent]=p;
                        // Clothing does not depend on labels, squad membership or
                        // the battle herald. Only the initial build applies bonuses.
                        try{gear.Build(agent,p);}
                        catch(Exception e){Log(e);}
                        try{owner.Benefits40(agent,p);}
                        catch(Exception e){Log(e);}
                        Silver43(agent,p);
                        try{drills.Add(agent,p);}catch(Exception e){Log(e);}
                        herald.Bind(agent,p,troop);
                        squad.Register(agent,p);orders.Bind(agent,p);
                        RollCall.InBattle(Mission,agent,p);
                    }
                }
                catch (Exception e) { Log(e); }
            }

            public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent,
                AgentState agentState, KillingBlow blow)
            {
                string ordered=null,enemyId=null;
                try
                {
                    var casualty=drills.Who(affectedAgent);
                    drills.Forget(affectedAgent,agentState==AgentState.Killed || agentState==AgentState.Unconscious);
                    gear.Forget(affectedAgent);
                    squad.Forget(affectedAgent);orders.Forget(affectedAgent);
                    bool died = agentState == AgentState.Killed;
                    if ((!died && agentState != AgentState.Unconscious) || !Current ||
                        Mission.CombatType != Mission.MissionCombatType.Combat ||
                        (Mission.Mode != MissionMode.Battle && Mission.Mode != MissionMode.Stealth) ||
                        affectedAgent == null || !affectedAgent.IsHuman || affectedAgent.IsMount ||
                        !removed.Add(affectedAgent)) return;
                    if(prizes52!=null && affectedAgent.IsHero && affectedAgent.Origin!=null)
                    {
                        enemyId=FieldOrders52.Key(affectedAgent.Origin.Troop as CharacterObject,affectedAgent.Character as CharacterObject);
                        if(prizes52.Current(enemyId)!=null)ordered=enemyId;
                    }
                    // YiGu attributes a charge to the current rider. Riderless mounts earn nothing.
                    if(affectorAgent!=null && affectorAgent.IsMount)affectorAgent=affectorAgent.RiderAgent;
                    CharacterObject troop;
                    ColumnBattle column;
                    owner.Fighting(battle);
                    if (soldiers.TryGetValue(affectedAgent, out troop))
                    {
                        string by=died?LastBlow.Read(battle,affectedAgent,affectorAgent):null;
                        if(by!=null && affectorAgent!=null && affectorAgent.Origin!=null)
                            owner.Duel50(battle,casualty,affectorAgent.Origin.Troop as CharacterObject,true);
                        if(detached.TryGetValue(affectedAgent,out column))
                        {
                            if(by!=null && affectedAgent.Origin!=null)
                                column.LastHit(troop.StringId,affectedAgent.Origin.UniqueSeed,by);
                        }
                        else if(!troop.IsHero)owner.Lost(battle, affectedAgent, troop, died,by);
                        else if(by!=null)owner.HeroBlow(battle,troop,by);
                        try{herald.Down(affectedAgent);}
                        catch(Exception e){herald.Stop();Log(e);}
                    }
                    else if(affectedAgent.IsHero && affectedAgent.Origin!=null && affectorAgent!=null && affectorAgent.Origin!=null)
                    {
                        string by=LastBlow.Read(battle,affectedAgent,affectorAgent);
                        if(!String.IsNullOrEmpty(by))
                            owner.LastStand50(battle,affectedAgent.Origin.Troop as CharacterObject,by,affectorAgent.Origin.Troop as CharacterObject);
                    }
                    if (affectorAgent==null || affectedAgent.Origin==null)return;
                    bool tracked=soldiers.TryGetValue(affectorAgent,out troop);
                    if(!tracked && !affectorAgent.IsHero)return;
                    PartyBase enemy = affectedAgent.Origin.BattleCombatant as PartyBase;
                    var party=affectorAgent.Origin==null?null:affectorAgent.Origin.BattleCombatant as PartyBase;
                    if (party==null || party.MapEvent!=battle || enemy == null || enemy.MapEvent != battle || !Opposed(party.Side, enemy.Side)) return;
                    Team ours = affectorAgent.Team, theirs = affectedAgent.Team;
                    if (ours == null || theirs == null || !ours.IsEnemyOf(theirs))return;
                    // Prefer the roster type to a temporary mission character.
                    // Even if a mod already detached its troop, keep the kill.
                    EliteKill victim=null;
                    string officer=null;
                    try
                    {
                        var origin=affectedAgent.Origin.Troop as CharacterObject;
                        var actor=affectedAgent.Character as CharacterObject;
                        officer=OfficerName(origin,actor);
                        if(died)
                        {
                            var unit=origin??actor;
                            if(unit!=null && !unit.IsHero && actor!=null && actor.IsHero)unit=actor;
                            if(unit!=null && (unit.IsHero || !affectedAgent.IsHero))
                                victim=EliteKill.IdentifyVictim(unit);
                        }
                    }
                    catch(Exception error){Log(error);}
                    if(!died && officer==null)return;
                    if(!tracked)
                    {
                        owner.GeneralVictory50(battle,affectorAgent.Origin.Troop as CharacterObject,died,officer!=null);
                        return;
                    }
                    Person credited;identified52.TryGetValue(affectorAgent,out credited);
                    if(officer!=null)owner.Duel50(battle,credited,affectedAgent.Origin.Troop as CharacterObject,false);
                    if(troop.IsHero)owner.HeroHit(battle,party,troop,died,false,victim,officer);
                    else if(detached.TryGetValue(affectorAgent,out column))
                    {
                        var member=column.Act(troop.StringId,affectorAgent.Origin.UniqueSeed,died,victim,officer);
                        if(member!=credited)return;
                    }
                    else owner.Tally(battle,affectorAgent,troop,victim,officer,died);
                    if(credited!=null && owner.HeraldBook40.Known40(credited))
                    {
                        var award=enemyId!=null && officer!=null && !owner.HeraldBook40.Lock40?
                            prizes52.Resolve(enemyId,credited.No,officer):null;
                        if(award!=null)ordered=null;
                        if(herald.Enabled)
                            herald.Victory(credited,died,victim,officer,owner.LiveKills(credited),owner.EncounterKills40(credited),award);
                    }
                }
                catch (Exception e) { Log(e); }
                finally
                {
                    // A defeat by the player, an ally or the environment cannot be paid to a different soldier.
                    if(ordered!=null){prizes52.Resolve(ordered,0,null);herald.Withdraw52(ordered);}
                }
            }

            public override void OnAgentDeleted(Agent agent)
            {
                if(agent!=null)identified52.Remove(agent);
                drills.Forget(agent,false);
                gear.Forget(agent);
                squad.Forget(agent);orders.Forget(agent);
                base.OnAgentDeleted(agent);
            }

            public override void OnRemoveBehavior()
            {
                field52.Stop();herald.Stop();identified52.Clear();
                base.OnRemoveBehavior();
            }
            public override void OnClearScene()
            {
                field52.Stop();identified52.Clear();
                gear.Clear();
                herald.Stop();
                squad.Reset();drills.Clear();orders.Clear();
                base.OnClearScene();
            }
        }
    }
}
