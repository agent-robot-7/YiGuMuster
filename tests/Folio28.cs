using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void PrintFolio28(Dictionary<string,object> views)
    {
        var b=new Book(30188);
        var r=new Roll{Day=1,Date="建安十六年十二月廿八"};
        foreach(string label in new[]{"虎豹骑","幽州义勇","白马义从","陷阵营","青州弓手","汉中弩兵","并州飞骑","重装大戟士","丹阳精兵","西凉铁骑"})
            r.Get(new UnitKind{Id="sample28"+label,Label=label}).Count=3;
        b.Reconcile(r);
        var p=b.All.Last();
        p.Name="皇甫云长子敬";p.CustomTitle="虎牢关前白马先锋";p.Favorite=true;p.Squad=true;
        p.Memo=String.Concat(Enumerable.Repeat("先登陷阵斩将夺旗",10));
        p.Kills=12345;p.EstimatedKills=678;
        p.Bio=String.Concat(Enumerable.Repeat("年少从军，常护粮道。",9));
        p.Note("建安十七年十一月廿九","参战 · 虎牢关 · 守城战 · 对阵曹操 · 胜利 · 击杀 16");
        for(int i=0;i<23;i++)
        {
            var row=new WarRow{No=p.No,Unit=p.Unit,Fought=true,Kills=i+2,Estimated=1};
            row.Elites.Add(new EliteKill{Id="test",Name="虎豹骑",Tier=7,Kills=1,Estimated=1});
            var battle=new WarReport{Own=true,Date="建安十七年九月"+(i+1)+"日",Year=170+i/2,Day=i+15,
                Title="虎牢关 · 守城战 · 对阵曹操 · 胜利",EliteKnown=true,Dead=i%5,Wounded=i%4};
            battle.Rows.Add(row);b.Reports.Add(battle);
        }
        var vm=new RosterVM(b,333,"建安十七年十二月廿九","皇甫云长子敬",unused=>{},(a,c)=>"");
        Check(vm.Card.FullName==p.Name && vm.Card.Headline.Length==8 && vm.Card.Kills=="13023","long personal name, badge and unified count");
        Check(vm.GroupPaged && vm.PeoplePaged && vm.IsMarked && vm.IsChosen,"visible team, favorite and both pagers");
        Check(vm.Card.HistoryRows[0].HistoryLine.Contains("胜利") && vm.Card.HistoryRows[0].HistoryLine.Contains("\n"),"wrap battle at phrase boundary");
        views["wide-name"]=CaptureDesk(vm);
        vm.ExecuteHonors();
        Check(vm.HonorsFront && !vm.BookText && vm.Card.MemoText.Length==80,"full memo and award information");
        views["full-memo"]=CaptureDesk(vm);
        vm.ExecuteDetailNext();
        Check(!vm.HonorsFront && vm.BookText,"promotion path page");
        views["career-path"]=CaptureDesk(vm);
        while(vm.MorePages)vm.ExecuteDetailNext();
        Check(vm.Body.Contains("折将先锋") && vm.Body.Contains("首次击倒或击杀敌将"),"officer award in honor conditions");
        views["conditions"]=CaptureDesk(vm);
        vm.ExecuteBack();
        vm.ExecuteMemo();views["edit-memo"]=CaptureDesk(vm);
        Check(vm.EditCount=="80 / 80 字" && vm.EditHeight==132f,"memo capacity");
        vm.ExecuteBack();
        vm.ExecuteRename();views["rename"]=CaptureDesk(vm);
        Check(vm.EditCount=="6 / 6 字" && vm.EditHeight==68f,"compact name editor");
        vm.ExecuteBack();
        vm.ExecuteTitle();
        vm.EditText="  白马先锋 ";
        Check(vm.EditCount=="4 / 8 字" && vm.EditHeight==68f,"title counter follows saved text");
        vm.ExecuteBack();
        vm.Scroll(384,315,true);vm.Scroll(1049,315,true);
        Check(vm.HavePreviousGroup && vm.HavePrevious,"both wheel regions at the trailing edge");
        views["two-pages"]=CaptureDesk(vm);
        vm.ExecuteGroupBack();vm.ExecutePrevious();
        vm.Scroll(387,405,true);vm.Scroll(405,185,true);
        Check(!vm.HavePreviousGroup && !vm.HavePrevious,"no scrolling from dividers or search controls");
        vm.SearchText=p.Name;
        Check(vm.HasSearch && !vm.GroupPaged && !vm.PeoplePaged,"search page visibility");
        views["search"]=CaptureDesk(vm);
        vm.ExecuteClear();vm.ExecuteBatch();
        Check(!vm.HasSearch && vm.TeamTools && vm.BatchPicking,"batch picker exposes team commands");
        views["batch"]=CaptureDesk(vm);
        vm.ExecuteBatch();vm.ExecuteTeam();
        Check(vm.TeamList && vm.TeamTools && !vm.BatchPicking,"team filter exposes team commands");
        vm.ExecuteClearTeam();views["clear-team"]=CaptureDesk(vm);
        vm.ExecuteBack();vm.ExecuteReports();
        Check(vm.Brief && vm.BattleFigures.Count==6 && vm.BattleFigures[4].Count=="25" && vm.BattleFigures[5].Count=="2" &&
            vm.Victory && vm.SummaryTroops=="虎豹骑×2" && vm.BattleCitations[0].Count.Contains(p.Name),"detailed report uses corrected totals");
        vm.ExecuteBattleElite();
        Check(vm.EnemyTable && vm.EnemyRows.Single().Count=="2" && !vm.BookText,"tier table single source");
        vm.ExecuteDetailNext();
        Check(vm.EnemyRows.Single().Title==p.Name && vm.EnemyRows.Single().Subtitle=="虎豹骑","per soldier tier table");
        views["elite-person"]=CaptureDesk(vm);
        vm.ExecuteBack();
        vm.ExecuteStats();
        Check(vm.Stats && !vm.EnemyTable && vm.HasAnnual && vm.ArmyFigures.Count==6 && vm.ArmyKills=="13023","annual totals and no stale table");
        vm.ExecuteTrends();vm.ExecuteChartLosses();vm.ExecuteEarlier();
        Check(vm.Earlier && vm.Later && vm.ChartThree && vm.DualSeries,"chart navigation");
        views["two-series"]=CaptureDesk(vm);
        vm.ExecuteGraphBack();vm.OnFinalize();

        var fresh=new RosterVM(new Book(5),0,"建安元年正月初一","主公",x=>{},(a,c)=>"");
        views["empty"]=CaptureDesk(fresh);
        fresh.ExecuteReports();views["no-reports"]=CaptureDesk(fresh);
        fresh.ExecuteStats();views["no-years"]=CaptureDesk(fresh);
        fresh.ExecuteTrends();views["no-points"]=CaptureDesk(fresh);
        fresh.OnFinalize();
        Console.WriteLine("PASS folio, large values, history, eight-character titles, 80-character notes, no stale paging and filters.");
    }
}
