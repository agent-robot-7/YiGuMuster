using System;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using YiGuMuster;

internal static partial class Scenarios
{
    private static bool withdrawCommand54;
    private static int withdrawAsked54;
    private static bool TestOrder54(MobileParty __0,MapEventSide __1,int __2,int __3,ref bool __result)
    {
        ++withdrawAsked54;
        __result=withdrawCommand54 && __0==__1.LeaderParty.MobileParty && __2==43 && __3==98;
        return false;
    }
    private static MobileParty WithdrawParty54(Clan clan,int total,int wounded)
    {
        var p=BattleObject<MobileParty>();
        var body=BattleObject<PartyBase>();
        BattleSet(body,"<MobileParty>k__BackingField",p);
        BattleSet(p,"<Party>k__BackingField",body);
        BattleSet(p,"<IsActive>k__BackingField",true);
        BattleSet(p,"<IsLordParty>k__BackingField",true);
        BattleSet(p,"_actualClan",clan);
        var troops=BattleObject<TroopRoster>();
        BattleSet(troops,"_totalRegulars",total);
        BattleSet(troops,"_totalWoundedRegulars",wounded);
        BattleSet(body,"<MemberRoster>k__BackingField",troops);
        var leader=BattleObject<Hero>();
        BattleSet(leader,"_companionOf",clan);
        BattleSet(leader,"_partyBelongedTo",p);
        BattleSet(leader,"_heroState",Hero.CharacterStates.Active);
        BattleSet(leader,"_health",100);
        var component=BattleObject<LordPartyComponent>();
        BattleSet(component,"_leader",leader);
        BattleSet(p,"_partyComponent",component);
        return p;
    }
    private static MapEventSide WithdrawSide54(MapEvent e,MobileParty p,BattleSideEnum team)
    {
        var side=BattleObject<MapEventSide>();
        var member=BattleObject<MapEventParty>();
        BattleSet(member,"<Party>k__BackingField",p.Party);
        BattleSet(side,"_mapEvent",e);
        BattleSet(side,"<MissionSide>k__BackingField",team);
        BattleSet(side,"<LeaderParty>k__BackingField",p.Party);
        BattleSet(side,"_battleParties",new MBList<MapEventParty>{member});
        BattleSet(p.Party,"_mapEventSide",side);
        return side;
    }
    private static MapEvent WithdrawFight54(MobileParty own,MobileParty enemies,BattleSideEnum team)
    {
        var e=BattleObject<MapEvent>();
        BattleSet(e,"_mapEventType",MapEvent.BattleTypes.FieldBattle);
        BattleSet(e,"_state",MapEventState.Wait);
        BattleSet(e,"<WonRounds>k__BackingField",new MBList<BattleSideEnum>());
        BattleSet(e,"<RetreatingSide>k__BackingField",BattleSideEnum.None);
        BattleSet(e,"<Position>k__BackingField",new CampaignVec2(new Vec2(10,10),true));
        var sides=new MapEventSide[2];
        sides[(int)team]=WithdrawSide54(e,own,team);
        var opposite=team==BattleSideEnum.Attacker?BattleSideEnum.Defender:BattleSideEnum.Attacker;
        sides[(int)opposite]=WithdrawSide54(e,enemies,opposite);
        BattleSet(e,"_sides",sides);
        return e;
    }
    // Run in a fresh process. Only substitute the player's answer: both the
    // zero-probability native decision and the four-round pursuit are real.
    internal static void CheckWithdrawal54()
    {
        var h=new Harmony("yigu.muster.tests.withdrawal54");
        var g=AccessTools.Field(typeof(Game),"_current");
        var c=AccessTools.Field(typeof(Campaign),"<Current>k__BackingField");
        var live=AccessTools.Field(typeof(MusterBehavior),"<Live>k__BackingField");
        if(g.GetValue(null)!=null || c.GetValue(null)!=null || live.GetValue(null)!=null)
            throw new InvalidOperationException("CheckWithdrawal54 requires an isolated test process");
        try
        {
            var game=BattleObject<Game>();
            var campaign=BattleObject<Campaign>();
            var clan=BattleObject<Clan>();
            var enemyClan=BattleObject<Clan>();
            var player=BattleObject<CharacterObject>();
            var hero=BattleObject<Hero>();
            BattleSet(hero,"_clan",clan);
            BattleSet(player,"_heroObject",hero);
            BattleSet(game,"<PlayerTroop>k__BackingField",player);
            BattleSet(game,"<RandomGenerator>k__BackingField",new MBFastRandom(123U));
            var main=WithdrawParty54(clan,100,0);
            BattleSet(campaign,"<MainParty>k__BackingField",main);
            BattleSet(campaign,"<PlayerDefaultFaction>k__BackingField",clan);
            g.SetValue(null,game);
            c.SetValue(null,campaign);
            var models=BattleObject<GameModels>();
            BattleSet(campaign,"_gameModels",models);
            BattleSet(campaign,"Options",BattleObject<CampaignOptions>());
            BattleSet(models,"<CampaignTimeModel>k__BackingField",new DefaultCampaignTimeModel());
            BattleSet(models,"<CharacterStatsModel>k__BackingField",new DefaultCharacterStatsModel());
            BattleSet(models,"<EncounterModel>k__BackingField",new DefaultEncounterModel());
            BattleSet(models,"<CombatSimulationModel>k__BackingField",new DefaultCombatSimulationModel());
            AccessTools.Method(typeof(CampaignTime),"Initialize").Invoke(null,new object[0]);
            var own=WithdrawParty54(clan,50,7);
            var foes=WithdrawParty54(enemyClan,100,2);
            var e=WithdrawFight54(own,foes,BattleSideEnum.Defender);
            var side=own.MapEventSide;
            int left,right;
            Check(Withdrawal54.Eligible(side)==own && Withdrawal54.Eligible(foes.MapEventSide)==null,
                "only a lone clan column may issue an order");
            Check(Withdrawal54.Assess(side,out left,out right) && left==43 && right==98,"healthy members on each side");
            Check(!Withdrawal54.Assess(null,out left,out right) && left==0 && right==0,"missing context");
            BattleSet(own,"_army",BattleObject<Army>());
            Check(!Withdrawal54.Assess(side,out left,out right),"a detachment cannot withdraw an army");
            BattleSet(own,"_army",null);
            var members=(MBList<MapEventParty>)side.Parties;
            members.Add(BattleObject<MapEventParty>());
            Check(!Withdrawal54.Assess(side,out left,out right),"allied reinforcement prevents order");
            members.RemoveAt(1);
            BattleSet(main.Party,"_mapEventSide",side);
            Check(!Withdrawal54.Assess(side,out left,out right),"player battle");
            BattleSet(main.Party,"_mapEventSide",null);
            BattleSet(e,"<IsPlayerSimulation>k__BackingField",true);
            Check(!Withdrawal54.Assess(side,out left,out right),"player auto-resolve");
            BattleSet(e,"<IsPlayerSimulation>k__BackingField",false);
            BattleSet(e,"<IsInvulnerable>k__BackingField",true);
            Check(!Withdrawal54.Assess(side,out left,out right),"protected event");
            BattleSet(e,"<IsInvulnerable>k__BackingField",false);
            BattleSet(foes,"_isCurrentlyUsedByAQuest",true);
            Check(!Withdrawal54.Assess(side,out left,out right),"scripted enemy");
            BattleSet(foes,"_isCurrentlyUsedByAQuest",false);
            BattleSet(e,"<Position>k__BackingField",new CampaignVec2(new Vec2(10,10),false));
            Check(!Withdrawal54.Assess(side,out left,out right),"naval event");
            BattleSet(e,"<Position>k__BackingField",new CampaignVec2(new Vec2(10,10),true));
            foreach(var kind in Enum.GetValues(typeof(MapEvent.BattleTypes)).Cast<MapEvent.BattleTypes>())
            {
                if(kind==MapEvent.BattleTypes.FieldBattle)continue;
                BattleSet(e,"_mapEventType",kind);
                Check(!Withdrawal54.Assess(side,out left,out right),"non-field event "+kind);
            }
            BattleSet(e,"_mapEventType",MapEvent.BattleTypes.FieldBattle);
            BattleSet(own.LeaderHero,"_health",1);
            Check(!Withdrawal54.Assess(side,out left,out right),"wounded commander");
            BattleSet(own.LeaderHero,"_health",100);
            BattleSet(e,"_battleState",BattleState.AttackerVictory);
            Check(!Withdrawal54.Assess(side,out left,out right),"already decided");
            BattleSet(e,"_battleState",BattleState.None);
            BattleSet(own.MemberRoster,"_totalWoundedRegulars",50);
            Check(!Withdrawal54.Assess(side,out left,out right),"no healthy troops");
            BattleSet(own.MemberRoster,"_totalWoundedRegulars",7);

            var native=AccessTools.Method(typeof(MapEvent),"CheckRunAway");
            Func<MapEvent,bool> check=evt=>(bool)native.Invoke(evt,new object[0]);
            Check(!check(e),"native outcome before hook");
            Check(Withdrawal54.Install(h) && Withdrawal54.Ready && Withdrawal54.Install(h),"single installed decision hook");
            BattleSet(own,"<StringId>k__BackingField","test_54");
            BattleSet(own.Party,"<RandomValue>k__BackingField",123);
            BattleSet(own.LeaderHero,"<StringId>k__BackingField","general_54");
            BattleSet(own.LeaderHero,"<RandomValue>k__BackingField",124);
            BattleSet(own.LeaderHero,"_name",new TaleWorlds.Localization.TextObject("关平"));
            BattleSet(foes.LeaderHero,"_name",new TaleWorlds.Localization.TextObject("曹仁"));
            var roster=new Book(540);var mail=roster.Mail53;
            mail.Clock53=()=>72;mail.Date54=()=>"建安八年";mail.Field.Manual=true;
            var gameBehavior=new MusterBehavior();
            BattleSet(gameBehavior,"book",roster);BattleSet(gameBehavior,"live",true);
            live.SetValue(null,gameBehavior);
            BattleSet(e,"<Position>k__BackingField",CampaignVec2.Zero);
            Check(!check(e) && mail.Letters.Count==1 && mail.Field.Orders.Count==1 && mail.Alert,
                "actual campaign behavior reports danger and waits for a manual order");
            mail.Field.Manual=false;
            Check(check(e) && e.PursuitRoundNumber==4 && mail.Letters.Count==2 &&
                mail.Field.Orders.Values.Single().Action==March54.Withdraw,"standing order triggers real pursuit only once");
            e=WithdrawFight54(own,foes,BattleSideEnum.Defender);
            h.Patch(AccessTools.Method(typeof(MusterBehavior),"Retreat54"),
                prefix:new HarmonyMethod(typeof(Scenarios),"TestOrder54"));
            live.SetValue(null,BattleObject<MusterBehavior>());
            withdrawCommand54=false;
            withdrawAsked54=0;
            Check(!check(e) && withdrawAsked54==1 && e.RetreatingSide==BattleSideEnum.None,"no order keeps native outcome");
            withdrawCommand54=true;
            foreach(var team in new[]{BattleSideEnum.Attacker,BattleSideEnum.Defender})
            {
                e=WithdrawFight54(own,foes,team);
                withdrawAsked54=0;
                Check(check(e) && e.RetreatingSide==team && e.PursuitRoundNumber==4 &&
                    withdrawAsked54==1 && !e.EndedByRetreat && !e.HasWinner,"native pursuit starts "+team);
                Check(!Withdrawal54.Assess(own.MapEventSide,out left,out right) && check(e) &&
                    e.PursuitRoundNumber==4 && withdrawAsked54==1,"no duplicate during pursuit "+team);
                Check(own.Party.NumberOfHealthyMembers==43 && foes.Party.NumberOfHealthyMembers==98,
                    "no changes to rosters in decision "+team);
            }
            WithdrawalYiGu54(models,own,foes,check);
        }
        finally
        {
            h.UnpatchAll(h.Id);
            live.SetValue(null,null);
            c.SetValue(null,null);
            g.SetValue(null,null);
        }
        Check(!Withdrawal54.Ready,"disabled cleanly after unpatch");
    }

    // When available, use the installed YiGu encounter and combat DLLs.
    // The scene-free fixture has no loaded campaign or real save data.
    private static void WithdrawalYiGu54(GameModels models,MobileParty own,MobileParty foes,Func<MapEvent,bool> check)
    {
        var bin=System.IO.Path.GetDirectoryName(typeof(MapEvent).Assembly.Location);
        var file=System.IO.Path.GetFullPath(System.IO.Path.Combine(bin,"..","..","Modules","YiGuThreeKingdoms",
            "bin","Win64_Shipping_Client","YiGu.ThreeKingdoms.dll"));
        if(!System.IO.File.Exists(file))return;
        var asm=System.Reflection.Assembly.LoadFrom(file);
        var current=AccessTools.Field(asm.GetType("YiGu.ThreeKingdoms.Core.TKCampaign",true),"_current");
        object previous=current.GetValue(null);
        try
        {
            int left,right;
            Func<Type,object> instance=t=>System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
            Func<string,object> yi=name=>instance(asm.GetType("YiGu.ThreeKingdoms."+name,true));
            var tk=yi("Core.TKCampaign");
            var history=yi("Modules.HistoricalMainline.CampaignBehaviors.HistoricalMainlineBehavior");
            var state=instance(AccessTools.Field(history.GetType(),"_state").FieldType);
            var reclaims=AccessTools.Field(state.GetType(),"Reclaims");
            reclaims.SetValue(state,Activator.CreateInstance(reclaims.FieldType));
            BattleSet(history,"_state",state);
            var battles=AccessTools.Field(history.GetType(),"_battles");
            var table=(System.Collections.IDictionary)Activator.CreateInstance(battles.FieldType);
            battles.SetValue(history,table);
            BattleSet(tk,"<HistoricalMainline>k__BackingField",history);
            current.SetValue(null,tk);
            var yModel=yi("Modules.HistoricalMainline.Models.HistoricalEncounterModel");
            var combat=yi("Modules.TKModels.GameModels.TKCombatSimulationModel");
            BattleSet(models,"<EncounterModel>k__BackingField",yModel);
            BattleSet(models,"<CombatSimulationModel>k__BackingField",combat);
            var e=WithdrawFight54(own,foes,BattleSideEnum.Attacker);
            Check(Withdrawal54.Assess(own.MapEventSide,out left,out right),"real YiGu supports unscripted field battle");
            withdrawAsked54=0;
            Check(check(e) && e.RetreatingSide==BattleSideEnum.Attacker && e.PursuitRoundNumber==4 &&
              withdrawAsked54==1,"real YiGu begins four-round pursuit");
            e=WithdrawFight54(own,foes,BattleSideEnum.Attacker);
            var historical=instance(battles.FieldType.GetGenericArguments()[1]);
            BattleSet(historical,"Enabled",true);
            BattleSet(historical,"Stage","scripted");
            table.Add(e,historical);
            Check(!Withdrawal54.Assess(own.MapEventSide,out left,out right),"real YiGu scripted battle veto");
            withdrawAsked54=0;
            Check(!check(e) && withdrawAsked54==0,"no command on story event");
        }
        finally{current.SetValue(null,previous);}
    }
}
