using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckOrders54()
    {
        var m=new Courier53();int now=99,issued=0,cancelled=0,outcome=0;string note;
        m.Clock53=()=>now;m.Date54=()=>"建安七年夏";
        m.Send54=delegate(March54 o,out string response){issued++;response="已发兵";return true;};
        m.Check54=delegate(March54 o,out string response){response="行军中";return outcome;};
        m.Cancel54=o=>{cancelled++;return true;};
        var f=Sight53("a");m.ObserveIntel(now,"",new[]{f});
        Check(!m.Issue54(m.Letters.Single(),1,out note) && issued==0,"no marching order from a fort or 5.3 history");
        f=Sight53("b");f.Party="south";f.Kind=3;f.Battle="at river";
        m.ObserveIntel(now,"",new[]{f});var l=m.Letters.Last();
        Check(!m.Issue54(l,1,out note) && !m.Issue54(l,6,out note),"no pursuit or raid for a field support report");
        m.Orders.Add("c",new FortOrder53{Id="c",Relief="south"});
        Check(!m.Issue54(l,3,out note),"cannot steal a relief column");m.Orders.Clear();
        m.CanDirect53=()=>false;Check(!m.Issue54(l,3,out note) && issued==0,"no new orders under captivity");m.CanDirect53=null;
        Check(m.Issue54(l,3,out note) && m.Field.Orders["south"].Destination=="at river" && issued==1,
            "support linked to original battle");
        Check(!m.Issue54(l,3,out note) && issued==1,"no duplicate support");
        var pending=m.Field.Orders["south"];m.ReviewMarch54();
        Check(issued==1 && m.InForce54(pending),"checking progress never reissues AI action");
        Check(m.StopMarch54(pending,out note) && !m.StopMarch54(pending,out note) && cancelled==1,"one cancellation");
        Check(m.Issue54(l,2,out note),"manual override of cooldown");
        outcome=4;m.ReviewMarch54();m.ReviewMarch54();
        Check(cancelled==2 && m.Field.Orders.Count==0 && m.Letters.Last().Body.Contains("敌踪"),"lost contact terminates order");
        now+=6;Check(!m.Issue54(l,4,out note),"too late to issue");
        f.Kind=6;f.Size=800;m.Field.Manual=true;
        m.Patrol54(new[]{f});Check(issued==2,"manual orders only");
        m.Field.Manual=false;m.Patrol54(new[]{f,f});
        Check(issued==3 && m.Field.Orders.Count==1 && m.Field.Orders["south"].Number==0,"one automatic dodge");
        outcome=0;now+=12;m.ReviewMarch54();Check(cancelled==3 && m.Field.Orders.Count==0,"time limit");
        Check(March54.Outmatched(100,200,100) && !March54.Outmatched(100,199,100) &&
            March54.Outmatched(50,75,100) && !March54.Outmatched(51,77,100) &&
            !March54.Outmatched(0,50,100),"danger boundaries and no post-defeat revival");
        Check(March54.Choices(4).First()==6 && March54.Choices(6).First()==2 && !March54.Choices(5).Contains(1),
            "relieve victims, avoid stronger pursuers, never auto-charge siege");
        m.Field.Locked=true;m.Patrol54(new[]{f});Check(issued==3,"frozen sidecar");
    }
    private static void OrderViews54(Dictionary<string,object> views)
    {
        var b=SectionBook51(12);
        var vm=DutiesWindow51(b);
        vm.ExecuteCourier53();vm.ExecuteThird50();vm.Sections50[3].ExecuteChoose();
        vm.Entries50.Single().ExecuteChoose();Check(vm.ShowCommand54,"order button");
        vm.ExecuteCommand54();vm.Entries50.First().ExecuteChoose();
        Check(vm.Leaf53 && vm.CommandLabel54=="查看现令","return after a single command");
        vm.ExecutePrior50();vm.Sections50[4].ExecuteChoose();
        Check(vm.Entries50.Count==2 && vm.Entries50.First().Title=="关平","urgent battles first");
        views["v54-march"]=CaptureDesk(vm);
        vm.Entries50.First().ExecuteChoose();Check(vm.MainAction50=="设法撤离","immediate retreat option");
        views["v54-retreat"]=CaptureDesk(vm);
        vm.ExecuteFirst50();Check(vm.Return53.Contains("已令"),"ordered withdrawal");
        vm.ExecutePrior50();vm.Entries50.Last().ExecuteChoose();vm.ExecuteFirst50();
        Check(vm.Entries50.Count==1 && b.Mail53.Field.Orders.Count==0 && b.Mail53.Letters.Count==0,"sandbox clean");
        vm.OnFinalize();
    }
}
