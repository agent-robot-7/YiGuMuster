using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckFriendJumps29()
    {
        var b=ArchiveScenario();
        var me=b.All[0];
        var field=b.Comrades(me).Where(x=>x.Person.Active).Select(x=>x.Person).Take(4).ToList();
        field[0].Name=field[1].Name="张义";
        field[2].Name="欧阳守义安";
        var vm=DemoArchiveVM(b);
        vm.ExecuteGroupRank();
        vm.SearchText=me.Number;
        vm.Groups.Last().ExecuteChoose();
        vm.ExecuteComrades();
        Check(!vm.CanFriendBack&&vm.AtFriends&&vm.Card.Person==me,"friend archive starts on current card");
        var same=vm.Stripes.Single(x=>x.Title=="随军");
        Check(same.MultiFriends&&same.HasFriend4&&!same.CanVisitPerson&&same.Friend1=="张义"&&same.Friend2==same.Friend1&&
            same.Friend3.Length==4&&same.Friend3.EndsWith("…"),"bounded inline person links");
        same.ExecuteFriend2();
        Check(vm.NormalView&&vm.CanFriendBack&&vm.FriendBackLabel=="返回同袍录"&&vm.Card.Person==field[1],
            "duplicate names resolve by identity");
        vm.ExecuteGroupName();
        vm.ExecuteFriendBack();
        Check(vm.AtFriends&&vm.Card.Person==me&&vm.GroupRank&&vm.GroupFiltered&&vm.SearchText==me.Number,
            "return restores roster, division, group and search");
        same.ExecuteFriend1();
        Check(vm.AtFriends,"detached link cannot reopen person");
        vm.Stripes.Single(x=>x.Title=="同日入伍").ExecuteChoose();
        Check(vm.LedgerName.Contains("同日入伍")&&vm.Stripes.All(x=>x.CanVisitPerson),"cohort header jumps");
        vm.ExecuteLeafNext();string volume=vm.LeafPage;
        var cohort=vm.Stripes.Last();
        cohort.ExecuteChoose();
        Check(vm.Card.Person==cohort.Person&&vm.CanFriendBack,"cohort member opens own service record");
        vm.ExecuteFriendBack();
        Check(vm.AtFriends&&vm.LeafPage==volume&&vm.Stripes.Last().Person==cohort.Person,"cohort volume restored");
        Command27(vm,"共战名次");
        var leader=vm.Stripes[0];
        leader.ExecuteChoose();
        Check(vm.Card.Person==leader.Person&&vm.CanFriendBack,"rank to profile");
        vm.ExecuteFriendBack();
        vm.ExecuteIndexNext();
        var last=vm.ArchiveRows.Last();
        Check(last.FriendShortcut&&!last.PlainIndex&&last.Person.No>8,"direct entry on second page");
        last.ExecuteFriend1();
        Check(vm.Card.Person==last.Person&&vm.Soldiers.Single(r=>r.Active).Person==last.Person,"index opens correct service page");
        vm.ExecuteFriendBack();
        Check(vm.AtFriends&&vm.PriorIndex&&vm.ArchiveRows.Last().Person==last.Person,"index page restored");
        vm.ArchiveQuery="0003";
        vm.ArchiveRows.Single().ExecuteChoose();
        Check(vm.LedgerName.Contains(b.All[2].Name)&&vm.Stripes.Count(x=>x.CanVisitPerson)==2,"comparison retained");
        vm.ExecuteLeafNext();volume=vm.LeafPage;
        vm.Stripes.Single(x=>x.Person==b.All[2]).ExecuteChoose();
        Check(vm.Card.Person==b.All[2]&&vm.Card.Person.Exit=="阵亡","comparison opens fallen soldier");
        vm.ExecuteShrine();vm.ExecuteLeafNext();vm.ExecuteLeafNext();
        var friend=vm.Stripes.First();
        friend.ExecuteChoose();
        Check(vm.Card.Person==friend.Person&&vm.FriendBackLabel=="返回英烈祠","memorial links by identity");
        vm.ExecuteFriendBack();
        Check(vm.AtShrine&&vm.LedgerTag.StartsWith("历年同袍"),"memorial landing page");
        vm.ExecuteArchiveBack();vm.ExecuteFriendBack();
        Check(vm.AtFriends&&vm.ArchiveQuery=="0003"&&vm.ArchiveRows.Single().Active&&vm.LeafPage==volume,
            "nested return to comparison and search");
        vm.ExecuteArchiveBack();
        Check(!vm.CanFriendBack&&vm.Card.Person==me,"end of friend navigation");
        vm.ExecuteCorps();Command27(vm,"历代成员");
        var member=vm.Stripes.Last();member.ExecuteChoose();
        Check(vm.Card.Person==member.Person&&vm.FriendBackLabel=="返回部曲","company member link");
        vm.ExecuteFriendBack();
        Check(vm.AtCamp&&vm.Stripes.Last().Person==member.Person,"company roster restored");
        vm.ExecuteArchiveBack();
        vm.ExecuteReports();vm.ExecuteSort();vm.SortOptions[1].ExecuteChoose();vm.Soldiers[0].ExecuteChoose();
        var before=vm.Card.Person;string scope=vm.SortTitle;
        vm.ExecuteComrades();vm.ArchiveRows[0].ExecuteFriend1();vm.ExecuteFriendBack();
        vm.ExecuteArchiveBack();
        Check(vm.ReadingReports&&vm.SortTitle==scope&&vm.Card.Person==before,"back to filtered report");
        vm.OnFinalize();

        vm=DemoArchiveVM(b);vm.SearchText="#9999";vm.ExecuteComrades();
        Check(!vm.HaveCard && vm.AtFriends && vm.PickOpen && !vm.PickMulti,"choose a subject from an empty roster search");
        vm.ExecutePickCancel();Command27(vm,"换人查看");
        vm.PickSearch="#"+field[1].Number;vm.PickRows.Single().ExecuteChoose();vm.ExecutePickAccept();
        Check(vm.AtFriends && vm.ArchiveLabel.Contains(field[1].Name) && !vm.HaveCard,
            "read a namesake's comrades without altering the main roster");
        vm.ArchiveQuery=me.Number;
        Command27(vm,"换人查看");vm.ExecutePickCancel();
        Check(vm.ArchiveQuery==me.Number && vm.ArchiveRows.Single().Person==me,"cancel retains comrade search");
        Command27(vm,"换人查看");vm.PickSearch="#"+me.Number;vm.PickRows.Single().ExecuteChoose();vm.ExecutePickAccept();
        Check(vm.ArchiveQuery=="" && vm.ArchiveLabel.Contains(me.Name) && vm.ArchiveRows.Count==8,"change reader in place");
        vm.ExecuteArchiveBack();
        Check(vm.SearchText=="#9999" && !vm.HaveCard,"archive switch leaves empty underlying search unchanged");
        vm.OnFinalize();
    }
}
