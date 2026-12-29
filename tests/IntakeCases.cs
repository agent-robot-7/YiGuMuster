using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    private static TroopRoster IntakeRoster(CharacterObject unit,int count)
    {
        var roster=BattleObject<TroopRoster>();
        object row=new TroopRosterElement();
        BattleSet(row,"Character",unit);
        BattleSet(row,"_number",count);
        BattleSet(roster,"data",new[]{(TroopRosterElement)row});
        BattleSet(roster,"_count",count>0?1:0);
        return roster;
    }

    // The real YiGu classes and delegate layout, with detached test objects.
    // No reward method is called and no game file or campaign is changed.
    private static void FakeClaim(string folder,CharacterObject unit,PartyScreenLogic screen)
    {
        var asm=Assembly.LoadFrom(Path.GetFullPath(Path.Combine(folder,"..","bin","Win64_Shipping_Client","Yigu.ThreeKingdoms.dll")));
        var owner=asm.GetType("YiGu.ThreeKingdoms.Modules.LZ201OfficialSystem.Military.CampaignBehaviors.CareerRewardAccess",true);
        var handler=owner.GetNestedTypes(BindingFlags.NonPublic).Single(t=>AccessTools.Field(t,"pending")!=null);
        var menu=FormatterServices.GetUninitializedObject(handler);
        var items=AccessTools.Field(handler,"pending");
        var list=(IList)Activator.CreateInstance(items.FieldType);
        items.SetValue(menu,list);
        foreach(string value in new[]{"court","stage:16","stage:17"})
        {
            bool court=value=="court";
            var callback=owner.GetNestedTypes(BindingFlags.NonPublic).Single(t=>{
                var r=AccessTools.Field(t,"r");
                return r!=null && r.FieldType.Name==(court?"CourtReward":"MilitaryReward");
            });
            var target=FormatterServices.GetUninitializedObject(callback);
            var reward=FormatterServices.GetUninitializedObject(AccessTools.Field(callback,"r").FieldType);
            if(!court)BattleSet(reward,"Id",value);
            BattleSet(target,"r",reward);
            var row=FormatterServices.GetUninitializedObject(items.FieldType.GetGenericArguments()[0]);
            BattleSet(row,"Count",court?2:3);
            BattleSet(row,"Troop",unit);
            var method=callback.GetMethods(AccessTools.all).First(m=>m.Name.Contains("<CollectPending>"));
            BattleSet(row,"Deduct",Delegate.CreateDelegate(typeof(Action<int>),target,method));
            list.Add(row);
        }
        var field=AccessTools.Field(typeof(PartyScreenLogic),"PartyPresentationDoneButtonDelegate");
        var done=handler.GetMethods(AccessTools.all).Single(m=>m.Name.Contains("<OpenClaimScreen>") && m.ReturnType==typeof(bool) && m.GetParameters().Length>4);
        field.SetValue(screen,Delegate.CreateDelegate(field.FieldType,menu,done));
    }

    private static void CheckSources(string folder,UnitKind a,UnitKind b)
    {
        string village=Intake.HireLabel("村庄招募","青石村","武威","张顺");
        int count;
        string troop,hero;
        Check(Intake.Legend("3名白马义从前来投奔公孙瓒，已归入麾下。",out count,out troop,out hero)
            && count==3 && troop=="白马义从" && hero=="公孙瓒","legend arrivals");
        Check(Intake.Legend("5名佩剑舞姬前来投奔貂蝉，已归入麾下。",out count,out troop,out hero)
            && count==5 && troop=="佩剑舞姬" && hero=="貂蝉","second legend pattern");
        Check(!Intake.Legend("2名白马义从",out count,out troop,out hero) &&
              !Intake.Legend("3名白马义从前来投奔，已归入麾下。",out count,out troop,out hero),"no guessed source from unit name");
        Check(village=="村庄招募 · 青石村（武威辖） · 经张顺招募","village, town and recruiting notable");
        Check(Intake.HireLabel("城镇招募","武威","","")=="城镇招募 · 武威","no invented contact");
        Check(Intake.Channel("lz201_reward_claim_option","","","",false)==Intake.Claim,"claim header");
        Check(Intake.Channel("","lz201_reward_claim_left","","",false)==Intake.Claim,"claim left header");
        Check(Intake.Channel("","tkjsma06","","",false).Contains("军司马"),"army camp");
        Check(Intake.Channel("","tkjsm406","","",false)=="将军调拨","commander");
        Check(Intake.Channel("","tk_new_army_camp_roster","","",false)=="新军大营调入","new army");
        Check(Intake.Channel("","","军需官发兵","",false)=="军需官领兵","explicit quartermaster");
        Check(Intake.Channel("","","","军需官张三的部队",false)=="","no fuzzy match for quartermaster");
        Check(Intake.Channel("EOQcQa5l","","","",false)=="","no invented rescue");
        Check(Intake.Channel("EOQcQa5l","","","",true)=="战后解救入伍","rescued enemy prisoners");
        Check(Intake.Award("MilitaryReward","stage:16")=="第16阶军职赏兵","rank");
        Check(Intake.Award("MilitaryReward","other")=="军职赏兵" && Intake.Award("other","stage:3")==Intake.Claim,"unknown reward metadata");
        Check(AwardPart.Read(null)==null && AwardPart.Read((Action)(()=>{}))==null,"no foreign callbacks");
        var main=BattleObject<PartyBase>();
        var unit=BattleObject<CharacterObject>();
        BattleSet(unit,"<StringId>k__BackingField","test_volunteer");
        var current=BattleObject<PartyScreenData>();
        var initial=BattleObject<PartyScreenData>();
        var screen=BattleObject<PartyScreenLogic>();
        BattleSet(screen,"<CurrentData>k__BackingField",current);
        BattleSet(screen,"<RightOwnerParty>k__BackingField",main);
        BattleSet(screen,"<Header>k__BackingField",new TextObject("{=lz201_reward_claim_option}领取属兵"));
        BattleSet(main,"<MemberRoster>k__BackingField",IntakeRoster(unit,10));
        initial.LeftMemberRoster=IntakeRoster(unit,8);
        initial.RightMemberRoster=IntakeRoster(unit,10);
        current.LeftMemberRoster=IntakeRoster(unit,2);
        current.RightMemberRoster=IntakeRoster(unit,16);
        FakeClaim(folder,unit,screen);
        var receipt=IntakeReceipt.Read(screen,initial,main);
        Check(receipt!=null && receipt.Channel=="领取属兵" && receipt.Entries.Count==1,"claim with cloned roster");
        var entry=receipt.Entries[0];
        Check(entry.Before==10 && entry.OfferedTaken==6 && entry.Awards!=null && entry.Awards.Count==3,"claim real baseline and pending contracts");
        var r=Stock(a,6);
        Group group=r.Get(a);
        entry.Describe(group,10,receipt.Channel,"洛阳");
        entry.Describe(group,9,receipt.Channel,"洛阳");
        Check(group.Received.Count==0,"no new soldiers on failed deduction");
        entry.Describe(group,16,receipt.Channel,"洛阳");
        Check(group.Received.Count==6 && group.Hired==0,"receipt never inflates roster");
        Check(group.Received[0]=="领取属兵 · 汉廷属兵 · 洛阳" && group.Received[1]==group.Received[0] &&
              group.Received.Skip(2).Take(3).All(s=>s=="领取属兵 · 第16阶军职赏兵 · 洛阳") &&
              group.Received[5]=="领取属兵 · 第17阶军职赏兵 · 洛阳","same troop split across three reward batches");
        var reduced=new Group();
        entry.Describe(reduced,11,receipt.Channel,"");
        Check(reduced.Received.Count==1 && reduced.Received[0].EndsWith("汉廷属兵"),"partial actual receipt");
        reduced.Received.Clear();
        entry.Describe(reduced,20,receipt.Channel,"");
        Check(reduced.Received.Count==6,"cap at selected count");
        current.LeftMemberRoster=IntakeRoster(unit,8);
        Check(IntakeReceipt.Read(screen,initial,main)==null,"return all before confirming");
        current.LeftMemberRoster=IntakeRoster(unit,0);
        BattleSet(screen,"<Header>k__BackingField",null);
        BattleSet(screen,"<LeftPartyName>k__BackingField",new TextObject("{=tkjsma06}中军大营"));
        Check(IntakeReceipt.Read(screen,initial,main)==null,"unknown cloned roster skipped");
        current.RightMemberRoster=main.MemberRoster;
        initial.RightMemberRoster=IntakeRoster(unit,2);
        var assigned=IntakeReceipt.Read(screen,initial,main);
        Check(assigned.Channel.Contains("军司马") && assigned.Entries.Single().Before==2 &&
            assigned.Entries.Single().OfferedTaken==8,"direct military transfer measured from session start");
        var book=new Book(12345);
        book.Reconcile(r);
        Check(book.All.All(p=>p.History[0].Contains(p.Source)) && book.All.Count==6,"first record carries channel");
        var previous=book.All.Select(p=>p.Source).ToArray();
        var upgrade=Stock(a,5);
        upgrade.Get(b).Count=1;
        upgrade.Change(a,b,1);
        book.Reconcile(upgrade);
        book=ViaSave(book);
        Check(book.All.Select(p=>p.Source).SequenceEqual(previous) && book.All[0].Unit==b.Label,"source survives promotion and reload");
        book=new Book(129);
        r=Stock(a,3);
        var g=r.Get(a);
        g.Captives=1;g.CaptiveSources.Add("俘虏收编 · 小沛附近");
        g.UnitSignals.Add(village);g.NamedHires.Add(village);
        g.UnitSignals.Add("应募入伍");
        g.Received.Add("战后解救入伍 · 小沛附近");
        book.Reconcile(r);
        Check(book.All.Count==3 && book.All.Any(p=>p.Source==village) &&
            book.All.Any(p=>p.Source.StartsWith("俘虏收编")) && book.All.Any(p=>p.Source.StartsWith("战后解救")),"mixed sources and duplicate prisoner signal");
        var soldier=book.All.Single(p=>p.Source==village);
        var card=new SoldierCardVM(soldier,"",44);
        Check(card.Joined.Contains(village) && card.Admission.Contains(a.Label),"card shows provenance and initial troop");
        var post=Stock(a,0);
        book.Reconcile(post,Move("洛阳",Stock(a,0),Stock(a,3)));
        book=ViaSave(book);
        book.Reconcile(Stock(a,3),Move("洛阳",Stock(a,3),Stock(a,0)));
        Check(book.All.Count==3 && book.All[soldier.No-1].Source==village &&
             book.All[soldier.No-1].History.Last().Contains("调回"),"garrison keeps first source");
        var unknown=Stock(a,4);
        book.Reconcile(unknown);
        Check(book.All.Last().Source.Contains("未记录"),"unattributed join is not an invented grant");
        book.All.Last().Source="应募于汉中";
        book=ViaSave(book);
        Check(book.All.Last().Source=="应募于汉中","do not rewrite old provenance");
    }
}
