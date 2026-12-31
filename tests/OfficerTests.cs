using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void OfficerPreview321(Dictionary<string,object> views)
    {
        var a=new UnitKind{Id="baima",Label="白马义从"};
        var b=new Book(321);
        b.Reconcile(Stock(a,10));
        var l=new BattleLedger(b,59);
        var actors=Enumerable.Range(0,10).Select(i=>new object()).ToArray();
        var people=actors.Select(o=>l.Bind(o,a.Id)).ToArray();
        int first=people[0].No,second=people[1].No;
        l.Tally(actors[0],a.Id,null,"张辽",false);
        l.Tally(actors[0],a.Id,null,"徐晃",true);
        l.Tally(actors[0],a.Id,Tiger);
        l.Tally(actors[1],a.Id,null,"于禁",false);
        l.Tally(actors[2],a.Id,null,"乐进",false);
        l.Tally(actors[3],a.Id,null,"曹洪",false);
        people[4].Memo="击败敌将 关羽";
        l.Tally(actors[4],a.Id);
        l.Tally(actors[4],a.Id);
        l.Commit(Stock(a,10),"建安六年 冬 十二月 上旬","濮阳附近 · 野战进攻 · 对阵曹操 · 胜利");
        l.Tally(actors[0],a.Id,null,"迟到的战果",true);
        Check(people.Take(4).All(p=>p.Badges.Count(t=>t=="折将先锋")==1) &&
            people.Skip(4).All(p=>!p.Honors.Contains("折将先锋")),
            "multiple officers count once per victor, ordinary kills, battle headings and memos do not count");
        Check(people[1].DisplayTitle=="折将先锋" && MusterBehavior.Bonus(people[1])==1 &&
            people[1].History.Last().Contains("获誉 折将先锋"),"knockout alone earns a title and one veteran bonus");
        var parts=OfficerStorage.Pack(b);
        var bare=Storage.Unpack(Storage.Pack(b));
        Check(OfficerStorage.Pack(bare).Length==0 && bare.All.Single(p=>p.No==first).History.Last().Contains("击败敌将 张辽、徐晃"),
            "base v5 retains the feat as plain text without the optional index");
        Check(bare.All.All(p=>!p.Badges.Contains("折将先锋")),"plain history alone cannot grant an officer honor");
        CheckLegacyOfficerRanking(bare);
        // Simulate an older save whose battle line predates the award.
        var legacy=bare.All.Single(p=>p.No==second);
        legacy.History[legacy.History.Count-1]=legacy.History.Last().Replace(" · 获誉 折将先锋","");
        var oldHistory=legacy.History.ToArray();
        var rows=bare.Reports.Single().Rows;
        var last=rows.Last(r=>r.No==people[3].No);
        last.No+=1000;
        bool refused=false;
        try{OfficerStorage.Restore(bare,parts);}catch(InvalidDataException){refused=true;}
        Check(refused && rows.All(r=>r.Officers.Length==0) && bare.All.All(p=>!p.Badges.Contains("折将先锋")),
            "mismatched index rejected without partial credit or honors");
        last.No-=1000;
        OfficerStorage.Restore(bare,parts);
        Check(rows.Sum(r=>r.Officers.Length)==5,"sparse index applies to correct rows");
        Check(legacy.Honors=="折将先锋" && legacy.History.SequenceEqual(oldHistory) &&
            bare.All.Count(p=>p.Badges.Contains("折将先锋"))==4,"restore old officer honors without rewriting history");
        CheckRestoredOfficerRanking(bare,first,second);
        b=ViaSave(b);
        var report=b.Reports.Single();
        Check(report.Rows.Single(r=>r.No==first).Officers.SequenceEqual(new[]{"张辽","徐晃"}) &&
            report.Rows.Single(r=>r.No==first).TotalKills==2 && report.Rows.Single(r=>r.No==second).TotalKills==0 &&
            report.Rows.Sum(r=>r.Officers.Length)==5,"hero defeats are independent from kills after save");
        var vm=new RosterVM(b,42,"建安六年 冬 十二月 上旬","陈昭",_=>{},(k,n)=>"");
        vm.ExecuteReports();
        Check(vm.BattleOfficers && vm.OfficerButton.Contains("5"),"summary tally");
        views["officer-report"]=CaptureDesk(vm);
        vm.ExecuteBattleOfficers();
        Check(vm.OfficerPage && vm.OfficerRows.Count==5,"one entry per officer");
        views["officer-battle"]=CaptureDesk(vm);
        vm.OfficerRows.First().ExecuteChoose();
        Check(vm.ShowCard && vm.Card.Person.No==first && vm.HasOfficerRecord,"battle to correct soldier");
        Check(AwardList(vm.Card).Count(t=>t=="折将先锋")==1 && AwardList(vm.Card).Contains("初破强敌"),
            "officer and elite honors coexist on the soldier card");
        views["officer-card"]=CaptureDesk(vm);
        vm.ExecutePersonalOfficers();
        Check(vm.OfficerPage && vm.OfficerRows.Count==2,"personal officer list");
        views["officer-person"]=CaptureDesk(vm);
        vm.OfficerRows.First().ExecuteChoose();
        Check(vm.Brief && vm.BattleOfficers,"return to correct battle");
        vm.SearchText="张辽";
        Check(vm.Soldiers.Single().Person.No==first,"search defeated officer name");
        vm.OnFinalize();
        var exported=Report.Render(b,"陈昭","今日",42,true);
        Check(exported.Contains(",null,[\"于禁\"]") && exported.Contains("[\"张辽\",\"徐晃\"]"),
            "export both with and without elite details");
        var many=new BattleLedger(b,60);
        var seats=actors.ToDictionary(o=>many.Bind(o,a.Id).No,o=>o);
        for(int i=0;i<7;i++)many.Tally(seats[first],a.Id,null,"敌将"+i,false);
        many.Tally(seats[second],a.Id,null,"曹操",false);
        many.Commit(Stock(a,10),"建安七年三月","白马 · 野战进攻 · 对阵曹操 · 胜利");
        b=ViaSave(b);
        Check(b.All.Where(p=>p.No==first || p.No==second).All(p=>p.Badges.Count(t=>t=="折将先锋")==1 &&
            p.History.Count(h=>h.Contains("折将先锋"))==1 && !p.History.Last().Contains("折将先锋")),
            "new victories after a save never repeat the award");
        vm=new RosterVM(b,43,"建安七年三月","陈昭",_=>{},(k,n)=>"");
        vm.ExecuteReports();
        vm.SearchText="曹操";
        Check(vm.Soldiers.Count==1,"defeated general is also named in the battle heading");
        vm.ExecuteBattleOfficers();
        Check(vm.OfficerRows.Count==7 && vm.MorePages,"officer page size");
        vm.ExecuteDetailNext();
        Check(vm.OfficerRows.Single().Count=="曹操","last officer on second page");
        vm.OfficerRows[0].ExecuteChoose();
        Check(vm.ShowCard && vm.SearchText=="","open from filtered report");
        vm.ExecutePersonalOfficers();
        Check(vm.OfficerRows.Count==2 && vm.OfficerRows[0].Count=="曹操","personal report newest first");
        vm.OfficerRows[1].ExecuteChoose();
        Check(vm.Brief && vm.OfficerButton.Contains("5"),"link goes to older battle");
        Check(vm.CanReturnFromReport && vm.DismissDetail() && vm.OfficerPage && vm.OfficerRows[0].Count=="曹操",
            "return from a battle to the exact officer record");
        vm.OnFinalize();
        report=b.Reports[0];

        var fallen=b.All.Single(p=>p.No==second);
        report.Rows.Single(r=>r.No==second).Dead=true;
        fallen.LeftDay=report.Day;fallen.Exit="阵亡";
        fallen.Note(report.Date,"阵亡 · "+report.Title+" · "+fallen.Unit);
        var stand=LastStand.Find(fallen,b);
        Check(stand!=null && stand.Details.Contains("击败敌将 于禁") && !stand.Details.Contains("斩敌"),
            "fallen victor keeps knockout without phantom kills");

        var c=new Book(323);c.Reconcile(Stock(a,1));
        var regular=c.All.Single();
        l=new BattleLedger(c,7);
        l.Tally(null,a.Id,null,"夏侯惇",false);
        l.Tally(null,a.Id,null,"曹仁",true);
        l.Commit(Stock(a,1),"三月初一","长坂坡 · 野战");
        Check(regular.TotalKills==1 && c.Reports.Single().Rows.Single().Officers.Length==2,"simulation kill and knockout");
        Check(regular.Honors=="折将先锋" && regular.History.Last().Contains("获誉 折将先锋"),
            "simulated victories also earn the honor once");
        regular.CustomTitle="白马先锋";
        var roster=TroopRoster.CreateDummyTroopRoster();
        var troop=BattleObject<CharacterObject>();
        roster.AddToCounts(troop,1,false,0,75,true);
        bool uncertain;
        Check(Commission.Run(c,regular,regular.Kind,12,"三月初二",new SoldierStack(roster,troop),
            new SimulatedRecruit(),out uncertain)==null && !uncertain,"victor commissioned");
        Check(regular.History.Last().Contains("册封时荣誉 折将先锋"),"commission preserves the officer honor");
        Career.First(regular,"三月初二",false,13,false,false,true,true);
        l=new BattleLedger(c,8);
        l.HeroAction(regular,false,false,officer:"许褚");
        l.HeroAction(regular,false,true,officer:"曹洪");
        l.Commit(new Roll{Day=13},"三月初三","虎牢关 · 守城战");
        c=ViaSave(c);
        vm=new RosterVM(c,15,"今日","主公",x=>{},(k,n)=>"");
        vm.Sections[7].ExecuteChoose();vm.ExecuteRecord();
        Check(vm.Dossier && vm.HasOfficerRecord && c.All.Single().TotalKills==1,"commission dossier");
        var companion=c.All.Single();
        Check(companion.DisplayTitle=="白马先锋" && AwardList(vm.Card).Count(t=>t=="折将先锋")==1 &&
            companion.History.Count(h=>h.Contains("获誉 折将先锋"))==1 && MusterBehavior.Bonus(companion)==0,
            "commissioned victor retains the badge and custom title without a second award or health bonus");
        vm.ExecutePersonalOfficers();
        Check(vm.OfficerPage && vm.OfficerRows.Count==4 && vm.Body.Contains("许褚") && vm.Body.Contains("夏侯惇"),
            "both sides of promotion retained");
        vm.ExecuteBack();Check(vm.Dossier,"officer details return to dossier");
        vm.ExecuteBack();RankOfficerVictories(vm);
        Check(vm.Soldiers.Single().Count=="击败 4 次","soldier and companion officer victories use one service number");
        vm.OnFinalize();
        CheckOfficerRankingAndSelection(a);
    }
}
