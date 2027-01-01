using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    internal static void CheckWarGrade55()
    {
        var b=RouteDemo43();
        var veteran=b.All.Last();
        var vm=RouteView43(b);
        vm.ExecuteMajorWar55();
        Check(vm.AnyWar55 && !vm.ReportTabs,"grade commands inactive outside reports");
        vm.ExecuteReports();
        Check(vm.AnyWar55 && vm.WarCount55=="8 场" && vm.Groups.Count==8,"all reports initially");
        var stale=vm.Groups[3];
        vm.ExecuteMajorWar55();
        stale.ExecuteChoose();
        Check(vm.MajorWar55 && !vm.AnyWar55 && !vm.KeyWar55 && vm.WarCount55=="2 场" &&
            vm.Groups.All(x=>x.Major43 && !x.Key43) && vm.Groups.Select(x=>x.Key).SequenceEqual(new[]{"7","0"}) &&
            vm.Copper43 && vm.Brief,"2001 with 751 foes and manual major, no key, stale row cannot reopen");
        vm.SearchText="公孙瓒";
        Check(vm.WarCount55=="1 场" && vm.BriefName43=="蓟北之战","combine rank and commander");
        vm.ExecuteKeyWar55();
        Check(vm.KeyWar55 && !vm.Brief && vm.WarCount55=="0 场" && vm.IsEmpty &&
            vm.EmptyHint.Contains("未找到") && vm.SearchText=="公孙瓒","rank switch preserves query and clears stale selection");
        vm.ExecuteClear();
        Check(vm.Groups.Single().Key43 && vm.Cinnabar43 && vm.BriefName43=="虎牢拒曹之战","clear query retains rank");
        vm.SearchText="张辽";
        Check(vm.Soldiers.Single().Person==veteran && vm.WarCount55=="1 场","search officer in key report");
        vm.SearchText="#"+veteran.Number;
        vm.ExecuteBattleEdit43();vm.ExecuteAnyWar55();
        Check(vm.KeyWar55 && vm.BattleEdit43 && vm.PersonalReportList,"editing blocks grade switch");
        vm.NameDraft43="虎牢之战";vm.ExecuteMajor43();vm.ExecuteSaveName43();
        Check(vm.MajorWar55 && vm.Copper43 && vm.WarCount55=="3 场" && vm.BriefName43=="虎牢之战" &&
            vm.SearchText=="#"+veteran.Number && vm.ServiceBattles.Single(x=>x.Active).Key=="4",
            "regrade follows edited report and preserves service lookup");
        vm.ExecuteClear();vm.ExecuteKeyWar55();
        Check(vm.WarCount55=="0 场" && !vm.Brief && vm.EmptyHint.Contains("暂无关键战役") &&
            !vm.PersonalReportList,"empty grade clears personal rows");
        vm.ExecuteMajorWar55();vm.SearchText="虎牢之战";
        vm.ExecuteBattleEdit43();vm.NameDraft43="";vm.ExecuteOrdinary43();vm.ExecuteSaveName43();
        Check(vm.AnyWar55 && vm.Ordinary43 && vm.SearchText=="" && vm.WarCount55=="8 场" &&
            vm.Groups.Single(x=>x.Active).Key=="4","demotion keeps battle and clears obsolete title search");
        vm.ExecuteMajorWar55();vm.ExecuteBattleFallen();
        Check(vm.IsEmpty,"empty casualty drilldown");
        vm.ExecuteAnyWar55();
        Check(!vm.IsEmpty && vm.Brief && vm.Soldiers.Count==1,"rank switch resets casualty scope");
        vm.OnFinalize();

        b=RouteDemo43();
        foreach(int i in new[]{0,4}){b.Reports[i].Own=false;b.Reports[i].Rows[0].Away=true;}
        vm=RouteView43(b);
        vm.SectionTabs.Single(x=>x.Key=="13").ExecuteChoose();vm.ExecuteReportSwitch();
        Check(vm.AwayReports && vm.AnyWar55 && vm.WarCount55=="3 场","detached subset");
        vm.ExecuteMajorWar55();
        Check(vm.AwayReports && vm.Groups.Single().Key=="0" && vm.DetailTitle=="别部战报",
            "detached major without own major");
        vm.ExecuteKeyWar55();
        Check(vm.AwayReports && vm.WarCount55=="1 场" && vm.Groups.Single().Key=="4","detached key");
        vm.Soldiers.Single().ExecuteChoose();vm.Card.ExecuteServiceReports();
        Check(vm.CanReturnFromReport && vm.AnyWar55 && !vm.AwayReports &&
            vm.WarCount55=="8 场" && vm.PersonalReportList,"linked veteran sees all battles");
        vm.ExecuteReturnFromReport();
        Check(vm.AwayReports && vm.KeyWar55 && vm.Groups.Single().Key=="4" && vm.ShowCard &&
            vm.Card.Person==b.All.Last(),"return to detached key report and veteran");
        vm.ExecuteReportSwitch();
        Check(vm.AnyWar55 && !vm.AwayReports && vm.WarCount55=="8 场","leave detached grade");
        vm.OnFinalize();

        b=RouteDemo43();
        for(int i=0;i<10;i++)
        {
            var r=new WarReport{Title="新野附近 · 野战进击 · 对阵高干 · 胜利",Date="建安七年九月"+(i+1)+"日",
                Day=90+i,Own=true,Name43="新野第"+(i+1)+"战",Decision43=1};
            r.Rows.Add(new WarRow{No=2,Unit="白马义从",Fought=true});
            b.Reports.Add(r);
        }
        vm=RouteView43(b);vm.ExecuteReports();vm.ExecuteMajorWar55();
        vm.ExecuteJumpGroups();vm.ExecuteKeyWar55();
        Check(vm.JumpOpen && vm.MajorWar55 && vm.WarCount55=="12 场" && vm.JumpTitle.Contains("2 页"),
            "page jump uses filtered count and blocks tab switching");
        vm.ExecuteJumpLast();vm.Groups.Last().ExecuteChoose();
        Check(vm.GroupPage=="2 / 2" && vm.Groups.Count==4 && vm.BriefName43=="蓟北之战","jump to oldest major");
        vm.SearchText="未有此战";vm.ExecuteClear();
        Check(vm.GroupPage=="2 / 2" && vm.Groups.Single(x=>x.Active).Key=="0",
            "restore original battle and page after empty search");
        vm.ExecuteGroupBack();vm.Groups.First().ExecuteChoose();vm.ExecuteEncounters();
        Check(vm.EncounterSheet && vm.FieldMeta.Contains("11 战"),"encounters include other grades");
        while(vm.MorePages)vm.ExecuteDetailNext();
        vm.FieldRows.Single(x=>x.Key=="1").ExecuteChoose();
        Check(vm.Brief && vm.AnyWar55 && vm.Ordinary43 && vm.WarCount55=="18 场" &&
            vm.Groups.Single(x=>x.Active).Key=="1" && vm.GroupPage=="3 / 3","linked ordinary opens across ranks");
        vm.OpenReport(b.Reports[4]);
        Check(vm.AnyWar55 && vm.Cinnabar43 && vm.Groups.Single(x=>x.Active).Key=="4","opening exact report resets grade");
        vm.OnFinalize();
    }
}
