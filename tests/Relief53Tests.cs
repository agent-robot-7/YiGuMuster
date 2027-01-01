using System;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckRelief53()
    {
        string note;
        Check(!Relief53.Options(null).Any() && !Relief53.Send(null,"old",out note) &&
            Relief53.Status(null,"old",out note)==2,"no dispatch to an unavailable fort");
        Check(Relief53.CanRedirect(AiBehavior.PatrolAroundPoint,AiBehavior.GoToPoint) &&
            Relief53.CanRedirect(AiBehavior.GoToSettlement,AiBehavior.Hold),"free parties can answer");
        foreach(AiBehavior v in new[]{AiBehavior.DefendSettlement,AiBehavior.RaidSettlement,AiBehavior.BesiegeSettlement,
            AiBehavior.EngageParty,AiBehavior.EscortParty,AiBehavior.AssaultSettlement,AiBehavior.JoinParty})
            Check(!Relief53.CanRedirect(v,AiBehavior.None),"do not replace active order "+v);
        Check(!Relief53.CanRedirect(AiBehavior.Hold,AiBehavior.FleeToGate) &&
            !Relief53.CanRedirect(AiBehavior.PatrolAroundPoint,AiBehavior.EngageParty),"respect short-term combat");

        var leader=BattleObject<Hero>();
        var party=BattleObject<MobileParty>();var body=BattleObject<PartyBase>();
        BattleSet(party,"<Party>k__BackingField",body);
        BattleSet(party,"<StringId>k__BackingField","relief/1");
        BattleSet(body,"<RandomValue>k__BackingField",111);
        BattleSet(leader,"<StringId>k__BackingField","hero_53");
        BattleSet(leader,"<RandomValue>k__BackingField",222);
        string id=Relief53.Identity(party,leader);
        Check(!String.IsNullOrEmpty(id) && Relief53.Identity(party,leader)==id,"stable relief identity");
        BattleSet(leader,"<RandomValue>k__BackingField",223);
        Check(Relief53.Identity(party,leader)!=id,"replacement leader rejected");
        BattleSet(leader,"<RandomValue>k__BackingField",222);
        BattleSet(body,"<RandomValue>k__BackingField",112);
        Check(Relief53.Identity(party,leader)!=id,"recreated party rejected");

        // Invoke the same vanilla order used in the live action, on detached objects.
        var current=AccessTools.Field(typeof(Campaign),"<Current>k__BackingField");
        var prior=current.GetValue(null);
        try
        {
            var campaign=BattleObject<Campaign>();var main=BattleObject<MobileParty>();
            BattleSet(campaign,"<MainParty>k__BackingField",main);
            current.SetValue(null,campaign);
            var fort=BattleObject<Settlement>();
            var gate=new CampaignVec2(new Vec2(83,147),true);
            BattleSet(fort,"<GatePosition>k__BackingField",gate);
            BattleSet(fort,"<Party>k__BackingField",BattleObject<PartyBase>());
            BattleSet(party,"<Ai>k__BackingField",BattleObject<MobilePartyAi>());
            var origin=party.Position;
            var dispatch=AccessTools.Method(typeof(Relief53),"March");
            Check((bool)dispatch.Invoke(null,new object[]{party,fort}) &&
                party.DefaultBehavior==AiBehavior.DefendSettlement && party.TargetSettlement==fort &&
                party.TargetPosition==gate && !party.IsTargetingPort &&
                party.DesiredAiNavigationType==MobileParty.NavigationType.Default,"native relief reaches the land gate target");
            Check(party.Position==origin && !party.Ai.DoNotMakeNewDecisions && !party.Ai.IsDisabled &&
                main.TargetSettlement==null && party.Party==body,"no teleport, AI lock, player order or replacement party");
            Check(!Relief53.CanRedirect(party.DefaultBehavior,party.ShortTermBehavior),"one order per relief force");
            party.SetMoveModeHold();
            Check(party.DefaultBehavior==AiBehavior.Hold && !party.Ai.DoNotMakeNewDecisions,"AI can override the call");
        }
        finally{current.SetValue(null,prior);}
    }
}
