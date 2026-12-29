using System.Runtime.Serialization;
using HarmonyLib;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using YiGuMuster;
using Kind = TaleWorlds.CampaignSystem.MapEvents.MapEvent.BattleTypes;
using Side = TaleWorlds.Core.BattleSideEnum;
using Target = YiGuMuster.BattleContext.Target;

internal static partial class Scenarios
{
    private static T BattleObject<T>()
    {
        return (T)FormatterServices.GetUninitializedObject(typeof(T));
    }

    private static void BattleSet(object obj,string field,object value)
    {
        AccessTools.Field(obj.GetType(),field).SetValue(obj,value);
    }

    private static void CheckContexts()
    {
        // Real Bannerlord runtime data types, detached from a running campaign.
        var battle=BattleObject<MapEvent>();
        var atk=BattleObject<MapEventSide>();
        var def=BattleObject<MapEventSide>();
        var ours=BattleObject<PartyBase>();
        var theirs=BattleObject<PartyBase>();
        var army=BattleObject<MobileParty>();
        var site=BattleObject<Settlement>();
        BattleSet(site,"<Party>k__BackingField",BattleObject<PartyBase>());
        BattleSet(site,"_name",new TextObject("虎牢关"));
        BattleSet(battle,"<MapEventSettlement>k__BackingField",site);
        BattleSet(battle,"_mapEventType",Kind.Siege);
        BattleSet(battle,"_sides",new[]{def,atk});
        BattleSet(battle,"<RetreatingSide>k__BackingField",Side.None);
        BattleSet(def,"<LeaderParty>k__BackingField",ours);
        BattleSet(atk,"<LeaderParty>k__BackingField",theirs);
        BattleSet(theirs,"<MobileParty>k__BackingField",army);
        BattleSet(theirs,"<CustomName>k__BackingField",new TextObject("曹操军"));
        BattleSet(army,"<Party>k__BackingField",theirs);

        var defense=BattleContext.Capture(battle,ours);
        var assault=BattleContext.Capture(battle,theirs);
        BattleSet(battle,"_battleState",BattleState.DefenderVictory);
        BattleSet(battle,"<MapEventSettlement>k__BackingField",null);
        BattleSet(theirs,"<CustomName>k__BackingField",new TextObject("改名"));
        Check(defense.Describe(battle,true,false)=="虎牢关 · 守城战 · 对阵曹操军 · 胜利","battle snapshot retains place + enemy");
        Check(assault.Describe(battle,false,true)=="虎牢关 · 攻城战 · 战败 · 自动战斗","siege from other side");
        Check(assault.Describe(battle,true,true).EndsWith("实战兼自动"),"mixed live and simulated");
        BattleSet(battle,"<MapEventSettlement>k__BackingField",site);
        BattleSet(battle,"_mapEventType",Kind.FieldBattle);
        BattleSet(site,"_name",new TextObject("新野"));
        BattleSet(site,"Village",BattleObject<Village>());
        BattleSet(battle,"_battleState",BattleState.None);
        BattleSet(battle,"<RetreatingSide>k__BackingField",Side.Defender);
        var field=BattleContext.Capture(battle,ours);
        Check(field.Describe(battle,true,false)=="新野附近 · 迎击敌袭 · 对阵改名 · 我方撤退","nearby village does not imply raid");
        BattleSet(site,"_lastAttackerParty",army);
        BattleSet(battle,"_wasEverInLootingPhase",true);
        Check(field.Describe(battle,true,false).StartsWith("新野 · 驰援村庄"),"raid restarted as field battle");
        Check(BattleContext.Capture(battle,theirs).Describe(battle,true,false).StartsWith("新野 · 劫掠村庄"),"raider perspective");

        Check(BattleContext.Outcome(BattleState.None,Side.Defender,Side.Attacker)=="敌军撤退","enemy withdrawal");
        Check(BattleContext.Outcome(BattleState.DefenderPullBack,Side.Attacker,Side.None)=="守军后撤","keep phase no premature victory");
        Check(BattleContext.Outcome(BattleState.AttackerVictory,Side.None,Side.None)=="胜负未明","unknown side");
        Check(BattleContext.Outcome(BattleState.AttackerVictory,Side.Attacker,Side.None)=="胜利","attack victory");
        Check(BattleContext.Action(Kind.SallyOut,Side.Attacker,false,false,false,Target.None)=="出城突围","sally out");
        Check(BattleContext.Action(Kind.SiegeOutside,Side.Attacker,false,false,false,Target.None)=="驰援解围","siege relief");
        Check(BattleContext.Action(Kind.SiegeOutside,Side.Defender,false,false,false,Target.None)=="阻击援军","intercept relief");
        Check(BattleContext.Action(Kind.None,Side.Attacker,true,false,false,Target.None)=="出城袭营","siege ambush");
        Check(BattleContext.Action(Kind.Raid,Side.Defender,false,false,false,Target.None)=="守村御敌","defend village");
        Check(BattleContext.Action(Kind.FieldBattle,Side.Defender,false,false,false,Target.Caravan)=="救援商队","protect caravan");
        Check(BattleContext.Action(Kind.FieldBattle,Side.Attacker,false,false,false,Target.Villagers)=="袭击村民","villagers");
        Check(BattleContext.Action(Kind.Hideout,Side.Attacker,false,false,false,Target.None)=="清剿匪巢","hideout");
        Check(BattleContext.Action(Kind.FieldBattle,Side.Defender,false,false,true,Target.None)=="驰援友军","reinforcements");
        Check(BattleContext.Action(Kind.FieldBattle,Side.Defender,false,true,false,Target.None)=="水上迎敌","naval battle");
        Check(BattleContext.Capture(null,null).Describe(null,false,false)=="遭遇战 · 胜负未明","no invented details");
    }
}
