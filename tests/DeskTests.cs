using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    private static readonly EliteKill Tiger=new EliteKill{Id="lz_yanzhou_Cavalry_T7_zhongyuanhubaoqi",Name="虎豹骑",Tier=7};
    private static readonly EliteKill Guard=new EliteKill{Id="lz_jizhou_Infantry_T6_zhongzhuangdajishi",Name="重装大戟士",Tier=6};
    private static readonly EliteKill Vanguard=new EliteKill{Id="lz_jizhou_Ranged_T7_xiandengsishi",Name="先登死士",Tier=7};
    private static void DemoDetails(Book b,Person hero)
    {
        foreach(var past in b.Reports)past.Year=201;
        hero.Favorite=true;hero.Memo="从虎牢关一路追随，已升任同伴。";
        var veteran=b.All.First(p=>p.Active&&!p.Wounded);
        veteran.Squad=true;veteran.Favorite=true;veteran.CustomTitle="白马先锋";
        veteran.Memo="下一次出征统领枪阵，列入册封候选。";
        var friends=b.All.Where(p=>p.Active&&!p.Wounded && p.Kind!=veteran.Kind).Take(6).ToList();
        foreach(var p in friends.Take(3))p.Squad=true;
        string[] dates={"建安七年四月十二","建安八年正月廿三","建安九年八月初六"};
        string[] titles={"官渡附近 · 野战 · 对阵袁绍 · 胜利","宛城 · 攻城战 · 对阵张绣 · 胜利","虎牢关 · 守城战 · 对阵曹操 · 胜利"};
        for(int i=0;i<dates.Length;i++)
        {
            var ledger=new BattleLedger(b,530+i);
            var fighter=new object();
            Person fallen=null;
            Check(ledger.Bind(fighter,veteran.Kind)==veteran,"demo selected veteran");
            int tigerCount=new[]{2,1,4}[i];
            for(int j=0;j<12+i*2;j++)ledger.Tally(fighter,veteran.Kind,j<tigerCount?Tiger:j<tigerCount+2?Guard:null);
            foreach(var p in friends)
            {
                var a=new object();
                var soldier=ledger.Bind(a,p.Kind);
                for(int j=0;j<(i+p.No)%4;j++)ledger.Tally(a,p.Kind);
                if(i==2 && p==friends.Last() && soldier!=null)
                {
                    fallen=soldier;
                    ledger.Lost(a,p.Kind,true);
                }
            }
            if(i==2)
            {
                var recruit=b.All.Last(p=>p.Active && !p.Wounded && p.Kills==0 && !friends.Any(t=>t.Kind==p.Kind) && p.Kind!=veteran.Kind);
                recruit.Squad=true;
                ledger.Tally(new object(),recruit.Kind);
            }
            ledger.HeroAction(hero,true,false,Vanguard);
            var details=new BattleDetails{KnownDeaths=true,KnownWounds=true,Defending=p=>i==2};
            var report=details.Report;
            report.Own=true;report.Day=145+i*84;report.Year=202+i;
            report.Wounded=new[]{3,1,4}[i];report.Dead=new[]{1,0,1}[i];
            if(fallen!=null)details.Losses.Expect(fallen.Kind,1,true);
            ledger.Commit(new Roll{Day=report.Day},dates[i],titles[i],null,details);
            if(fallen!=null)
            {
                b.Active[fallen.Kind].Remove(fallen);fallen.Exit="阵亡";fallen.LeftDay=report.Day;
                fallen.Squad=false;fallen.Note(dates[i],"阵亡 · 虎牢关守城战");
                LastBlow.Write(fallen,dates[i],"虎豹骑（7 阶）");
            }
        }
        Check(veteran.Honors.Contains("陷阵先锋")&&b.Reports.Last().Rows.Any(r=>r.Recommended),"demo seasoned officer");
        Check(veteran.History.Any(h=>h.Contains("获誉 陷阵先锋")) && b.Reports.Last().Rows.Any(r=>r.First)
            && b.Reports.Last().Rows.Any(r=>r.Dead),"honor event and battle highlights");
    }

    private static void CheckDesk(UnitKind a,UnitKind b)
    {
        var line=new[]{"新卒","长枪兵","精锐枪兵","重甲步兵","乡勇"}.Select(s=>{
            var unit=BattleObject<CharacterObject>();
            BattleSet(unit,"_basicName",new TextObject(s));
            return unit;
        }).ToList();
        BattleSet(line[0],"<UpgradeTargets>k__BackingField",new[]{line[1]});
        BattleSet(line[4],"<UpgradeTargets>k__BackingField",new[]{line[1]});
        BattleSet(line[1],"<UpgradeTargets>k__BackingField",new[]{line[2],line[3]});
        var routes=RosterVM.AllRoutes(line[1],line);
        Check(routes.Contains("新卒 → 长枪兵")&&routes.Contains("乡勇 → 长枪兵") &&
            routes.Contains("长枪兵 → 精锐枪兵")&&routes.Contains("长枪兵 → 重甲步兵"),"full troop tree");
        BattleSet(line[2],"<UpgradeTargets>k__BackingField",new[]{line[1]});
        Check(RosterVM.AllRoutes(line[1],line).Count<10,"cycle-safe troop tree");
        var book=new Book(3922);
        book.Reconcile(Stock(a,24));
        bool requested=false;
        var vm=new RosterVM(book,120,"今日","主公",x=>requested=true,(kind,no)=>"");
        var p=vm.Card.Person;
        vm.ExecuteFavorite();Check(p.Favorite,"favorite");
        vm.ExecuteFavorites();Check(vm.Soldiers.Count==1 && vm.Card.Person==p,"favorites");
        vm.ExecuteMemo();vm.EditText="保卫家乡";vm.ExecuteCommit();
        Check(p.Memo=="保卫家乡","memo committed");
        vm.ExecuteMemo();vm.EditText="抛弃";Check(vm.DismissDetail() && p.Memo=="保卫家乡","memo cancel");
        vm.ExecuteRename();vm.EditText=book.All.First().Name;vm.ExecuteCommit();
        Check(vm.Editing && p.Name!=vm.EditText,"no duplicate");
        vm.EditText="军籍<1>";vm.ExecuteCommit();Check(vm.Editing,"invalid name rejected");
        vm.EditText="孙南风";vm.ExecuteCommit();Check(p.Name=="孙南风" && book.Names.Contains(p.Name) && p.History.Last().Contains("更名"),"rename");
        vm.Sections[6].ExecuteChoose();vm.SearchText="家乡";
        Check(vm.Soldiers.Count==1&&vm.Card.Person==p,"search by memo");
        vm.ExecuteClear();
        vm.ExecuteBatch();vm.Soldiers[0].ExecuteChoose();vm.Soldiers[1].ExecuteChoose();
        Check(book.All.Count(t=>t.Squad)==2,"click multi");
        vm.ExecuteNext();vm.ExecutePageAdd();vm.ExecuteBatch();
        Check(book.All.Count(t=>t.Squad)==10,"page join");
        vm.ExecuteTeam();Check(vm.HaveNext && vm.Soldiers.All(x=>x.Person.Squad),"show selected");
        vm.ExecuteClearTeam();vm.ExecuteBack();Check(book.All.Count(t=>t.Squad)==10,"cancel clear");
        vm.ExecuteClearTeam();vm.ExecuteCommit();Check(!book.All.Any(t=>t.Squad)&&vm.IsEmpty,"confirm clear");
        vm.Sections[0].ExecuteChoose();
        p.Kills=40;p.EstimatedKills=9;p.Wounds=10;p.Peak=15;p.CombatCount=100;p.Defenses=10;
        Check(MusterBehavior.Bonus(p)==5 && MusterBehavior.Bonus(book.All.First())==0,"capped opt-in bonus");
        Check(MusterBehavior.MarkFounders(book,"某年","汉")==24 && MusterBehavior.MarkFounders(book,"某年","汉")==0 && p.Founder,"founding recognition idempotent");
        for(int i=0;i<7;i++)
        {
            vm.ExecuteSort();vm.SortOptions[i+1].ExecuteChoose();
            if(i>=3 && i<6)Check(vm.Card.Person==p,"sort "+vm.SortTitle);
            if(i==6)Check(vm.SortTitle.Contains("高阶") && vm.Soldiers.All(x=>x.Count=="高阶 0"),"elite sort no duplicate confirmation column");
        }
        vm.SearchText="九死一生";Check(vm.Soldiers.Count==1,"medal search");vm.ExecuteClear();
        vm.ExecuteHonors();Check(vm.Panel && vm.Body.Contains("开国元勋") && vm.MorePages,"medals");
        vm.ExecuteDetailNext();Check(vm.Body.Contains(p.Initial),"service path");
        vm.ExecuteDetailNext();Check(vm.Body.Contains("可选路线"),"future path");
        vm.ExecuteBack();
        vm.ExecuteReports();Check(vm.IsEmpty && vm.Panel && vm.Body.Contains("还没有"),"empty dispatch");
        var q=new DispatchQueue();q.Reset(book);
        var away=new WarReport{Title="别部"};
        book.Reports.Add(away);Check(q.Poll(book,true)==null,"no remote interruption");
        for(int i=0;i<10;i++)
        {
            var r=new WarReport {Title=i==4?"北海 · 攻城战":"西凉 · 野战",Date="今日"+i,Day=100+i,Year=195+i,Own=true,Dead=i,Wounded=10-i};
            r.Rows.Add(new WarRow {No=p.No,Unit=b.Label,Fought=true,Kills=15,Recommended=true});
            r.Rows.Add(new WarRow{No=1,Unit=a.Label,Fought=false,Estimated=90});
            r.Rows.Add(new WarRow{No=2,Unit=a.Label,Fought=true,First=true,Kills=1,Wounded=true});
            book.Reports.Add(r);
        }
        Check(q.Poll(book,false)==null,"blocked report waits");
        var newest=q.Poll(book,true);
        Check(newest==book.Reports.Last()&&q.Poll(book,true)==null,"exactly once");
        CheckSaveHandoff(book,newest);
        vm.OpenReport(newest);
        Check(vm.Brief&&vm.Body.Contains("孙南风") && vm.Body.Contains("负伤") && vm.Soldiers.Count==3 && vm.HaveNextGroup,"battle summary");
        Check(vm.Soldiers.First().Person.No==1 && vm.Soldiers.First().Subtitle==a.Label && vm.Soldiers.First().Count=="90 杀" && vm.Soldiers[1].Person==p && vm.Soldiers[1].Subtitle==b.Label,"historical unit and unified ranking");
        vm.ExecuteLeader();Check(vm.ShowCard && vm.Card.Person.No==1,"first merit link");
        vm.ExecuteAll();vm.ExecuteRecommended();Check(vm.Soldiers.Count==1 && vm.CanCommission,"recommendation");
        vm.ExecuteAll();vm.ExecuteGroupNext();vm.Groups[0].ExecuteChoose();
        Check(vm.HavePreviousGroup && vm.Brief && vm.Body.Contains("今日1"),"old reports page");
        vm.SearchText="北海";Check(vm.Groups.Count==1 && vm.Soldiers.Count==3 && vm.Body.Contains("北海"),"battle search");
        vm.SearchText="孙南风";Check(vm.Soldiers.Count==1&&vm.Card.Person==p,"battle participant search");
        vm.ExecuteClear();vm.ExecuteSort();vm.SortOptions[1].ExecuteChoose();Check(vm.Soldiers.Count==2,"exclude escorts from fought");
        vm.ExecuteSort();vm.SortOptions[2].ExecuteChoose();Check(vm.Soldiers.Count==1&&vm.Card.Person.No==2,"first blood");
        vm.ExecuteStats();Check(vm.Stats && vm.Annual.Count==4 && vm.MorePages &&
            vm.Annual.All(y=>y.FatalWidth<=200 && y.InjuryWidth<=200),"annual casualty overview");
        vm.ExecuteDetailNext();vm.ExecuteDetailNext();Check(vm.Annual.Count==2 && !vm.MorePages,"all years");
        vm.ExecuteAuto();vm.ExecuteBonus();Check(book.MuteReports && book.VeteranBonus,"toggles");
        book.Reports.Add(new WarReport{Own=true});Check(q.Poll(book,true)==null,"silence");
        vm.ExecuteAuto();Check(q.Poll(book,true)==null,"no retroactive report");
        vm.OpenReport(newest);vm.ExecuteRecommended();vm.ExecuteCommission();
        Check(vm.Nominee==p && requested,"commission from report");
        book=ViaSave(book);
        var after=book.All[p.No-1];
        Check(after.Favorite && after.Memo=="保卫家乡" && after.Name==p.Name && book.VeteranBonus && after.Honors==p.Honors,"record changes retained");
        q.Reset(book);Check(q.Poll(book,true)==null,"no replay on reload");
        vm.OnFinalize();
    }
}
