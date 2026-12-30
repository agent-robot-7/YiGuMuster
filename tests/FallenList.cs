using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckFallenList(Dictionary<string,object> views)
    {
        var b=new Book(294);
        var kind=new UnitKind{Id="test_west",Label="西凉重骑",Mounted=true};
        var muster=Stock(kind,13);
        muster.Day=1;muster.Date="建安六年 秋 九月 初一";
        b.Reconcile(muster);
        const string date="建安六年 冬 十二月 上旬";
        const string title="棘阳附近 · 野战进击 · 对阵刘琮 · 胜利";
        var report=new WarReport{Title=title,Date=date,Day=64,Own=true,Dead=11};
        b.Reports.Add(report);
        foreach(var p in b.All)
        {
            int kills=p.No==1?4:p.No%4;
            var row=new WarRow{No=p.No,Unit=kind.Label,Fought=true,Dead=p.No<=10,Kills=kills};
            report.Rows.Add(row);
            if(p.No==1)
            {
                p.Name="夏侯羽";
                p.Note(date,"参战 · 博望附近 · 野战防守 · 胜利 · 击杀 7");
                p.Battles++;p.CombatCount++;p.Kills=7;
                row.Elites.Add(new EliteKill{Id="tiger",Name="虎豹骑",Tier=7,Kills=1});
                row.Elites[0].Accumulate(p.Elites);
            }
            p.Note(date,"参战 · "+title+(kills>0?" · 击杀 "+kills:"")+EliteKill.Summary(row.Elites));
            p.Battles++;p.CombatCount++;p.Kills+=kills;
            if(!row.Dead)continue;
            b.Members(kind.Id).Remove(p);p.Exit="阵亡";p.LeftDay=64;
            p.Note(date,"阵亡 · "+title+" · "+p.Unit);
            if(p.No==1)LastBlow.Write(p,date,"武将 张辽");
        }
        b.Reports.Add(new WarReport{Date=date,Day=64,Title="宛城附近 · 野战防守 · 胜利",Own=true});
        var vm=new RosterVM(b,65,date,"徐将军",x=>{},(k,n)=>"");
        vm.OpenReport(report);
        Check(vm.BattleCitations[2].Subtitle.Contains("本场斩敌 4") && vm.BattleCitations[2].Subtitle.Contains("高阶 1"),"fallen summary uses this battle");
        vm.SearchText="夏侯羽";
        Check(vm.Brief && vm.Soldiers.Count==1,"one matching casualty");
        vm.ExecuteBattleFallen();
        Check(vm.ListHeader.Contains("阵亡名单") && vm.ListHeader.Contains("10 人") && vm.Soldiers.Count==8 &&
            vm.HaveNext && vm.Soldiers.All(x=>x.Person.No<=10),"fallen only, ignores previous search and unmatched heroes");
        var first=vm.Card.Person;
        var snapshot=first.History.ToArray();
        var rows=vm.Card.HistoryRows;
        Check(first.No==1 && rows[0].HistoryFate && rows[0].HistoryLine.Contains("西凉重骑") &&
            rows[0].HistoryLine.Contains("斩敌 4") && rows[0].HistoryLine.Contains("虎豹骑×1") &&
            rows[0].HistoryLine.Contains("张辽") && rows.Count(x=>x.HistoryLine.Contains("棘阳"))==1 &&
            rows[1].HistoryLine.Contains("博望") && rows[1].HistoryLine.Contains("击杀 7"),"one fatal battle, other encounter untouched");
        views["battle-fallen"]=CaptureDesk(vm);
        vm.ExecuteNext();
        Check(vm.Soldiers.Count==2 && vm.Soldiers.Last().Count=="0 杀","last page includes zero kills");
        vm.Soldiers.Last().ExecuteChoose();
        Check(vm.ShowCard && vm.Card.Entry1.Contains("西凉重骑") && !vm.Card.Entry1.Contains("斩敌"),"no invented feats");
        vm.ExecuteAll();vm.ExecuteBattleFallen();
        Check(vm.Brief && vm.ListHeader.Contains("13 人") && vm.FallenAction=="阵亡名单","back to same battle");
        vm.OpenReport(b.Reports.Last());vm.ExecuteBattleFallen();
        Check(vm.IsEmpty && vm.Brief && vm.EmptyHint.Contains("无人阵亡"),"zero casualty battle");
        b.Reports.Last().Dead=1;
        Check(vm.EmptyHint.Contains("暂无可核对"),"unmatched hero not misreported as zero deaths");
        Check(first.History.SequenceEqual(snapshot),"display keeps original history");
        var longName="南阳郡叶县与鲁阳之间的山道北侧 · 野战防守 · 对阵夏侯惇所部 · 胜利";
        report.Title=longName;
        for(int i=0;i<first.History.Count;i++)first.History[i]=first.History[i].Replace(title,longName);
        var longCard=new SoldierCardVM(first,"",65,b);
        string complete=String.Join("",longCard.HistoryRows.Select(x=>x.HistoryLine));
        Check(complete.Contains("虎豹骑") && complete.Contains("张辽") && complete.Contains("斩敌 4") &&
              longCard.HistoryRows.Count(x=>x.HistoryFate)==1,"long place preserves merits and attacker");
        var companion=b.All[11];
        companion.Exit=Commission.Granted;
        companion.Career=new Career();
        companion.Career.End=64;companion.Career.Fate="阵亡";
        companion.History.Clear();
        companion.Note(date,"阵亡");
        companion.Note(date,"参战 · "+longName+" · 击杀 2");
        var post=report.Rows[11];post.Dead=true;post.Kills=2;
        var companionCard=new SoldierCardVM(companion,"",65,b);
        Check(companionCard.Entry1.Contains("阵亡")==false && companionCard.HistoryRows[0].HistoryFate &&
            String.Join("",companionCard.HistoryRows.Select(x=>x.HistoryLine)).Contains("同伴 · 斩敌 2"),"companion death before combat note");
        vm.OnFinalize();
    }
}
