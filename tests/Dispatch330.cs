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
}
