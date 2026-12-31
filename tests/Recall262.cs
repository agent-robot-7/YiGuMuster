using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckManyOrders()
    {
        var book=new Book(292);
        for(int i=1;i<=21;i++)
        {
            var p=BindingSoldier(i);p.Exit="";p.Name="林"+i;
            if(i<21){p.Post=i<13?"a":"b";p.PostName=i<13?"洛阳":"许昌";p.PostOwner="owner";}
            else p.Squad=true;
            if(i==1)p.DueHour=1200;
            p.Wounded=i==8;
            book.Register(p);
        }
        var vm=new RosterVM(book,52,"今日","主公",_=>{},(kind,no)=>"");
        vm.ReadHour=()=>1000;vm.PlanRecall=p=>RecallPlan.Route(p.Post=="a"?10:110,1000);
        vm.Sections[1].ExecuteChoose();
        Check(vm.RecallTools&&vm.CanSelectAll&&!vm.TeamTools,"direct garrison selection");
        vm.ExecuteRecallPage();
        Check(vm.RecallCallText=="调回 8 人","select garrison page");
        vm.ExecuteSelectAll();vm.ExecuteNext();
        Check(vm.Soldiers.All(x=>x.SelectedTroop) && vm.RecallCallText=="调回 19 人" && !vm.CanSelectAll,"all posts across three pages except pending");
        var omit=vm.Soldiers[3].Person;vm.Soldiers[3].ExecuteChoose();
        Check(vm.RecallCallText=="调回 18 人" && !vm.Soldiers[3].SelectedTroop,"individual removal");
        vm.ExecuteCallGroup();
        Check(vm.RecallSheet && vm.CallReady=="18 人" && vm.RecallRoutes.Count==2 && book.Orders().Count()==1,"preview is read-only");
        vm.ExecuteBack();vm.ExecuteClearCalls();
        Check(!vm.CanCallGroup && book.All.Single(p=>p.Squad).No==21,"cancel leaves team alone");
        vm.Groups.Single(x=>x.Title=="许昌").ExecuteChoose();
        vm.ExecuteSelectAll();Check(vm.RecallCallText=="调回 8 人","filter by post");
        vm.SearchText="#0013";Check(vm.RecallCallText=="调回 1 人","no hidden selection when narrowing");
        vm.ExecuteClear();vm.ExecuteAll();vm.ExecuteSelectAll();
        vm.ExecuteCallGroup();vm.PlanRecall=p=>p.Post=="a"?RecallPlan.Route(200,1000):RecallPlan.Refused("驻地正在交战或被围");
        vm.ExecuteCommit();
        Check(vm.RecallSheet&&vm.CallBlocked=="8 人"&&vm.CallReady=="11 人"&&book.Orders().Count()==1,"reapprove changed route or eligibility");
        vm.ExecuteCommit();vm.ExecuteCommit();
        Check(book.Orders().Count()==12 && book.All[0].DueHour==1200 && book.All.Where(p=>p.No>=2&&p.No<=12).All(p=>p.DueHour==1072&&p.History.Count==1&&p.Stationed) &&
            book.All.Single(p=>p.Squad).No==21 && book.All[7].Wounded && !vm.Confirmable,"issue once including wounded, no instant move");
        vm.ExecuteSelectAll();vm.ExecuteCallGroup();vm.ExecuteCommit();
        Check(!vm.Confirmable && vm.CallBlocked=="8 人" && book.Orders().Count()==12,"all refused");
        vm.ExecuteBack();vm.PlanRecall=p=>RecallPlan.Route((p.No-12)*96,1000);vm.ExecuteCallGroup();
        Check(vm.RoutePaging && vm.RecallRoutes.Count==7,"route list paging");vm.ExecuteDetailNext();
        Check(vm.RecallRoutes.Count==1 && vm.RecallRoutes[0].Subtitle.Contains("8 天"),"last route");
        vm.ExecuteCommit();
        Check(book.Orders().Count()==20 && book.All[19].DueHour==1192 && ViaSave(book).Orders().Count()==20,"per-route ETA and save round trip");
        vm.OnFinalize();
    }
    private static Roll RecallStock(UnitKind a,int count,int wounded,UnitKind b,int other)
    {
        var roll=Stock(a,count,wounded);
        if(other>0)roll.Get(b).Count=other;
        return roll;
    }

    private static void CheckRecall262(UnitKind a,UnitKind b)
    {
        CheckManyOrders();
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
        var elsewhere=book.Posts["id许昌"].First();
        vm.ExecuteRecord41();
        Check(!vm.PickOpen && vm.OrderPanel && vm.OriginLabel=="洛阳" && vm.CalledNumber.Contains(injured.Number) &&
            vm.CalledState=="负伤" && vm.ArrivalText.Contains("3 天") && !book.Orders().Any(),
            "review the selected garrison soldier and travel time directly");
        vm.ExecuteBack();
        Check(vm.ShowCard && vm.Card.Person==injured && !book.Orders().Any(),"back to original garrison soldier");
        vm.Groups.Single(x=>x.Title=="许昌").ExecuteChoose();
        vm.Soldiers.Single(x=>x.Person==elsewhere).ExecuteChoose();
        vm.ExecuteRecord41();
        Check(!vm.PickOpen && vm.OrderPanel && vm.OriginLabel=="许昌" && vm.CalledNumber.Contains(elsewhere.Number),
            "a change of fort updates the chosen soldier");
        distance=98;vm.ExecuteCommit();
        Check(!elsewhere.Ordered && !injured.Ordered && vm.CalledNumber.Contains(elsewhere.Number) && vm.ArrivalText.Contains("2 天"),
            "route change re-quotes the chosen soldier");
        var owner=elsewhere.PostOwner;elsewhere.PostOwner="lost";
        vm.ExecuteCommit();elsewhere.PostOwner=owner;
        Check(vm.ShowCard && vm.Card.Person==elsewhere && !book.Orders().Any(),"changed post owner prevents stale order");
        vm.Groups.Single(x=>x.Title=="洛阳").ExecuteChoose();
        vm.Soldiers.Single(x=>x.Person==injured).ExecuteChoose();
        distance=200;
        vm.ExecuteRecord();
        Check(vm.OrderPanel && !vm.TextPanel && vm.CalledState=="负伤" && vm.ArrivalText.Contains("3 天") && !injured.Ordered,"preview before any move");
        vm.ExecuteBack();Check(!injured.Ordered && vm.ShowCard,"escape preview");
        vm.ExecuteRecord41();vm.ExecuteCommit();
        Check(injured.Ordered && injured.DueHour==1082 && vm.OrderLabel=="调令 1","wounded order");
        vm.ExecuteRecord41();
        Check(!vm.PickOpen && vm.OrderPanel && vm.CalledNumber.Contains(injured.Number) && vm.CommitLabel=="撤销调令" &&
            injured.DueHour==1082,"an existing order opens for review, never another recall");
        vm.ExecuteBack();
        vm.Soldiers.Single(x=>x.Person==target).ExecuteChoose();
        vm.ExecuteRecord41();
        Check(!vm.PickOpen && vm.CalledNumber.Contains(target.Number) && vm.OriginLabel=="洛阳" &&
            vm.CalledUnit==a.Label && vm.CalledState=="健康" &&
            vm.Confirmable && vm.CommitLabel=="下达调令","show selected unit and destination");
        distance=98;vm.ExecuteCommit();
        Check(!target.Ordered && vm.ArrivalText.Contains("2 天"),"changed route quoted again");
        vm.ExecuteCommit();vm.ExecuteCommit();
        Check(!healthy.First().Ordered && vm.Card.Person==target,"no other soldier receives the order");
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
        blocked.ExecuteRecord41();blocked.ExecuteCommit();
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
