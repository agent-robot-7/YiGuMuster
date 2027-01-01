using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using YiGuMuster;

internal static partial class Scenarios
{
    private sealed class PurchaseRate55:DefaultPartyWageModel
    {
        public override ExplainedNumber GetTroopRecruitmentCost(CharacterObject troop,Hero leader,bool descriptions)
        { return new ExplainedNumber(40f); }
    }
    // Real game recruitment and wallet code, with a fixed quote and no event listeners.
    private static void TestNativePurchase55()
    {
        var field=AccessTools.Field(typeof(Campaign),"<Current>k__BackingField");
        object prior=field.GetValue(null);
        try
        {
            var game=BattleObject<Campaign>();
            var models=BattleObject<GameModels>();
            var events=BattleObject<CampaignEventDispatcher>();
            BattleSet(game,"_gameModels",models);
            BattleSet(models,"<PartyWageModel>k__BackingField",BattleObject<PurchaseRate55>());
            BattleSet(game,"<CampaignEventDispatcher>k__BackingField",events);
            BattleSet(events,"_eventReceivers",new CampaignEventReceiver[0]);
            field.SetValue(null,game);
            var party=BattleObject<MobileParty>();
            var body=BattleObject<PartyBase>();
            BattleSet(party,"<Party>k__BackingField",body);
            BattleSet(body,"<MobileParty>k__BackingField",party);
            var lord=BattleObject<LordPartyComponent>();
            var captain=BattleObject<Hero>();var payer=BattleObject<Hero>();payer.ChangeHeroGold(80);
            BattleSet(party,"_partyComponent",lord);
            BattleSet(lord,"_leader",captain);
            var source=BattleObject<Hero>();
            BattleSet(source,"_stayingInSettlement",BattleObject<Settlement>());
            var unit=BattleObject<CharacterObject>();
            var roster=TroopRoster.CreateDummyTroopRoster();
            BattleSet(body,"<MemberRoster>k__BackingField",roster);
            roster.AddToCounts(unit,5,false,2,95,true);
            BattleSet(source,"VolunteerTypes",new[]{unit,unit,unit});
            var behavior=BattleObject<RecruitmentCampaignBehavior>();
            var action=AccessTools.Method(typeof(RecruitmentCampaignBehavior),"GetRecruitVolunteerFromIndividual");
            int paid,before;string note;
            Exception failure=null;
            int result=LevyPurchase55.Commit(payer,captain,roster,source,1,unit,unit,40,40,delegate{
                try{action.Invoke(behavior,new object[]{party,unit,source,1});}
                catch(Exception ex){failure=ex;throw;}
            },out paid,out note,out before);
            if(failure!=null)throw failure;
            Check(result==1 && paid==40 && payer.Gold==40 && captain.Gold==0 &&
                source.VolunteerTypes[1]==null && source.VolunteerTypes[0]==unit && source.VolunteerTypes[2]==unit &&
                roster.GetTroopCount(unit)==6 && roster.TotalWounded==2 && before==5,"actual native recruit");
        }
        finally{field.SetValue(null,prior);}
    }
    internal static void CheckLevyPurchase55()
    {
        TestNativePurchase55();
        Check(LevyPurchase55.SlotLimit(-1,6)==0 && LevyPurchase55.SlotLimit(3,6)==3 &&
            LevyPurchase55.SlotLimit(7,7)==6 && LevyPurchase55.SlotLimit(5,4)==4,"levy respects exclusive relation limit");
        var payer=BattleObject<Hero>();
        var captain=BattleObject<Hero>();
        var source=BattleObject<Hero>();
        var raw=BattleObject<CharacterObject>();
        var converted=BattleObject<CharacterObject>();
        var stock=new[]{raw,raw,raw,raw,raw,raw};
        BattleSet(source,"VolunteerTypes",stock);
        payer.ChangeHeroGold(120);
        var roster=TroopRoster.CreateDummyTroopRoster();
        roster.AddToCounts(raw,5,false,2,95,true);
        int paid,before,calls=0;
        string reason;
        Action normal=delegate{
            calls++;
            if(captain.Gold!=40)throw new Exception("advance must precede native action");
            captain.ChangeHeroGold(-40);
            stock[0]=null;
            roster.AddToCounts(raw,1);
        };
        Check(LevyPurchase55.Commit(payer,captain,roster,source,0,raw,raw,40,39,normal,out paid,out reason,out before)==-1 &&
            calls==0 && paid==0 && payer.Gold==120 && captain.Gold==0 && stock[0]==raw,"levy insufficient budget");
        Check(LevyPurchase55.Commit(payer,captain,roster,source,0,raw,raw,121,140,normal,out paid,out reason,out before)==-1 &&
            calls==0 && paid==0 && payer.Gold==120,"levy insufficient player purse");
        Check(LevyPurchase55.Commit(payer,captain,roster,source,0,raw,raw,40,40,normal,out paid,out reason,out before)==1 &&
            calls==1 && paid==40 && payer.Gold==80 && captain.Gold==0 && stock[0]==null && stock[1]==raw &&
            before==5 && roster.GetTroopCount(raw)==6 && roster.TotalWounded==2,"levy exact one paid once including old wounded");
        Check(LevyPurchase55.Commit(payer,captain,roster,source,0,raw,raw,40,40,normal,out paid,out reason,out before)==0 &&
            paid==0 && calls==1 && payer.Gold==80,"levy stale slot never charged twice");
        captain.ChangeHeroGold(10);
        Check(LevyPurchase55.Commit(payer,captain,roster,source,1,raw,raw,40,40,delegate{throw new Exception();},
            out paid,out reason,out before)==-3 && paid==0 && captain.Gold==10 && payer.Gold==80 &&
            stock[1]==raw,"levy rejected purchase reverses advance");
        Check(LevyPurchase55.Commit(payer,captain,roster,source,1,raw,raw,40,40,delegate{
            captain.ChangeHeroGold(-40);stock[1]=null;throw new Exception();
        },out paid,out reason,out before)==-3 && paid==0 && captain.Gold==10 && payer.Gold==80 &&
            stock[1]==raw,"levy exception before roster addition restores slot and gold");
        Check(LevyPurchase55.Commit(payer,captain,roster,source,1,raw,converted,40,40,delegate{
            captain.ChangeHeroGold(-40);stock[1]=null;roster.AddToCounts(converted,1);throw new Exception();
        },out paid,out reason,out before)==1 && paid==40 && before==0 && captain.Gold==10 && payer.Gold==40 &&
            roster.GetTroopCount(converted)==1 && roster.GetTroopCount(raw)==6,"levy YiGu conversion and late event failure verified");
        Check(LevyPurchase55.Commit(payer,captain,roster,source,2,raw,raw,40,40,delegate{
            captain.ChangeHeroGold(-40);stock[2]=null;roster.AddToCounts(converted,1);
        },out paid,out reason,out before)==-3 && paid==40 && payer.Gold==0 && captain.Gold==10 &&
            roster.GetTroopCount(raw)==6,"levy unplanned conversion never counted as ordered soldier");
        var h=new Harmony("tests.yigu.muster.levy55");
        try
        {
            Check(LevyPurchase55.Install(h) && LevyPurchase55.Ready && LevyPurchase55.Install(h),
                "levy guards installed exactly once on native recruitment handlers");
        }
        finally{h.UnpatchAll(h.Id);}
        Check(!LevyPurchase55.Ready,"levy fails closed if native guards removed");
    }
}
