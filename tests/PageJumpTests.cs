using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckPageJump(Dictionary<string,object> views)
    {
        var book=new Book(35004);
        var roll=new Roll{Day=12,Date="建安九年三月初五"};
        var units=new[]{"白马义从","虎豹骑","西凉铁骑","青州弓手","重装大戟士","幽州义勇",
            "并州飞骑","中原轻骑","荆州军士","丹阳精兵","先登死士","汉中弩兵"};
        var numbers=new[]{38,32,26,23,20,18,17,31,24,26,19,26};
        for(int i=0;i<units.Length;i++)
            roll.Get(new UnitKind{Id="troop"+i,Label=units[i]}).Count=numbers[i];
        book.Reconcile(roll);
        foreach(var p in book.All)
        {
            p.Kills=p.No*7%19;
            p.Battles=8;p.CombatCount=p.Kills==0?3:8;
            p.Note("建安九年八月初九","参战 · 官渡附近 · 野战进攻 · 胜利");
            if(p.No%7==0)p.Favorite=true;
        }
        var vm=new RosterVM(book,208,"建安九年八月十一","陈昭",x=>{},(k,n)=>"");
        vm.Soldiers[3].ExecuteChoose();
        var start=vm.Card.Person;
        vm.ExecuteJumpPeople();
        Check(vm.JumpOpen && vm.JumpTitle.Contains("名册") && vm.JumpTitle.Contains("38 页") &&
            vm.JumpInput=="" && vm.JumpHint.Contains("第 1 页"),"empty page entry with current page and ceiling");
        foreach(string invalid in new[]{"","0","-3","1.2","２页","３９","2 3","999999999999999999"})
        {
            vm.JumpInput=invalid;vm.ExecuteJumpGo();
            Check(vm.JumpOpen && vm.Card.Person==start && vm.JumpHint.Contains("请输入"),
                "page error retains current soldier and dialog "+invalid);
        }
        vm.JumpInput="２６";
        Check(vm.JumpInput=="26" && !vm.JumpHint.Contains("请输入"),"wide digits and corrected input");
        views["page-jump"]=CaptureDesk(vm);
        vm.ExecuteJumpGo();
        Check(!vm.JumpOpen && vm.SoldierPage=="26 / 38" && vm.Card.Person.No==100,"direct page jump");
        vm.ExecuteJumpPeople();vm.ExecuteJumpAhead();
        Check(!vm.JumpOpen && vm.SoldierPage=="36 / 38","forward ten pages");
        vm.ExecuteJumpPeople();vm.ExecuteJumpAhead();
        Check(!vm.JumpOpen && !vm.HaveNext && vm.Soldiers.Count==4,"clamp to partial last page");
        vm.ExecuteJumpPeople();vm.ExecuteJumpBehind();
        Check(!vm.JumpOpen && vm.SoldierPage=="28 / 38","back ten pages");
        vm.ExecuteJumpPeople();vm.ExecuteJumpFirst();vm.Soldiers[5].ExecuteChoose();
        start=vm.Card.Person;
        vm.ExecuteJumpPeople();vm.ExecuteJumpBehind();
        Check(!vm.JumpOpen && !vm.HavePrevious && vm.Card.Person==start,"clamped jump on same page preserves active row");
        vm.ExecuteJumpPeople();vm.JumpInput="12";vm.ExecuteJumpCancel();vm.ExecuteJumpGo();
        Check(!vm.JumpOpen && vm.JumpInput=="" && vm.Card.Person==start,"cancel and late enter are harmless");
        vm.ExecuteJumpPeople();vm.Scroll(570,460,true);vm.Scroll(200,460,true);
        Check(vm.JumpOpen && vm.DismissDetail() && !vm.JumpOpen && !vm.HavePreviousGroup &&
            vm.Card.Person==start,"wheel cannot move either list through the popup, escape cancels");
        vm.ExecuteJumpGroups();
        Check(vm.JumpOpen && vm.JumpTitle.Contains("兵种") && vm.JumpTitle.Contains("2 页"),"left pages use own count");
        vm.ExecuteJumpLast();
        Check(!vm.JumpOpen && !vm.HaveNextGroup && vm.Card.Person==start && !vm.HavePrevious,
            "left jump does not force a new troop or soldier");
        vm.Groups[0].ExecuteChoose();
        string kind=vm.Card.Person.Kind;
        vm.ExecuteSort();vm.SortOptions[1].ExecuteChoose();
        vm.ExecuteBatch();vm.Soldiers[1].ExecuteChoose();var picked=vm.Card.Person;
        vm.ExecuteJumpPeople();vm.ExecuteJumpLast();
        Check(vm.GroupFiltered && vm.HavePreviousGroup && !vm.HaveNext && vm.HavePrevious && vm.SortTitle.Contains("击杀") &&
            vm.Soldiers.All(x=>x.Person.Kind==kind) && picked.Squad && book.All.Count(p=>p.Squad)==1,
            "page jump preserves sorting, troop and batch selection without clicking rows");
        vm.ExecuteBatch();vm.ExecuteMemo();vm.EditText="待封赏";vm.ExecuteJumpGroups();vm.ExecuteJumpPeople();
        Check(!vm.JumpOpen && vm.Editing && vm.EditText=="待封赏","jump cannot interrupt an edit");
        vm.ExecuteBack();vm.ExecuteClearTeam();vm.ExecuteJumpPeople();
        Check(vm.Confirmable && !vm.JumpOpen,"jump cannot bypass confirmation");
        vm.ExecuteBack();vm.ExecuteSort();vm.ExecuteJumpGroups();
        Check(vm.SortOpen && !vm.JumpOpen,"one popup at a time");vm.ExecuteCloseSort();
        vm.ExecuteAll();vm.SearchText="#"+picked.Number;vm.ExecuteJumpPeople();vm.ExecuteJumpGroups();
        Check(!vm.JumpOpen && vm.Card.Person==picked,"one-page lists cannot open page jump");

        for(int i=0;i<17;i++)
        {
            var battle=new WarReport{Own=true,Day=30+i,Title="濮阳附近 · 野战进攻 · 胜利",Date="建安九年四月"+(1+i)+"日"};
            foreach(var p in book.All.Take(20))battle.Rows.Add(new WarRow{No=p.No,Unit=p.Unit,Fought=true});
            book.Reports.Add(battle);
        }
        vm.ExecuteReports();string summary=vm.Body;
        vm.ExecuteJumpGroups();
        Check(vm.JumpOpen && vm.JumpTitle.Contains("军报") && vm.JumpTitle.Contains("3 页"),"report page count");
        vm.JumpInput=" ３ ";vm.ExecuteJumpGo();
        Check(vm.Brief && vm.Body==summary && vm.GroupPage=="3 / 3" && vm.SoldierPage=="1 / 3",
            "jumping through report list does not switch selected battle");
        vm.ExecuteJumpPeople();vm.ExecuteJumpLast();
        Check(vm.Brief && vm.Body==summary && vm.GroupPage=="3 / 3" && vm.SoldierPage=="3 / 3" && vm.Soldiers.Count==4,
            "paged participants preserve summary and report index");
        vm.OnFinalize();
    }
}
