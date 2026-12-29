using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckFontSpacing()
    {
        var archive=new Book(924);
        var p=BindingSoldier(1);archive.Register(p);
        var legacy=Commission.LegacyBiography(p);
        var original=Commission.Biography(p);
        var visible=FontText.Visible(original);
        Check(legacy.Contains("\u3000") && original.Contains("\u3000") &&
            visible.Contains("0001  建安三年") && !visible.Contains("\u3000"),"preserve legacy identity separators");
        var hero=BindingHero("commissioned281",73,visible);
        var binding=new HeroBinding();
        binding.Rebuild(archive,new[]{hero});
        Check(binding.Find(hero)==p,"post-update biography linked without stored hero ID");

        var saved=SampleOrigins264();
        var first=saved.All[0];
        first.Memo="千里\u3000同袍";
        first.CustomTitle="白马\u3000先锋";
        const string originalLine="建安元年 · 参战 · 阳平关\u3000守城";
        first.History.Add(originalLine);
        saved.NoteAnnal(80,"建安元年","入仕 · 校尉\u3000幽州");
        saved=ViaSave(saved);
        var vm=DemoArchiveVM(saved);
        vm.SearchText="#0001";
        if(vm.Soldiers.Count==0)vm.SearchText="0001";
        vm.Soldiers.First(x=>x.Person.No==1).ExecuteChoose();
        Check(vm.Card.Entry1.Contains("阳平关  守城") && vm.Card.Headline=="白马  先锋" &&
            vm.Card.MemoText=="千里  同袍" && !vm.Card.HistoryRows.Any(r=>r.HistoryLine.Contains("\u3000")),
            "legacy history, title and memo render with ordinary spaces");
        vm.ExecuteMemo();
        Check(vm.EditText=="千里  同袍","legacy editor text");
        vm.EditText=vm.EditText;
        vm.ExecuteCommit();
        Check(saved.All[0].Memo==first.Memo,"editor echo cannot silently change the stored memo");
        vm.Card.ExecuteOrigin();
        Check(!vm.Body.Contains("\u3000") && vm.Body.Contains("本次入伍"),"incident account spacing");
        vm.ExecuteBack();vm.ExecuteAnnals();
        vm.ArchiveQuery="校尉\u3000幽州";
        Check(vm.Stripes.Count==1 && vm.Stripes[0].Subtitle=="校尉" && vm.Stripes[0].Status=="幽州" &&
            vm.ArchiveQuery=="校尉  幽州","annal search and field separation unchanged");
        vm.ExecuteReadSheet();
        Check(vm.PaperText.Contains("校尉  幽州") && !vm.ArchiveText.Contains("\u3000"),"annal detail, display only");
        vm.OnFinalize();
        Check(saved.All[0].History.Last()==originalLine && saved.All[0].History[1].Contains("\u3000") &&
            !ParadeDialog.History(saved.All[0],0).Contains("\u3000"),"legacy source and parade display stay separate");
        Console.WriteLine("PASS: ordinary spaces in archive, old history, incident, parade, editor and hero biography.");
    }
}
