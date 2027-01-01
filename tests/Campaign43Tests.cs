using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Book RouteDemo43()
    {
        var b=new Book(431);
        var roll=new Roll{Day=2,Date="建安六年冬十二月下旬"};
        roll.Get(new UnitKind{Id="r43",Label="白马义从"}).Count=2;
        b.Reconcile(roll);
        var p=b.All.Last();b.Names.Remove(p.Name);p.Name="吕阳";b.Names.Add(p.Name);p.Kills=35;p.Peak=11;p.CombatCount=7;p.Battles=8;
        p.OfficerVictory=true;p.CustomTitle="虎牢卫士";p.Initial="幽州骑士";
        p.Note("建安七年春正月","晋升 · 幽州骑士 → 白马义从");
        var labels=new[]{"蓟县","晋阳","邺县","白马津","虎牢关","洛阳","宛县","襄阳"};
        float[] east={1914,1730,1822,1829,1767,1728,1733,1723};
        float[] north={1608,1481,1390,1350,1307,1282,1194,1140};
        string[] foes={"公孙瓒","高干","袁绍","颜良","曹操","李傕","张绣","刘表"};
        for(int i=0;i<8;i++)
        {
            string date="建安七年"+("春春春夏夏夏秋秋"[i])+" "+"正二三四五六七八"[i]+"月 上旬";
            var r=new WarReport{Own=i!=5,Day=8+i*10,Year=7,Date=date,East43=east[i],North43=north[i],
                Title=(i==5?"赵云所部 · ":"")+labels[i]+(i==4?" · 守城战":"附近 · 野战进击")+" · 对阵"+foes[i]+" · 胜利",
                Field=new FieldRecord{Ours=i==7?1250:650,Enemy=i==7?751:i==4?980:650,Foe=foes[i],Leader="刘备"}};
            if(i==4){r.Decision43=2;r.Name43="虎牢拒曹之战";}
            if(i==0){r.Name43="蓟北之战";r.Decision43=1;}
            var row=new WarRow{No=p.No,Fought=i!=2,Kills=i==4?11:i==2?0:4,Unit=p.Unit,Away=i==5};
            if(i==4)row.Officers=new[]{"张辽"};
            r.Rows.Add(row);
            b.Reports.Add(r);
            p.Note(date,(row.Fought?"参战":"随军")+" · "+r.Title);
        }
        p.Note("建安七年秋八月中旬","任职 · 同甘营 · 第1什 · 什长 · 择优补缺");
        return b;
    }
    private static RosterVM RouteView43(Book book)
    {
        var vm=new RosterVM(book,104,"建安七年秋八月下旬","刘备",x=>{},(k,n)=>"");
        vm.Gazetteer43=()=>new Dictionary<string,Location43>{{"襄阳",Location43.Project(1723,1140,true)}};
        vm.PlaceSource43=LocalitySample43;
        return vm;
    }
    private static void CheckCampaign43(Dictionary<string,object> views)
    {
        var b=RouteDemo43();var p=b.All.Last();var latest=b.Reports.Last();var orig=latest.Title;
        var vm=RouteView43(b);
        Check(latest.Rank43==1 && latest.Pending43 && latest.Proposed43=="襄阳之战" && b.Reports[1].Rank43==0 &&
            b.Reports[4].Rank43==2 && b.Reports[0].Rank43==1,"2001 total with 751 foes, key overrides, manual promotion");
        Func<int,int,WarReport> battle=(ours,enemy)=>new WarReport{Field=new FieldRecord{Ours=ours,Enemy=enemy}};
        Check(battle(1249,751).Rank43==0 && battle(1000,1000).Rank43==0 &&
            battle(1251,750).Rank43==0 && battle(2500,749).Rank43==0 && battle(1250,751).Rank43==1,
            "major requires strictly over 2000 total AND strictly over 750 enemies");
        Check(new WarReport().Rank43==0 && battle(9999,-1).Rank43==0 && battle(-1,3000).Rank43==0 &&
            battle(int.MaxValue,9).Rank43==0 && battle(int.MaxValue,751).Rank43==1,
            "no invention for partial tallies, long arithmetic and one-sided armies");
        var demoted=battle(1700,1200);demoted.Decision43=0;
        Check(demoted.Rank43==0 && !demoted.Pending43,"manual demotion wins even above both thresholds");
        Check(vm.Card.Person==p && vm.Card.Summary43.Contains("虎牢拒曹之战") && vm.Card.Summary43.Contains("张辽") &&
            vm.Card.Summary43.Contains("同甘营什长") && vm.Card.Summary43.Contains("升为白马义从") &&
            !vm.Card.Summary43.Contains(p.Bio),"profile reads the actual postings, promotions, opponents and major fights");
        views["service-summary"]=CaptureDesk(vm);
        vm.Card.ExecuteOrigin();Check(vm.Body.Contains(p.Bio.Substring(0,5)),"biography retained in origin");vm.ExecuteBack();
        vm.Card.ExecuteAtlas43();
        Check(vm.AtlasOpen43 && vm.AtlasRows43.Count==7 && !vm.MainShown41 && vm.AtlasRows43.All(r=>r.Plotted43) &&
            vm.AtlasRows43.Any(r=>r.Key43) && vm.AtlasRows43.Any(r=>r.Major43),"actual battles only and grade pins");
        views["atlas"]=CaptureDesk(vm);
        vm.ExecuteAtlasMarches43();
        Check(vm.AtlasPrev43 && vm.AtlasRows43.Count==2,"overlap at page boundary");
        vm.ExecuteAtlasPrev43();Check(vm.AtlasNext43 && vm.AtlasRows43.Count==7,"earlier segment");
        vm.ExecuteAtlasNext43();vm.ExecuteAtlasNoted43();
        Check(vm.AtlasRows43.Count==3,"two majors and key");vm.ExecuteAtlasKey43();
        Check(vm.AtlasRows43.Count==1 && vm.RouteCredit43.Contains("张辽"),"one key battle");
        vm.ExecuteAtlasFought43();vm.ExecuteZoomIn43();vm.ExecuteZoomOut43();
        vm.ExecuteFinder43();vm.ExecutePlacePass43();vm.PlaceText43="虎牢";
        Check(vm.PlaceMatches43.Count==1 && vm.FocusPlace43=="河南尹-虎牢关" && vm.MapDetail43 &&
            vm.PlaceLabels43.Any(r=>r.Active && r.Pass43 && r.VillageText43),"lookup and focus named pass");
        views["atlas-pass"]=CaptureDesk(vm);
        var fullCatalog=LocalitySample43();
        vm.ExecutePlaceAll43();
        foreach(var landmark in fullCatalog)
        {
            vm.PlaceText43=landmark.Id;
            if(vm.PlaceMatches43.Count>1)vm.PlaceMatches43.Single(t=>t.Key==landmark.Id).ExecuteChoose();
            Check(vm.PlaceLabels43.Any(t=>t.Key==landmark.Id && t.Active && t.VillageText43 &&
                t.DotX43+vm.PlaceLabels43.IndexOf(t)>=0 && t.DotY43>=0),"search and map each landmark: "+landmark.Id);
        }
        vm.Pan43(50000,-30000);Check(vm.MapX43==0 && vm.MapY43==960-vm.MapHeight43,"clamped panning");
        vm.ExecutePlaceClear43();vm.ExecutePlaceAll43();
        if(vm.PlaceNext43){vm.ExecutePlaceNext43();Check(vm.PlacePrev43,"gazetteer paging");vm.ExecutePlacePrev43();}
        vm.ExecutePlaceFort43();Check(vm.PlaceMatches43.All(x=>x.Subtitle=="城堡"),"castles only");
        vm.ExecutePlaceCity43();Check(vm.PlaceMatches43.All(x=>x.Subtitle=="城镇"),"towns only");
        vm.ExecutePlaceAll43();vm.PlaceText43="不存在的城镇";Check(vm.NoMatches43,"empty gazetteer");
        vm.DismissDetail();vm.ExecuteZoomReset43();
        var dot=vm.AtlasRows43.Last();vm.PickPin43(dot.PinX43+dot.Step43+21,dot.PinY43+21);
        Check(dot.Active && vm.RouteCaption43.Contains("襄阳之战"),"map picking");
        vm.ExecuteAtlasReport43();
        Check(vm.Brief && vm.GradeAction43.Contains("题名") && vm.ReportBackLabel=="返回征战图","map to report");
        views["grade-prompt"]=CaptureDesk(vm);
        vm.ExecuteBattleEdit43();
        Check(!vm.SortClosed && vm.NameDraft43=="襄阳之战" && vm.DraftMajor43,"suggested name and input lock");
        views["grade-edit"]=CaptureDesk(vm);
        vm.ExecuteKey43();vm.NameDraft43="绝不写入";vm.DismissDetail();
        Check(latest.Pending43 && latest.Name43=="","cancel is side effect free");
        vm.ExecuteBattleEdit43();vm.NameDraft43=" \n ";vm.ExecuteSaveName43();
        Check(vm.BattleEdit43 && !vm.ValidEdition43,"empty blocked");
        vm.NameDraft43="12345678901　9";Check(!vm.ValidEdition43,"13 blocked");
        vm.NameDraft43="襄阳　破敌长坂坡会战纪略";Check(vm.ValidEdition43,"12 inc ideographic space");vm.ExecuteKey43();vm.ExecuteSaveName43();
        Check(latest.Name43.Length==12 && latest.Rank43==2 && !latest.Pending43 && latest.Title==orig,"commit without changing linked record");
        var copy=ViaSave(b);
        Check(copy.Reports.Last().Rank43==2 && copy.Reports.Last().Name43==latest.Name43 && copy.Reports.Last().East43==1723,"strategic name and coordinates persisted");
        vm.ExecuteBattleEdit43();vm.NameDraft43="汉水会战";vm.ExecuteSaveName43();vm.ExecuteReturnFromReport();
        Check(vm.AtlasOpen43 && vm.RouteCaption43.Contains("汉水会战"),"map round trip retains exact military number");
        vm.ExecuteAtlasBack43();Check(vm.Card.Person==p && vm.Card.Summary43.Contains("汉水会战"),"heading refresh");
        vm.ExecuteReports();vm.SearchText="汉水会战";Check(vm.Groups.Count==1 && vm.Cinnabar43,"name lookup");
        vm.ExecuteBattleEdit43();vm.ExecuteOrdinary43();vm.ExecuteSaveName43();Check(latest.Rank43==0,"downgrade");
        Check(ViaSave(b).Reports.Last().Rank43==0,"downgrade survives automatic threshold");
        vm.SearchText="关键战役";Check(vm.Groups.Count==1,"grade lookup");
        vm.ExecuteBattleEdit43();vm.ExecuteOrdinary43();vm.NameDraft43="";vm.ExecuteSaveName43();
        Check(vm.Brief && vm.SearchText=="" && vm.Ordinary43,"a downgraded battle stays open");
        var different=RouteDemo43();different.Reports.Last().Title="其他";
        bool refused=false;try{CampaignStorage43.Restore(different,CampaignStorage43.Pack(b));}catch(InvalidDataException){refused=true;}
        Check(refused && different.Reports[4].Rank43==2,"foreign sidecar rejected atomically");
        latest.North43=latest.East43=0;
        var old=RouteView43(b);
        old.ExecuteAtlas43();Check(old.AtlasRows43.Last().Approximate43,"map older recorded site only where known");
        old.ExecuteAtlasBack43();
        foreach(var r in b.Reports){r.East43=1723;r.North43=1140;}
        old.ExecuteAtlas43();var dots=old.AtlasRows43;
        foreach(var a in dots)foreach(var d in dots)if(a!=d)
            Check(Math.Abs(a.PinX43+a.Step43-d.PinX43-d.Step43)>=42 || Math.Abs(a.PinY43-d.PinY43)>=42,"no overlap at repeated sites");
        old.ExecuteAtlasBack43();old.Soldiers.Last().ExecuteChoose();old.ExecuteAtlas43();
        Check(old.AtlasEmpty43 && old.DismissDetail() && old.ShowCard,"empty history returns to its owner");
    }
}
