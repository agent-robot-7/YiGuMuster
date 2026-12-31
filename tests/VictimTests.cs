using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void VictimPreview340(Dictionary<string,object> views)
    {
        var a=new UnitKind{Id="baima",Label="白马义从"};
        var b=new Book(3400);
        b.Reconcile(Stock(a,1));
        var vm=new RosterVM(b,42,"今日","主公",x=>{},(k,n)=>"");
        vm.Card.ExecuteKillDetails();
        Check(vm.KillTypes && vm.KillsEmpty && vm.VictimRows.Count==0 && vm.KillAmount=="共 0 杀","empty ledger");
        vm.ExecuteBack();vm.OnFinalize();
        var militia=new EliteKill{Id="spear",Tier=3,Name="中原长枪兵"};
        var guard=new EliteKill{Id="shield",Tier=5,Name="中原环刀士"};
        var archer=new EliteKill{Id="bow",Tier=4,Name="中原弓手"};
        var rider=new EliteKill{Id="horse",Tier=5,Name="中原轻骑"};
        var hero=new EliteKill{Id="hero1",Tier=-1,Name="曹洪"};
        string[] sites={"濮阳附近","陈留郡-封丘县附近","白马附近","虎牢关"};
        string[] foes={"张辽","夏侯惇","于禁","曹操"};
        for(int i=0;i<4;i++)
        {
            var l=new BattleLedger(b,41+i);
            var actor=new object();
            for(int j=0;j<=i;j++)l.Tally(actor,a.Id,militia);
            l.Tally(actor,a.Id,Tiger);
            if(i==0)l.Tally(actor,a.Id,null,"徐晃",false);
            if(i==1)l.Tally(actor,a.Id,hero,"曹洪",true);
            if(i<3)l.Tally(actor,a.Id,archer);
            if(i<=1)l.Tally(null,a.Id,rider);
            l.Tally(actor,a.Id,guard);
            if(i>=2)l.Tally(actor,a.Id,guard);
            l.Commit(Stock(a,1),"建安六年 冬 "+(i<2?"十一":"十二")+"月 "+(i%2==0?"上":"中")+"旬",
                sites[i]+(i==3?" · 守城战":" · 野战进击")+" · 对阵"+foes[i]+" · 胜利");
        }
        var parts=VictimStorage.Pack(b);
        var old=Storage.Unpack(Storage.Pack(b));
        Check(parts.Length>0 && VictimStorage.Pack(old).Length==0,"v5 unchanged and readable without current detail");
        b=ViaSave(b);
        var regular=b.All.Single();
        Check(regular.TotalKills==26 && regular.EliteTotal==4,"normal and elite kills after reload");
        vm=new RosterVM(b,50,"建安六年 冬 十二月 下旬","陈昭",x=>{},(k,n)=>"");
        vm.Card.ExecuteKillDetails();
        Check(vm.KillTypes && vm.VictimRows.Select(x=>x.Count).SequenceEqual(new[]{"10","6","4","3","2","1"}) &&
            vm.VictimRows[5].Subtitle=="武将" && vm.VictimRows[5].Title=="曹洪" &&
            vm.VictimRows.Sum(x=>Int32.Parse(x.Count))==regular.TotalKills,"soldier total across tiers without knockout");
        views["kill-tally"]=CaptureDesk(vm);
        vm.VictimRows[0].ExecuteChoose();
        Check(vm.KillFights && vm.KillAmount=="共 10 杀" && vm.VictimRows.Count==4 &&
            vm.VictimRows[0].Count=="4" && vm.VictimRows[0].Title.Contains("虎牢关"),"newest battle first");
        views["kill-fights"]=CaptureDesk(vm);
        vm.ExecuteBack();vm.ExecuteBack();vm.ExecuteHonors();vm.Card.ExecuteKillDetails();
        vm.ExecuteBack();Check(vm.HonorsFront,"return to honors");
        vm.ExecuteBack();vm.Card.ExecuteKillDetails();vm.VictimRows[0].ExecuteChoose();vm.VictimRows[3].ExecuteChoose();
        Check(vm.Brief && vm.Card.Person==regular && vm.SummaryPlace.Contains("濮阳"),"drill to exact report");
        Check(vm.CanReturnFromReport && vm.DismissDetail() && vm.KillFights && vm.KillAmount=="共 10 杀" &&
            vm.VictimRows[3].Title.Contains("濮阳"),"return to the same victim ledger after reading a dispatch");
        vm.ExecuteBack();vm.ExecuteBack();
        Check(vm.ShowCard && vm.Card.Person==regular && !vm.CanReturnFromReport,"linked report cleanup");
        vm.OnFinalize();

        old.All.Single().Kills+=5;
        vm=new RosterVM(old,50,"今日","陈昭",x=>{},(k,n)=>"");
        vm.Card.ExecuteKillDetails();
        Check(vm.VictimRows.Count==2 && vm.VictimRows.Last().Title=="兵种未详" &&
            vm.VictimRows.Last().Count=="27" && vm.VictimRows[0].Title=="虎豹骑","legacy unknown with all dated and undated kills");
        views["kill-legacy"]=CaptureDesk(vm);
        vm.VictimRows.Last().ExecuteChoose();
        Check(vm.VictimRows.Count==5 && vm.VictimRows.Last().Count=="5" && vm.VictimRows.Last().Subtitle=="未留军报",
            "no fabricated report for legacy kills");
        vm.OnFinalize();
        old.Reports.Last().Rows[0].No++;
        bool refused=false;
        try{VictimStorage.Restore(old,parts);}catch(InvalidDataException){refused=true;}
        Check(refused && old.Reports.All(r=>r.Rows[0].OtherVictims==null),"no partial load when final soldier differs");
        old.Reports.Last().Rows[0].No--;
        VictimStorage.Restore(old,parts);
        old.Reports.Last().Rows[0].OtherVictims[0].Kills=Int32.MaxValue;
        refused=false;
        try{VictimStorage.Pack(old);}catch(InvalidDataException){refused=true;}
        Check(refused,"over-counted kills rejected");

        var roster=TroopRoster.CreateDummyTroopRoster();
        var troop=BattleObject<CharacterObject>();
        roster.AddToCounts(troop,1,false,0,75,true);
        bool uncertain;
        Check(Commission.Run(b,regular,regular.Kind,51,"正月初一",new SoldierStack(roster,troop),
            new SimulatedRecruit(),out uncertain)==null && !uncertain,"promote a credited soldier");
        Career.First(regular,"正月初一",false,52,false,false,true,true);
        for(int i=0;i<5;i++)
        {
            var l=new BattleLedger(b,85+i);
            l.HeroAction(regular,true,false,militia);
            l.HeroAction(regular,true,true,new EliteKill{Id="militia"+i,Tier=1,Name="郡兵"});
            l.Commit(new Roll{Day=52+i},"正月","宛城 · 守城战");
        }
        b=ViaSave(b);
        vm=new RosterVM(b,59,"今日","陈昭",x=>{},(k,n)=>"");
        vm.Sections[7].ExecuteChoose();vm.ExecuteRecord();vm.Card.ExecuteKillDetails();
        Check(vm.KillTypes && vm.KillAmount=="共 36 杀" && vm.MorePages && vm.VictimRows[0].Count=="15",
            "commission lifetime kills, paginated");
        vm.VictimRows[0].ExecuteChoose();vm.ExecuteDetailNext();
        Check(vm.VictimRows.Count==2 && vm.KillFights && vm.PriorPages,"fight pagination");
        vm.VictimRows[1].ExecuteChoose();vm.ExecuteReturnFromReport();
        Check(vm.KillFights && vm.PriorPages && vm.VictimRows.Count==2,"return to the same fight page");
        vm.ExecuteBack();vm.ExecuteDetailNext();
        Check(vm.VictimRows.Count==4 && vm.PriorPages,"same labels with different unit IDs");
        vm.VictimRows[1].ExecuteChoose();vm.ExecuteBack();
        Check(vm.KillTypes && vm.PriorPages && vm.VictimRows.Count==4,"return to same page");
        vm.ExecuteBack();Check(vm.Dossier,"return to dossier");
        vm.OnFinalize();
    }
}
