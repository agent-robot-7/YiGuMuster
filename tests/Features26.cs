using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckFeatures26(UnitKind unit)
    {
        var book=new Book(8265);
        book.Reconcile(Stock(unit,3));
        var vm=new RosterVM(book,250,"今日","主公",x=>{},(k,n)=>"");
        var p=vm.Card.Person;
        vm.ExecuteTitle();vm.EditText="有九个字的称号过长";vm.ExecuteCommit();
        Check(vm.Editing && p.CustomTitle=="","title length");
        vm.EditText="{=x}";vm.ExecuteCommit();Check(vm.Editing,"disallow markup");
        vm.EditText="  白马先锋  ";vm.ExecuteCommit();
        Check(vm.ShowCard && vm.Card.Badge=="白马先锋" && vm.Soldiers.First().BannerTitle=="白马先锋"
            && p.Honors=="" && MusterBehavior.Bonus(p)==0,"title visible, grants no health");
        vm.ExecuteTitle();vm.EditText="取消";vm.ExecuteBack();
        Check(p.CustomTitle=="白马先锋" && ViaSave(book).All[p.No-1].DisplayTitle=="白马先锋","persist title and cancel draft");
        vm.SearchText="白马先锋";Check(vm.Soldiers.Count==1,"title search");vm.ExecuteClear();
        p.Kills=10;
        vm.ExecuteTitle();vm.EditText=" ";vm.ExecuteCommit();
        Check(p.CustomTitle=="" && vm.Card.Badge=="初露锋芒","restore earned badge");
        vm.ExecuteStats();vm.ExecuteTrends();
        Check(vm.GraphOpen && vm.NoPoints && vm.Points.Count==0 && !vm.HasBattle && !vm.NormalView,"empty graph");
        Check(vm.DismissDetail() && vm.Stats && !vm.GraphOpen,"escape plot only");
        for(int i=0;i<23;i++)
        {
            var r=new WarReport{Own=true,Year=200+i/2,Date="第"+(i+1)+"日",Title="城外野战",EliteKnown=i>0,Dead=i%3,Wounded=i%4};
            var row=new WarRow{No=p.No,Unit=p.Unit,Fought=true,Kills=i,Estimated=23-i};
            if(i>0)
            {
                var entry=new EliteKill{Id=Tiger.Id,Tier=Tiger.Tier,Name=Tiger.Name,Kills=i,Estimated=23-i};
                row.Elites.Add(entry);entry.Accumulate(p.Elites);
            }
            r.Rows.Add(row);book.Reports.Add(r);
            if(i==0)
            {
                vm.ExecuteTrends();vm.ExecuteChartElite();
                Check(vm.Points.Count==1 && !vm.Points[0].Linked && !vm.Points[0].Known && vm.ChartElites=="未记录","single legacy gap");
                vm.ExecuteGraphBack();
            }
            if(i>0 && i<10)
            {
                vm.ExecuteTrends();
                var point=vm.Points[0];
                var spacing=144+2*point.PaddingX;
                Check(spacing*vm.Points.Count<=1440 && spacing*vm.Points.Count>=1420 &&
                    Math.Abs(point.LengthA*Math.Cos(point.AngleA*Math.PI/180)-spacing)<0.01,
                    "spread points for sparse graphs "+(i+1));
                vm.ExecuteGraphBack();
            }
        }
        book.Reports.Add(new WarReport{Own=false,Dead=999});
        vm.ExecuteTrends();vm.ExecuteChartElite();
        Check(vm.Points.Count==10 && vm.Earlier && !vm.Later && vm.ChartBattles=="23 战" &&
            vm.Points.Last().Subtitle=="23" && vm.Points.Last().Status=="" && vm.SingleSeries && !vm.Points.Last().SecondPoint,"main-party elite series");
        for(int i=0;i<9;i++)
        {
            var u=vm.Points[i];var v=vm.Points[i+1];
            Check(u.Linked && u.AngleA==0 && !u.SecondLink && Math.Abs(u.LengthA*Math.Cos(u.AngleA*Math.PI/180)-144)<0.01 &&
                Math.Abs(u.MarkerA+u.LengthA*Math.Sin(u.AngleA*Math.PI/180)-v.MarkerA)<0.01,"connect actual point "+i);
        }
        vm.ExecuteEarlier();vm.ExecuteEarlier();
        Check(!vm.Earlier && vm.Later && !vm.Points[0].Known && !vm.Points[0].Linked && vm.Points[1].Linked,"skip old gaps");
        vm.ExecuteTimeline();vm.ExecuteEarlier();
        Check(!vm.HasBattle && !vm.Points[0].Known && vm.Points[1].Subtitle=="46","year aggregation and incomplete year");
        vm.ExecuteChartLosses();Check(vm.Points[0].Subtitle=="1" && vm.Points[0].Status=="1","casualties");
        vm.ExecuteChartFought();Check(vm.Points[0].Subtitle=="2" && vm.Points[0].Status=="0","participation");
        vm.ExecuteTimeline();vm.ExecuteChartKills();vm.Points.Last().ExecuteChoose();vm.ExecuteReadBattle();
        Check(!vm.GraphOpen && vm.Brief && vm.Body.Contains("虎豹骑×23") && vm.Body.Contains("第23日"),"open selected report");
        vm.ExecuteBattleElite();
        Check(vm.Body.Contains("7 阶") && vm.Body.Contains("虎豹骑") && !vm.Body.Contains("估算") && vm.Body.Contains("× 23") && vm.MorePages,"report per type");
        vm.ExecuteDetailNext();Check(vm.Body.Contains(p.Name),"battle personal credit");
        vm.ExecuteBack();Check(vm.Brief,"return to battle");
        vm.ExecuteSort();vm.SortOptions[7].ExecuteChoose();
        Check(vm.Soldiers.Count==1 && vm.Soldiers[0].Count=="高阶 23","report filter by elite credit");
        vm.SearchText="虎豹骑";Check(vm.GroupHeader.Contains("22 场"),"search killed troop");vm.ExecuteClear();
        vm.OpenReport(book.Reports[0]);Check(vm.Body.Contains("未记录"),"legacy summary");
        vm.ExecuteBattleElite();Check(vm.Body.Contains("未记录"),"legacy details");
        vm.Sections[0].ExecuteChoose();
        vm.ExecuteSort();vm.SortOptions[7].ExecuteChoose();
        Check(vm.Card.Person==p && vm.Soldiers[0].Count=="高阶 506","elite ranking");
        vm.ExecutePersonalElite();Check(vm.Body.Contains("506") && vm.MorePages,"career ledger");
        vm.ExecuteDetailNext();Check(vm.Body.Contains("第23日") && vm.Body.Contains("虎豹骑"),"individual by battle");
        vm.ExecuteStats();Check(vm.Body.Contains("全册高阶斩杀  506"),"global summary");
        vm.ExecuteArmyElite();Check(vm.Body.Contains("506"),"army ledger");
        vm.ExecuteBack();Check(vm.Stats,"return to stats");
        p.Kills=1000;p.CombatCount=100;p.Peak=30;p.Wounds=10;p.Defenses=30;p.Founder=true;
        for(int i=0;i<4;i++)p.Elites.Add(new EliteKill{Id="u"+i,Name="甲士",Tier=6,Kills=1});
        Check(p.Badges.Count==16 && p.DisplayTitle=="千人斩" && MusterBehavior.Bonus(p)==5,"sixteen honors without officer credit");
        p.OfficerVictory=true;
        Check(p.Badges.Count==17 && p.DisplayTitle=="千人斩" && MusterBehavior.Bonus(p)==5,"seventeen honors keep bonus cap");
        vm.OnFinalize();
    }
}
