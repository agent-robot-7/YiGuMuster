using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Roll RecallStock(UnitKind a,int count,int wounded,UnitKind b,int other)
    {
        var roll=Stock(a,count,wounded);
        if(other>0)roll.Get(b).Count=other;
        return roll;
    }

    private static void CheckRecall262(UnitKind a,UnitKind b)
    {
        var book=new Book(262);
        book.Reconcile(Stock(a,8,2));
        book.Reconcile(Stock(a,2),Move("洛阳",Stock(a,0),Stock(a,6,2)));
        book.Reconcile(Stock(a,0),Move("许昌",Stock(a,0),Stock(a,2)));
        book.Reconcile(Stock(b,2));
        book.Reconcile(Stock(b,0),Move("洛阳",Stock(a,6,2),RecallStock(a,6,2,b,2)));
        var post=book.Posts["id洛阳"];
        var healthy=post.Where(p=>p.Kind==a.Id&&!p.Wounded).OrderBy(p=>p.No).ToArray();
        var target=healthy.Last();
        var injured=post.Last(p=>p.Wounded);
        target.CustomTitle="破阵校尉";target.Favorite=true;target.Kills=16;
        int history=target.History.Count;
        Check(RecallPlan.Route(0,10).Days==1 && RecallPlan.Route(96,10).Days==1 &&
            RecallPlan.Route(96.01,10).Days==2 && RecallPlan.Route(288,10).Days==3 &&
            RecallPlan.Route(double.NaN,10).Error!="" && RecallPlan.Route(-1,10).Error!="","safe travel time and distance boundaries");
        var vm=new RosterVM(book,42,"今日","主公",x=>{},(kind,no)=>"");
        long hour=1010;
        double distance=200;
        vm.ReadHour=()=>hour;
        vm.PlanRecall=p=>RecallPlan.Route(distance,hour);
        vm.Sections[1].ExecuteChoose();
        vm.Groups.Single(x=>x.Title=="洛阳").ExecuteChoose();
        vm.Soldiers.Single(x=>x.Person==injured).ExecuteChoose();
        vm.ExecuteRecord();
        Check(vm.OrderPanel && !vm.TextPanel && vm.CalledState=="负伤" && vm.ArrivalText.Contains("3 天") && !injured.Ordered,"preview before any move");
        vm.ExecuteBack();Check(!injured.Ordered && vm.ShowCard,"escape preview");
        vm.ExecuteRecord();vm.ExecuteCommit();
        Check(injured.Ordered && injured.DueHour==1082 && vm.OrderLabel=="调令 1","wounded order");
        vm.Soldiers.Single(x=>x.Person==target).ExecuteChoose();
        vm.ExecuteRecord();
        Check(vm.OriginLabel=="洛阳" && vm.CalledUnit==a.Label && vm.CalledState=="健康" &&
            vm.Confirmable && vm.CommitLabel=="下达调令","show selected unit and destination");
        distance=98;vm.ExecuteCommit();
        Check(!target.Ordered && vm.ArrivalText.Contains("2 天"),"changed route quoted again");
        vm.ExecuteCommit();vm.ExecuteCommit();
        Check(target.Ordered && injured.Ordered && target.DueHour==1058 && target.Stationed && vm.RecordAction=="查看调令" &&
            target.History.Count==history+1 && Sound(book),"parallel orders without native deduction");
        vm.ExecuteOrders();
        Check(vm.Soldiers.Count==2 && vm.GroupHeader.Contains("驻地") && vm.OrderLabel=="调令 2","order list");
        vm.Soldiers.Single(x=>x.Person==injured).ExecuteChoose();
        vm.ExecuteRecord();vm.ExecuteBack();Check(injured.Ordered,"back preserves order");
        vm.ExecuteRecord();vm.ExecuteCommit();
        Check(!injured.Ordered && vm.Soldiers.Count==1 && vm.Card.Person==target && vm.OrderLabel=="调令 1","cancel one order only");
        vm.OnFinalize();
        var loaded=ViaSave(book);
        var officer=loaded.All[target.No-1];
        Check(officer.Ordered && officer.DueHour==1058 && loaded.Orders().Count()==1,"pending recall persistent");
        var resumed=new RosterVM(loaded,42,"明日","主公",x=>{},(kind,no)=>"");
        resumed.ReadHour=()=>1048;resumed.ExecuteOrders();
        Check(resumed.Soldiers.Single().Status.Contains("10"),"time countdown on resume");
        resumed.ExecuteRecord();Check(resumed.ArrivalText.Contains("10 小时"),"view order after reload");resumed.OnFinalize();
        int moved=0;
        Check(!loaded.TryArrive(officer,1057,"明日",p=>{moved++;return null;}) && moved==0,"no early delivery");
        Check(!loaded.TryArrive(officer,1058,"后日",p=>"主队已满") && officer.WaitReason=="主队已满" &&
            officer.Stationed && officer.Ordered && Sound(loaded),"full party deferral");
        Check(!loaded.TryArrive(officer,1059,"后日",p=>"驻地被围") && officer.Stationed,"siege deferral");
        var stock=TaleWorlds.CampaignSystem.Roster.TroopRoster.CreateDummyTroopRoster();
        var party=TaleWorlds.CampaignSystem.Roster.TroopRoster.CreateDummyTroopRoster();
        var unit=BattleObject<TaleWorlds.CampaignSystem.CharacterObject>();
        stock.AddToCounts(unit,6,false,2,110,true);
        bool uncertain=false;
        Check(loaded.TryArrive(officer,1060,"后日",p=>{moved++;return RecallTransfer.Move(stock,party,unit,p.Wounded,out uncertain);}) &&
            !uncertain && moved==1 && stock.GetTroopCount(unit)==5 && party.GetTroopCount(unit)==1 &&
            officer.Active && !officer.Ordered && officer.History.Last().Contains("奉调从洛阳归队"),"one native and named arrival");
        Check(!loaded.TryArrive(officer,1061,"后日",p=>{moved++;return null;}) && moved==1,"no replay after native commit");
        loaded.Reconcile(Stock(a,1));
        loaded.CheckPost("id洛阳","",RecallStock(a,5,2,b,2),Stock(a,1));
        var done=ViaSave(loaded);
        Check(done.All.Count==10 && done.All[target.No-1].Active && !done.Orders().Any() &&
            done.All[target.No-1].CustomTitle=="破阵校尉" && done.All[target.No-1].Kills==16 && Sound(done),"arrival survives save and reconciliation");
        var captured=ViaSave(book);
        captured.CheckPost("id洛阳","new-owner",RecallStock(a,6,2,b,2),Stock(a,0));
        Check(!captured.Orders().Any() && !captured.All[target.No-1].Active,"lost garrison invalidates order");
        var refused=ViaSave(book);
        var blocked=new RosterVM(refused,42,"今日","主公",x=>{},(kind,no)=>"");
        blocked.ReadHour=()=>hour;
        blocked.Sections[1].ExecuteChoose();blocked.Groups.Single(x=>x.Title=="洛阳").ExecuteChoose();
        blocked.Soldiers.Single(x=>x.Person.No==injured.No).ExecuteChoose();
        blocked.PlanRecall=p=>RecallPlan.Refused("权限不足");
        blocked.ExecuteRecord();blocked.ExecuteCommit();
        Check(!blocked.Confirmable && blocked.Body.Contains("权限不足") && !refused.All[injured.No-1].Ordered,"no unauthorized orders");
        blocked.OnFinalize();
        book.Reconcile(Stock(a,1),Move("许昌",Stock(a,2),Stock(a,1)));
        book.Reconcile(RecallStock(a,1,0,b,1),Move("洛阳",RecallStock(a,6,2,b,2),RecallStock(a,6,2,b,1)));
        book.Reconcile(RecallStock(a,2,1,b,1),Move("洛阳",RecallStock(a,6,2,b,1),RecallStock(a,5,1,b,1)));
        Check(target.Ordered && target.Stationed && Sound(book),"unrelated transfer or injury does not consume order");
        book.Reconcile(RecallStock(a,4,1,b,1),Move("洛阳",RecallStock(a,5,1,b,1),RecallStock(a,3,1,b,1)));
        Check(target.Active && !target.Ordered && healthy.First().Active && healthy[1].Stationed &&
            healthy[2].Stationed && book.All.Count==10 && Sound(book),"manual pickup clears automatic order and preserves serial fallback");
    }
}
