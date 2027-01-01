using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using YiGuMuster;

internal static partial class Scenarios
{
    // Feed the offline preview the same properties as the Gauntlet bindings.
    private static object CaptureDesk(object obj)
    {
        if(obj==null || obj is string || obj is float || obj is uint || obj is bool || obj is int)return obj;
        var list=obj as IEnumerable;
        if(list!=null)return list.Cast<object>().Select(CaptureDesk).ToArray();
        var output=new Dictionary<string,object>();
        foreach(var field in obj.GetType().GetProperties(BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.Instance))
            if(field.GetIndexParameters().Length==0)output.Add(field.Name,CaptureDesk(field.GetValue(obj,null)));
        return output;
    }

    private static void PreviewDesk(Book b,string sample)
    {
        var views=new Dictionary<string,object>();
        CheckHallViews40(views);Views42(views);MoraleView43(views);CheckCampaign43(views);Views50(views);
        DeputyExamples51(views);DutyExamples51(views);ReunionExamples51(views);CareerExamples51(views);
        MeritViews51(views);CourierViews53(views);LevyViews55(views);
        CheckPageJump(views);
        CheckRosterLinks(views);
        CheckFallenList(views);
        CheckColumnViews(views);
        CheckMarchView(views);
        var memorial=new RosterVM(b,313,"建安九年八月初六","陈昭",x=>{},(k,n)=>"");
        memorial.ExecuteReports();
        var dead=b.All.First(p=>LastBlow.Of(p).StartsWith("虎豹骑",StringComparison.Ordinal));
        memorial.SearchText="#"+dead.Number;
        memorial.Soldiers.Single().ExecuteChoose();
        Check(memorial.Card.HistoryRows.Count(x=>x.HistoryLine.Contains("虎牢关"))==1 &&
            memorial.Card.Entry1.Contains("斩敌 3") && memorial.Card.Entry1.Contains("虎豹骑"),"match short historic death location");
        views["last-blow"]=CaptureDesk(memorial);
        memorial.OnFinalize();
        var vm=new RosterVM(b,313,"建安九年八月初六","陈昭",x=>{},(k,n)=>"");
        views["home"]=CaptureDesk(vm);
        vm.ExecuteSort();
        Check(vm.SortOpen && vm.SortOptions.Count==10 && vm.SortOptions[9].Title=="军功" && vm.SortOptions.Single(x=>x.Active).Title=="军籍","open ordering menu without cycling");
        views["sort-menu"]=CaptureDesk(vm);
        var current=vm.Card.Person;
        vm.Scroll(590,460,true);
        Check(vm.DismissDetail() && !vm.SortOpen && vm.Card.Person==current && vm.ShowCard,"wheel and escape keep selection");
        vm.ExecuteSort();vm.SortOptions[7].ExecuteChoose();
        Check(!vm.SortOpen && vm.SortTitle.Contains("高阶击杀"),"one click for last metric");
        vm.ExecuteSort();vm.SortOptions[0].ExecuteChoose();
        Check(vm.SortTitle.Contains("军籍"),"restore first option");
        vm.Sections[5].ExecuteChoose();
        views["layout"]=CaptureDesk(vm);
        vm.Card.ExecuteOlder();views["older"]=CaptureDesk(vm);vm.Card.ExecuteNewer();
        vm.ExecuteHonors();
        views["honors"]=CaptureDesk(vm);
        vm.ExecuteBack();
        vm.ExecuteTitle();
        views["title"]=CaptureDesk(vm);
        vm.ExecuteBack();
        vm.ExecuteReports();
        views["dispatch"]=CaptureDesk(vm);
        vm.ExecuteSort();
        Check(vm.SortReport && vm.SortOptions.Count==9 && vm.SortOptions[8].Title=="击败敌将","battle menu has nine filters");
        views["filter-menu"]=CaptureDesk(vm);
        vm.SortOptions[0].ExecuteChoose();
        Check(!vm.SortOpen && vm.Brief,"choosing same filter keeps report");
        vm.ExecuteBattleElite();
        views["elite"]=CaptureDesk(vm);
        vm.Sections[0].ExecuteChoose();
        vm.ExecuteStats();
        views["statistics"]=CaptureDesk(vm);
        vm.ExecuteTrends();
        views["trends"]=CaptureDesk(vm);
        vm.ExecuteGraphBack();
        vm.Sections[7].ExecuteChoose();
        views["companion"]=CaptureDesk(vm);
        vm.ExecuteRecord();
        views["dossier"]=CaptureDesk(vm);
        vm.Sections[1].ExecuteChoose();
        vm.ReadHour=()=>7512;
        vm.PlanRecall=p=>RecallPlan.Route(p.PostName=="襄阳"?85:210,7512);
        views["garrison"]=CaptureDesk(vm);
        vm.ExecuteSelectAll();
        views["garrison-all"]=CaptureDesk(vm);
        vm.ExecuteCallGroup();
        Check(vm.RecallSheet && vm.Confirmable,"garrison group approval sheet");
        views["garrison-recall"]=CaptureDesk(vm);
        vm.ExecuteBack();vm.ExecuteClearCalls();
        vm.ExecuteRecord();
        views["recall"]=CaptureDesk(vm);
        vm.ExecuteBack();
        var posted=vm.Card.Person;
        posted.DueHour=7512+58;
        vm.ExecuteOrders();
        views["orders"]=CaptureDesk(vm);
        vm.ExecuteRecord();
        views["orderDetail"]=CaptureDesk(vm);
        posted.ClearOrder();
        vm.OnFinalize();
        var full=FullDossier262();
        views["awards"]=CaptureDesk(full);
        full.OnFinalize();
        var example=SampleOrigins264();
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(sample),"origins.html"),
            Report.Render(example,"陈昭","建安九年八月初六",313,true));
        var origin=new RosterVM(example,313,"建安九年八月初六","陈昭",x=>{},(k,n)=>"");
        origin.Soldiers.First(s=>s.Person.Source.Contains("败卒")).ExecuteChoose();
        views["incidentCard"]=CaptureDesk(origin);
        origin.Card.ExecuteOrigin();
        views["incident"]=CaptureDesk(origin);
        origin.ExecuteBack();
        origin.Soldiers.First(s=>s.Person.Source.Contains("酒馆")).ExecuteChoose();
        views["tavern"]=CaptureDesk(origin);
        origin.OnFinalize();
        Preview27(views);
        PrintFolio28(views);
        Grouping29(views);
        PostingPreview32(views);
        OfficerPreview321(views);
        FieldPreview330(views);
        VictimCombatTests();
        VictimPreview340(views);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(sample),"preview.json"),new JavaScriptSerializer{MaxJsonLength=32000000}.Serialize(views));
    }
}
