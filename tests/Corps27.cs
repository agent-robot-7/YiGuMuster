using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CorpsSampleFight(Book book,string title,params WarRow[] rows)
    {
        var report=new WarReport{Title=title,Date="同日",Day=42,Year=206,Own=true};
        foreach(var row in rows)
        {
            var p=book.All[row.No-1];
            row.Unit=p.Unit;
            if(row.Kills>0)row.Elites.Add(new EliteKill{Id="sample_victim",Name="虎豹骑",Tier=7,Kills=1});
            if(row.Estimated>0)row.Elites.Add(new EliteKill{Id="sample_guard",Name="精锐枪兵",Tier=6,Estimated=1});
            foreach(var elite in row.Elites)elite.Accumulate(p.Elites);
            row.Credit(p,false);
            report.Rows.Add(row);
        }
        book.Reports.Add(report);
    }

    private static void CheckCorps27(UnitKind a,UnitKind b)
    {
        var book=new Book(270);
        book.Reconcile(Stock(a,8));
        var men=book.All;
        men[0].Squad=true;men[1].Squad=true;
        CorpsSampleFight(book,"建营前",new WarRow{No=1,Fought=true,Kills=20});
        Check(book.CreateCorps("","今日",men)!=null && book.CreateCorps("不该通过的超长营名","今日",men)!=null &&
            book.CreateCorps("空名","今日",new Person[0])!=null && book.CreateCorps("<标记>","今日",men)!=null &&
            book.CreateCorps("异人","今日",new[]{men[0],new Person{No=2}})!=null &&
            book.Corps.Count==0 && book.CorpsOf(men[0])==null,"corps rejects invalid name, no roster, stale identity");
        Check(book.CreateCorps(" 先登营 ","初一",men.Where(p=>p.Squad))==null && men[0].Squad &&
            book.Corps[0].Name=="先登营","company by selection, native selection left alone");
        var first=book.Corps[0];
        Check(book.CreateCorps("先登营","翌日",new[]{men[2]})!=null &&
            book.CreateCorps("右营","翌日",new[]{men[0],men[1]},true)!=null &&
            book.Corps.Count==1 && book.CorpsOf(men[2])==null,"all occupied founders must leave first");
        Check(book.CreateCorps("右营","翌日",new[]{men[0],men[2],men[2]})==null &&
            book.CorpsOf(men[0])==first && book.Corps[1].Founders==1,"one free founder, duplicate and occupied skipped");
        var second=book.Corps[1];
        Check(book.NameCorps(second,"先登营")!=null && second.Name=="右营" && book.NameCorps(second,"白马营")==null,
            "name must remain unique");
        Check(book.OfficerCorps(first,false,"liao","张辽")==null && book.OfficerCorps(first,true,"liao","张辽")!=null &&
            book.OfficerCorps(second,true,"liao","张辽")!=null && book.OfficerCorps(first,true,"jin","于禁")==null &&
            book.OfficerCorps(second,true,"","无编号")!=null && book.OfficerCorps(first,true,"","")==null,
            "one office per companion across corps");
        CorpsSampleFight(book,"官渡守城",new WarRow{No=1,Fought=true,Kills=4},new WarRow{No=2,Estimated=1},
            new WarRow{No=3,Fought=true,Kills=8});
        var stats=book.CorpsStats(first);
        Check(stats.Battles==1 && stats.Fought==1 && stats.Rows==2 && stats.Kills==4 && stats.Estimated==1 &&
            stats.Elite==1 && stats.EliteEstimated==1 && stats.TotalKills==5 && stats.TotalElite==2 && stats.Actions[0].Best.No==1,
            "credit only assigned numbers since foundation, distinguish reserve and estimates");
        Check(book.EnlistCorps(second,"同日",new[]{men[1],men[3]})==null && book.CorpsOf(men[3])==second &&
            book.CorpsMembers(first).Count==2 && book.CorpsMembers(second).Count==2,"only free recruit joins");
        Check(book.EnlistCorps(second,"同日",new[]{men[1],men[3],men[2]},true)!=null && book.CorpsOf(men[1])==first &&
            book.LeaveCorps(first,"同日",new[]{men[1]})==null && book.EnlistCorps(second,"同日",new[]{men[1]})==null &&
            book.CorpsMembers(second).Count==3 && book.CorpsMembers(first).Count==1 &&
            book.CorpsMembers(first,true).Count==2,"leave before enlistment, previous members recorded");
        CorpsSampleFight(book,"官渡野战",new WarRow{No=1},new WarRow{No=2,Fought=true,Kills=9});
        Check(book.CorpsStats(first).Battles==1 && book.CorpsStats(first).Actions.Count==2 &&
            book.CorpsStats(second).Kills==17,"same-day transfer and no fabricated battle for a reserve");
        Check(book.LeaveCorps(second,"同日",new[]{men[1]})==null && book.EnlistCorps(first,"同日",new[]{men[1]})==null &&
            book.LeaveCorps(first,"同日",new[]{men[1]})==null && book.EnlistCorps(second,"同日",new[]{men[1]})==null &&
            book.LeaveCorps(second,"同日",new[]{men[1]})==null && book.EnlistCorps(first,"同日",new[]{men[1]})==null,
            "multiple explicit departures and returns without a new battle");
        CorpsSampleFight(book,"洛阳救援",new WarRow{No=2,Fought=true,Kills=3,Wounded=true,Inferred=true});
        Check(book.CorpsStats(first).Kills==7 && book.CorpsStats(first).Elite==2 && book.CorpsStats(first).Inferred==1 &&
            book.CorpsStats(second).Kills==17 && book.CorpsMembers(first,true).Count==2,"rejoining never duplicates scores");
        Check(book.LeaveCorps(first,"同日",new[]{men[0],men[3]})!=null && book.CorpsOf(men[0])==first,
            "failed batch departure is atomic");
        // The book changes between snapshots for promotions, commissioning and garrisons.
        var promotion=Stock(a,7);
        promotion.Get(b).Count=1;promotion.Change(a,b,1);
        book.Reconcile(promotion);
        Check(men[0].Kind==b.Id && book.CorpsOf(men[0])==first,"promotion keeps service");
        var officer=men[0];
        book.Active[b.Id].Remove(officer);
        officer.Exit=Commission.Granted;officer.HeroId="87654@old_soldier";officer.Squad=false;officer.LeftDay=42;
        Career.First(officer,"初四",false,20,false,false,true,true);
        Check(book.OfficerCorps(second,false,officer.HeroId,officer.Name)!=null &&
            book.OfficerCorps(first,true,officer.HeroId,officer.Name)==null &&
            book.EnlistCorps(second,"初四",new[]{officer},true)!=null && book.CorpsOf(officer)==first,
            "commissioned founder can serve and cannot be posted twice");
        var posted=men[1];
        book.Active[a.Id].Remove(posted);posted.Squad=false;
        posted.Post="w";posted.PostName="宛";posted.PostOwner="owner";posted.DueHour=4200;book.Posts.Add(posted.Post,new List<Person>{posted});
        CorpsSampleFight(book,"宛城防守",new WarRow{No=1,Fought=true,Kills=3},new WarRow{No=2,Fought=true,Kills=2,Away=true});
        var save=ViaSave(book);
        Check(save.Corps.Count==2 && save.Orders().Count()==1 && save.CorpsOf(save.All[1])==save.Corps[0] &&
            save.Corps[0].DeputyId=="87654@old_soldier" && save.Corps[0].ChiefName=="张辽" &&
            save.CorpsStats(save.Corps[0]).Kills==12 && save.CorpsStats(save.Corps[1]).Kills==17 &&
            save.Corps[0].Date=="初一" && Sound(save),"persist corps, terms, officer slots and pending recall together");
        Check(save.CorpsPages(save.Corps[0],1,"官渡守城").Single().Contains("虎豹骑") &&
            save.CorpsPages(save.Corps[0],2,"元老").Single().Contains(save.All[0].Number) &&
            save.CorpsPages(save.Corps[0]).First().Contains("驻军 1") && save.CorpsPages(save.Corps[0],1,"建营前").Single().Contains("未找到"),
            "query roster and battles, pre-service records never attributed");
        save.All[0].Career.Died(save.All[0],"初五",43,"阵亡");
        Check(save.CorpsOf(save.All[0])==null && save.CorpsPages(save.Corps[0]).First().Contains("阵亡 1") &&
            save.CorpsMembers(save.Corps[0],true).Count==2 && save.CorpsMembers(save.Corps[0]).Count==1,
            "fallen officer remembered, no active slot");
        Check(save.LeaveCorps(save.Corps[1],"初六",save.CorpsMembers(save.Corps[1]))==null &&
            save.CorpsMembers(save.Corps[1]).Count==0 && save.CorpsStats(save.Corps[1]).Kills==17 &&
            save.EnlistCorps(save.Corps[1],"初七",new[]{save.All[5]})==null &&
            save.Corps[1].Founders==1 && save.CorpsMembers(save.Corps[1],true).Count==4,
            "empty regiment retains name, veterans and service");
        CorpsSampleFight(save,new string('战',340)+"尽",new WarRow{No=6,Fought=true,Kills=1});
        for(int tab=0;tab<3;tab++)
            foreach(var page in save.CorpsPages(save.Corps[1],tab))
                Check(page.Length>0 && page.Split('\n').Length<=13 && page.Split('\n').All(line=>line.Length<=23),
                    "corps page within detail bounds");
        var final=ViaSave(save);
        Check(final.CorpsStats(final.Corps[1]).Kills==18 && final.CorpsMembers(final.Corps[1]).Count==1,
            "new generation adds to old totals once");
        var invalid=final.Corps[0].Terms[0];
        invalid.No=final.Corps[1].Terms.Last().No;
        bool rejected=false;
        try{Storage.Unpack(Storage.Pack(final));}catch(InvalidDataException){rejected=true;}
        Check(rejected,"reject double affiliation on load");
        Console.WriteLine("PASS corps creation, exclusive service, commission, garrison, generations, tenure-scoped battle history, save/load.");
    }
}
