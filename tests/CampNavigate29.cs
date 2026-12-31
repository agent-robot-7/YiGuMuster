using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckCampNavigate29()
    {
        var b=ArchiveScenario();
        var vm=DemoArchiveVM(b);
        var member=b.All[0];var home=b.Corps[0];var other=b.Corps[1];
        vm.ExecuteGroupRole();
        vm.SearchText=member.Number;
        Check(vm.Card.Person==member && vm.HasOwnCamp && vm.OwnCampLabel.Contains(home.Name),"profile links current camp");
        vm.ExecuteOwnCamp();
        Check(vm.AtCamp && vm.ArchiveRows.Single(x=>x.Active).Title==home.Name,"own camp selected");
        vm.ArchiveQuery=home.Name;
        Command27(vm,"历代成员");vm.ExecuteLeafNext();
        var leaf=vm.LeafPage;
        Command27(vm,"现役成员");
        Check(vm.NormalView && vm.CanFriendBack && vm.GroupName && vm.FriendBackLabel=="返回部曲" && vm.SearchText=="" &&
            vm.Card.Person==member && vm.Soldiers.All(x=>b.CorpsOf(x.Person)==home),"camp opens focused member");
        var current=vm.Soldiers.Select(x=>x.Person).ToList();
        while(vm.HavePrevious){vm.ExecutePrevious();current.AddRange(vm.Soldiers.Select(x=>x.Person));}
        Check(current.Distinct().Count()==b.CorpsMembers(home).Count && !current.Contains(b.All[2]),
            "current roster excludes fallen and other camps");
        vm.ExecuteGroupCulture();vm.Groups.Last().ExecuteChoose();
        vm.SearchText=member.Number;
        vm.ExecuteComrades();vm.ArchiveQuery="0011";
        vm.ArchiveRows.Single().ExecuteFriend1();
        Check(vm.Card.Person==b.All[10] && vm.OwnCampLabel.Contains(other.Name),"visitor in another camp");
        vm.ExecuteOwnCamp();
        Check(vm.AtCamp && vm.ArchiveRows.Single(x=>x.Active).Title==other.Name,"camp shortcut targets the actual company");
        vm.ExecuteArchiveBack();vm.ExecuteFriendBack();
        Check(vm.AtFriends && vm.ArchiveQuery=="0011","friend details restored from member list");
        vm.ExecuteArchiveBack();
        Check(vm.Card.Person==member && vm.GroupCulture && vm.GroupFiltered && vm.SearchText==member.Number &&
            vm.CanFriendBack && vm.FriendBackLabel=="返回部曲","nested roster context restored");
        vm.ExecuteClear();
        Check(vm.Soldiers.All(x=>b.CorpsOf(x.Person)==home),"clearing restored search remains scoped to company");
        vm.SearchText=member.Number;vm.ExecuteOwnCamp();
        Command27(vm,"变更番号");vm.ArchiveDraft="北地长枪营";Command27(vm,"确认更名");vm.ExecuteArchiveBack();
        Check(vm.OwnCampLabel.Contains("北地长枪营"),"rename reflected in personal camp link");
        vm.ExecuteFriendBack();
        Check(vm.AtCamp && vm.ArchiveRows.Single(x=>x.Active).Title==home.Name && vm.LeafPage==leaf,
            "back restores same camp and page after rename");
        vm.ExecuteArchiveBack();
        Check(vm.Card.Person==member && vm.GroupRole && vm.SearchText==member.Number && !vm.CanFriendBack,
            "return to initial person and original grouping");
        vm.ExecuteOwnCamp();Command27(vm,"现役成员");vm.ExecuteOwnCamp();
        SelectCamp27(vm,"调离本营",member);Command27(vm,"确认调离");vm.ExecuteArchiveBack();
        Check(b.CorpsOf(member)==null && vm.Soldiers.Count==8 && !vm.HaveNext &&
            vm.Soldiers.All(x=>x.Person!=member),"detaching selected soldier updates company roster");
        vm.ExecuteFriendBack();vm.ExecuteArchiveBack();
        Check(vm.Card.Person==member,"member's original service card preserved after leaving");
        vm.ExecuteOwnCamp();
        Check(!vm.HasOwnCamp && vm.OwnCampLabel=="" && !vm.ArchiveOpen,"unassigned profile has no camp shortcut");
        vm.Sections[6].ExecuteChoose();vm.SearchText="0003";
        Check(vm.Card.Person==b.All[2] && !vm.HasOwnCamp,"no link to historical company of a fallen member");
        vm.OnFinalize();
    }
}
