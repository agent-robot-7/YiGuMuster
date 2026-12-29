using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckCorpsExclusive29(UnitKind kind)
    {
        var book=new Book(2974);
        book.Reconcile(Stock(kind,9));
        var people=book.All;
        book.CreateCorps("甲营","初一",people.Take(2));
        book.CreateCorps("乙营","初一",people.Skip(2).Take(1));
        var alpha=book.Corps[0];var beta=book.Corps[1];
        var first=people[0];
        int entries=first.History.Count;
        Check(!book.AvailableForCorps(first) && book.AvailableForCorps(people[3]) &&
            book.EnlistCorps(beta,"初二",new[]{first},true)!=null &&
            book.CreateCorps("丙营","初二",new[]{first},true)!=null && book.Corps.Count==2,
            "legacy transfer flag cannot move one member or create an empty camp");
        Check(book.CorpsOf(first)==alpha && first.History.Count==entries &&
            alpha.Last[first.No].Until<0 && !beta.Last.ContainsKey(first.No),"rejected move leaves all terms and notes alone");
        Check(book.EnlistCorps(beta,"初二",new[]{first,people[3],people[3]},true)==null &&
            book.CorpsOf(first)==alpha && book.CorpsOf(people[3])==beta &&
            book.CorpsMembers(beta).Count==2,"legacy mixed request admits the free member exactly once");
        foreach(var i in new[]{0,2,4,5})people[i].Squad=true;

        var vm=DemoArchiveVM(book);
        vm.SearchText=first.Number;
        vm.ExecuteCorps();
        vm.ArchiveRows.Single(x=>x.Title==beta.Name).ExecuteChoose();
        Check(vm.ArchiveActions.Count<=10 && vm.ArchiveActions.Any(x=>x.Title=="现役成员") &&
            !vm.ArchiveActions.Any(x=>x.Title.StartsWith("调入 · ")),
            "occupied member has no cross-camp admission button and command list fits");
        Command27(vm,"前往所属营");
        Check(vm.ArchiveTitle.Contains(alpha.Name) && vm.ArchiveActions.Any(x=>x.Title.StartsWith("调离 · ")),
            "locate current camp to leave explicitly");
        Command27(vm,"新建部曲");
        Check(!vm.ArchiveActions.Any(x=>x.Title.StartsWith("用当前")) &&
            vm.ArchiveText.Contains("可入营  2 人"),"founding menu excludes occupied individual");
        Command27(vm,"用自选队");
        Check(vm.Drafting && vm.ArchiveText.Contains("新建部曲  2 人") && vm.ArchiveText.Contains("略过 2 名") &&
            vm.ArchiveActions.All(x=>!x.Title.Contains("转营")),"preview counts include only the two free founders");
        vm.ArchiveDraft="丙营";vm.ExecuteArchiveBack();
        Check(book.Corps.Count==2 && book.AvailableForCorps(people[4]),"cancel founding leaves free members unassigned");
        Command27(vm,"新建部曲");Command27(vm,"用自选队");vm.ArchiveDraft="丙营";Command27(vm,"确认建营");
        var gamma=book.Corps.Last();
        Check(book.Corps.Count==3 && gamma.Founders==2 && book.CorpsMembers(gamma).SequenceEqual(people.Skip(4).Take(2)) &&
            vm.ArchiveNote.Contains("略过 2 名") && people.Count(p=>p.Squad)==4,
            "commit and preview agree, original selection retained");
        Command27(vm,"补入自选队成员");
        Check(vm.CanBrowseArchive && vm.ArchiveNote.Contains("略过 4 名") && gamma.Terms.Count==2,
            "all assigned selection has no transfer confirmation");

        people[6].Squad=true;people[7].Squad=true;
        Command27(vm,"补入自选队成员");
        Check(!vm.CanBrowseArchive && vm.ArchiveText.Contains("调入丙营  2 人") &&
            vm.ArchiveText.Contains("略过 4 名"),"existing unit preview excludes all currently enrolled soldiers");
        book.EnlistCorps(beta,"初三",new[]{people[7]});
        Command27(vm,"确认调入");
        Check(vm.ArchiveNote.Contains("军籍已有变动") && book.CorpsOf(people[7])==beta &&
            book.AvailableForCorps(people[6]) && gamma.Terms.Count==2,"stale preview cannot transfer a newly claimed member");
        vm.ExecuteArchiveBack();
        Command27(vm,"补入自选队成员");Command27(vm,"确认调入");
        Check(book.CorpsOf(people[6])==gamma && gamma.Terms.Count==3 && vm.ArchiveNote.Contains("略过 5 名"),
            "fresh preview admits exactly one remaining recruit");
        vm.ExecuteArchiveBack();vm.OnFinalize();
        var save=ViaSave(book);
        Check(save.CorpsOf(save.All[0])==save.Corps[0] && save.Corps[0].Last[first.No].Until<0 &&
            save.Corps[2].Founders==2 && save.CorpsMembers(save.Corps[2]).Count==3 &&
            save.All[0].History.Count==entries,"exclusive affiliations survive reload without extra notes");
    }
}
