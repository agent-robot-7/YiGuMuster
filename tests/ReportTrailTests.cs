using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckRosterLinks(Dictionary<string,object> views)
    {
        var book=new Book(3535);
        var kind=new UnitKind{Id="guard",Label="白马义从"};
        book.Reconcile(Stock(kind,29));
        var veteran=book.All[10];
        veteran.Name=book.All.Last().Name="高远";
        string[] places={"白马附近","濮阳","官渡附近","陈留郡-封丘县附近","乌巢","延津","新野城","江夏附近","夏口","宛城","汝南"};
        foreach(var p in book.All)p.Favorite=true;
        for(int i=0;i<places.Length;i++)
        {
            var battle=new WarReport{Own=i!=2,Title=places[i]+" · "+(i%2==0?"守城战":"野战进攻")+" · 对阵"+
                new[]{"曹仁","夏侯渊","张辽","徐晃"}[i%4]+" · 胜利",Day=30+i,Date="建安五年 春 三月 "+(i+1)+"日"};
            foreach(var p in book.All)
            {
                bool fought=p!=veteran || i!=2;
                var row=new WarRow{No=p.No,Unit=kind.Label,Fought=fought,Kills=fought?(p.No+i)%4:0,Away=i==2};
                if(p==veteran && i%3==0)row.Officers=new[]{new[]{"许褚","夏侯惇","张辽","曹洪"}[i/3]};
                if(p.No==4 && i==9)row.Officers=new[]{"于禁"};
                row.Credit(p,false);battle.Rows.Add(row);p.Battles++;
                p.Note(battle.Date,(fought?"参战":"随军")+" · "+battle.Title+(row.Officers.Length>0?" · "+row.OfficerLine:""));
            }
            book.Reports.Add(battle);
        }
        var vm=new RosterVM(book,43,"建安五年 春 三月 中旬","陈昭",x=>{},(k,n)=>"");
        RankOfficerVictories(vm);
        Check(vm.Card.Person==veteran && vm.Soldiers[0].Count=="击败 4 次","rank and card match");
        views["officer-rank"]=CaptureDesk(vm);
        vm.ExecuteFavorites();vm.SearchText=kind.Label;vm.Groups[1].ExecuteChoose();
        vm.ExecuteNext();vm.ExecuteNext();vm.Soldiers[2].ExecuteChoose();
        Check(vm.Card.Person==veteran && vm.SoldierPage=="3 / 4","select veteran on third page");
        vm.Card.ExecuteToggleHistory();vm.Card.ExecuteOlder();
        string page=vm.Card.HistoryPage;
        vm.Card.ExecuteServiceReports();
        Check(vm.Brief && vm.CanReturnFromReport && vm.ReportBackLabel=="返回个人军籍" &&
            vm.GroupPage=="1 / 2" && vm.Soldiers.Single().Person==veteran && vm.SearchText=="#0011",
            "personal dispatches exclude the namesake");
        views["personal-reports"]=CaptureDesk(vm);
        Check(vm.PersonalReportList && vm.ServiceBattles.Count==8 && vm.ServiceBattles[0].Active &&
            vm.ServiceBattles[1].UnitOfficers=="1" && vm.ServiceBattles[0].Count=="1" && vm.ServiceBattles[1].Count=="0",
            "individual reports show eight rows of personal kills and officer credit");
        vm.ServiceBattles[1].ExecuteChoose();
        Check(vm.ServiceBattles[1].Active && vm.BriefSite.Contains("宛城") && vm.Card.Person==veteran,"personal war row opens matching report");
        vm.Scroll(805,630,true);
        Check(vm.ServiceBattles.Count==3 && vm.ServiceBattles.First().Status=="随军" && vm.HavePreviousGroup,"scroll both personal dispatch columns");
        vm.ServiceBattles[0].ExecuteChoose();
        Check(vm.Brief && vm.Card.Person==veteran && vm.Soldiers[0].Count=="0 杀" && vm.DetailTitle=="别部战报",
            "service report includes away noncombatants");
        vm.Soldiers[0].ExecuteChoose();vm.ExecuteHonors();
        Check(vm.DismissDetail() && vm.ShowCard && vm.DismissDetail() && vm.Brief &&
            vm.HavePreviousGroup && vm.SearchText=="#0011","escape honors to card to same report");
        Check(vm.DismissDetail() && vm.ShowCard && vm.Card.Person==veteran && vm.FavoriteList &&
            !vm.Card.ShowLife && vm.Card.HistoryPage==page && vm.SoldierPage=="3 / 4" && vm.GroupFiltered &&
            vm.SearchText==kind.Label && !vm.CanReturnFromReport,"escape restores filter, group, soldier, expanded history and page");
        vm.Card.ExecuteServiceReports();vm.ExecuteClear();vm.BattleCitations[0].ExecuteChoose();
        Check(vm.Brief && !vm.PersonalReportList && vm.SortTitle=="筛选 · 首功" && vm.Soldiers.Count>1,"leaders from full battle");
        views["dispatch-leaders"]=CaptureDesk(vm);
        vm.Soldiers[1].ExecuteChoose();var leader=vm.Card.Person;
        vm.Card.ExecuteServiceReports();vm.ExecuteReturnFromReport();
        Check(vm.ShowCard && vm.Card.Person==leader && vm.SortTitle=="筛选 · 首功" && vm.CanReturnFromReport,
            "nested return restores previous battle, scope and person");
        vm.ExecuteReturnFromReport();
        Check(vm.FavoriteList && vm.Card.Person==veteran,"return to original favorite");
        vm.Sections[0].ExecuteChoose();vm.ExecuteClear();vm.ExecuteMarchPick();vm.Soldiers[3].ExecuteChoose();
        var chosen=vm.Card.Person;
        vm.Card.ExecuteServiceReports();vm.ExecuteReturnFromReport();
        Check(vm.Picking31 && vm.MarchSendLabel=="调遣 1 人" && vm.Card.Person==chosen && vm.Soldiers[3].SelectedTroop,
            "report link retained a pending selection without issuing orders");
        Check(vm.DismissDetail() && !vm.Picking31 && !chosen.OnMarch,"escape selection issues no orders");
        vm.ExecuteReports();vm.ExecuteNext();vm.Soldiers[4].ExecuteChoose();var focus=vm.Card.Person;
        Check(vm.DismissDetail() && vm.Brief && vm.Card.Person==focus && vm.HavePrevious && !vm.DismissDetail(),
            "manual report card returns to summary, next escape exits without looping");
        vm.OnFinalize();
        book.Reports.Clear();
        vm=new RosterVM(book,43,"今日","陈昭",x=>{},(k,n)=>"");
        vm.Card.ExecuteServiceReports();
        Check(vm.IsEmpty && vm.Panel && vm.Footer.Contains("暂无") && vm.DismissDetail() && vm.ShowCard,"empty reports return to soldier");
        vm.OnFinalize();
    }
}
