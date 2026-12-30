using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    private static MapEventParty PrisonParty(MapEvent map,BattleSideEnum side,string id,CharacterObject troop,int count)
    {
        var party=LastParty(map,side);
        var mobile=BattleObject<MobileParty>();mobile.StringId=id;
        BattleSet(party,"<MobileParty>k__BackingField",mobile);
        BattleSet(mobile,"<Party>k__BackingField",party);
        BattleSet(party,"<CustomName>k__BackingField",new TextObject("守军"+id));
        BattleSet(party,"<MemberRoster>k__BackingField",TroopRoster.CreateDummyTroopRoster());
        BattleSet(party,"<PrisonRoster>k__BackingField",TroopRoster.CreateDummyTroopRoster());
        party.MemberRoster.AddToCounts(troop,count);
        var entry=ColumnEntry(troop,count);
        BattleSet(entry,"<Party>k__BackingField",party);
        BattleSet(party.MapEventSide,"_battleParties",new MBList<MapEventParty>{entry});
        return entry;
    }
    private static void CheckPrisonWatch()
    {
        foreach(var scenario in new[]{"all","partial","split","retreat","reinforce","residual","oldPrisoner","loss","unknown"})
        {
            var book=new Book(316);
            var man=BattleDetachment(book,"cohort");
            var unrelated=BattleDetachment(book,"elsewhere");
            var unit=LastUnit(man.Kind,man.Unit);
            var map=BattleObject<MapEvent>();
            var defender=PrisonParty(map,BattleSideEnum.Defender,"cohort",unit,3);
            var enemy=PrisonParty(map,BattleSideEnum.Attacker,"enemy",unit,2);
            var extra=PrisonParty(map,BattleSideEnum.Attacker,"reinforcement",unit,1);
            var winners=new MBList<MapEventParty>{enemy};
            BattleSet(enemy.Party.MapEventSide,"_battleParties",winners);
            BattleSet(map,"_sides",new[]{defender.Party.MapEventSide,enemy.Party.MapEventSide});
            BattleSet(map,"<RetreatingSide>k__BackingField",BattleSideEnum.None);
            enemy.Party.PrisonRoster.AddToCounts(unit,4);
            if(scenario=="oldPrisoner")defender.Party.PrisonRoster.AddToCounts(unit,1);
            var watch=new PrisonWatch();
            watch.Observe(map,defender.Party,book.Columns["cohort"]);
            winners.Add(extra);
            if(scenario!="unknown")watch.Observe(map);
            BattleSet(map,"_battleState",scenario=="loss"?BattleState.DefenderVictory:BattleState.AttackerVictory);
            if(scenario=="retreat")BattleSet(map,"<RetreatingSide>k__BackingField",BattleSideEnum.Defender);
            defender.DiedInBattle.AddToCounts(unit,1);
            defender.Party.MemberRoster.AddToCounts(unit,scenario=="residual"?-2:-3);
            if(scenario=="reinforce")extra.Party.PrisonRoster.AddToCounts(unit,2);
            else enemy.Party.PrisonRoster.AddToCounts(unit,scenario=="partial"||scenario=="split"?1:2);
            if(scenario=="split")extra.Party.PrisonRoster.AddToCounts(unit,1);
            watch.Finish(map,book,12,"初三");watch.Finish(map,book,12,"初三");
            if(scenario=="all" || scenario=="reinforce")
            {
                string target=scenario=="all"?"enemy":"reinforcement";
                Check(man.Exit=="被俘" && man.CaptorId==target && !man.Detached &&
                    book.Held[target].Single()==man && man.History.Count(x=>x.Contains("被俘"))==1,
                    "single verified prison delta "+scenario);
                book.CheckPrisoners(target,null,new Roll{Date="初五"});
                Check(man.Exit=="离队" && man.History.Last().Contains("去向未明") && !man.History.Last().Contains("脱俘"),
                    "unverified prisoner loss remains unknown");
            }
            else Check(man.Detached && book.Held.Count==0,"ambiguous capture rejected "+scenario);
            Check(unrelated.Detached && Sound(book),"other detachment unaffected "+scenario);
        }
        Console.WriteLine("PASS prisoner observation without rules patches: survival, deltas, overlap, retreat, reinforcements, ambiguity.");
    }
}
