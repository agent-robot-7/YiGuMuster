using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Book DeputyFixture51()
    {
        var b=TrainingBook50(100);
        var u=b.Corps[0];var c=b.Commands40[u];var p=b.All[0];
        b.Appoint40(c,3,p,0,"建安六年正月初九");
        b.ObservePosts50("建安六年正月初九");
        Career51.Assign(b.Officer50(p),3,Career51.Pack(6,1,2));
        Check(c.Posts[3].Chief==p.No && c.Posts[0].Chief==p.No,"a captain also holding a file");
        return b;
    }
    private static RosterVM DeputyDesk51(Book b)
    {
        var vm=new RosterVM(b,65,"建安六年三月初七","刘备",_=>{},(k,n)=>"");
        UseGeneralDemo42(vm);OpenDuty42(vm);vm.ExecuteDutyGenerals();
        Check(vm.DutyPostName=="主将" && vm.DutyPeople.All(x=>x.Person==null),"no soldier candidate for chief");
        vm.DutyPosts.Single(x=>x.Title=="副将").ExecuteChoose();
        Check(vm.DutyPeople.First().Person==b.All[0] && vm.DutyPeople.First().Count=="擢升","captain visible before heroes");
        return vm;
    }
    private static void DeputyExamples51(Dictionary<string,object> views)
    {
        var b=DeputyFixture51();var u=b.Corps[0];b.OfficerCorps(u,false,"demo1","关羽");
        for(int i=0;i<3;i++)Joint50(b);
        var vm=DeputyDesk51(b);
        views["deputy-candidates"]=CaptureDesk(vm);
        vm.DutyPeople.First().ExecuteChoose();
        Check(vm.Desk50 && vm.First50 && vm.Entries50.Count==4,"deputy offer");
        views["deputy-order"]=CaptureDesk(vm);
        vm.ExecuteFirst50();
        Check(vm.DutyHasChief && vm.DutyIncumbent=="吕阳" && vm.DutyCurrentInfo.Contains("统御"),"active deputy shown by name");
        views["deputy-active"]=CaptureDesk(vm);
        vm.OnFinalize();
    }
    private static void CheckDeputy51()
    {
        var b=DeputyFixture51();var u=b.Corps[0];var c=b.Commands40[u];
        var p=b.All[0];var l=b.Officer50(p);
        Func<bool> undo;
        b.PromoteDeputy51(b.Preview42(u),b.All[1],"","初三",out undo);
        Check(undo==null && u.DeputyId=="","ordinary soldier cannot command camp");
        var outdated=b.Preview42(u);p.Wounded=true;
        b.PromoteDeputy51(outdated,p,"","初三",out undo);
        Check(undo==null && u.DeputyId=="" && c.Posts[3].Chief==1,"wounded captain rejects stale order");
        p.Wounded=false;
        var vm=DeputyDesk51(b);vm.ExecuteDutyFamily();
        Check(vm.DutyPeople.All(x=>x.Person!=p),"hero-only filter");
        vm.ExecuteDutyEvery();vm.DutySearch="#"+p.Number;
        int notes=p.History.Count,positions=b.Posts50.Count;
        var row=vm.DutyPeople.Single();
        row.ExecuteChoose();vm.ExecutePrior50();
        Check(vm.Under50 && c.Posts[3].Chief==1 && p.History.Count==notes && u.DeputyId=="","cancel promotion");
        vm.DutyPeople.Single().ExecuteChoose();vm.ExecuteFirst50();
        Check(vm.DutyUndo && b.IsDeputy51(p) && vm.DutyDescription.Contains("军士擢升") &&
            vm.DutyPosts.Single(x=>x.Title=="副将").Status=="在任" &&
            p.Exit=="" && b.All.Count==100 && vm.MemberCount42(u)==100 && b.At50(u,-2)==l &&
            c.Posts.Values.All(x=>x.Chief!=1 && x.Acting!=1) && c.Posts[3].Former==1 &&
            b.Duty40(p)=="副将" && b.Highest51(l)==3 && l.Spec==6 && l.Field51==1 && l.Command51==2,
            "captain promoted without duplicate membership or lower seats");
        Check(b.OfficerCorps(u,false,u.DeputyId,p.Name)!=null && u.ChiefId=="" &&
            b.LeaveCorps(u,"初三",new[]{p})!=null && b.CanAppoint42(b.Preview42(u),0,p)!=null &&
            !b.Nominations40(b.Preview42(u)).Any(x=>x.Value==p),"no general impersonation, transfer or dual command");
        vm.ExecuteDutyUndo();row.ExecuteChoose();
        Check(vm.Under50 && !b.IsDeputy51(p) && c.Posts[0].Chief==1 && c.Posts[3].Chief==1 &&
            notes==p.History.Count && positions==b.Posts50.Count,"undo restores all previous seats and their history");
        vm.DutyPeople.First().ExecuteChoose();vm.ExecuteFirst50();
        vm.ExecuteDutyRemove();Check(u.DeputyId=="" && c.Posts[3].Chief==0,"relieve without automatically restoring captain");
        vm.ExecuteDutyUndo();Check(b.IsDeputy51(p),"undo removal");
        vm.DutySearch="张飞";vm.DutyPeople.Single().ExecuteChoose();PickSkill50(vm);
        Check(u.DeputyId=="demo2" && !b.IsDeputy51(p) && vm.MemberCount42(u)==101,"hero can take over from soldier");
        vm.ExecuteDutyUndo();
        Check(b.IsDeputy51(p) && vm.MemberCount42(u)==100 && b.At50(u,-2)==l,"undo hero replacement");
        vm.ExecuteDutyBack();Command27(vm,"现役成员");
        Check(vm.CampLeaders42.Last().Person==p && vm.CampLeaders42.Last().Active,"deputy has a directly accessible roster card");
        vm.CampLeaders42.Last().ExecuteChoose();
        Check(vm.HaveCard && vm.Card.Person==p,"open the soldier, never a hero with his name");
        vm.OnFinalize();

        Check(b.Chain50(b.All[1]).Any(x=>x.Key==l && x.Value==4) && !b.Chain50(p).Any(),"only subordinates receive deputy support");
        p.Wounded=true;Check(!b.Chain50(b.All[1]).Any(),"wounded deputy unavailable");p.Wounded=false;
        var battle=Joint50(b,r=>r.Rows[3].CommandSource40="c/elsewhere");
        var own=battle.Commanders50.Single(x=>x.Id==l.Id);
        Check(own.Post==-2 && own.Men==98 && !own.Served51.Contains(4) && p.Earned51(6)==1 &&
            p.Earned51(9)==3 && p.Earned51(13)==3,"deputy commands only companions in arms and retains three studies");
        b=ViaSave(b);u=b.Corps[0];p=b.All[0];l=b.Officer50(p);
        Check(!b.Lock40 && b.SoldierDeputy51(u)==p && b.At50(u,-2)==l && l.Led==1 && p.Earned51(13)==3,
            "soldier deputy survives game save");
        var other=ViaSave(b);var person=other.All[0];var camp=other.Corps[0];
        person.Exit=Commission.Granted;person.HeroId="123@raised";other.Members(person.Kind).Remove(person);
        other.Audit40("册封");
        Check(!other.Lock40 && camp.DeputyId==person.HeroId && !other.IsDeputy51(person) &&
            other.At50(camp,-2)==other.Officer50(person),"real commission reuses ledger with actual hero ID");
        var loss=Joint50(b,r=>r.Rows[0].Dead=true);
        Check(loss.Commanders50.Any(x=>x.Id==l.Id && x.Dead && x.Post==-2) && l.LastPost==-2 && u.DeputyId=="",
            "fallen soldier deputy remembered before releasing office");
        b=ViaSave(b);Check(!b.Lock40 && b.Corps[0].DeputyId=="" && b.Officer50(b.All[0]).Death==1,"vacancy retained on reload");

        b=DeputyFixture51();p=b.All[0];vm=OpenPersonalPosts42(b,p);
        CommandClick40(vm,"副将");vm.ExecuteFirst50();
        Check(b.IsDeputy51(p) && vm.HallRows.Count==1,"personal order shows only the deputy seat");
        CommandClick40(vm,"副将");vm.ExecuteHallYes();
        Check(!b.IsDeputy51(p) && b.Commands40[b.Corps[0]].Posts[3].Chief==0,"personal relief");
        vm.OnFinalize();
        Console.WriteLine("PASS 5.1 military deputy promotion, removal, undo, transfer guard, report, save and commission");
    }
}
