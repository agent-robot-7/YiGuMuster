using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckTavern264(UnitKind a)
    {
        const string id="yigu.muster.test.tavern";
        var h=new Harmony(id);
        var current=AccessTools.Field(typeof(Campaign),"<Current>k__BackingField");
        var live=AccessTools.Property(typeof(MusterBehavior),"Live");
        var old=current.GetValue(null);
        var previous=live.GetValue(null,null);
        var roll=Stock(a,5);
        var group=roll.Get(a);
        try
        {
            var campaign=BattleObject<Campaign>();
            var owner=new MusterBehavior();
            var main=BattleObject<MobileParty>();
            var party=BattleObject<PartyBase>();
            var site=BattleObject<Settlement>();
            var town=BattleObject<Town>();
            var unit=BattleObject<CharacterObject>();
            var talks=BattleObject<ConversationManager>();
            var encounter=BattleObject<PlayerEncounter>();
            BattleSet(unit,"<StringId>k__BackingField",a.Id);
            BattleSet(unit,"_basicName",new TextObject(a.Label));
            BattleSet(site,"<Party>k__BackingField",BattleObject<PartyBase>());
            BattleSet(site,"Town",town);
            BattleSet(site,"_name",new TextObject("洛阳"));
            BattleSet(main,"<Party>k__BackingField",party);
            BattleSet(main,"_currentSettlement",site);
            var roster=IntakeRoster(unit,1);
            BattleSet(party,"<MemberRoster>k__BackingField",roster);
            BattleSet(talks,"_conversationAgents",new List<IAgent>{new MapConversationAgent(unit)});
            BattleSet(encounter,"<EncounterSettlementAux>k__BackingField",site);
            BattleSet(campaign,"<ConversationManager>k__BackingField",talks);
            BattleSet(campaign,"<PlayerEncounter>k__BackingField",encounter);
            BattleSet(campaign,"<MainParty>k__BackingField",main);
            BattleSet(owner,"live",true);
            BattleSet(owner,"roll",roll);
            var units=(Dictionary<string,UnitKind>)AccessTools.Field(typeof(MusterBehavior),"units").GetValue(owner);
            units.Add(a.Id,a);
            live.SetValue(null,owner,null);
            current.SetValue(null,campaign);
            var recruitment=new RecruitmentCampaignBehavior();
            var offer=recruitment.GetMercenaryData(town);
            BattleSet(offer,"<TroopType>k__BackingField",unit);
            BattleSet(offer,"<Number>k__BackingField",6);
            var begin=AccessTools.Method(typeof(Tavern),"Begin");
            var finish=AccessTools.Method(typeof(Tavern),"Finish");
            Tavern.Install(h);
            foreach(string method in new[]{Tavern.Menu,Tavern.Talk})
            {
                bool talk=method==Tavern.Talk;
                var target=AccessTools.Method(typeof(RecruitmentCampaignBehavior),method);
                var patches=Harmony.GetPatchInfo(target);
                Check(patches!=null && patches.Prefixes.Count(p=>p.owner==id)==1 &&
                    patches.Postfixes.Count(p=>p.owner==id)==1,"native tavern hook "+method);
                // Exercise both real callback snapshots with detached game objects.
                // A roster and stock edit stands in for paying gold in the engine.
                object[] args={recruitment,target,null};
                begin.Invoke(null,args);
                var entry=args[2] as Tavern.Receipt;
                Check(entry!=null && entry.Conversation==talk && entry.Unit==unit && entry.Town=="洛阳",
                    "tavern offer selection "+method);
                Check(entry.Received(roster)==0,"cancelled purchase");
                BattleSet(offer,"<Number>k__BackingField",offer.Number-2);
                Check(entry.Received(roster)==0,"stock deduction alone does not prove a join");
                Check(entry.Received(IntakeRoster(unit,20))==0,"ignore a different roster");
                var data=AccessTools.Field(typeof(TroopRoster),"data");
                data.SetValue(roster,data.GetValue(IntakeRoster(unit,entry.Before+4)));
                Check(entry.Received(roster)==2,"cap at exact stock decrease");
                data.SetValue(roster,data.GetValue(IntakeRoster(unit,entry.Before+1)));
                Check(entry.Received(roster)==1,"cap at actual main-party increase");
                var one=new Group();
                entry.Describe(one,1);
                Check(one.Received.Single()==(talk?"酒馆招募 · 洛阳 · 当面雇佣":"酒馆招募 · 洛阳"),
                    "single tavern recruit without a fictitious group");
                data.SetValue(roster,data.GetValue(IntakeRoster(unit,entry.Before+2)));
                if(talk)group.UnitSignals.AddRange(new[]{"交谈雇佣","交谈雇佣"});
                finish.Invoke(null,new object[]{entry});
                Check(group.Received.Count==(talk?4:2) && group.Hired==(talk?2:0),
                    "tavern receipt never adds a duplicate hire");
            }
            var action=AccessTools.Method(typeof(RecruitmentCampaignBehavior),"buy_mercenaries_on_consequence");
            var info=Harmony.GetPatchInfo(action);
            Check(info==null || !info.Owners.Contains(id),"do not patch YiGu's free mercenary action");
        }
        finally
        {
            live.SetValue(null,previous,null);
            current.SetValue(null,old);
            h.UnpatchAll(id);
        }
        Check(!Harmony.HasAnyPatches(id),"tavern hooks removed");
        var book=new Book(264);
        book.Reconcile(Stock(a,1));
        string first=book.All[0].Source;
        book.Reconcile(roll);
        book=ViaSave(book);
        Check(book.All.Count==5 && book.All[0].Source==first &&
            book.All.Count(p=>p.Source=="酒馆招募 · 洛阳 · 同批应募 2 人")==2 &&
            book.All.Count(p=>p.Source=="酒馆招募 · 洛阳 · 当面雇佣 2 人")==2,
            "two tavern paths, same troop, no retroactive attribution");
        Check(book.All.Skip(1).All(p=>p.History[0].Contains(p.Source) && p.Initial==a.Label),
            "tavern source on individual service records after reload");
    }
}
