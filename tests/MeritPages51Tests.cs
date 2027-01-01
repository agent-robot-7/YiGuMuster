using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void MeritViews51(Dictionary<string,object> views)
    {
        var b=SectionBook51(20);
        string[] names={"陈留","襄阳","虎牢关","官渡","宛城","博望","新野","许昌"};
        string[] foes={"张辽","夏侯惇","许褚","郭嘉","徐晃","曹仁","夏侯渊","典韦"};
        for(int n=0;n<names.Length;n++)
        {
            Joint50(b,r=>{
                r.Title=names[n]+" · "+(n%2==0?"守城战":"野战进击")+" · 对阵"+foes[n]+" · 胜利";
                r.Field=new FieldRecord{Ours=350,Enemy=741,Foe=foes[n]};
                foreach(var row in r.Rows)
                {
                    row.Kills=row.No==2?4:row.No%4;
                    if(row.No==2)
                    {
                        row.Officers=new[]{foes[n]};
                        row.Wounded=n==7;
                        row.Elites.Add(new EliteKill{Id="hb",Name="虎豹骑",Tier=7,Kills=2});
                        row.OtherVictims=new List<EliteKill>{new EliteKill{Id="qi",Name="中原轻骑",Tier=3,Kills=1},
                            new EliteKill{Id="foe"+n,Name=foes[n],Tier=-1,Kills=1}};
                    }
                }
            });
        }
        var vm=DutiesWindow51(b);var person=b.All[1];
        vm.ExecuteSort();vm.SortOptions.Single(x=>x.Title=="军功").ExecuteChoose();
        Check(vm.Soldiers.First().Person==person && vm.Soldiers.First().Count.Contains("军功"),"sort by merit across roster");
        vm.ExecuteWarMerit51();
        Check(vm.Desk50 && vm.Head50.Contains(person.Name) && vm.Next50 && vm.Entries50.First().Status.Contains("+67"),"earned 25+30+3+2+5+2");
        views["v51-merit"]=CaptureDesk(vm);
        vm.Entries50.First().ExecuteChoose();
        Check(vm.Head50.Contains("+67") && vm.Entries50.Any(x=>x.Subtitle.Contains("两倍")),"visible outnumbered bonus");
        Check(vm.Entries50.Any(x=>x.Status=="典韦") && vm.Entries50.Any(x=>x.Status=="虎豹骑"),"names beside the credited tier");
        views["v51-detail"]=CaptureDesk(vm);
        vm.ExecutePrior50();vm.Sections50[1].ExecuteChoose();
        Check(vm.Head50.Contains("全军") && vm.Entries50.First().Person==person && vm.Entries50.First().Status.Contains("530"),"all battle totals");
        views["v51-rank"]=CaptureDesk(vm);
        vm.Sections50[2].ExecuteChoose();
        Check(vm.Entries50.Count==6 && vm.Entries50.First().Title.Contains("一至四"),"rules on one page");
        views["v51-rules"]=CaptureDesk(vm);
        vm.ExecutePrior50();vm.OpenReport(b.Reports.Last());vm.ExecuteMerits50();vm.ExecuteThird50();
        Check(vm.Entries50.First().Person==person && vm.Entries50.First().Status.Contains("67"),"top soldier of this battle");
        views["v51-battle"]=CaptureDesk(vm);
        vm.Entries50.First().ExecuteChoose();vm.ExecuteFirst50();
        Check(vm.Brief && !vm.Desk50,"return to current report");
        vm.OnFinalize();
    }
}
