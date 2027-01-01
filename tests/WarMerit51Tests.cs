using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckWarMerit51()
    {
        var plain=new WarReport{Own=true,Title="樊城附近 · 野战进击 · 战败"};
        int[] value={1,1,2,3,5,8,11,15,15,15,15,15};
        for(int i=0;i<value.Length;i++)
        {
            var row=new WarRow{No=1,Fought=true,Kills=1,Estimated=1};
            var v=new EliteKill{Id="type"+i,Name="骑兵",Tier=i,Kills=1,Estimated=1};
            if(i>=6)row.Elites.Add(v);else row.OtherVictims=new List<EliteKill>{v};
            Check(WarMerit51.Score(plain,row).Points==value[i]*2,"merit per tier "+i);
        }
        var unranked=new WarRow{No=1,Fought=true,Kills=2,OtherVictims=new List<EliteKill>{new EliteKill{Tier=0,Kills=1}}};
        var basic=WarMerit51.Score(plain,unranked);
        Check(basic.Points==2 && basic.Breakdown.Any(x=>x.Key=="0 阶 × 1") &&
            basic.Breakdown.Any(x=>x.Key=="未详 × 1"),"recorded tier zero and unknown are distinct, each worth one");
        var duel=new WarRow{No=1,Fought=true,Officers=new[]{"张辽"}};
        Check(WarMerit51.Score(plain,duel).Points==50,"nonlethal hero defeat");
        duel.Kills=1;
        Check(WarMerit51.Score(plain,duel).Points==50,"old officer record consumes unidentified kill");
        duel.Elites.Add(new EliteKill{Tier=7,Kills=1});
        Check(WarMerit51.Score(plain,duel).Points==65,"known regular kill plus nonlethal victory");
        duel.Kills=2;
        duel.OtherVictims=new List<EliteKill>{new EliteKill{Id="zhang",Tier=-1,Kills=1}};
        Check(WarMerit51.Score(plain,duel).Points==65,"two sources describe one general");
        duel.Officers=new[]{"张辽","徐晃"};
        Check(WarMerit51.Score(plain,duel).Points==120,"two named heroes credited once with multiple-hero merit");
        duel.Officers=new[]{"张辽"};
        duel.OtherVictims.Add(new EliteKill{Id="xu",Tier=-1,Kills=1});duel.Kills=3;
        Check(WarMerit51.Score(plain,duel).Points==120,"larger distinct hero victim ledger counted once");
        var repeated=new WarRow{No=2,Fought=true,Officers=new[]{"张辽","张辽"," 张辽 "}};
        Check(WarMerit51.Score(plain,repeated).Points==50,"duplicate names are one takedown");
        repeated.Kills=3;
        repeated.OtherVictims=new List<EliteKill>{
            new EliteKill{Id="a",Name="张辽",Tier=-1,Kills=2},
            new EliteKill{Id="a",Name="张文远",Tier=-1,Kills=1}};
        Check(WarMerit51.Score(plain,repeated).Points==50,"same id and repeated death never earn extra merit");
        repeated.Officers=new[]{"徐晃"};
        Check(WarMerit51.Score(plain,repeated).Points==105,"different named officer and hero do not overlap");
        repeated.Officers=new[]{"张辽"};
        repeated.OtherVictims[1].Id="b";repeated.OtherVictims[1].Name="张辽";
        Check(WarMerit51.Score(plain,repeated).Points==105,"two different hero ids sharing one name");
        var fight=new WarReport{Own=true,Title="樊城 · 攻城战 · 对阵关羽 · 胜利",
            Name43="我方撤退",Decision43=2,Field=new FieldRecord{Ours=100,Enemy=100}};
        var soldier=new WarRow{No=1,Fought=true};
        int[] enemy={-1,100,101,149,150,199,200,299,300,Int32.MaxValue};
        int[] bonus={0,0,1,1,3,3,5,5,8,8};
        for(int i=0;i<enemy.Length;i++)
        {
            fight.Field.Enemy=enemy[i];
            Check(WarMerit51.Score(fight,soldier).Points==4+bonus[i],"real deployment and odds "+enemy[i]);
        }
        fight.Field.Ours=0;
        Check(WarMerit51.Score(fight,soldier).Points==4,"unknown odds cannot earn advantage");
        fight.Field.Ours=100;fight.Field.Enemy=300;
        soldier.Fought=false;
        Check(WarMerit51.Score(fight,soldier).Points==0,"a spectator earns no points");
        soldier.Estimated=2;soldier.Wounded=true;
        Check(WarMerit51.Score(fight,soldier).Points==2,"assigned kills get base only without participation");
        soldier.Fought=true;soldier.Inferred=true;
        Check(WarMerit51.Score(fight,soldier).Points==2,"inferred casualty cannot earn deployment points");
        soldier.Inferred=false;
        Check(WarMerit51.Score(fight,soldier).Points==16,"wounded and killed in same battle");
        fight.Title="樊城 · 守城 · 我方撤退";fight.Name43="大胜 · 攻城 · 胜利";
        Check(WarMerit51.Score(fight,soldier).Points==6,"renaming a defeat cannot turn it into victory");

        var book=new Book(510);
        var p=new Person{No=1,Name="吕阳",Kind="horse",Kills=4};
        var q=new Person{No=2,Name="刘平",Kind="horse"};
        book.Register(p);book.Register(q);
        for(int i=0;i<6;i++)
        {
            var report=new WarReport{Own=true,Title=i==3?"樊城 · 守城战 · 胜利":"野战进击",
                Field=new FieldRecord{Ours=100,Enemy=300}};
            if(i==2){p.Exit=Commission.Granted;p.Career=new Career{Before=p.Kills};}
            var row=new WarRow{No=1,Fought=i!=1,Kills=i==1?0:i==4?10:11,Away=i>1};
            if(i==3){row.Officers=new[]{"关羽","张飞"};row.Wounded=true;}
            row.Credit(p,false);report.Rows.Add(row);report.Rows.Add(new WarRow{No=2});
            book.Reports.Add(report);
        }
        var awards=book.Awards51(p).ToList();
        // 11 + reserve + 11 + (2 heroes, 9 ordinary, 20 capped extra) + 10 + 11.
        Check(book.BattleMerits51(book.Reports[3])[1]==129 && book.BattleMerits51(book.Reports[5])[1]==11,
            "streak spans reserve and commission, stops at ten, bonuses capped");
        Check(awards.Count==6 && awards[0].Report==book.Reports[5] && awards.Last().Report==null &&
            awards.Last().Points==4 && awards.All(a=>a.Breakdown.Sum(x=>x.Value)==a.Points &&
                a.Breakdown.All(x=>x.Key.Length<=20 && x.Value>0)),"military ledger order and exact sum");
        var ranking=book.Merits51();
        Check(ranking[p.No]==176 && ranking[p.No]==awards.Sum(a=>a.Points) && ranking[q.No]==0 &&
            !book.Awards51(q).Any() && book.Merits51()[1]==176,"all three views agree without repeated credit");
        var huge=new WarRow{No=1,Kills=Int32.MaxValue};
        huge.Elites.Add(new EliteKill{Tier=Int32.MaxValue,Kills=Int32.MaxValue});
        Check(WarMerit51.Score(plain,huge).Points==15L*Int32.MaxValue,"foreign tier respects cap and ranking exceeds a signed 32-bit total");
    }
}
