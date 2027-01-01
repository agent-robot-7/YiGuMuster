using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void Views50(Dictionary<string,object> views)
    {
        var b=SectionBook51(50);var u=b.Corps.Single();var c=b.Commands40[u];
        var captain=b.All[15];
        b.Appoint40(c,2,captain,0,"建安六年正月初九");b.ObservePosts50("建安六年正月初九");
        var setup=new RosterVM(b,43,"正月初十","徐凤年",_=>{},(identity,no)=>"");
        setup.ExecuteCorps();Command27(setup,"军职任免");
        Check(setup.DutyCatchup50,"old appointments expose opt-in one-step specialty");
        setup.ExecuteDutyCatchup50();Check(setup.Order50 && setup.Head50.Contains("补定"),"bulk review before signing");
        setup.ExecutePrior50();Check(b.Officer50(captain).Spec==-1 && b.Officer50(captain).Field51==-1,
            "cancel batch leaves both new specialties blank");
        setup.ExecuteDutyCatchup50();PickSkill50(setup,3);
        Check(b.Officer50(captain).Spec==3 && b.Officer50(captain).Field51==0 &&
            b.Officer50(b.All[0]).Spec==6 && b.Officer50(b.All[0]).Field51==-1 && !setup.DutyCatchup50,
            "fill only unset, existing officer untouched");setup.OnFinalize();
        for(int n=0;n<23;n++)Joint50(b,r=>{
            if(n%2==0)r.Rows[0].Officers=new[]{"张辽"};
            r.Rows[3].Officers=new[]{"徐晃"};
        },n<10?"攻城":"守城");
        var p=b.All[0];var pupil=b.All[1];var result=b.Reports.Last();
        var vm=new RosterVM(b,80,"建安六年三月初一","徐凤年",_=>{},(identity,no)=>"");
        Action<string> snap=k=>{
            Check(vm.Desk50 && vm.Head50!="" && !vm.Message50.Contains("未能"),"snapshot "+k+" / "+vm.Message50);
            views[k]=CaptureDesk(vm);
        };
        Action<string> tab=k=>vm.Sections50.Single(x=>x.Title==k).ExecuteChoose();
        vm.SearchText="#"+p.Number;
        vm.ExecuteDossierTraining50();
        Check(vm.Head50.Contains("旧部") && vm.Talents50.Count==5 && vm.Entries50.Count==6 && vm.Next50 &&
            b.Officer50(p).Followers.Count==9 && vm.MainAction50=="重聚故部","officer qualities and service");
        snap("officer");
        tab("统兵");
        vm.ExecuteFirst50();Check(vm.Order50 && vm.LastFour50[2].Active,"retains appointed specialty");
        snap("specialty");var stale=vm.FirstFour50[1];
        vm.ExecutePrior50();stale.ExecuteChoose();Check(b.Officer50(p).Spec==6,"cancel cannot commit stale specialty");
        tab("统兵");snap("officer-traits");tab("特性");snap("trait-guide");
        Check(vm.Entries50.Count==6 && vm.Next50,"all twelve criteria available");
        tab("履职");snap("service-roll");tab("旧部");
        vm.Entries50.Single(x=>x.Title==pupil.Name).ExecuteChoose();
        Check(vm.ShowCard && vm.Card.Person==pupil && !vm.Desk50,"inspect an individual former soldier");
        vm.AttributeSource43=(source,person)=>new AttributeSnapshot43{
            Tier=4,Level=21,Limit=100,Skills=new[]{120,90,160,90,45,80,90,95,0,70,45,35,10,20,0,15,20,0}};
        vm.ExecuteDossierAttributes43();
        int bonus=pupil.Training50.Gain[6];
        Check(bonus>0 && vm.EnduranceSkills43[0].SkillGain50=="+"+bonus && vm.EnduranceSkills43[0].Count==(90+bonus).ToString()
            && vm.AttributeRank43.Contains("已计入"),"single trained value with a visible included increment");
        views["trained"]=CaptureDesk(vm);
        vm.ExecuteTraining43();Check(vm.Head50=="军中所学","skills to education");
        vm.ExecutePrior50();Check(vm.AttributesOpen43,"back to skills");vm.ExecuteHallBack();
        vm.ExecuteDossierTraining50();
        Check(vm.Head50=="军中所学" && vm.Entries50.Any(x=>x.Title=="骑术"),"confirmed personal riding skill");
        snap("lessons");
        tab("历任长官");snap("captains");
        vm.Entries50[0].ExecuteChoose();Check(vm.Desk50 && vm.Name50==p.Name,"direct navigation to superior");
        vm.ExecutePrior50();vm.ExecutePrior50();
        vm.ExecuteCorps();Command27(vm,"营旗与传承");snap("colours");
        vm.ExecuteFirst50();vm.Input50="北地苍狼";snap("custom-banner");
        vm.ExecuteStamp50();Check(b.Colours50(u).Title=="北地苍狼" && !vm.Ask50,"new standard is hoisted");
        vm.ExecuteSecond50();snap("standards");vm.ExecutePrior50();
        tab("开营元老");Check(vm.Seek50 && vm.Next50,"founders can be searched and paged");
        snap("founders");
        var old=vm.Entries50.First();vm.ExecuteForward50();old.ExecuteChoose();Check(vm.Prev50,"old page row detached");
        vm.Search50="李清河";Check(vm.Entries50.Count==1 && !vm.Prev50,"best match on first page");vm.ExecuteClear50();
        tab("历任");snap("captain-roll");tab("名战");snap("glory");tab("整军");
        vm.Entries50.First().ExecuteChoose();snap("camp-orders");
        vm.ExecuteFirst50();snap("livery");vm.Entries50[2].ExecuteChoose();
        Check(b.Colours50(u).Cloak=="2","livery without inventory");
        if(vm.Head50=="定一营衣色")vm.ExecutePrior50();
        vm.ExecuteSecond50();snap("signals");vm.ExecutePrior50();vm.ExecutePrior50();
        Check(vm.AtCamp,"return to same camp");vm.DismissDetail();vm.OnFinalize();
        vm=new RosterVM(b,80,"建安六年三月初一","徐凤年",_=>{},(identity,no)=>"");
        vm.OpenReport(result);vm.ExecuteMerits50();
        Check(vm.Entries50.Count>0 && vm.MainAction50=="重聚故部","recommendations and reunion available");
        snap("merits");var previous=CommandArchive40(b);
        vm.Entries50.First().ExecuteChoose();snap("promotion-order");
        vm.ExecutePrior50();Check(previous.SequenceEqual(CommandArchive40(b)),"no appointment on preview cancel");
        tab("领兵与传习");snap("battle-drill");
        vm.ExecutePrior50();vm.OnFinalize();
        var loss=Joint50(b,r=>{r.Rows[0].Dead=true;r.Rows[0].Officers=new[]{"徐晃"};r.Witness.Record(1,"zhang",true);});
        vm=new RosterVM(b,80,"建安六年三月初一","徐凤年",_=>{},(identity,no)=>"");
        vm.OpenReport(loss);vm.ExecuteMerits50();Check(vm.Head50=="殉职将校","prioritize officer fallen this battle");
        snap("command-loss");vm.Entries50.Single().ExecuteChoose();snap("memorial50");
        vm.ExecuteFirst50();snap("posthumous");vm.ExecuteStamp50();Check(p.Extra40.Contains("追授屯长"),"honor from memorial");
        var successor=vm.Entries50.First(x=>x.Person!=null);successor.ExecuteChoose();
        Check(vm.Order50,"succession requires specialty");PickSkill50(vm,1);
        Check(b.Commands40[u].Posts[1].Chief==successor.Person.No && b.Officer50(successor.Person).Spec==1 &&
            vm.Entries50.Any(x=>x.Title=="继任"),"succession tied to this post, not just same company");
        vm.OnFinalize();
        Rally50(views);
    }
    private static void Rally50(Dictionary<string,object> views)
    {
        var b=TrainingBook50();
        Joint50(b);Joint50(b);
        var p=b.All[0];p.Exit=Commission.Granted;p.HeroId="64@luyang";p.LeftDay=54;b.Members(p.Kind).Remove(p);
        b.Audit40("三月");
        var vm=new RosterVM(b,80,"建安六年三月初一","徐凤年",_=>{},(identity,no)=>"");
        var g=new General42{Id=p.HeroId,Name="吕阳",Role=General42.Raised,Place="吕阳所部",Record=p};
        vm.GeneralSource42=()=>new[]{g};
        string id="leader_c/ly";int room=32;
        vm.ColumnLeader50=(l,officer)=>id;
        vm.ReadHour=()=>600;vm.PlanMarch=list=>new List<MarchPlan>{Plan31(list,"c/ly",room,"吕阳所部")};
        vm.ExecuteGenerals42();vm.ExecuteOfficerRoll50();
        Check(vm.Desk50 && vm.MainAction50=="召集旧部" && vm.Entries50.Count==4,"promoted hero keeps his old command");
        Check(vm.DismissDetail() && vm.GeneralOpen42 && !vm.Desk50,"back from officer directory to general");
        vm.ExecuteOfficerRoll50();vm.ExecuteFirst50();
        Check(vm.PickOpen && !vm.Desk50 && vm.PickRows.Count==4 && vm.PickRows.All(x=>x.Person.No>=2 && x.Person.No<=5),
            "rally exclusive to real followers");
        vm.ExecutePickAll();views["old-guard"]=CaptureDesk(vm);
        Check(vm.DismissDetail() && vm.Desk50 && !vm.PickOpen && !b.Marching.Any(),"cancel selection without dismissing directory");
        vm.ExecuteFirst50();vm.ExecutePickAll();id="other";vm.ExecutePickAccept();
        Check(vm.Desk50 && !vm.PickOpen && !b.Marching.Any(),"no order for a replaced leader");
        id="leader_c/ly";room=1;vm.ExecuteFirst50();vm.ExecutePickAll();vm.ExecutePickAccept();
        Check(vm.Desk50 && !b.Marching.Any(),"full destination does not partially assign");
        room=32;vm.ExecuteFirst50();vm.ExecutePickAll();vm.ExecutePickAccept();
        Check(vm.MarchReview && vm.Confirmable && vm.MarchRows.Count==4 && !b.Marching.Any(),"summons opens the ordinary dispatch confirmation");
        vm.ExecuteCommit();Check(b.Marching.Count==4 && b.Marching.All(x=>x.Marching.Leader==id && x.Marching.To=="c/ly"),
            "former unit gives a single delayed march order to its leader");
        vm.OnFinalize();
    }
}
