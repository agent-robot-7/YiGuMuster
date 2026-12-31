using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static List<General42> GeneralDemo42()
    {
        var data=new List<General42>();
        string[] names={"刘备","关羽","张飞","赵云","刘封","关平","孙尚香","陈到","廖化","周仓","简雍","徐庶","糜竺"};
        int[] levels={39,45,43,42,19,24,27,31,23,29,26,34,30};
        for(int i=0;i<names.Length;i++)
        {
            int role=i==0?General42.Player:i==4||i==6?General42.Family:i==9?General42.Follower:
                i==11?General42.Former:i==12?General42.Raised:General42.Companion;
            bool main=i!=4 && i!=7 && i!=11;
            data.Add(new General42{Id="demo"+i,Name=names[i],Role=role,Level=levels[i],Age=34+i,HP=89+i,MaxHP=110,
                State=i==11?"已离队":"",Place=i==11?"":main?"主队":i==4?"新野":"陈到所部",House="刘氏",Culture=i==1?"河东":"中原",
                WithParty=main,Image="GeneralDemo"+i,Skills=new[]{191-i,158+i,167+i,202-i,231-i,104+i,185-i,137+i,92-i,115+i,54+i,48+i}});
        }
        return data;
    }
    internal static void UseGeneralDemo42(RosterVM vm){vm.GeneralSource42=GeneralDemo42;}

    internal static void CheckGenerals42()
    {
        var b=new Book(421);
        b.Reconcile(Stock(new UnitKind{Id="soldier42",Label="荆州长枪兵"},10));
        b.CreateCorps("同甘营","初一",b.All);
        var u=b.Corps.Single();
        var raised=b.All[1];b.Active[raised.Kind].Remove(raised);
        raised.Exit=Commission.Granted;raised.LeftDay=42;raised.HeroId="1200@raised";
        Career.First(raised,"初二",false,15,false,false,true,true);
        b.OfficerCorps(u,false,"demo1","关羽");b.OfficerCorps(u,true,raised.HeroId,raised.Name);
        var source=GeneralDemo42();
        source.Single(x=>x.Id=="demo12").Id=raised.HeroId;
        source.Single(x=>x.Id==raised.HeroId).Name=raised.Name;
        source.Single(x=>x.Id=="demo4").Child=true;
        source.Single(x=>x.Id=="demo7").Captive=true;
        source.Add(source[1]);
        var vm=new RosterVM(b,45,"初四","刘备",x=>{},(k,n)=>"");
        vm.GeneralSource42=()=>source;
        var candidates=vm.OfficerSource().Select(x=>x.Key).ToList();
        Check(candidates.Count==10 && candidates.Contains("demo0") && candidates.Contains("demo6") &&
            candidates.Contains("demo9") && !candidates.Contains("demo4") && !candidates.Contains("demo7") &&
            !candidates.Contains("demo11") && candidates.Contains(raised.HeroId),"one appointment source with main party and family, no former, child or prisoner");
        Check(vm.GeneralRoleOf42(raised.HeroId)=="册封" && vm.GeneralSkill42("demo1",false)=="统御 190" &&
            vm.GeneralSkill42("demo1",true)=="战术 159" && vm.GeneralDetail42("demo1").Contains("主队") &&
            vm.GeneralPortrait42("demo1")!="" && vm.MemberCount42(u)==11,"general data shared with command, deduplicated membership");
        vm.ExecuteGenerals42();
        Check(vm.GeneralOpen42 && vm.GeneralTabs42.Count==7 && vm.GeneralRows42.Count==8 && vm.GeneralCount42=="13 人" &&
            vm.GeneralSkills42.Count==6 && vm.GeneralRole42=="主角" && !vm.GeneralCanPrev42 && vm.GeneralCanNext42,"all generals and player");
        vm.ExecuteGeneralNext42();Check(vm.GeneralCanPrev42 && vm.GeneralRows42.Count==5,"second page");
        vm.ExecuteGeneralPrev42();
        var stale=vm.GeneralRows42[0];vm.GeneralSearch42="同甘营";stale.ExecuteChoose();
        Check(vm.GeneralRows42.Count==2 && vm.GeneralCamp42.Contains("同甘营") && vm.GeneralHasImage42,"camp search and stale click");
        vm.GeneralTabs42.Single(x=>x.Title=="册封").ExecuteChoose();
        Check(vm.GeneralRows42.Count==1 && vm.GeneralHasRecord42 && vm.GeneralService42.Contains(raised.Number),"commission lookup");
        vm.GeneralSearch42="查无此将";
        Check(!vm.GeneralHasCard42 && !vm.GeneralHasImage42 && vm.GeneralSkills42.Count==0 && !vm.GeneralHasCamp42,"empty is safe");
        vm.ExecuteGeneralClear42();vm.ExecuteGeneralCamp42();Command27(vm,"现役成员");
        Check(vm.CampLeaders42.Count==2 && vm.CampLeaders42.All(x=>x.Active && x.Person==null) &&
            !vm.Soldiers.Any(x=>x.Person==raised) && vm.Soldiers.All(x=>x.Person!=null),"separate leadership seats");
        var focus=vm.Card.Person;
        vm.CampLeaders42[0].ExecuteChoose();
        Check(vm.GeneralName42=="关羽" && vm.GeneralCamp42.Contains("主将") && !vm.GeneralHasRecord42,"chief dossier");
        vm.ExecuteGeneralBack42();
        Check(!vm.GeneralOpen42 && vm.Card.Person==focus && vm.ShowCampLeaders42,"same member selected on return");
        vm.CampLeaders42[1].ExecuteChoose();vm.ExecuteGeneralRecord42();
        Check(vm.Card.Person==raised && !vm.ShowCampLeaders42 && b.All.Count==10 && u.Terms.Count==10 &&
            !b.All.Any(x=>x.Squad) && b.Gear40.Count==0,"original serial, no synthetic soldiers or team mutation");
        b.OfficerCorps(u,false,"demo2","张飞");vm.ExecuteGenerals42();vm.GeneralSearch42="张飞";
        Check(vm.GeneralCamp42.Contains("主将") && vm.MemberCount42(u)==11,"changed appointment");
        vm.ExecuteGeneralBack42();
        source.Single(x=>x.Id=="demo2").Dead=true;
        vm.ExecuteGenerals42();vm.GeneralSearch42="张飞";
        Check(!vm.GeneralHasCamp42 && vm.GeneralRole42=="旧部" && vm.MemberCount42(u)==10 &&
            !vm.OfficerSource().Any(x=>x.Key=="demo2") && u.ChiefId=="demo2","death leaves the historical slot id but no live command");
        vm.ExecuteGeneralBack42();vm.OnFinalize();

        b.RememberGeneral42("154@former","韩昭");b.RememberGeneral42("154@former","韩昭");
        b.RememberGeneral42("unstable","不记");b.RememberGeneral42("","不记");
        var saved=ViaSave(b);
        Check(saved.SeenGenerals42.Count==1 && saved.SeenGenerals42["154@former"]=="韩昭" &&
            saved.Corps.Single().DeputyId==raised.HeroId && saved.All.Count==10,"optional identities survive round trip");
        var former=new RosterVM(saved,46,"初五","刘备",x=>{},(k,n)=>"");
        former.GeneralSource42=()=>new[]{new General42{Id="211@former",Name="韩昭"}};
        former.ExecuteGenerals42();former.GeneralTabs42.Single(x=>x.Title=="旧部").ExecuteChoose();
        Check(former.GeneralRows42.Count==1 && former.GeneralRows42[0].Key=="154@former" && !former.GeneralHasCamp42 &&
            !former.GeneralHasImage42 && !former.OfficerSource().Any(x=>x.Key=="154@former"),"former party member is not matched to a reused ID");
        former.ExecuteGeneralBack42();
        former.GeneralSource42=()=>new[]{new General42{Id="154@former",Name="韩昭",Role=General42.Follower,WithParty=true}};
        former.ExecuteGenerals42();
        Check(former.GeneralCount42=="1 人" && former.GeneralRole42=="随队" && former.OfficerSource().Count()==1,"actual return restores eligibility once");
        former.ExecuteGeneralBack42();former.OnFinalize();
        var empty=new Book(421);
        GeneralStorage42.Load(new MemoryStore(),empty);
        Check(empty.SeenGenerals42.Count==0,"old save has no fabricated former party members");
        for(int i=0;i<950;i++)empty.RememberGeneral42((1+i)+"@hero"+i,"将领"+i);
        var store=new MemoryStore{IsSaving=true};
        GeneralStorage42.Save(store,empty);store.IsSaving=false;
        var next=new Book(421);GeneralStorage42.Load(store,next);
        Check(next.SeenGenerals42.Count==950 && store.Values.Count>2,"multi-chunk identities");
        store.Values["yg_muster_generals_420_1"]="bad";
        bool rejected=false;
        try{GeneralStorage42.Load(store,next);}catch(Exception){rejected=true;}
        Check(rejected && next.SeenGenerals42.Count==950,"partial roster rejected without losing an existing directory");
    }
}
