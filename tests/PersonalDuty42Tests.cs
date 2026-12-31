using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static RosterVM OpenPersonalPosts42(Book b,Person p,General42 officer=null)
    {
        var vm=new RosterVM(b,70,"初七","主公",_=>{},(id,no)=>"");
        if(officer!=null)vm.GeneralSource42=()=>new[]{officer};
        vm.Sections[6].ExecuteChoose();
        vm.SearchText="#"+p.Number;
        Check(vm.HaveCard && vm.Card.Person==p,"personal duty card in focus");
        vm.ExecuteDossierReward();
        Check(vm.HallBrowse && !vm.PickOpen && !vm.DutyOpen,"no second soldier selection before reward");
        CommandClick40(vm,"授予军职");
        Check(vm.HallBrowse && vm.HallTitle.Contains("授予军职") && !vm.PickOpen && !vm.DutyOpen &&
            !vm.MaySwitch42 && vm.HallSubject.Contains(p.Name),"same soldier on appointment list");
        return vm;
    }
    internal static void CheckPersonalDuty42()
    {
        var b=Soldiers40(11);
        var u=b.Corps.Single();
        var p=b.All[10];
        b.Arrange40(u,b.Pending40(u),"今日");
        var c=b.Commands40[u];
        b.Appoint40(c,0,b.All[0],0,"今日");
        var vm=OpenPersonalPosts42(b,p);
        const string first="第1伍 · 伍长",second="第2伍 · 伍长";
        var original=CommandArchive40(b);
        var old=vm.HallRows.Single(r=>r.Title==first);
        old.ExecuteChoose();
        Check(vm.HallAsk && vm.HallInfo.Contains(b.All[0].Number) && vm.HallInfo.Contains(p.Name) &&
            vm.HallInfo.Contains(b.All[4].Number) && vm.HallInfo.Contains("对调") && vm.HallInfo.Contains("第3伍") &&
            vm.HallInfo.Contains("第1伍"),"show removed officer and both files and exact swap before replacement");
        vm.ExecuteHallBack();old.ExecuteChoose();
        Check(vm.HallBrowse && original.SequenceEqual(CommandArchive40(b)),"cancel retires detached offer");
        CommandClick40(vm,first);p.Wounded=true;vm.ExecuteHallYes();
        Check(original.SequenceEqual(CommandArchive40(b)) && vm.HallHint.Contains("重新核对"),"stale candidate health");
        p.Wounded=false;
        vm.ExecuteHallBack();CommandClick40(vm,"授予军职");CommandClick40(vm,first);vm.ExecuteHallYes();
        int entries=p.History.Count;
        vm.ExecuteHallYes();old.ExecuteChoose();
        Check(c.Posts[0].Chief==p.No && c.Holds(0,p.No) && c.Holds(40,5) && entries==p.History.Count &&
            c.Posts[0].Former==1 && vm.HallRows.First().Title==first,"one conditional replacement and one swap");
        Check(!vm.HallAsk && vm.HallRows.All(r=>r.Title!=second && r.Active) &&
            vm.HallRows.Single(r=>r.Title==first).Subtitle.Contains("跨伍任职须先卸任"),
            "show the restriction on the incumbent only, keep appointments within their file");
        CommandClick40(vm,first);Check(vm.HallInfo.Contains("卸去"),"incumbent may resign on own card");
        vm.ExecuteHallYes();
        Check(c.Posts[0].Chief==0 && c.Posts[0].Former==p.No && c.Holds(0,p.No),"resign without leaving the file");
        vm.ExecuteHallBack();vm.ExecuteHallBack();
        Check(vm.NormalView && vm.Card.Person==p && vm.SearchText=="#"+p.Number,"return through reward to same card");
        vm.OnFinalize();

        b=Soldiers40(300);u=b.Corps[0];p=b.All[0];
        b.Arrange40(u,b.Pending40(u),"初一");
        b.Appoint40(b.Commands40[u],0,p,0,"初一");
        vm=OpenPersonalPosts42(b,p);
        Check(!vm.HallNext && vm.HallRows.Count==4 && vm.HallRows.Count(x=>x.Subtitle.Contains("卸任"))==1 &&
            vm.HallRows.All(x=>x.Active) && vm.HallInfo.Contains("可任 3 职"),"no long list of unreachable posts for a file leader");
        vm.OnFinalize();

        b=Soldiers40(5);u=b.Corps[0];p=b.All[4];
        b.LeaveCorps(u,"前日",new[]{p});
        vm=OpenPersonalPosts42(b,p);
        CommandClick40(vm,u.Name);
        Check(vm.HallAsk && b.CorpsOf(p)==null && vm.HallInfo.Contains("不授职"),"explicit separate enrollment");
        vm.ExecuteHallBack();CommandClick40(vm,u.Name);
        Check(b.CreateCorps("别营","今日",new[]{p})==null,"external enrollment during confirmation");
        vm.ExecuteHallYes();
        Check(b.CorpsOf(p)==b.Corps[1] && b.CorpsMembers(u).Count==4,"cannot silently transfer a soldier from another company");
        vm.OnFinalize();

        b=Soldiers40(5);u=b.Corps[0];p=b.All[4];
        b.LeaveCorps(u,"前日",new[]{p});
        vm=OpenPersonalPosts42(b,p);CommandClick40(vm,u.Name);vm.ExecuteHallYes();
        Check(b.CorpsOf(p)==u && b.Commands40.Count==0 && !vm.PickOpen && vm.HallRows.Single().Title==first,
            "enrolled member immediately sees projected office, no forced formation");
        CommandClick40(vm,first);vm.ExecuteHallYes();
        Check(b.Commands40[u].Posts[0].Chief==5 && !ViaSave(b).Lock40,"appoint the new member directly");
        vm.OnFinalize();

        b=Soldiers40(6);u=b.Corps[0];p=b.All[0];b.LeaveCorps(u,"前日",b.All.ToArray());
        vm=OpenPersonalPosts42(b,p);
        CommandClick40(vm,"另立新营");vm.HallAnswer="前营";vm.ExecuteHallYes();
        Check(b.CorpsOf(p)==b.Corps[1] && vm.HallRows.First().Subtitle.Contains("满 5 人"),"new officer needs a full file");
        CommandClick40(vm,"补入军士");
        Check(vm.PickOpen && vm.PickMulti && vm.PickRows.All(x=>x.Person!=p),"only pick other unassigned recruits");
        vm.ExecutePickAll();vm.ExecutePickAccept();b.EnlistCorps(u,"插入",new[]{b.All[5]});
        vm.ExecuteHallYes();
        Check(b.CorpsMembers(b.Corps[1]).Count==1 && b.CorpsOf(b.All[5])==u,"stale roster aborts entire supplemental enrollment");
        CommandClick40(vm,"补入军士");vm.ExecutePickAll();vm.ExecutePickAccept();vm.ExecuteHallYes();
        Check(b.CorpsMembers(b.Corps[1]).Count==5 && vm.HallRows.Single().Title==first,"additional members unlock the office");
        vm.OnFinalize();

        b=Soldiers40(6);u=b.Corps[0];p=b.All[4];
        p.Exit=Commission.Granted;p.HeroId="83@promoted";p.LeftDay=10;b.Members(p.Kind).Remove(p);
        var g=new General42{Id=p.HeroId,Name="张辽",Role=General42.Raised};
        b.OfficerCorps(u,false,"3@captain","陈冲");
        vm=OpenPersonalPosts42(b,p,g);
        CommandClick40(vm,"主将");
        Check(vm.HallAsk && vm.HallInfo.Contains("陈冲") && vm.HallInfo.Contains("张辽"),"name both generals");
        g.Captive=true;vm.ExecuteHallYes();
        Check(u.ChiefName=="陈冲" && vm.HallRows.All(x=>!x.Active) && vm.HallRows[0].Subtitle.Contains("敌方"),
            "new captivity invalidates offer, no silent replacement");
        g.Captive=false;vm.ExecuteHallBack();CommandClick40(vm,"授予军职");
        CommandClick40(vm,"主将");vm.ExecuteHallYes();
        Check(u.ChiefId==p.HeroId && vm.HallRows.Single().Title=="主将" &&
            vm.HallRows.Single().Subtitle.Contains("改任副将须先卸任"),"one hero office at a time");
        CommandClick40(vm,"主将");vm.ExecuteHallYes();
        CommandClick40(vm,"副将");vm.ExecuteHallYes();
        Check(u.ChiefId=="" && u.DeputyId==p.HeroId && b.Commands40.Count==0,"commissioned hero never occupies a soldier seat");
        vm.OnFinalize();
    }
}
