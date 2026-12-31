using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckMarchView(Dictionary<string,object> views)
    {
        var b=new Book(315);
        int n=0;
        foreach(string name in new[]{"陈峻","李衡","周启","夏侯青","庞安","杨武","孙让","高平","刘兴","魏仪","吕宁","张顺"})
        {
            n++;
            var p=new Person{No=n,Name=name,Unit=n<=9?"西凉铁骑":"白马义从",Kind=n<=9?"heavy":"light",
                Joined="建安六年正月初四",JoinedDay=4,Source="从洛阳驻军调入",Initial="西凉轻骑",
                Bio="初随乡勇护送军粮，后随军北上，擅长骑射。",Origin="凉州武威",Kills=23-n,Wounded=n==2};
            p.Note(p.Joined,"入伍 · "+p.Source);b.Register(p);
        }
        b.All[0].Squad=true;
        Check(b.CreateCorps("破阵营","建安六年二月初九",b.All)==null,"dispatch corps");
        var vm=new RosterVM(b,113,"建安六年九月初三","陈昭",x=>{},(id,no)=>"");
        int room=38;
        vm.ReadHour=()=>600;
        vm.PlanMarch=people=>{
            var ready=Plan31(people,"c/zhao",room);
            var full=Plan31(people,"c/guan",1,"关羽所部");
            var busy=Plan31(people,"c/zhang",26,"张飞所部");busy.Error="交战或围城中";busy.Limit=0;
            var far=Plan31(people,"c/ma",53,"马超所部");
            foreach(var key in far.Travel.Keys.ToArray())far.Travel[key]=120;
            return new List<MarchPlan>{ready,full,busy,far};
        };
        var original=vm.Card.Person;
        original.Exit="离队";
        vm.ExecuteMarchShortcut();
        Check(!vm.PickOpen && !vm.MarchSheet && vm.Footer.Contains("在役") && !b.Marching.Any(),
            "an inactive card cannot silently redirect the order to an available soldier");
        original.Exit="";
        bool direction=vm.Ascending41;
        foreach(var edit in new Action[]{vm.ExecuteRename,vm.ExecuteMemo,vm.ExecuteTitle})
        {
            edit();vm.EditText="百战精兵";
            vm.ExecuteSort();vm.ExecuteReverse41();vm.ExecuteMarchPick();vm.ExecuteMarchShortcut();
            Check(vm.Editing && vm.EditText=="百战精兵" && vm.Card.Person==original && !vm.SortOpen &&
                vm.Ascending41==direction && !vm.Picking31 && !vm.PickOpen && vm.Footer.Contains("保存"),
                "sort and dispatch cannot discard a name, memo or title draft");
            vm.ExecuteBack();
        }
        vm.ExecuteReverse41();
        Check(vm.Ascending41!=direction,"reverse works after cancelling edits");
        vm.ExecuteReverse41();vm.ExecuteSort();
        Check(vm.SortOpen && vm.Card.Person==original,"sort menu re-enabled after cancelling edits");
        vm.ExecuteCloseSort();
        vm.ExecuteMarchShortcut();
        Check(!vm.PickOpen && vm.MarchTargets && vm.MarchHead.Contains(original.Name) &&
            vm.MarchHead.Contains(original.Number) && !vm.Confirmable,"current soldier goes directly to destinations");
        vm.ExecuteBack();
        Check(vm.Card.Person==original && !vm.MarchSheet && b.Marching.Count==0,"cancel single dispatch preserves roster focus");
        vm.ExecuteNext();vm.Soldiers.Last().ExecuteChoose();
        var other=vm.Card.Person;
        Check(other!=original && vm.HavePrevious,"switch to a soldier on a later page");
        vm.ExecuteMarchShortcut();
        vm.MarchRows[0].ExecuteChoose();
        Check(vm.MarchReview && vm.MarchRows.Single().Person==other && vm.Card.Person==other && !b.Marching.Any(),
            "review only the current service number");
        vm.ExecuteReverse41();vm.ExecuteSort();vm.ExecuteMarchPick();vm.ExecuteMarchShortcut();
        Check(!vm.SortOpen && !vm.Picking31 && !vm.PickOpen && vm.Ascending41==direction &&
            vm.MarchReview && vm.MarchRows.Single().Person==other && vm.Footer.Contains("调令"),
            "do not interrupt the single-person order review");
        vm.ExecuteBack();vm.ExecuteBack();
        Check(vm.Card.Person==other && vm.HavePrevious && !b.Marching.Any(),"back from review retains the exact card");
        vm.ExecutePrevious();
        vm.ExecuteMarchPick();vm.Soldiers[0].ExecuteChoose();vm.Soldiers[1].ExecuteChoose();
        vm.ExecuteNext();vm.Soldiers[0].ExecuteChoose();vm.ExecutePrevious();
        Check(vm.MarchSendLabel=="调遣 3 人" && vm.Soldiers.Count(x=>x.SelectedTroop)==2 && b.All[0].Squad,"cross-page selection independent from squad");
        vm.ExecuteMarchSend();
        Check(vm.MarchSheet && vm.MarchTargets && !vm.Confirmable && vm.MarchRows.Count==4,"destination panel");
        vm.ExecuteSort();vm.ExecuteReverse41();vm.ExecuteMarchClear();vm.ExecuteMarchAll();vm.ExecuteMarchPick();
        Check(!vm.SortOpen && vm.MarchTargets && vm.MarchSendLabel=="调遣 3 人" && vm.Ascending41==direction,
            "retain the dispatch list while choosing a destination");
        vm.MarchRows[1].ExecuteChoose();Check(!vm.Confirmable && vm.Footer.Contains("名额"),"no overbooking");
        vm.MarchRows[0].ExecuteChoose();room=2;vm.ExecuteCommit();
        Check(vm.MarchTargets && b.Marching.Count==0,"capacity rechecked on confirmation");
        vm.ExecuteBack();vm.ExecuteMarchClear();room=38;
        vm.ExecuteMarchAll();vm.ExecuteMarchSend();
        views["march-targets"]=CaptureDesk(vm);
        vm.MarchRows[0].ExecuteChoose();
        Check(vm.MarchReview && vm.Confirmable && vm.MarchRows.Count==6 && vm.MorePages,"dispatch review paged");
        views["march-review"]=CaptureDesk(vm);
        vm.ExecuteDetailNext();Check(vm.MarchRows[0].Person.No==7 && !vm.MorePages,"list second page");
        vm.ExecuteMarchSend();vm.ExecuteReverse41();vm.ExecuteSort();
        Check(vm.MarchReview && vm.MarchRows[0].Person.No==7 && !vm.SortOpen && vm.Ascending41==direction,
            "retain review page when the player presses the dispatch button again");
        vm.ExecuteBack();vm.ExecuteBack();vm.ExecuteMarchPick();
        Check(!vm.Picking31 && b.Marching.Count==0 && vm.MarchTools,"back does not issue");
        vm.ExecuteOwnCamp();Command27(vm,"现役成员");
        vm.SearchText="#0001";Check(vm.Soldiers.Count==1 && vm.MarchShortcut=="整营调遣","corps button");
        vm.ExecuteMarchShortcut();vm.MarchRows[0].ExecuteChoose();vm.ExecuteCommit();
        Check(b.Marching.Count==12 && vm.OrderLabel=="调令 12" && b.All[0].Squad,"entire company independent of search");
        vm.ExecuteOrders();vm.ExecuteRecord();
        Check(vm.MarchBatchCancel && vm.MarchSheet && vm.CommitLabel=="撤销此令","cancel offers");
        views["march-order"]=CaptureDesk(vm);
        vm.ExecuteMarchBatch();views["march-cancel"]=CaptureDesk(vm);
        vm.ExecuteBack();vm.ExecuteCommit();
        Check(b.Marching.Count==11 && vm.OrderLabel=="调令 11","individual cancel");
        vm.ExecuteRecord();vm.ExecuteMarchBatch();vm.ExecuteCommit();
        Check(b.Marching.Count==0 && vm.OrderLabel=="调令 0" && !vm.HaveCard,"batch cancel remaining");
        vm.OnFinalize();
        b.Reconcile(Stock(new UnitKind{Id="heavy",Label="西凉铁骑"},8,1),ToColumn(new Roll(),
            Stock(new UnitKind{Id="heavy",Label="西凉铁骑"},1)));
        vm=new RosterVM(b,113,"建安六年九月初三","陈昭",x=>{},(id,no)=>"");
        room=0;
        vm.ReadHour=()=>600;vm.PlanMarch=people=>new List<MarchPlan>{Plan31(people,March.Main,room)};
        vm.SectionTabs[2].ExecuteChoose();
        Check(vm.RecordAction=="调回主队" && vm.CanOpenRecord,"personal recall");
        var away=vm.Card.Person;
        vm.ExecuteRecord41();
        Check(vm.MarchTargets && !vm.PickOpen && !vm.Confirmable && vm.Footer.Contains("名额") && !b.Marching.Any(),
            "a full main party explains the blocked recall and never opens an unrelated picker");
        vm.ExecuteBack();room=2;vm.ExecuteRecord41();
        Check(!vm.PickOpen && vm.MarchReview && vm.Confirmable && vm.MarchRows.Single().Person==away &&
            away.Detached && !b.Marching.Any(),"review this detached soldier immediately without issuing");
        vm.ExecuteBack();
        Check(vm.MarchTargets && !b.Marching.Any(),"detached recall can return to destination choice");
        vm.ExecuteBack();vm.ExecuteRecord41();
        vm.ExecuteCommit();
        Check(b.Marching.Single()==away && away.Marching.To==March.Main,"recall issued from current dossier");
        vm.OnFinalize();
        var g=new Book(317){Initialized=true};
        g.Register(new Person{No=1,Name="马同",Kind="spear",Joined="昨日",Source="招募",Bio="从军",Initial="长枪兵",Origin="洛阳",Unit="长枪兵",Post="x",PostName="洛阳",PostOwner="my"});
        g.Register(new Person{No=2,Name="张宁",Kind="spear",Joined="昨日",Source="招募",Bio="从军",Initial="长枪兵",Origin="洛阳",Unit="长枪兵",Post="x",PostName="洛阳",PostOwner="my"});
        g.GiveOrders(Plan31(g.All.Take(1)),"昨日");
        vm=new RosterVM(g,51,"今日","陈昭",x=>{},(id,no)=>"");
        vm.ReadHour=()=>600;vm.PlanRecall=p=>RecallPlan.Route(10,600);vm.Sections[1].ExecuteChoose();
        vm.ExecuteSelectAll();vm.ExecuteCallGroup();vm.ExecuteSort();vm.ExecuteReverse41();
        Check(vm.RecallSheet && !vm.SortOpen && vm.Confirmable && !g.Orders().Any(),"pending recall remains uncommitted and visible");
        vm.ExecuteCommit();
        Check(g.Orders().Single()==g.All[1] && !g.All[0].Ordered && g.All[0].OnMarch && vm.OrderLabel=="调令 2",
            "bulk garrison orders skip those already assigned to another party");
        vm.Sections[6].ExecuteChoose();vm.SearchText="#"+g.All[1].Number;
        vm.ExecuteMarchShortcut();
        Check(!vm.PickOpen && !vm.MarchSheet && vm.Footer.Contains("已有") && g.All[1].Ordered &&
            vm.OrderLabel=="调令 2","an existing garrison recall blocks a conflicting personal dispatch");
        vm.OnFinalize();
        g=ViaSave(g);
        Check(g.Marching.Count==1 && g.Orders().Count()==1 && g.All[0].Marching.Due==672 &&
            g.All[1].DueHour==624 && Sound(g),"both order types coexist across save and reload");
    }
}
