using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Book ArchiveScenario()
    {
        var b=new Book(229);
        var k=new UnitKind{Id="roster27_demo",Label="辽东重骑",Mounted=true};
        var r=Stock(k,12);r.Date="建安四年二月初八";r.Day=4;
        for(int i=0;i<12;i++)r.Get(k).Arrivals.Add("酒馆招募 · 蓟");
        b.Reconcile(r);
        b.CreateCorps("玄甲营","建安四年二月十二",b.All.Take(10));
        b.OfficerCorps(b.Corps[0],false,"chief27","赵云");
        b.OfficerCorps(b.Corps[0],true,"second27","张承");
        b.CreateCorps("白马营","建安五年正月初三",b.All.Skip(10));
        var deceased=b.All[2];deceased.CustomTitle="易京卫士";
        deceased.Memo="当日同出蓟城，归来时少了一骑。";
        b.NoteAnnal(4,"建安四年二月初八","入仕 · 随公孙瓒军");
        b.NoteAnnal(16,"建安四年三月初二","同伴 · 迎来赵云");
        var battles=new[]{"蓟附近 · 野战 · 胜利","易京 · 守城战 · 胜利","北平 · 野战 · 胜利","陈留 · 攻城战 · 胜利"};
        var dates=new[]{"建安五年三月初三","建安五年九月十八","建安六年五月廿五","建安七年正月初二"};
        for(int n=0;n<4;n++)
        {
            var rows=b.All.Where(p=>p.Active).Select(p=>new WarRow{No=p.No,Fought=p.No==1 || p.No<=12-n,
                Kills=p.No<=12-n?(p.No+n)%4:0,Dead=n==1&&p==deceased}).ToArray();
            CorpsSampleFight(b,battles[n],rows);
            var report=b.Reports.Last();report.Date=dates[n];report.Day=40+n*43;
            report.Dead=n==1?1:0;
            foreach(var row in rows)if(row.Fought)b.All[row.No-1].Battles++;
            b.AnnalBattle(n,n!=2,n==1?"enemy_27":"",n==1?"袁绍":"");
            if(n==1)
            {
                b.Members(k.Id).Remove(deceased);deceased.Exit="阵亡";deceased.LeftDay=report.Day;
                deceased.Note(report.Date,"阵亡 · 易京");
                LastBlow.Write(deceased,report.Date,"武将 颜良");
            }
        }
        b.NoteAnnal(87,"建安五年九月廿二","军职 · 校尉 → 中郎将");
        b.NoteAnnal(170,"建安七年正月初三","城池 · 家族领有陈留");
        return b;
    }

    private static void Command27(RosterVM vm,string name)
    {
        var row=vm.ArchiveActions.FirstOrDefault(x=>x.Title.StartsWith(name,StringComparison.Ordinal));
        if(row==null)throw new Exception("Missing "+name+" in "+String.Join(",",vm.ArchiveActions.Select(r=>r.Title)));
        row.ExecuteChoose();
    }
    private static RosterVM DemoArchiveVM(Book b)
    {
        var vm=new RosterVM(b,208,"建安七年三月十五","陈昭",x=>{},(k,n)=>"");
        vm.OfficerSource=()=>new[]{new KeyValuePair<string,string>("demo1","周平"),
            new KeyValuePair<string,string>("demo2","周平"),new KeyValuePair<string,string>("demo3","李朗")};
        return vm;
    }
    private static void SelectCamp27(RosterVM vm,string action,params Person[] chosen)
    {
        Command27(vm,action);
        Check(vm.PickOpen && !vm.Drafting,"pick members after choosing "+action);
        if(chosen.Length==0)vm.ExecutePickAll();
        else foreach(var p in chosen)
        {
            vm.PickSearch="#"+p.Number;
            var row=vm.PickRows.Single();
            Check(row.Person==p,"resolve exact camp candidate "+p.Number);
            row.ExecuteChoose();
        }
        vm.ExecutePickAccept();
        Check(!vm.PickOpen && vm.AtCamp && !vm.CanBrowseArchive,"review members before "+action);
    }
    private static void Preview27(Dictionary<string,object> views)
    {
        var vm=DemoArchiveVM(ArchiveScenario());
        vm.ExecutePrevious();
        vm.SearchText="0001";vm.ExecuteComrades();
        views["comrades"]=CaptureDesk(vm);
        vm.ArchiveRows.First(x=>x.FriendShortcut).ExecuteFriend1();
        views["friend-record"]=CaptureDesk(vm);
        vm.ExecuteFriendBack();
        vm.ExecuteIndexNext();views["index-last"]=CaptureDesk(vm);vm.ExecuteIndexPrev();
        Command27(vm,"共战名次");
        views["companions-rank"]=CaptureDesk(vm);
        vm.ArchiveRows[0].ExecuteChoose();
        views["shared"]=CaptureDesk(vm);
        vm.ExecuteShrine();
        views["shrine"]=CaptureDesk(vm);
        vm.ArchiveRows[0].ExecuteChoose();
        views["memorial"]=CaptureDesk(vm);
        vm.ExecuteLeafNext();
        views["tribute"]=CaptureDesk(vm);
        vm.ExecuteCorps();
        views["corps"]=CaptureDesk(vm);
        Command27(vm,"历次战事");
        views["corps-history"]=CaptureDesk(vm);
        Command27(vm,"历代成员");
        views["members"]=CaptureDesk(vm);
        Command27(vm,"变更番号");
        views["camp-confirm"]=CaptureDesk(vm);
        vm.ExecuteArchiveBack();
        vm.ExecuteAnnals();
        views["annals"]=CaptureDesk(vm);
        vm.ExecuteReadSheet();
        views["details"]=CaptureDesk(vm);
        vm.ExecuteArchiveBack();
        Command27(vm,"军职");
        views["annals-filter"]=CaptureDesk(vm);
        vm.ArchiveQuery="渑池未录";
        views["annals-empty"]=CaptureDesk(vm);
        vm.ExecuteArchiveBack();vm.OnFinalize();
    }

    private static void CheckArchive27(UnitKind k,UnitKind other)
    {
        var book=ViaSave(ArchiveScenario());
        CheckSheets271(book);
        var vm=DemoArchiveVM(book);
        vm.SearchText="0001";
        vm.ExecuteComrades();
        Check(vm.ArchiveOpen && !vm.NormalView && vm.MoreIndex && vm.ArchiveRows.Count==8 && vm.MoreLeaf,"friends tab paging");
        vm.Scroll(200,400,true);
        Check(vm.PriorIndex && vm.ArchiveRows.Count==3 && !vm.MoreIndex,"index scroll");
        vm.Scroll(700,400,true);Check(vm.PriorLeaf,"leaf scroll");
        vm.ArchiveQuery="0003";Check(vm.ArchiveRows.Count==1,"filter comrade");
        vm.ArchiveRows[0].ExecuteChoose();
        Check(vm.ArchiveText.Contains("0003")&&vm.ArchiveText.Contains("易京"),"pair history");
        Command27(vm,"前往英烈祠");
        Check(vm.AtShrine && vm.ArchiveText.Contains("易京") && vm.ArchiveRows.Count==1,"comrade to memorial");
        vm.ExecuteLeafNext();Check(vm.ArchiveText.Contains("归来时"),"memorial inscription");
        Command27(vm,"查看军籍");
        Check(vm.NormalView && vm.Card.Person==book.All[2] && !vm.ArchiveOpen,"locate fallen service number");
        vm.ExecuteAnnals();Command27(vm,"军职");Check(vm.ArchiveText.Contains("中郎将") && !vm.ArchiveText.Contains("初胜"),"career filter");
        vm.ArchiveQuery="初胜 袁绍";
        Check(vm.ArchiveText.Contains("袁绍"),"annals combined search");
        vm.ExecuteArchiveClear();vm.ExecuteLeafNext();
        Check(vm.ArchiveRows[1].Active,"annals left tracks article page");
        Check(vm.DismissDetail() && vm.NormalView,"esc");
        vm.SearchText="部曲 玄甲营";Check(vm.Soldiers.Count==8 && vm.HaveNext,"current camp filter");
        vm.ExecuteCorps();Check(vm.AtCamp && vm.ArchiveTitle.Contains("玄甲营"),"open membership");
        Command27(vm,"历次战事");Check(vm.ArchiveText.Contains("陈留"),"campaign reports");
        Command27(vm,"历代成员");Check(vm.ArchiveText.Contains("元老"),"members view");
        Command27(vm,"设为战斗");Command27(vm,"确认替换");
        Check(book.All.Count(p=>p.Squad)==9 && !book.All[2].Squad,"active healthy and wounded only");
        Command27(vm,"变更番号");vm.ArchiveDraft="白马营";Command27(vm,"确认更名");
        Check(vm.Drafting && !vm.CanBrowseArchive && book.Corps[0].Name=="玄甲营","duplicate name refused");
        vm.ExecuteArchiveBack();
        Command27(vm,"军职任免");
        Check(vm.DutyOpen && vm.DutyCamp=="玄甲营" && vm.DutyBack=="返回部曲","camp opens its own appointment page");
        vm.ExecuteDutyGenerals();
        Check(vm.DutyPosts.Count==2 && vm.DutyPosts[0].Title=="主将" && vm.DutyPosts[1].Title=="副将","both general posts");
        vm.DutyPosts[0].ExecuteChoose();
        Check(vm.DutyIncumbent=="赵云" && vm.DutyPeople.Count==3 && vm.DutyPeople.Count(x=>x.Title=="周平")==2,
            "both namesakes are available to replace the chief");
        var staleChief=vm.DutyPeople[0];
        vm.DutyPeople[0].ExecuteChoose();PickSkill50(vm);
        Check(book.Corps[0].ChiefId=="demo1" && book.Corps[0].ChiefName=="周平","hero appointment");
        vm.DutyPosts[1].ExecuteChoose();
        Check(vm.DutyIncumbent=="张承" && vm.DutyPeople.Count==2 && vm.DutyPeople.Count(x=>x.Title=="周平")==1,
            "exclude the appointed hero by id and retain his namesake");
        staleChief.ExecuteChoose();
        Check(book.Corps[0].ChiefId=="demo1" && book.Corps[0].DeputyId=="second27","stale row cannot appoint the same officer twice");
        vm.DutyPeople[0].ExecuteChoose();PickSkill50(vm);
        Check(book.Corps[0].DeputyId=="demo2" && book.Corps[0].ChiefId=="demo1" &&
            book.Corps[0].DeputyName==book.Corps[0].ChiefName,"same name, different heroes");
        vm.ExecuteDutyBack();
        Check(vm.AtCamp && !vm.HallOpen && vm.ArchiveTitle.Contains("玄甲营"),"return to the same camp after appointment");
        Command27(vm,"新建部曲");
        Check(!vm.PickOpen && !vm.Drafting && vm.ArchiveNote.Contains("暂无可入营") &&
            vm.CanBrowseArchive,"occupied soldiers cannot found another camp");
        Command27(vm,"调离本营");
        Check(vm.PickOpen && vm.PickRows.Count==8 && vm.PickNext,"remove picker spans all nine members");
        vm.ExecutePickCancel();
        Check(vm.AtCamp && vm.CanBrowseArchive && !vm.PickOpen && book.All.Count(p=>p.Squad)==9,"cancel picker preserves detachment");
        SelectCamp27(vm,"调离本营");
        Check(vm.MoreLeaf && vm.ArchiveText.Contains("9 人"),"review all nine members across pages");
        vm.ExecuteLeafNext();
        Check(vm.PriorLeaf && vm.ArchiveText.Contains(book.All[9].Number),"last member visible on second review page");
        vm.ExecuteArchiveBack();
        Check(book.Corps.Count==2 && book.CorpsMembers(book.Corps[0]).Count==9,"cancel moves nobody");
        SelectCamp27(vm,"调离本营");Command27(vm,"确认调离");
        SelectCamp27(vm,"新建部曲");vm.ArchiveDraft="前锋营";Command27(vm,"确认建营");
        Check(book.Corps.Count==3 && book.CorpsMembers(book.Corps[2]).Count==9 && book.CorpsMembers(book.Corps[0]).Count==0,
            "former members can found after leaving explicitly");
        SelectCamp27(vm,"调离本营");Command27(vm,"确认调离");
        Check(book.CorpsMembers(book.Corps[2]).Count==0 && book.CorpsMembers(book.Corps[2],true).Count==9,"departures in archive");
        SelectCamp27(vm,"补入本营");Command27(vm,"确认调入");
        vm.ExecuteArchiveBack();vm.OnFinalize();
        book=ViaSave(book);
        Check(book.Corps.Count==3 && book.CorpsMembers(book.Corps[2]).Count==9 && book.CorpsStats(book.Corps[2]).Battles==0
            && book.CorpsStats(book.Corps[0]).Battles==4 && book.AnnalPages("军职").First().Contains("校尉"),"save both histories");
        var empty=DemoArchiveVM(new Book(20));
        empty.ExecuteComrades();empty.ExecuteShrine();empty.ExecuteCorps();empty.ExecuteAnnals();
        Check(empty.ArchiveOpen && empty.AtAnnals,"no troop campaign");
        empty.ExecuteArchiveBack();empty.OnFinalize();
        var small=new Book(27);small.Reconcile(Stock(k,1));
        vm=DemoArchiveVM(small);vm.SearchText="#9999";vm.ExecuteCorps();
        Check(!vm.HaveCard && !small.All.Any(p=>p.Squad),"found without a card or selected squad");
        SelectCamp27(vm,"新建部曲",small.All.Single());
        vm.ArchiveDraft="破阵营";Command27(vm,"确认建营");
        Check(small.Corps.Single().Name=="破阵营"&&vm.CanBrowseArchive,"one-person camp");
        SelectCamp27(vm,"调离本营",small.All.Single());Command27(vm,"确认调离");
        Check(small.CorpsOf(small.All.Single())==null,"personal departure");
        SelectCamp27(vm,"补入本营",small.All.Single());Command27(vm,"确认调入");
        Check(small.CorpsOf(small.All.Single())==small.Corps.Single(),"personal return");
        vm.OnFinalize();
    }
}
