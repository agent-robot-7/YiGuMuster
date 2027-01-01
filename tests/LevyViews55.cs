using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void LevyViews55(Dictionary<string,object> views)
    {
        var army=RouteDemo43();
        var vm=RouteView43(army);
        vm.ExecuteReports();vm.ExecuteMajorWar55();
        views["v55-major"]=CaptureDesk(vm);
        vm.ExecuteKeyWar55();
        views["v55-key"]=CaptureDesk(vm);
        vm.OnFinalize();

        var b=SectionBook51(12);var u=b.Corps.Single();
        u.Name="同甘营";u.ChiefName="吕阳";u.ChiefId="1@ly";
        var m=b.Mail53;int hour=510;
        m.Clock53=()=>hour;m.Date54=()=>"建安七年六月上旬";
        var plan=new LevyPlan55{Advance=850};
        var o=plan.Order;o.Name=u.Name;o.ChiefName=u.ChiefName;o.Chief=u.ChiefId;o.Temporary=true;
        o.Guards.AddRange(new[]{2,3,4,5,6});
        plan.Troops.Add("a","中原弓手");plan.Troops.Add("b","荆州军士");plan.Troops.Add("c","中原轻骑");
        foreach(string place in new[]{"宛城","博望","穰县","育阳","新野","叶县","雉县"})
        {
            var s=new LevySite55{Id=place,Name=place,Town=place=="宛城"};
            s.Stock.AddRange(new[]{"a","b","a","c","a","a"});plan.Sites.Add(s);
        }
        vm=DutiesWindow51(b);
        vm.Draft55(u,plan);
        vm.ExecuteFirst50();
        Check(vm.Message50.Contains("地点") && !vm.Ask50,"cannot dispatch before site");
        vm.Sections50[1].ExecuteChoose();
        vm.Entries50.First().ExecuteChoose();
        Check(vm.Seek50 && vm.Entries50.Count==6 && vm.Sections50.Count==4,"market search");
        views["v55-sites"]=CaptureDesk(vm);
        vm.Search50="宛城";vm.Entries50.Single().ExecuteChoose();
        vm.Entries50[1].ExecuteChoose();vm.Entries50.First().ExecuteChoose();
        Check(o.Kind=="a" && o.Site=="宛城" && o.Roving,"choose site and most available kind");
        vm.Entries50[2].ExecuteChoose();vm.Input50="501";vm.ExecuteStamp50();
        Check(o.Count==5 && !vm.Ask50,"reject above limit");
        vm.Entries50[2].ExecuteChoose();vm.Input50="12";vm.ExecuteStamp50();
        vm.Entries50[3].ExecuteChoose();vm.Input50="1800";vm.ExecuteStamp50();
        Check(o.Count==12 && o.Budget==1800,"edits persist");
        views["v55-order"]=CaptureDesk(vm);
        vm.ExecuteFirst50();Check(vm.Ask50 && vm.Prompt50.Contains("850") && vm.Prompt50.Contains("15 袋"),"explicit party costs");
        vm.ExecutePrior50();vm.ExecutePrior50();
        Check(!vm.Desk50 && m.Levy.Orders.Count==0,"declining draft has no effect");
        o.Batch=7;o.Until=hour+120;o.Party="party7";o.Route.AddRange(plan.Sites.Select(x=>x.Id));
        o.Waiting.AddRange(o.Guards);m.Levy.Next=8;m.Levy.Orders.Add(o);
        o.Record(m.Levy,7,45);o.Record(m.Levy,8,45);
        bool duplicate=false;try{o.Record(m.Levy,7,45);}catch(InvalidOperationException){duplicate=true;}
        Check(duplicate && o.Spent==90 && o.Hired.Count==2,"same receipt cannot count twice");
        m.Signal55(o,"兵源不足，请示","诸处只募得二人，尚缺十人。请示下一步方略。",true);
        var letter=m.Letters.Single();
        m.Send54=delegate(March54 ord,out string why){why="避敌";return true;};
        m.Patrol54(new[]{new Finding53{Party=o.Party,Kind=6,Size=170,Own=7,Id="bandits"}});
        Check(m.Field.Orders.Single().Value.Action==March54.Evade && !m.Assigned54("other"),"levy yields to automatic evasion");
        m.Field.Orders.Clear();
        Check(m.Pending54(letter) && m.Assigned54(o.Party),"reserved and pending");
        vm.ExecuteCourier53();vm.Sections50[1].ExecuteChoose();vm.Entries50.Single().ExecuteChoose();
        Check(vm.Entries50.Count==6 && vm.MainAction50=="立即回师" && letter.Read,"pending petition direct commands");
        views["v55-reply"]=CaptureDesk(vm);
        vm.Sections50[1].ExecuteChoose();Check(vm.Entries50.Count==2,"recruit roll");
        vm.Sections50[2].ExecuteChoose();Check(vm.Entries50.Count==5,"guard roll");
        vm.Sections50[0].ExecuteChoose();var stale=vm.Entries50.Last();
        vm.Entries50[4].ExecuteChoose();stale.ExecuteChoose();
        Check(o.Hold>0 && o.Roving && !o.Similar && o.Pending==0 && letter.Closed && !m.Pending54(letter),"expand, no stale reply");
        m.Signal55(o,"兵源不足，请示","未见新兵。",true);
        Check(m.Reply55(o,0) && o.Next==hour+24 && !m.Reply55(o,2),"wait once");
        hour+=24;m.Signal55(o,"兵源不足，请示","尚缺。",true);
        Check(m.Reply55(o,2) && o.Similar && o.Accepts("a"),"substitution only after consent");
        var provider=UnitFacet.Provider;
        try
        {
            UnitFacet.Provider=k=>new UnitFacet{Tier=k=="low"?1:3,Category=k=="other"?"弓手":"骑兵"};
            Check(o.Accepts("same") && !o.Accepts("low") && !o.Accepts("other"),"same branch and tier only");
        }
        finally{UnitFacet.Provider=provider;}
        vm.ExecutePrior50();vm.Sections50[5].ExecuteChoose();vm.Entries50.Single().ExecuteChoose();vm.ExecuteFirst50();
        Check(o.Back && !m.Reply55(o,3) && !m.Reply55(o,1),"return order irrevocable");
        m.Levy.Orders.Clear();m.Signal55(o,"募兵复命","本批已交接 7 人，主将已归队。");
        vm.ExecutePrior50();vm.Entries50.Single().ExecuteChoose();
        Check(vm.Leaf53 && vm.FirstMetric53=="本批已募" && vm.Supplies53=="第 7 批","closed receipt");
        vm.OnFinalize();
        Console.WriteLine("PASS 5.5 recruitment, inbox, roll, funding, storage and war grade scenarios");
    }
}
