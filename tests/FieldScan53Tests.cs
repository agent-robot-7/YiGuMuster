using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    // Isolated process only. No map scene is loaded. Substitute diplomacy,
    // concealment and the nearest-place lookup, and use real campaign objects
    // for the party, event, attachment and distance calculations.
    private static bool ScanWar53(IFaction __0,IFaction __1,ref bool __result)
    {
        __result=__0!=__1;
        return false;
    }
    private static bool ScanVisibility53(ref float __result)
    {
        __result=.75f;
        return false;
    }
    private static bool ScanPlace53(ref string __result)
    {
        __result="郊野";
        return false;
    }
    private static CampaignVec2 ScanPosition53(float x)
    {
        return new CampaignVec2(new Vec2(x,5),true);
    }
    private static void ScanStrength53(MobileParty party,int total,int wounded)
    {
        var troops=BattleObject<TroopRoster>();
        BattleSet(troops,"_totalRegulars",total);
        BattleSet(troops,"_totalWoundedRegulars",wounded);
        BattleSet(party.Party,"<MemberRoster>k__BackingField",troops);
    }
    private static MobileParty ScanParty53(Clan clan,string id,int total,int wounded)
    {
        var party=BattleObject<MobileParty>();
        var body=BattleObject<PartyBase>();
        BattleSet(body,"<MobileParty>k__BackingField",party);
        BattleSet(party,"<Party>k__BackingField",body);
        BattleSet(party,"<IsActive>k__BackingField",true);
        BattleSet(party,"_actualClan",clan);
        BattleSet(party,"<StringId>k__BackingField",id);
        BattleSet(party,"_position",ScanPosition53(9));
        ScanStrength53(party,total,wounded);
        return party;
    }
    private static void ScanLord53(MobileParty party,string name)
    {
        var hero=BattleObject<Hero>();
        BattleSet(hero,"_name",new TextObject(name,null));
        var component=BattleObject<LordPartyComponent>();
        BattleSet(component,"_leader",hero);
        BattleSet(party,"_partyComponent",component);
        BattleSet(party,"<IsLordParty>k__BackingField",true);
    }
    internal static void FieldScanTests53()
    {
        var harmony=new Harmony("yigu.muster.tests.fieldscan53");
        var gameSlot=AccessTools.Field(typeof(Game),"_current");
        var campaignSlot=AccessTools.Field(typeof(Campaign),"<Current>k__BackingField");
        if(gameSlot.GetValue(null)!=null || campaignSlot.GetValue(null)!=null)
            throw new InvalidOperationException("Run FieldScanTests53 in a fresh process");
        try
        {
            harmony.Patch(AccessTools.Method(typeof(FactionManager),"IsAtWarAgainstFaction"),
                prefix:new HarmonyMethod(typeof(Scenarios),"ScanWar53"));
            harmony.Patch(AccessTools.Method(typeof(DefaultMapVisibilityModel),"GetPartySpottingRatioForMainPartySeeingRange"),
                prefix:new HarmonyMethod(typeof(Scenarios),"ScanVisibility53"));
            harmony.Patch(AccessTools.Method(typeof(FieldScan53),"Nearby"),
                prefix:new HarmonyMethod(typeof(Scenarios),"ScanPlace53"));
            var clan=BattleObject<Clan>();
            var enemies=BattleObject<Clan>();
            var game=BattleObject<Game>();
            var hero=BattleObject<Hero>();
            var player=BattleObject<CharacterObject>();
            BattleSet(hero,"_clan",clan);
            BattleSet(player,"_heroObject",hero);
            BattleSet(game,"<PlayerTroop>k__BackingField",player);
            var campaign=BattleObject<Campaign>();
            var main=ScanParty53(clan,"main",100,0);
            BattleSet(campaign,"<MainParty>k__BackingField",main);
            BattleSet(campaign,"<PlayerDefaultFaction>k__BackingField",clan);
            gameSlot.SetValue(null,game);
            campaignSlot.SetValue(null,campaign);
            var models=BattleObject<GameModels>();
            BattleSet(campaign,"_gameModels",models);
            BattleSet(campaign,"Options",BattleObject<CampaignOptions>());
            BattleSet(models,"<CampaignTimeModel>k__BackingField",new DefaultCampaignTimeModel());
            BattleSet(models,"<MapVisibilityModel>k__BackingField",new DefaultMapVisibilityModel());
            AccessTools.Method(typeof(CampaignTime),"Initialize").Invoke(null,new object[0]);

            var point=Activator.CreateInstance(AccessTools.Inner(typeof(FieldScan53),"Point"),true);
            BattleSet(point,"From","主将朱弦");
            BattleSet(point,"Origin",ScanPosition53(5));
            BattleSet(point,"Squared",100f);
            BattleSet(point,"Side",clan);
            BattleSet(point,"Own",200);
            var sight=AccessTools.Method(typeof(FieldScan53),"Sight");
            Func<MobileParty,Finding53> see=p=>(Finding53)sight.Invoke(null,new object[]{point,p,null});

            var foe=ScanParty53(enemies,"troopA",250,5);
            BattleSet(foe.Party,"<RandomValue>k__BackingField",772);
            var f=see(foe);
            Check(f!=null && f.Kind==2 && f.Rank==2 && f.Size==250 && f.Id=="772/troopA",
                "large force estimated size and stable party key");
            BattleSet(foe,"_position",ScanPosition53(13));
            Check(see(foe)==null,"terrain conceals party inside nominal range");
            BattleSet(foe,"_position",ScanPosition53(17));
            Check(see(foe)==null,"outside local sight range");
            BattleSet(foe,"_position",ScanPosition53(9));
            BattleSet(foe,"<Bearing>k__BackingField",new Vec2(-1,0));
            BattleSet(point,"Own",100);
            f=see(foe);
            Check(f!=null && f.Kind==6 && f.Rank==3 && f.Id=="772/troopA","double-strength column approaching");
            BattleSet(foe,"<Bearing>k__BackingField",new Vec2(1,0));
            Check(see(foe).Kind==2,"departing enemy not counted as approaching");
            BattleSet(foe,"_isCurrentlyAtSea",true);
            Check(see(foe)==null,"inland observer excludes sea forces");
            BattleSet(foe,"_isCurrentlyAtSea",false);
            BattleSet(foe,"_actualClan",clan);
            Check(see(foe)==null,"own faction excluded");
            BattleSet(foe,"_actualClan",enemies);

            var fort=BattleObject<Settlement>();
            var town=BattleObject<Town>();
            var siege=BattleObject<SiegeEvent>();
            var camp=BattleObject<BesiegerCamp>();
            BattleSet(fort,"Town",town);
            BattleSet(fort,"<SettlementComponent>k__BackingField",town);
            BattleSet(fort,"<Party>k__BackingField",BattleObject<PartyBase>());
            BattleSet(fort,"<SiegeEvent>k__BackingField",siege);
            BattleSet(fort,"_name",new TextObject("襄阳",null));
            BattleSet(fort,"<GatePosition>k__BackingField",ScanPosition53(10));
            BattleSet(town,"_ownerClan",clan);
            BattleSet(fort.Party,"<Settlement>k__BackingField",fort);
            BattleSet(town,"_owner",fort.Party);
            BattleSet(camp,"_leaderParty",foe);
            BattleSet(siege,"BesiegedSettlement",fort);
            BattleSet(siege,"BesiegerCamp",camp);
            BattleSet(camp,"<SiegeEvent>k__BackingField",siege);
            BattleSet(foe,"_besiegerCamp",camp);
            Check(see(foe)==null,"do not repeat own siege alerts");
            BattleSet(foe,"_besiegerCamp",null);
            var attached=ScanParty53(enemies,"troopB",95,5);
            BattleSet(attached,"_attachedTo",foe);
            BattleSet(foe,"_attachedParties",new MBList<MobileParty>{attached});
            Check(see(foe).Size==350 && see(attached)==null,"attached column counted once");

            var evt=BattleObject<MapEvent>();
            var attack=BattleObject<MapEventSide>();
            var defense=BattleObject<MapEventSide>();
            var sides=new MapEventSide[2];
            sides[(int)BattleSideEnum.Attacker]=attack;
            sides[(int)BattleSideEnum.Defender]=defense;
            BattleSet(evt,"_mapEventType",MapEvent.BattleTypes.FieldBattle);
            BattleSet(evt,"_sides",sides);
            BattleSet(attack,"_mapEvent",evt);
            BattleSet(defense,"_mapEvent",evt);
            BattleSet(attack,"<MissionSide>k__BackingField",BattleSideEnum.Attacker);
            BattleSet(defense,"<MissionSide>k__BackingField",BattleSideEnum.Defender);
            BattleSet(foe.Party,"_mapEventSide",attack);
            var ally=ScanParty53(clan,"ally",90,0);
            ScanLord53(ally,"孙坚");
            BattleSet(ally.Party,"_mapEventSide",defense);
            var participant=BattleObject<MapEventParty>();
            BattleSet(participant,"<Party>k__BackingField",ally.Party);
            BattleSet(defense,"_battleParties",new MBList<MapEventParty>{participant});
            f=see(foe);
            Check(f.Kind==3 && f.Rank==3 && f.Body.Contains("孙坚"),"known ally named");
            BattleSet(ally,"_position",ScanPosition53(14));
            f=see(foe);
            Check(f.Kind==2 && !f.Body.Contains("孙坚"),"unknown ally concealed");
            BattleSet(main.Party,"_mapEventSide",defense);
            Check(see(foe)==null,"no reports on player engagements");
            BattleSet(main.Party,"_mapEventSide",null);

            var village=BattleObject<Settlement>();
            var hamlet=BattleObject<Village>();
            BattleSet(village,"Village",hamlet);
            BattleSet(village,"<SettlementComponent>k__BackingField",hamlet);
            BattleSet(village,"<Party>k__BackingField",BattleObject<PartyBase>());
            BattleSet(hamlet,"_bound",fort);
            BattleSet(village,"_position",ScanPosition53(9));
            BattleSet(village,"_name",new TextObject("万家村",null));
            BattleSet(evt,"_mapEventType",MapEvent.BattleTypes.Raid);
            BattleSet(evt,"<MapEventSettlement>k__BackingField",village);
            f=see(foe);
            Check(f.Kind==4 && f.Rank==3 && f.Body.Contains("万家村"),"friendly village raided");
            BattleSet(village,"_position",ScanPosition53(17));
            f=see(foe);
            Check(f.Kind==2 && !f.Body.Contains("万家村"),"village outside sight");
            BattleSet(foe.Party,"_mapEventSide",null);
            BattleSet(foe,"_attachedParties",new MBList<MobileParty>());
            ScanStrength53(foe,60,10);
            ScanLord53(foe,"张辽");
            f=see(foe);
            Check(f.Kind==1 && f.Rank==1 && f.Body.Contains("张辽") && f.Size==50,"ordinary lord party");

            BattleSet(town,"_ownerClan",BattleObject<Clan>());
            BattleSet(foe,"_besiegerCamp",camp);
            f=see(foe);
            Check(f.Kind==5 && f.Rank==2 && f.Body.Contains("襄阳") && f.Size==50,"nearby siege visible column only");
            BattleSet(fort,"<GatePosition>k__BackingField",ScanPosition53(20));
            f=see(foe);
            Check(f.Kind==1 && !f.Body.Contains("襄阳"),"distant siege concealed");
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
            gameSlot.SetValue(null,null);
            campaignSlot.SetValue(null,null);
        }
    }
}
