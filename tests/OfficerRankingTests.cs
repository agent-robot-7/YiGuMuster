using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void RankOfficerVictories(RosterVM vm)
    {
        vm.ExecuteSort();vm.SortOptions.Single(x=>x.Title=="击败敌将").ExecuteChoose();
    }
    private static void CheckLegacyOfficerRanking(Book book)
    {
        var vm=new RosterVM(book,42,"今日","主公",x=>{},(k,n)=>"");
        RankOfficerVictories(vm);
        Check(vm.Soldiers.All(x=>x.Count=="击败 0 次"),"no false credits from free text on a legacy save");
        vm.OnFinalize();
    }
    private static void CheckRestoredOfficerRanking(Book book,int first,int second)
    {
        var vm=new RosterVM(book,42,"今日","主公",x=>{},(k,n)=>"");
        RankOfficerVictories(vm);
        Check(vm.Soldiers[0].Person.No==first && vm.Soldiers[0].Count=="击败 2 次" &&
            vm.Soldiers.Single(x=>x.Person.No==second).Count=="击败 1 次",
            "restored records include ordinary knockouts in officer ranking");
        vm.OnFinalize();
    }
    private static void CheckOfficerRankingAndSelection(UnitKind kind)
    {
        var book=new Book(34902);book.Reconcile(Stock(kind,17));
        foreach(var p in book.All){p.Favorite=true;p.Squad=true;p.Memo="北营老兵";}
        var a=book.All[11];var b=book.All[3];
        a.Name=b.Name="同名甲";
        var away=new WarReport{Own=false,Title="北海 · 守城战",Date="昨日"};
        away.Rows.Add(new WarRow{No=a.No,Unit=a.Unit,Fought=true,Officers=new[]{"徐晃","张辽"}});
        var main=new WarReport{Own=true,Title="白马 · 野战进攻",Date="今日"};
        foreach(var p in book.All)
        {
            var row=new WarRow{No=p.No,Unit=p.Unit,Fought=true};
            if(p==a || p==b)row.Officers=new[]{"徐晃"};
            main.Rows.Add(row);
        }
        book.Reports.Add(away);book.Reports.Add(main);
        var vm=new RosterVM(book,45,"今日","主公",x=>{},(k,n)=>"");
        RankOfficerVictories(vm);
        Check(vm.Card.Person==a && vm.Soldiers[0].Count=="击败 3 次" && vm.Soldiers[1].Person==b &&
            vm.Soldiers[1].Count=="击败 1 次" && vm.Soldiers[2].Person.No==1 && vm.Soldiers[2].Count=="击败 0 次",
            "own and away battles credited by number, ties ordered by service number");
        vm.SearchText="同名甲";
        Check(vm.Soldiers.Count==2 && vm.Soldiers[0].Person==a && vm.Soldiers[0].Count=="击败 3 次" &&
            vm.Soldiers[1].Person==b && vm.Soldiers[1].Count=="击败 1 次",
            "filter retains career officer totals and separates identical names");
        vm.SearchText="北营老兵";vm.ExecuteNext();vm.Soldiers[3].ExecuteChoose();
        var selected=vm.Card.Person;
        vm.ExecuteTitle();vm.EditText="折冲";vm.ExecuteCommit();
        Check(vm.ShowCard && vm.HavePrevious && vm.Card.Person==selected && vm.Soldiers[3].Active &&
            vm.Soldiers[3].BannerTitle=="折冲","editing a matching soldier keeps filtered page and selected row");
        var next=vm.Soldiers[4].Person;
        vm.ExecuteMemo();vm.EditText="调东营";vm.ExecuteCommit();
        Check(vm.HavePrevious && vm.Card.Person==next && vm.Soldiers[3].Active && vm.SearchText=="北营老兵",
            "edited record no longer matches, choose next remaining row");
        vm.ExecuteFavorites();vm.ExecuteNext();vm.ExecuteNext();var last=vm.Card.Person;
        vm.ExecuteFavorite();
        Check(!last.Favorite && vm.HavePrevious && !vm.HaveNext && vm.Soldiers.Last().Active,
            "unfavorite final page chooses previous last row");
        vm.ExecuteTeam();vm.ExecuteNext();vm.Soldiers[4].ExecuteChoose();next=vm.Soldiers[5].Person;
        vm.ExecuteSquad();
        Check(vm.HavePrevious && vm.Card.Person==next && vm.Soldiers[4].Active,
            "remove from squad keeps neighboring soldier on current page");

        vm.ExecuteReports();vm.SearchText="白马";
        vm.ExecuteSort();vm.SortOptions[1].ExecuteChoose();
        vm.ExecuteNext();vm.Soldiers[4].ExecuteChoose();selected=vm.Card.Person;
        vm.ExecuteMemo();vm.EditText="守城";vm.ExecuteCommit();
        Check(vm.ShowCard && vm.HavePrevious && vm.Card.Person==selected && vm.SortTitle.Contains("参战") &&
            vm.Soldiers[4].Active && vm.SearchText=="白马","report edit preserves person, report scope and page");
        vm.SearchText="同名甲";vm.Soldiers[1].ExecuteChoose();selected=vm.Card.Person;
        vm.ExecuteRename();vm.EditText="白虎玄";vm.ExecuteCommit();
        Check(vm.Brief && selected.Name=="白虎玄" && vm.Soldiers.Single().Person!=selected,
            "when no longer matching, show the report, not a different soldier's card");
        vm.OnFinalize();
    }
}
