using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void FieldPreview330(Dictionary<string,object> views)
    {
        var art=new MarshalArt();
        var liu=BindingHero("liu",1,null);
        var other=BindingHero("other",2,null);
        art.Index(new[]{liu});
        Check(art.Find("","李明")==liu && art.Find("unknown","李明")==null,"legacy only unique name, modern only by id");
        art.Index(new[]{other});
        Check(art.Find("","李明")==null && art.Find("liu","旧名")==liu,"duplicate names have no legacy portrait");
        var soldier=LastUnit("test330","白马义从");
        var entry=ColumnEntry(soldier,8);
        BattleSet(entry,"_healthyManCountAtStart",8);
        entry.DiedInBattle.AddToCounts(soldier,1,false,0,0,true);
        entry.WoundedInBattle.AddToCounts(soldier,2,false,0,0,true);
        var routed=TaleWorlds.CampaignSystem.Roster.TroopRoster.CreateDummyTroopRoster();
        routed.AddToCounts(soldier,3,false,0,0,true);
        BattleSet(entry,"_routedInBattle",routed);
        var army=new FieldForces();
        army.Attack.Add(entry);army.Attack.Add(entry);
        var context=new BattleContext();
        BattleSet(context,"side",TaleWorlds.Core.BattleSideEnum.Defender);
        var figures=context.FinishField(army);
        Check(figures.EnemyParties==1 && figures.Enemy==8 && figures.EnemyDead==1 &&
            figures.EnemyLoss==3 && figures.OurLoss<0,"side totals exclude routed and repeated entries");
        BattleSet(context,"side",TaleWorlds.Core.BattleSideEnum.Attacker);
        Check(context.FinishField(army).OurLoss==3,"correct perspective");
        var b=new Book(330);
        var kind=new UnitKind{Id="zhong",Label="中原轻骑"};
        b.Reconcile(Stock(kind,45));
        string[] units={"白马义从","西凉重骑","中原持盾步兵","青州弓手","虎豹骑","荆州军士","幽州长枪兵","冀州弩手","黄巾义军"};
        string[] places={"襄乡附近","堵阳附近","南阳郡-叶县附近","南阳郡-宛县附近","博望附近","育阳附近","堵阳附近","雉县附近"};
        string[] enemies={"刘备","反贼","曹月娥","简正","蒋承","乌桓军劫营校尉","黄祖","糜竺"};
        for(int i=15;i>=0;i--)
        {
            string foe=i<8?enemies[i]:"刘备";
            string place=i<8?places[i]:i==8?"新野":i==9?"樊城":i==10?"汝南附近":"博望附近";
            string action=i==8?"攻城战":i==9?"守城战":i%8<5?"野战进击":"迎击敌袭";
            string result=i==5||i==9?"战败":i==11?"敌军撤退":"胜利";
            var r=new WarReport{Title=place+" · "+action+" · 对阵"+foe+" · "+result,Own=true,
                Date="建安"+(i<8?"七":"六")+"年 "+new[]{"夏 五月 上旬","春 三月 中旬","春 三月 上旬","春 二月 下旬","春 二月 中旬","春 二月 上旬","冬 一月 下旬","冬 一月 中旬"}[i%8],
                Day=188-i,Year=i<8?207:206,Dead=i==0?4:0,Wounded=i==0?3:0};
            if(i==0 || i==14 || i==13)
                r.Field=new FieldRecord{Foe=foe,FoeId=i==14?"other_liu":"liu",Leader="陈昭",Ours=315,Enemy=428,
                    OurParties=3,EnemyParties=5,OurLoss=49,EnemyLoss=216,OurDead=13,EnemyDead=121};
            foreach(var p in b.All.Take(i==0?45:4))
            {
                int idx=p.No-1;
                var row=new WarRow{No=p.No,Unit=units[idx%9],Fought=idx<42,
                    Kills=i==0?(idx==0?6:idx<42?(idx*7)%4:0):idx+1,First=i==0 && idx<3,
                    Dead=i==0 && idx>=21 && idx<=24,Wounded=i==0 && idx>=28 && idx<=30};
                if(i==0 && idx==0)
                {
                    row.Officers=new[]{"关羽","张飞"};
                    p.OfficerVictory=true;
                    row.Elites.Add(new EliteKill{Id="test",Name="白毦军",Tier=7,Kills=2});
                    row.Elites[0].Accumulate(p.Elites);
                }
                p.Kills+=row.Kills;p.Battles++;r.Rows.Add(row);
            }
            b.Reports.Add(r);
        }
        var parts=FieldStorage.Pack(b);
        var baseline=Storage.Unpack(Storage.Pack(b));
        Check(FieldStorage.Pack(baseline).Length==0,"optional side data not written into legacy v5");
        var name=baseline.Reports.Last().Title;
        baseline.Reports.Last().Title="旧报";
        bool rejected=false;
        try{FieldStorage.Restore(baseline,parts);}catch(InvalidDataException){rejected=true;}
        Check(rejected && baseline.Reports.All(r=>r.Field==null),"no partial attachment when tail mismatches");
        baseline.Reports.Last().Title=name;
        FieldStorage.Restore(baseline,parts);
        Check(baseline.Reports.Count(r=>r.Field!=null)==3 && baseline.Reports.Last().Field.EnemyLoss==216,"field index restored");
        b=ViaSave(b);
        var last=b.Reports.Last();
        Check(last.Field.FoeId=="liu" && last.Field.Ours==315 && last.Field.Enemy==428 && last.Field.OurLoss==49 &&
            last.Field.Leader=="陈昭" && last.Field.EnemyParties==5 && last.Rows[0].Officers.Length==2,"side and officer blocks coexist");
        var vm=new RosterVM(b,188,last.Date,"陈昭",x=>{},(k,n)=>"");
        vm.ExecuteReports();
        Check(vm.Groups.Count==8 && vm.Groups[0].Title=="对阵 刘备" && vm.Groups[2].Subtitle=="南阳郡-叶县附近 · 野战进击" &&
            vm.Groups[5].Subtitle.Contains("迎击敌袭") && vm.Groups[1].ReportSeal=="匪" &&
            vm.Groups.All(x=>x.DispatchRow&&!x.Subtitle.Contains("年")&&!x.Mark.Any(Char.IsDigit)),"two-line opponent index and fallback");
        views["dispatch-front"]=CaptureDesk(vm);
        vm.ExecuteSituation();
        Check(vm.Situation && vm.HasComparison && !vm.BookText && vm.OurCost=="亡 13  伤 36" && vm.EnemyCost=="亡 121  伤 95" &&
            vm.FieldSurvivors.Contains("阵亡 4 人") && Math.Abs(vm.ForceWidth-600f*315/743)<0.01,"two-sided figures vs roster and relative strength");
        views["dispatch-sides"]=CaptureDesk(vm);
        vm.ExecuteBack();vm.ExecuteUnitSheet();
        Check(vm.UnitSheet && vm.FieldRows.Count==7 && vm.MorePages && vm.FieldRows.Any(x=>x.Title=="白马义从"&&x.UnitOfficers=="2"),
            "by original formation, not present troop type");
        views["dispatch-units"]=CaptureDesk(vm);
        vm.ExecuteDetailNext();Check(vm.FieldRows.Count==2,"all units accounted for");
        string unit=vm.FieldRows.Last().Title;
        vm.FieldRows.Last().ExecuteChoose();
        Check(vm.Soldiers.Count==5 && vm.Soldiers.All(x=>last.Rows.Single(r=>r.No==x.Person.No).Unit==unit) && vm.ListHeader.Contains(unit),
            "drill down by exact historical troop");
        vm.ExecuteAll();Check(vm.Brief && vm.ListHeader.Contains("45 人"),"clear unit drilldown");
        vm.ExecuteEncounters();
        Check(vm.EncounterSheet && vm.FieldRows[0].Active && vm.FieldMeta.Contains("8 战") && vm.FieldMeta.Contains("1 败"),
            "same ID or legacy name only, distinguish namesakes");
        views["dispatch-rivals"]=CaptureDesk(vm);
        vm.ExecuteDetailNext();vm.FieldRows.Single().ExecuteChoose();
        Check(vm.Brief && vm.SummaryDate==b.Reports.First().Date && vm.HavePreviousGroup,"jump to older encounter");
        vm.ExecuteSituation();
        Check(vm.HasRollOnly && !vm.HasComparison && vm.OurStrength=="4" && vm.EnemyStrength=="0" && vm.OurCost=="","no invented opposition on legacy");
        views["dispatch-legacy"]=CaptureDesk(vm);
        vm.ExecuteBack();vm.SearchText="刘备";vm.Groups[0].ExecuteChoose();
        Check(vm.Brief && vm.BriefHead.Contains("刘备"),"search foe and select");
        vm.Sections[0].ExecuteChoose();
        Check(vm.Groups.All(g=>g.PlainGroup) && !vm.FieldPage,"regular groups restored");
        vm.OnFinalize();
        BattleSearch350(b,last);
        BattleFigures350();
        var empty=new WarReport{Title="野战进击 · 胜负未明",Own=true,Field=new FieldRecord()};
        Check(new ReportHeading(empty).ShortFight=="野战进击","unknown site and opponent");
        b.Reports.Add(empty);
        vm=new RosterVM(b,188,last.Date,"陈昭",x=>{},(k,n)=>"");
        vm.ExecuteReports();vm.ExecuteSituation();
        Check(vm.OurStrength=="未记" && !vm.CompareStrength && vm.ForceWidth==0,"missing strengths not counted as zero");
        vm.ExecuteBack();vm.ExecuteUnitSheet();
        Check(vm.FieldEmpty && vm.FieldRows.Count==0,"empty troops");
        vm.OnFinalize();
    }
    private static void BattleSearch350(Book book,WarReport battle)
    {
        var vm=new RosterVM(book,188,battle.Date,"陈昭",x=>{},(k,n)=>"");
        vm.OpenReport(battle);
        vm.ExecuteBattleFallen();
        vm.SearchText="青州弓手";
        Check(vm.SortTitle.Contains("阵亡") && vm.Soldiers.Single().Person.No==22 &&
            vm.BattleFigures[2].Count=="4","casualty search intersects the roster without changing totals");
        vm.SearchText="#0001";
        Check(vm.IsEmpty && vm.Brief && vm.EmptyHint.Contains("搜索") && vm.Footer==vm.EmptyHint,
            "survivor cannot leak into fallen list or imply that casualty attribution is missing");
        vm.ExecuteClear();
        Check(vm.Soldiers.Count==4 && vm.FallenAction=="全部将士","clearing the query keeps the fallen filter");
        vm.SearchText="青州弓手";
        vm.ExecuteBattleFallen();
        Check(vm.SearchText=="" && vm.ListHeader.Contains("45 人"),"explicit all-soldiers shortcut still clears both");
        vm.ExecuteSort();vm.SortOptions[8].ExecuteChoose();
        vm.SearchText="关羽";
        Check(vm.SortTitle.Contains("击败敌将") && vm.Soldiers.Single().Count=="击败 2 次","officer search retains officer counts");
        vm.SearchText="#0002";
        Check(vm.IsEmpty && vm.Brief && vm.EmptyHint.Contains("击败敌将"),"only credited officers in search");
        vm.ExecuteSort();vm.SortOptions[0].ExecuteChoose();
        Check(vm.Soldiers.Single().Person.No==2 && !vm.Footer.Contains("无人"),"removing scope preserves query and refreshes empty hint");
        vm.ExecuteAll();vm.ExecuteLeader();
        Check(vm.SearchText=="" && vm.Card.Person.No==1,"leader clears conflicting query");
        vm.ExecuteAll();vm.ExecuteUnitSheet();
        vm.FieldRows.Single(x=>x.Title=="白马义从").ExecuteChoose();
        vm.SearchText="#0002";
        Check(vm.IsEmpty && vm.ListHeader.Contains("白马义从"),"single-battle unit intersection excludes another unit");
        vm.SearchText="#0001";
        Check(vm.Soldiers.Single().Person.No==1 && vm.SortTitle.Contains("兵种"),"unit retained while editing");
        vm.ExecuteClear();
        Check(vm.Soldiers.Count==5,"clear query within one historical unit");
        vm.SearchText="新野";
        Check(vm.Soldiers.Count==4 && vm.SortTitle.Contains("全部") && vm.BriefSite.Contains("新野"),"unit drilldown never carries over to a different battle");
        vm.ExecuteSort();vm.SortOptions[1].ExecuteChoose();
        vm.SearchText="无此战地";vm.SearchText="无此战地及主将";
        Check(vm.Groups.Count==0 && vm.IsEmpty && vm.SortTitle.Contains("参战") && vm.EmptyHint.Contains("军报"),"retain filter through repeated search misses");
        vm.ExecuteClear();
        Check(vm.BriefSite.Contains("新野") && vm.HavePreviousGroup && vm.SortTitle.Contains("参战"),
            "restore the previous battle, index page and scope after a miss");
        vm.Groups[1].ExecuteChoose();
        Check(vm.SortTitle.Contains("全部") && vm.BriefSite.Contains("樊城"),"manual report selection resets scope");
        vm.OnFinalize();
    }
    private static void BattleFigures350()
    {
        var book=new Book(350);
        book.Reconcile(Stock(new UnitKind{Id="yi350",Label="白马义从"},6));
        var battle=new WarReport{Own=true,Date="建安七年",Title="白马 · 野战进击 · 胜利",Dead=2,Wounded=1};
        book.Reports.Add(battle);
        battle.Rows.Add(new WarRow{No=1,Fought=true,Kills=3,First=true,Dead=true});
        battle.Rows.Add(new WarRow{No=2,Fought=true,Kills=3,Recommended=true});
        battle.Rows.Add(new WarRow{No=3,Fought=true,Kills=1,Wounded=true,First=true});
        battle.Rows.Add(new WarRow{No=4,Fought=true});
        battle.Rows.Add(new WarRow{No=5});
        battle.Rows[1].Elites.Add(new EliteKill{Id="elite",Name="白毦军",Tier=7,Kills=2});
        var vm=new RosterVM(book,188,battle.Date,"陈昭",x=>{},(k,n)=>"");
        vm.OpenReport(battle);
        vm.SearchText="#0004";
        var old=vm.BattleFigures[1];
        vm.BattleFigures[0].ExecuteChoose();
        Check(vm.Brief && vm.SearchText=="" && vm.Soldiers.Count==4 && vm.SortTitle.Contains("参战"),
            "tap summary ignores previous query and keeps the full battle open");
        old.ExecuteChoose();
        Check(vm.Soldiers.Count==4,"ignore stale summary action");
        vm.BattleFigures[1].ExecuteChoose();
        Check(vm.Soldiers.Single().Person.No==5,"accompanying only");
        vm.BattleFigures[2].ExecuteChoose();
        Check(vm.BattleFigures[2].Count=="2" && vm.Soldiers.Single().Person.No==1,"unmatched losses never fabricate a soldier");
        vm.BattleFigures[3].ExecuteChoose();
        Check(vm.Soldiers.Single().Person.No==3,"wounded only");
        vm.BattleFigures[4].ExecuteChoose();
        Check(vm.SortTitle.Contains("斩敌") && vm.Soldiers.Count==3 && vm.BattleFigures[4].Count=="7","kill total drills down to scorers");
        vm.BattleFigures[5].ExecuteChoose();
        Check(vm.Soldiers.Single().Person.No==2 && vm.Soldiers[0].Count=="高阶 2","elite scorers");
        vm.BattleCitations[0].ExecuteChoose();
        Check(vm.Brief && vm.SortTitle.Contains("首功") && vm.Soldiers.Select(x=>x.Person.No).SequenceEqual(new[]{1,2}),
            "every tied leader including the fallen");
        vm.SearchText="#0003";
        Check(vm.IsEmpty && vm.EmptyHint.Contains("首功"),"special filter supports a query with zero hits");
        vm.ExecuteClear();vm.ExecuteSort();
        Check(vm.SortOptions.Count==9 && !vm.SortOptions.Any(x=>x.Active),"summary shortcuts keep dropdown size unchanged");
        vm.SortOptions[0].ExecuteChoose();
        Check(vm.Soldiers.Count==5,"restore all after special filter");
        vm.ExecuteAll();vm.BattleCitations[1].ExecuteChoose();
        Check(vm.Soldiers.Count==2 && vm.Soldiers.All(x=>x.Person.No==1 || x.Person.No==3),"all first kills");
        vm.BattleCitations[2].ExecuteChoose();
        Check(vm.Soldiers.Single().Person.No==1 && vm.FallenAction=="全部将士","casualty citation");
        vm.BattleCitations[3].ExecuteChoose();
        Check(vm.Soldiers.Single().Person.No==2,"recommended soldier");
        vm.ExecuteLeader();
        Check(vm.ShowCard && vm.Card.Person.No==1 && vm.Soldiers.Count==5,"original leader button opens the top soldier");
        var quiet=new WarReport{Title="白马 · 野战防守",Date="建安八年",Own=true,Wounded=1};
        quiet.Rows.Add(new WarRow{No=1,Fought=true});
        book.Reports.Add(quiet);vm.OpenReport(quiet);
        vm.BattleCitations[0].ExecuteChoose();
        Check(vm.Brief && vm.IsEmpty && vm.Footer.Contains("暂无斩获"),"no leaders for an all-zero battle");
        vm.BattleFigures[3].ExecuteChoose();
        Check(vm.IsEmpty && vm.Footer.Contains("暂无可核对"),"unmatched wounded hero");
        vm.OnFinalize();
    }
}
