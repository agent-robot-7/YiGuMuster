using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // The vanilla simulation tests for a retreat before each field round.
    // Leave both game models intact and the roll, pursuit, losses, outcome
    // and persistence of the pursuit entirely to MapEvent.
    internal static class Withdrawal54
    {
        private static readonly MethodInfo target=typeof(MapEvent).GetMethod("CheckSideRunAway",
            BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(MapEventSide)},null);
        private static readonly MethodInfo chance=typeof(EncounterModel).GetMethod("GetMapEventSideRunAwayChance",
            new[]{typeof(MapEventSide)});
        private static string owner;
        private static bool matched;

        private static bool Unmodified(MethodBase method)
        {
            if(method==null)return false;
            var patches=Harmony.GetPatchInfo(method);
            return patches==null || !patches.Owners.Any();
        }
        internal static bool Ready
        {
            get
            {
                try
                {
                    if(!matched || target==null || owner==null)return false;
                    var p=Harmony.GetPatchInfo(target);
                    return p!=null && p.Prefixes.Count==0 && p.Postfixes.Count==0 && p.Finalizers.Count==0 &&
                        p.Transpilers.Count==1 && p.Transpilers[0].owner==owner &&
                        p.Transpilers[0].PatchMethod.DeclaringType==typeof(Withdrawal54);
                }
                catch(Exception){return false;}
            }
        }
        internal static bool Install(Harmony h)
        {
            try
            {
                if(h==null || target==null || target.ReturnType!=typeof(void) ||
                    chance==null || chance.ReturnType!=typeof(float))return false;
                if(Ready)return owner==h.Id;
                if(!Unmodified(target))return false;
                owner=h.Id;
                h.Patch(target,transpiler:new HarmonyMethod(typeof(Withdrawal54),"AtRoll"));
                return Ready;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Field withdrawal unavailable: "+e);return false;}
        }
        private static IEnumerable<CodeInstruction> AtRoll(IEnumerable<CodeInstruction> instructions)
        {
            matched=false;
            var code=instructions.ToList();
            var roll=typeof(MBRandom).GetProperty("RandomFloat").GetGetMethod();
            var i=code.FindIndex(c=>c.Calls(chance));
            // Require the exact 1.4.8 model -> probability -> roll sequence.
            if(i<1 || i+2>=code.Count || code[i-1].opcode!=OpCodes.Ldarg_1 ||
                !code[i+1].Calls(roll) || code[i+2].opcode!=OpCodes.Ble_Un_S && code[i+2].opcode!=OpCodes.Ble_Un ||
                code.Count(c=>c.Calls(chance))!=1)return code;
            code.Insert(i+1,new CodeInstruction(OpCodes.Ldarg_1));
            code.Insert(i+2,new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Withdrawal54),"OrderChance")));
            matched=true;
            return code;
        }

        // Only a lone, independent clan column can speak for its whole side.
        // Check the live participant list again when the next round starts.
        internal static MobileParty Eligible(MapEventSide side)
        {
            try
            {
                if(side==null || Campaign.Current==null || side.Parties==null || side.Parties.Count!=1 ||
                    side.LeaderParty==null || !side.LeaderParty.IsMobile || side.Parties[0]==null ||
                    side.Parties[0].Party!=side.LeaderParty)return null;
                var p=side.LeaderParty.MobileParty;
                if(p==null || p.IsMainParty || !p.IsActive || !p.IsLordParty || p.IsDisbanding ||
                    p.Army!=null || p.AttachedTo!=null || p.AttachedParties!=null && p.AttachedParties.Count!=0 ||
                    p.CurrentSettlement!=null || p.BesiegerCamp!=null || p.IsCurrentlyUsedByAQuest ||
                    p.IsCurrentlyAtSea || p.IsInRaftState || p.IsTransitionInProgress ||
                    p.MapEventSide!=side || p.MemberRoster==null)return null;
                var clan=Clan.PlayerClan;
                var main=MobileParty.MainParty;
                if(clan==null || p.ActualClan!=clan || main==null || p.MapFaction==null ||
                    p.MapFaction!=main.MapFaction)return null;
                var leader=p.LeaderHero;
                if(leader==null || leader==Hero.MainHero || !leader.IsActive || leader.Clan!=clan ||
                    leader.PartyBelongedTo!=p || leader.IsWounded)return null;
                var e=side.MapEvent;
                if(e==null || e.IsPlayerMapEvent || e.IsPlayerSimulation || !e.IsFieldBattle || e.IsNavalMapEvent ||
                    e.IsInvulnerable || e.MapEventSettlement!=null || e.IsFinalized ||
                    side.MissionSide==BattleSideEnum.None || e.GetMapEventSide(side.MissionSide)!=side)return null;
                return p;
            }
            catch(Exception){return null;}
        }

        private static bool YiGu(Type t,string expected)
        {
            return t.FullName==expected && String.Equals(t.Assembly.GetName().Name,
                "YiGu.ThreeKingdoms",StringComparison.OrdinalIgnoreCase);
        }
        private static bool NormalBattle(MapEvent battle)
        {
            var models=Campaign.Current.Models;
            var combat=models.CombatSimulationModel.GetType();
            var model=models.EncounterModel.GetType();
            if(combat!=typeof(DefaultCombatSimulationModel) &&
                !YiGu(combat,"YiGu.ThreeKingdoms.Modules.TKModels.GameModels.TKCombatSimulationModel"))return false;
            var signature=new[]{typeof(MapEventSide)};
            if(!Unmodified(typeof(DefaultEncounterModel).GetMethod(chance.Name,signature)))return false;
            if(model==typeof(DefaultEncounterModel))return true;
            if(!YiGu(model,"YiGu.ThreeKingdoms.Modules.HistoricalMainline.Models.HistoricalEncounterModel") ||
                !Unmodified(model.GetMethod(chance.Name,signature)))return false;
            // A scripted veto and a normal high-morale zero have the same
            // probability. Query the public YiGu story context, never guess
            // from the number and never patch the story or either game model.
            var tk=model.Assembly.GetType("YiGu.ThreeKingdoms.Core.TKCampaign",true);
            var session=tk.GetProperty("Current").GetValue(null,null);
            if(session==null)return false;
            var story=tk.GetProperty("HistoricalMainline").GetValue(session,null);
            if(story==null)return true;
            var api=story.GetType();
            var arg=new object[]{battle};
            var types=new[]{typeof(MapEvent)};
            return api.GetMethod("GetHistoricalBattle",types).Invoke(story,arg)==null &&
                (BattleSideEnum)api.GetMethod("ReclaimExecutorSide",types).Invoke(story,arg)==BattleSideEnum.None;
        }
        internal static bool Assess(MapEventSide side,out int own,out int foes)
        {
            own=foes=0;
            try
            {
                if(Eligible(side)==null)return false;
                var battle=side.MapEvent;
                if(battle.State!=MapEventState.Wait || battle.DiplomaticallyFinished || battle.BattleState!=BattleState.None ||
                    battle.RetreatingSide!=BattleSideEnum.None || battle.PursuitRoundNumber!=0)return false;
                var enemy=battle.GetMapEventSide(battle.GetOtherSide(side.MissionSide));
                if(enemy==null || enemy.LeaderParty==null || enemy.Parties==null || enemy.Parties.Count==0)return false;
                foreach(var member in enemy.Parties)
                {
                    var party=member==null?null:member.Party;
                    var p=party==null?null:party.MobileParty;
                    if(p==null || p.IsMainParty || !p.IsActive || p.IsCurrentlyUsedByAQuest ||
                        p.IsCurrentlyAtSea || p.IsInRaftState || p.IsTransitionInProgress ||
                        p.BesiegerCamp!=null || p.MapEventSide!=enemy || p.MemberRoster==null)return false;
                }
                int left=side.TroopCount,right=enemy.TroopCount;
                if(left<=0 || right<=0 || !NormalBattle(battle))return false;
                own=left;foes=right;
                return true;
            }
            catch(Exception){return false;}
        }
        private static float OrderChance(float original,MapEventSide side)
        {
            try
            {
                var live=MusterBehavior.Live;
                int own,foes;
                if(live!=null && original>=0 && original<1 && Assess(side,out own,out foes) &&
                    Ready && live.Retreat54(side.LeaderParty.MobileParty,side,own,foes))return 1f;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Field withdrawal order: "+e);}
            return original;
        }
    }
}
