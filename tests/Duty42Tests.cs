using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void OpenDuty42(RosterVM vm)
    {
        vm.ExecuteCorps();
        vm.ArchiveQuery="同甘";
        Command27(vm,"军职任免");
        Check(vm.DutyOpen && vm.DutyDesk && vm.DutyCamp=="同甘营" && vm.DutyAll,"command desk from selected camp");
    }
    private static void SelectDutyPerson42(RosterVM vm,Person p)
    {
        Check(vm.PickOpen && !vm.PickMulti,"named transfer picker");
        vm.PickSearch="#"+p.Number;
        var row=vm.PickRows.Single();
        Check(row.Person==p,"exact service number before transfer");
        row.ExecuteChoose();
        Check(vm.PickOpen && vm.PickCanAccept,"selection alone must not confirm the transfer");
    }
    internal static void CheckDuty42()
    {
        var b=new Book(420);
        b.Reconcile(Stock(new UnitKind{Id="duty_test",Label="西凉重骑",Mounted=true},11));
        Check(b.CreateCorps("同甘营","今日",b.All)==null,"eleven members");
        var u=b.Corps.Single();
        var source=GeneralDemo42();
        var vm=new RosterVM(b,45,"初四","刘备",x=>{},(k,n)=>"");
        vm.GeneralSource42=()=>source;
        var before=CommandArchive40(b);
        var notes=b.All.Select(p=>p.History.Count).ToArray();
        OpenDuty42(vm);
        Check(vm.DutyPosts.Select(x=>x.Key).SequenceEqual(new[]{"-1","-2","1","0","20"}) &&
            vm.DutyPosts.Count(x=>x.TreeRoot42)==2 && vm.DutyPosts.Count(x=>x.TreeFirst42)==2 &&
            vm.DutyPosts.All(x=>x.DutyVacant) && !vm.DutyIntro,"two command seats, one squad and two full files");
        vm.ExecuteDutyTeams();
        Check(vm.DutyTeams42 && vm.DutyPosts.Count==3 && vm.DutyPosts.Last().Status=="未满","eleventh member visible in a partial file without creating a rank");
        vm.ExecuteDutyBack();vm.ExecuteDutyBack();
        Check(vm.AtCamp && vm.ArchiveQuery=="同甘" && !b.Commands40.Any() && before.SequenceEqual(CommandArchive40(b)) &&
            notes.SequenceEqual(b.All.Select(x=>x.History.Count)) && u.ChiefId=="" && u.DeputyId=="","browsing and closing cannot commit a new command");
        Command27(vm,"军职任免");
        vm.ExecuteDutyGenerals();
        vm.DutySearch="关羽";
        var oldChief=vm.DutyPeople.Single();
        oldChief.ExecuteChoose();PickSkill50(vm);
        Check(u.ChiefId=="demo1" && vm.DutyIncumbent=="关羽" && vm.DutyHasImage42 &&
            vm.DutyCurrentInfo.Contains("统御") && vm.DutyCurrentInfo.Contains("战术") && !b.Commands40.Any(),
            "general assigned without enrolling any fictitious soldier");
        vm.DutyPosts.Single(x=>x.Title=="副将").ExecuteChoose();
        oldChief.ExecuteChoose();
        vm.DutySearch="关羽";
        Check(vm.DutyNoApplicants && u.DeputyId=="","stale chief row cannot occupy a second office");
        vm.DutySearch="张飞";vm.DutyPeople.Single().ExecuteChoose();PickSkill50(vm);
        Check(vm.MemberCount42(u)==13 && u.DeputyId=="demo2" && vm.DutyUndo,"new deputy counted once");
        vm.ExecuteDutyUndo();
        Check(u.DeputyId=="" && u.ChiefId=="demo1" && !vm.DutyUndo && vm.MemberCount42(u)==12,"undo deputy only");
        vm.DutySearch="张飞";vm.DutyPeople.Single().ExecuteChoose();PickSkill50(vm);
        vm.DutySearch="赵云";var departed=vm.DutyPeople.Single();
        source.Single(x=>x.Id=="demo3").Role=General42.Former;
        departed.ExecuteChoose();PickSkill50(vm);
        Check(u.DeputyId=="demo2" && vm.DutyStatus.Contains("无法任职") && !b.Commands40.Any(),"candidate left before appointment");
        vm.ExecuteDutyAll();
        vm.DutyPosts.Single(x=>x.Key=="0").ExecuteChoose();
        var tail=b.Group40(b.Preview42(u),40).Single();
        vm.DutySearch="#"+tail.Number;
        var foreign=vm.DutyPeople.Single();
        Check(foreign.Person==tail && !b.Commands40.Any(),"full camp can supply an outsider for a file");
        foreign.ExecuteChoose();PickSkill50(vm);
        var c=b.Commands40[u];
        Check(c.Posts[0].Chief==tail.No && c.Holds(0,tail.No) && vm.DutyUndo && c.Seats.Count==11 && c.Posts.Count==3,
            "cross-file appointment moves the named candidate");
        vm.ExecuteDutyUndo();foreign.ExecuteChoose();
        Check(!b.Commands40.Any() && before.SequenceEqual(CommandArchive40(b)) && notes.SequenceEqual(b.All.Select(x=>x.History.Count)) &&
            u.ChiefId=="demo1" && u.DeputyId=="demo2","undo restores initial seats, rejects detached row and keeps both generals");
        vm.DutySearch="#"+tail.Number;vm.DutyPeople.Single().ExecuteChoose();PickSkill50(vm);
        c=b.Commands40[u];
        vm.ExecuteDutyTeams();vm.DutyPosts.Single(x=>x.Key=="0").ExecuteChoose();
        Check(!vm.TeamCanAdd42 && vm.DutyPeople.Count==5 && vm.DutyPeople.Single(x=>x.Person==tail).TeamLocked42,
            "full first file, incumbent cannot be exchanged away");
        var left=b.Group40(c,0).First(x=>x!=tail);var right=b.Group40(c,20).First();
        var appointed=CommandArchive40(b);
        vm.DutyPeople.Single(x=>x.Person==left).ExecuteChoose();SelectDutyPerson42(vm,right);
        var oldPick=vm.PickRows.Single();vm.ExecutePickCancel();oldPick.ExecuteChoose();
        Check(!vm.PickOpen && appointed.SequenceEqual(CommandArchive40(b)),"cancel and stale picker callback");
        vm.DutyPeople.Single(x=>x.Person==left).ExecuteChoose();SelectDutyPerson42(vm,right);
        vm.ExecutePickAccept();vm.ExecutePickAccept();
        Check(vm.DutyTeams42 && !vm.PickOpen && c.Holds(20,left.No) && c.Holds(0,right.No) &&
            c.Posts[0].Chief==tail.No && vm.DutyPeople.Any(x=>x.Person==right),"swap two selected members exactly once");
        vm.ExecuteDutyUndo();
        Check(vm.DutyTeams42 && appointed.SequenceEqual(CommandArchive40(b)),"team undo restores both former places");
        vm.DutyPosts.Single(x=>x.Key=="40").ExecuteChoose();
        Check(vm.TeamCanAdd42 && vm.DutyPeople.Count==1,"add to incomplete third file");
        vm.ExecuteTeamAdd42();SelectDutyPerson42(vm,right);
        left.Note("初四","战功更正");
        vm.ExecutePickAccept();
        Check(appointed.SequenceEqual(CommandArchive40(b)) && vm.DutyStatus.Contains("重新核对") &&
            left.History.Last().Contains("战功更正"),"reject a transfer whose roster changed after selection");
        vm.ExecuteTeamAdd42();SelectDutyPerson42(vm,right);vm.ExecutePickAccept();
        Check(b.Commands40[u].Holds(40,right.No) && vm.DutyPeople.Count==2 && vm.TeamCanAdd42 &&
            !b.Commands40[u].Posts.ContainsKey(40),"partial file accepts a transfer without creating a third chief");
        var moved=CommandArchive40(b);
        vm.ExecuteDutyBack();vm.ExecuteDutyBack();
        Command27(vm,"军职任免");
        Check(!vm.DutyUndo && vm.DutyPosts.Count==5 && vm.DutyPosts.Single(x=>x.Key=="0").Subtitle==tail.Name &&
            moved.SequenceEqual(CommandArchive40(b)),"reopening restores posts and discards transient undo");
        vm.ExecuteDutyTeams();vm.DutySearch="#"+right.Number;
        Check(vm.DutyPosts.Single().Key=="40" && vm.DutyPeople.Any(x=>x.Person==right),"locate new assignment by service number");
        vm.ExecuteDutyBack();vm.ExecuteDutyBack();vm.ExecuteArchiveBack();vm.OnFinalize();
        var restored=ViaSave(b);
        Check(moved.SequenceEqual(CommandArchive40(restored)) && restored.Corps[0].ChiefId=="demo1" &&
            restored.Corps[0].DeputyId=="demo2" && restored.All.Count==11 && restored.Corps[0].Terms.Count==11,
            "reordered troops and independent leaders survive a save and load");
    }
}
