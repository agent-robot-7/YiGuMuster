using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckUnifiedKills(UnitKind kind)
    {
        string first="六月 · 随军 · 洛阳 · 实战击杀 2 · 估算击杀 8 · 高阶斩杀 虎豹骑×1 · 高阶估算 虎豹骑×2、精锐枪兵×1 · 获誉 陷阵先锋";
        string clean=KillText.Clean(first);
        Check(clean=="六月 · 随军 · 洛阳 · 击杀 10 · 高阶斩杀 虎豹骑×3、精锐枪兵×1 · 获誉 陷阵先锋" && KillText.Clean(clean)==clean,"prior history mixed kills and combined victims");
        Check(KillText.Clean("七月 · 守城战 · 估算击杀 4")=="七月 · 守城战 · 击杀 4","old short history");
        Check(KillText.Clean("六月 · 备注 · 实战击杀 1 · 估算击杀 2").Contains("估算击杀 2"),"do not rewrite player notes");
        Check(KillText.Clean("初七 · 册封为同伴 · 军籍 0001 · 确认击杀 7 · 估算 8 · 高阶确认 2 · 高阶估算 3")==
            "初七 · 册封为同伴 · 军籍 0001 · 击杀 15 · 高阶斩杀 5","legacy commission");
        Check(KillText.CleanBio(Commission.LegacyBiography(BindingSoldier(1)))==Commission.Biography(BindingSoldier(1)),"old hero encyclopedia");
        var b=new Book(272);b.Reconcile(Stock(kind,1));
        var p=b.All.Single();
        p.History.Add(first);
        p.Kills=2;p.EstimatedKills=13;p.Peak=2;
        var old=new WarReport{Own=true,Day=12,Title="洛阳"};
        var row=new WarRow {No=p.No,Unit=p.Unit,Estimated=13,Kills=2};
        var entry=new EliteKill{Id="tiger",Name="虎豹骑",Tier=7,Kills=1,Estimated=2};
        row.Elites.Add(entry);entry.Accumulate(p.Elites);
        old.Rows.Add(row);b.Reports.Add(old);
        var upgraded=Storage.Unpack(Storage.Pack(b));
        p=upgraded.All.Single();
        Check(p.TotalKills==15 && p.Peak==15 && p.EliteTotal==3 && p.Honors.Contains("陷阵先锋") &&
            p.Honors.Contains("初露锋芒") && p.CombatCount==0 && upgraded.Reports[0].Rows[0].First,"historical achievements without false deployment");
        var vm=new RosterVM(upgraded,24,"今日","主公",x=>{},(k,n)=>"");
        Check(vm.Card.Kills=="15" && vm.Card.EliteKills=="3" && !vm.Card.Entry1.Contains("估算"),"combined old card");
        vm.OpenReport(upgraded.Reports[0]);
        Check(vm.Soldiers[0].Count=="15 杀" && vm.Body.Contains("虎豹骑×3") && !vm.Body.Contains("估算"),"old battle unified");
        vm.OnFinalize();
        var text=Report.Render(upgraded,"主公","今日",24,true);
        Check(!text.Contains("估算") && !text.Contains("确认击杀") && p.History.Last()==first,"old export and raw history");
        var reloaded=ViaSave(upgraded);
        var battle=new BattleLedger(reloaded,177);
        battle.Tally(null,p.Kind,Tiger);
        battle.Commit(Stock(kind,1),"初一","官渡 · 自动战斗");
        var final=ViaSave(reloaded);
        Check(final.All.Single().TotalKills==16 && final.All.Single().EliteTotal==4 && !final.Reports.Last().Rows.Single().First &&
            final.All.Single().History.Last().Contains("击杀 1 · 高阶斩杀 虎豹骑×1"),"one extra allocation, one extra kill after repeated saves");
        Console.WriteLine("PASS unified kill accounting, legacy histories, titles, military reports and export.");
    }
}
