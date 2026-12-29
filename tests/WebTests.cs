using System;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckWeb()
    {
        var book=new Book(32);
        var p=new Person {No=1,Name="姜侯",Kind="spear",Unit="甲士",Initial="乡勇",Joined="春",
            Favorite=true,Squad=true,Founder=true,Memo="甲</script>\n\"乙",Peak=16,Kills=24,
            JoinedDay=2,CombatCount=4,Wounds=2,Defenses=3,Streak=1,CustomTitle="虎卫</script>"};
        p.Elites.Add(new EliteKill {Id="tiger",Name="虎豹骑",Tier=6,Kills=3,Estimated=1});
        book.All.Add(p);
        var report=new WarReport {Title="虎牢关 · 守城",Date="冬",Own=true,Year=195,Day=6,Dead=3,Wounded=4};
        report.Rows.Add(new WarRow {No=1,Unit="乡勇",Kills=16,Estimated=0,Fought=true,First=true,Recommended=true});
        report.Rows.Add(new WarRow {No=2,Unit="弓手",Wounded=true,Inferred=true,Away=true});
        book.Reports.Add(report);
        var next=new WarReport {Title="野战",Own=true,Year=196};
        next.Rows.Add(new WarRow {No=1,Unit="甲士",Kills=8,Estimated=1,Fought=true});
        next.Rows[0].Elites.Add(new EliteKill {Id="tiger",Name="虎豹骑",Tier=6,Kills=2,Estimated=1});
        next.Rows[0].Elites.Add(new EliteKill {Id="guard",Name="弓手<&>",Tier=7,Kills=1});
        p.Elites.Add(next.Rows[0].Elites[1]);
        book.Reports.Add(next);
        book.Reports.Add(new WarReport {Title="旧军报",EliteKnown=false});
        string page=Report.Render(book,"我军","次年春",7,false);
        Check(page.Contains("\"memo\":\"甲\\u003c/script\\u003e\\u000a\\\"乙\"")&&!page.Contains("甲</script>"),"web notes stay plain text");
        Check(page.Contains("\"combat\":4") && page.Contains("\"peak\":16") && page.Contains("\"favorite\":true") &&
              page.Contains("\"squad\":true") && page.Contains("\"wounds\":2") && page.Contains("开国元勋"),"web medals and career");
        Check(page.Contains("\"year\":195,\"own\":true,\"dead\":3,\"wounded\":4") &&
              page.Contains("[1,\"乡勇\",16,0,25]") && page.Contains("[2,\"弓手\",0,0,100]"),"web war snapshot and status flags");
        Check(page.Contains("id=\"chronicle\"")&&page.Contains("id=\"army\"")&&page.Contains("id=\"trend\""),"web pages bundled");
        Check(page.Contains("\"customTitle\":\"虎卫\\u003c/script\\u003e\"") && !page.Contains("虎卫</script>"),"web user title quoted");
        Check(page.Contains("\"elites\":[[\"tiger\",\"虎豹骑\",6,3,1],") &&
              page.Contains("[1,\"甲士\",8,1,1,[[\"tiger\",\"虎豹骑\",6,2,1],[\"guard\",\"弓手\\u003c\\u0026\\u003e\",7,1,0]]]"),
              "web career and battle elite counts remain distinct");
        Check(page.Contains("\"eliteKnown\":true") && page.Contains("\"eliteKnown\":false") &&
              page.Contains("id=\"byWar\"") && page.Contains("id=\"armyElite\""),"web charts and prior battle coverage");
        Check(Report.Render(new Book(1),"","",0,true).Contains("\"people\":[],\"reports\":[]"),"empty web export");
    }
}
