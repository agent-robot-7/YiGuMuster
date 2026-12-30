using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void PostingPreview32(Dictionary<string,object> views)
    {
        var a=new UnitKind{Id="baima",Label="白马义从"};
        var b=new UnitKind{Id="qing",Label="青州弓手"};
        var book=new Book(320);
        var muster=RecallStock(a,42,2,b,16);
        muster.Date="建安六年 秋 八月 上旬";book.Reconcile(muster);
        var first=RecallStock(a,38,2,b,16);first.Date="建安六年 秋 九月 下旬";
        book.Reconcile(first,Move("洛阳",Stock(a,0),Stock(a,4)));
        var second=RecallStock(a,38,2,b,11);second.Date="建安六年 冬 十月 中旬";
        book.Reconcile(second,Move("襄阳",Stock(a,0),Stock(b,5)));
        var third=RecallStock(a,35,2,b,11);third.Date="建安六年 冬 十二月 上旬";
        book.Reconcile(third,Move("东郡-濮阳",Stock(a,0),Stock(a,3)));
        var fourth=RecallStock(a,26,0,b,6);fourth.Date=third.Date;
        book.Reconcile(fourth,Move("东郡-濮阳",Stock(a,3),RecallStock(a,12,2,b,5)));
        var old=book.Posts["id洛阳"][0];
        old.Posting=null;
        var post=book.Posts["id东郡-濮阳"];
        var batch=post.Last().Posting;
        var members=post.Where(p=>p.Posting==batch).ToList();
        Check(batch.Id==4 && members.Count==14 && members.Count(p=>p.Wounded)==2 &&
            members.Select(p=>p.Kind).Distinct().Count()==2,"mixed posting fixture");
        for(int i=0;i<members.Count;i++)
        {
            members[i].Kills=(i*7)%19;
            members[i].Battles=13+i;
            members[i].History.Insert(1,"建安六年 冬 十一月 下旬 · 参战 · 博望附近 · 野战进攻 · 胜利");
        }
        members[2].DueHour=1500;
        members[5].Marching=new March{From=March.Location(members[5]),FromOwner="owner",To="c/ma",Leader="ma",
            Name="马超所部",FromName="东郡-濮阳驻军",Batch=1,Start=990,Due=1300};
        book.Marching.Add(members[5]);
        var vm=new RosterVM(book,141,"建安六年 冬 十二月 中旬","徐凤年",_=>{},(id,no)=>"");
        vm.ReadHour=()=>1000;vm.PlanRecall=p=>RecallPlan.Route(154,1000);
        vm.Sections[1].ExecuteChoose();
        vm.ExecuteGroupPosting();
        Check(vm.GroupPosting && !vm.CanRecallHere && vm.Groups.Count==6 && vm.Groups[1].Mark=="04" &&
            vm.Groups[2].Mark=="03" && vm.Groups.Last().Mark=="旧","numbered postings newest first, unassigned last");
        vm.Groups.Last().ExecuteChoose();
        Check(!vm.CanRecallHere && vm.Soldiers.Count==1 && vm.CanSelectAll,"legacy garrison supports manual orders only");
        vm.Groups[1].ExecuteChoose();
        Check(vm.CanRecallHere && !vm.CanCallGroup && vm.RecallCallText=="整批调回" && vm.HaveNext &&
            vm.ListHeader.Contains("第4批") && vm.Soldiers.All(x=>members.Contains(x.Person)),"pick a single posting");
        views["posting"]=CaptureDesk(vm);
        vm.ExecuteNext();vm.ExecuteCallGroup();
        Check(vm.PostingPreview && vm.CallTotal=="14 人" && vm.CallReady=="12 人" && vm.CallBlocked=="2 人" &&
            vm.PostingSummary.Contains("14 人") && book.Orders().Count()==1,"cross-page preview protects existing orders");
        views["posting-return"]=CaptureDesk(vm);
        vm.ExecuteBack();
        Check(!vm.PostingPreview && vm.CanRecallHere,"cancel leaves no selection");
        vm.SearchText="#"+members[0].Number;
        Check(!vm.CanRecallHere && vm.Soldiers.Count==1,"never call hidden members under a filter");
        vm.ExecuteSelectAll();vm.ExecuteCallGroup();
        Check(vm.RecallSheet && !vm.PostingPreview && vm.CallReady=="1 人","filtered partial call stays partial");
        vm.ExecuteBack();vm.ExecuteClearCalls();vm.ExecuteClear();
        vm.ExecuteSelectAll();vm.Soldiers.First(x=>x.SelectedTroop).ExecuteChoose();
        vm.ExecuteCallGroup();
        Check(!vm.PostingPreview && vm.CallReady=="11 人","manual exclusion within posting");
        vm.ExecuteBack();
        vm.Groups[2].ExecuteChoose();
        Check(vm.CanRecallHere && !vm.CanCallGroup && vm.ListHeader.Contains("第3批"),"different posting drops prior selection");
        vm.Groups[1].ExecuteChoose();vm.ExecuteCallGroup();
        members[0].DueHour=999;
        Check(book.TryArrive(members[0],1000,"今日",p=>null),"one person has already returned");
        var busy=members.First(x=>x.Stationed && !x.Ordered && !x.OnMarch);
        busy.DueHour=1678;
        vm.ExecuteCommit();
        Check(vm.PostingPreview && vm.CallTotal=="13 人" && vm.CallBlocked=="3 人" && book.Orders().Count()==2,"new order requires another confirmation");
        vm.ExecuteCommit();vm.ExecuteCommit();
        Check(!vm.RecallSheet && members.All(p=>!p.Stationed || p.Ordered || p.OnMarch) &&
            members[2].DueHour==1500 && busy.DueHour==1678 && members[5].OnMarch &&
            book.Orders().All(p=>p.Posting==batch) && !vm.CanRecallHere,"only the remaining members received orders once");
        vm.ExecuteOrders();
        Check(vm.GroupPost && !vm.GroupPosting && vm.OrdersList,"order list does not inherit a hidden batch filter");
        vm.OnFinalize();
    }
}
