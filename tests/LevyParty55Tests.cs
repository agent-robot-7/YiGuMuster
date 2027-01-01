using System;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckLevyParty55()
    {
        MobileParty absent;
        string note;
        Check(!LevyParty55.Raise(null,1,out absent,out note) && absent==null && !String.IsNullOrEmpty(note) &&
            !LevyParty55.Merge(null,null,out note) && !String.IsNullOrEmpty(note) &&
            !LevyParty55.Abort(null,null,100,out note),"no detached levy creation, refund or dismissal");
        Check(LevyParty55.Room(16,20,3,1,3)==null && LevyParty55.Room(17,20,3,1,3)!=null &&
            LevyParty55.Room(20,20,0,1,0)!=null && LevyParty55.Room(19,20,0,1,0)==null,
            "a returning captain needs his own seat");
        Check(LevyParty55.Room(2,100,0,1,1)!=null && LevyParty55.Room(2,100,1,2,1)!=null &&
            LevyParty55.Room(2,100,0,0,0)!=null && LevyParty55.Room(2,100,Int32.MaxValue,1,Int32.MaxValue)!=null,
            "no unexpected men, extra heroes, leaderless parties or capacity overflow");
        Check(LevyParty55.CargoGate(0,0,false,0)==null && LevyParty55.CargoGate(1,0,false,0)!=null &&
            LevyParty55.CargoGate(0,1,false,0)!=null && LevyParty55.CargoGate(0,0,true,0)!=null &&
            LevyParty55.CargoGate(0,0,false,1)!=null,"prisoners, ships and unsettled accounts stay with the field party");

        var h=BattleObject<Hero>();
        var p=BattleObject<MobileParty>();
        var body=BattleObject<PartyBase>();
        BattleSet(p,"<Party>k__BackingField",body);
        BattleSet(p,"<StringId>k__BackingField","normal_lord_party");
        BattleSet(body,"<RandomValue>k__BackingField",551);
        BattleSet(h,"<StringId>k__BackingField","companion_55");
        BattleSet(h,"<RandomValue>k__BackingField",552);
        Check(!LevyParty55.Matches(p,h,Relief53.Identity(p,h)),"even a valid mandate cannot dismantle a pre-existing clan party");
        BattleSet(p,"<StringId>k__BackingField","yg_muster_levy_0bd5cc6f59cf490b8ade6f119c4d8b72_party_1");
        string id=Relief53.Identity(p,h);
        Check(LevyParty55.Matches(p,h,id) && !LevyParty55.Matches(p,h,null),"mandate bound to original temporary party");
        BattleSet(h,"<RandomValue>k__BackingField",553);
        Check(!LevyParty55.Matches(p,h,id),"changed commander invalidates automatic dismissal");
        BattleSet(h,"<RandomValue>k__BackingField",552);
        BattleSet(body,"<RandomValue>k__BackingField",554);
        Check(!LevyParty55.Matches(p,h,id),"reused party id is not enough");
        // The native hero transfer clears leadership but keeps legal ownership.
        var component=BattleObject<LordPartyComponent>();
        BattleSet(component,"<Owner>k__BackingField",h);
        BattleSet(component,"_leader",h);
        BattleSet(p,"_partyComponent",component);
        Check(p.Owner==h && p.LeaderHero==h,"lord-party owner and captain agree on departure");
        typeof(LordPartyComponent).GetMethod("OnChangePartyLeader",BindingFlags.NonPublic|BindingFlags.Instance)
            .Invoke(component,new object[]{null});
        Check(p.Owner==h && p.LeaderHero==null,"owner retained for the final empty-party check");
        var payer=BattleObject<Hero>();
        BattleSet(payer,"_gold",1000);
        BattleSet(h,"_gold",250);
        Check(LevyParty55.TransferAdvance(payer,h,750) && payer.Gold==250 && h.Gold==1000 &&
            !LevyParty55.TransferAdvance(payer,h,251) && !LevyParty55.TransferAdvance(payer,h,-7) &&
            !LevyParty55.TransferAdvance(payer,payer,20) && payer.Gold==250 && h.Gold==1000,
            "advance is a funded transfer, never a partial debit or a free credit");
        Check(LevyParty55.TransferAdvance(h,payer,750) && payer.Gold==1000 && h.Gold==250,
            "failed handoff can refund only the top-up, leaving the captain's original purse");
        BattleSet(h,"_gold",Int32.MaxValue);
        Check(!LevyParty55.TransferAdvance(payer,h,1) && h.Gold==Int32.MaxValue && payer.Gold==1000,
            "reject before native purse saturation");

        var item=BattleObject<ItemObject>();
        var plain=new EquipmentElement(item);
        var fine=new EquipmentElement(item,BattleObject<ItemModifier>());
        var other=new EquipmentElement(BattleObject<ItemObject>());
        foreach(int generated in new[]{15,22,29})
        {
            var main=new ItemRoster();var field=new ItemRoster();
            main.AddToCounts(plain,18);main.AddToCounts(fine,2);
            field.AddToCounts(plain,generated);
            Check(LevyParty55.StripSeed(field,plain) && field.Count==0 &&
                LevyParty55.MoveStack(main,field,plain,LevyParty55.Grain) &&
                main[main.FindIndexOfElement(plain)].Amount==3 && main[main.FindIndexOfElement(fine)].Amount==2 &&
                field.GetItemNumber(item)==15,"the grant cannot mint food");
            field.AddToCounts(plain,-4);
            field.AddToCounts(fine,1);
            field.AddToCounts(other,3);
            Check(LevyParty55.MoveStack(field,main,fine,1) && LevyParty55.MoveStack(field,main,other,3) &&
                LevyParty55.MoveStack(field,main,plain,11) && field.Count==0 &&
                !LevyParty55.MoveStack(field,main,plain,11) && main.Count==3 &&
                main[main.FindIndexOfElement(fine)].Amount==3 && main[main.FindIndexOfElement(plain)].Amount==14 &&
                main.GetItemNumber(other.Item)==3,"return exact modifiers, loot and unused provisions once");
        }
        var bag=new ItemRoster();var hold=new ItemRoster();
        bag.AddToCounts(plain,14);bag.AddToCounts(fine,4);
        Check(!LevyParty55.StripSeed(bag,plain) && !LevyParty55.MoveStack(bag,hold,plain,15) &&
            !LevyParty55.MoveStack(bag,bag,plain,2) && bag[bag.FindIndexOfElement(plain)].Amount==14 &&
            bag[bag.FindIndexOfElement(fine)].Amount==4 && hold.Count==0,
            "insufficient ordinary grain cannot be replaced by better goods");
        var skin=new EquipmentElement(item,null,other.Item,false);
        hold.AddToCounts(skin,1);
        Check(!LevyParty55.MoveStack(hold,bag,skin,1) && hold.Count==1 && bag[bag.FindIndexOfElement(plain)].Amount==14,
            "native equality must not collapse distinct appearances");
        var quest=new EquipmentElement(item,null,null,true);
        var mission=new ItemRoster();mission.AddToCounts(quest,2);
        Check(!LevyParty55.MoveStack(mission,bag,quest,2) && mission.GetItemNumber(item)==2,
            "quest cargo is never silently merged");
        var blocked=new ItemRoster();blocked.AddToCounts(plain,2);
        blocked.RosterUpdatedEvent+=delegate{throw new InvalidOperationException("reject deposit");};
        Check(!LevyParty55.MoveStack(bag,blocked,plain,3) && bag[bag.FindIndexOfElement(plain)].Amount==14 &&
            blocked.GetItemNumber(item)==2,"failed delivery restores the withdrawn stack");
    }
}
