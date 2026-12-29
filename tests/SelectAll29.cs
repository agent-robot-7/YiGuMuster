using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckSelectAll29(UnitKind a,UnitKind b)
    {
        var book=new Book(2941);
        var roll=Stock(a,30);
        roll.Get(b).Count=4;
        book.Reconcile(roll);
        var men=book.All.Where(p=>p.Kind==a.Id).OrderBy(p=>p.No).ToList();
        var others=book.All.Where(p=>p.Kind==b.Id).ToList();
        foreach(var p in men.Take(23).Concat(others))p.Memo="西营轮值";
        men[0].Squad=men[29].Squad=others[0].Squad=true;
        men[1].Wounded=true;
        men[20].Exit="阵亡";
        men[21].Post="wudu";men[21].PostName="武都";
        men[22].Exit="离队";

        var vm=new RosterVM(book,65,"今日","主公",close=>{},(id,no)=>"");
        vm.ExecuteSelectAll();
        Check(!vm.CanSelectAll && book.All.Count(p=>p.Squad)==3,"inactive bulk command cannot alter selection");
        vm.Sections[6].ExecuteChoose();
        vm.ExecuteGroupName();
        vm.SearchText="西营轮值";
        vm.Groups.Single(x=>x.Title==a.Label).ExecuteChoose();
        vm.ExecuteNext();
        var selected=vm.Card.Person;
        var page=vm.SoldierPage;
        vm.ExecuteBatch();
        Check(vm.BatchPicking && vm.CanSelectAll && vm.SearchText=="西营轮值" &&
            vm.Card.Person==selected && vm.SoldierPage==page && vm.HaveNext && vm.HavePrevious,
            "enter batch without dropping section, group, query, page or focus");
        vm.ExecutePageAdd();
        Check(vm.Soldiers.All(x=>x.SelectedTroop) && book.All.Count(p=>p.Squad)==11 &&
            vm.CanSelectAll && vm.SelectAllLabel=="全选","page command still only adds this page");
        vm.ExecuteSelectAll();
        Check(men.Take(20).All(p=>p.Squad) && men[1].Squad && men[1].Wounded &&
            !men.Skip(20).Take(9).Any(p=>p.Squad),"select across pages keeps wounded flag and excludes unavailable soldiers");
        Check(men[29].Squad && others[0].Squad && !others.Skip(1).Any(p=>p.Squad) &&
            book.All.Count(p=>p.Squad)==22,"preserve hidden picks without adding hidden nonmembers");
        Check(vm.Footer.Contains("新增 11 人") && vm.Footer.Contains("已选 9 人") &&
            vm.Footer.Contains("略过 3 人") && !vm.CanSelectAll && vm.SelectAllLabel=="已全选",
            "bulk feedback distinguishes newly selected, existing and skipped");
        vm.ExecuteSelectAll();
        Check(vm.Card.Person==selected && vm.SoldierPage==page && book.All.Count(p=>p.Squad)==22,
            "repeat select all preserves the same people and focus");
        vm.ExecuteNext();
        Check(vm.Soldiers.All(x=>x.SelectedTroop) && !vm.CanSelectAll,"selection appears on the last page");
        vm.Soldiers[0].ExecuteChoose();
        Check(vm.CanSelectAll && vm.SelectAllLabel=="全选" && book.All.Count(p=>p.Squad)==21,
            "one click can remove a soldier from the full selection");
        vm.ExecuteSelectAll();
        vm.SearchText="绝无匹配的备注";
        vm.ExecuteSelectAll();
        Check(vm.IsEmpty && !vm.CanSelectAll && book.All.Count(p=>p.Squad)==22,"empty result cannot select hidden rows");
        vm.ExecuteClear();
        vm.ExecuteGroupName();
        vm.Groups.Single(x=>x.Title==b.Label).ExecuteChoose();
        Check(vm.CanSelectAll,"switching group recalculates eligibility");
        vm.ExecuteClearTeam();vm.ExecuteSelectAll();
        Check(vm.Confirmable && book.All.Count(p=>p.Squad)==22,"no accidental selection during clear confirmation");
        vm.ExecuteBack();
        vm.ExecuteBatch();vm.ExecuteTeam();vm.ExecuteSelectAll();
        Check(!vm.BatchPicking && vm.TeamList && !vm.CanSelectAll && book.All.Count(p=>p.Squad)==22,
            "self-selected view never expands selection implicitly");
        vm.ExecuteClearTeam();vm.ExecuteCommit();
        Check(vm.IsEmpty && !book.All.Any(p=>p.Squad),"clear the entire team still requires confirmation");
    }
}
