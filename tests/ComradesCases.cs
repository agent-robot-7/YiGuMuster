using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static string ReadTablet27(List<string> pages)
    {
        Check(pages.Count>0 && pages.All(s=>s.Trim().Length!=0 && s.Split('\n').Length<=13 &&
            s.Split('\n').All(line=>line.Length<=23 && (line.Length==0 ||
            (!Char.IsLowSurrogate(line[0])&&!Char.IsHighSurrogate(line[line.Length-1]))))),
            "regular text panel bounds, no split surrogate");
        return String.Concat(pages).Replace("\n","");
    }

    private static void CheckComrades27(UnitKind a,UnitKind b)
    {
        var book=new Book(573);
        var start=Stock(a,12);
        var group=start.Get(a);
        for(int i=0;i<10;i++)group.Received.Add("酒馆招募 · 洛阳");
        book.Reconcile(start);
        var p=book.All[0];
        var partner=book.All[1];
        var regular=book.All[2];
        var reserve=book.All[3];
        var departed=book.All[4];
        var estimated=book.All[5];
        var elder=book.All[6];
        var unknown=book.All[7];
        var far=book.All[8];
        var defector=book.All[9];
        Check(book.ComradeCohort(book.All[11]).Count==0 && book.ComradeCohort(p).Count==10 &&
            ReadTablet27(book.ComradePages(book.All[10])).Contains("来源不详"),"exact source and no fabricated cohort at first census");
        Check(book.Comrades(p).Count==0 && book.Fallen("").Count==0 &&
            ReadTablet27(book.ShrinePages("")).Contains("尚无人阵亡"),"empty shrine before losses");
        var action=new BattleLedger(book,10);
        action.Accompany(p);action.Accompany(partner);
        action.Commit(new Roll{Day=45},"十七","同行无出战");
        var older=new WarReport{Day=46,Date="十八",Title="襄阳 · 迎击敌袭",Own=true};
        older.Rows.Add(new WarRow{No=p.No,Fought=true,Unit=a.Label});
        older.Rows.Add(new WarRow{No=partner.No,Fought=true,Unit=a.Label});
        older.Rows.Add(new WarRow{No=regular.No,Fought=true,Unit=a.Label});
        older.Rows.Add(new WarRow{No=reserve.No,Estimated=1,Unit=a.Label});
        older.Rows.Add(new WarRow{No=far.No,Fought=true,Wounded=true,Inferred=true,Away=true,Unit=a.Label});
        book.Reports.Add(older);
        var elsewhere=new WarReport{Day=47,Date="十九",Title="未亲历"};
        elsewhere.Rows.Add(new WarRow{No=p.No,Estimated=3});
        elsewhere.Rows.Add(new WarRow{No=partner.No,Fought=true});
        book.Reports.Add(elsewhere);

        // The same service number first fought as a regular, then as a companion.
        foreach(var soldier in new[]{partner,elder,unknown,defector})
        {
            book.Members(soldier.Kind).Remove(soldier);
            soldier.Exit=Commission.Granted;soldier.LeftDay=47;
            Career.First(soldier,"十九",false,21,false,false,true,true);
        }
        partner.Career.Died(partner,"二十",48,"阵亡");
        elder.Career.Died(elder,"廿一",49,"寿终");
        unknown.Career.Died(unknown,"廿一",49,"已故（核对时发现）");
        defector.Career.Died(defector,"廿一",49,"被处决");
        var latest=new WarReport{Day=48,Date="二十",Title="虎牢关 · 守城战 · 对阵吕布 · 胜利",Own=true};
        latest.Rows.Add(new WarRow{No=p.No,Fought=true,Unit=a.Label});
        latest.Rows.Add(new WarRow{No=partner.No,Fought=true,Dead=true,Unit=a.Label,Kills=5,Estimated=2});
        latest.Rows.Add(new WarRow{No=estimated.No,Dead=true,Inferred=true,Unit=a.Label});
        latest.Rows.Add(new WarRow{No=departed.No,Dead=true,Unit=a.Label});
        book.Reports.Add(latest);
        foreach(var soldier in new[]{estimated,departed,regular,far})book.Members(soldier.Kind).Remove(soldier);
        estimated.Exit="阵亡";estimated.LeftDay=48;
        estimated.Note("二十","阵亡 · "+latest.Title+" · "+a.Label);
        departed.Exit="离队";departed.LeftDay=49;departed.Note("廿一","离队");
        regular.Exit="阵亡";regular.LeftDay=49;
        regular.Note("廿一","阵亡 · "+regular.Unit);
        regular.Note("廿二","备注 · 阵亡 · 假战场 · "+regular.Unit);
        far.Post="LY";far.PostName="洛阳";
        book.Posts.Add("LY",new List<Person>{far});
        partner.CustomTitle="虎牢卫士";latest.Rows.Single(row=>row.No==partner.No).Credit(partner,false);partner.CombatCount=2;
        partner.Memo="魂归故里";partner.Unit=b.Label;
        var mates=book.Comrades(p);
        Check(mates.Select(x=>x.Person.No).SequenceEqual(new[]{partner.No,regular.No,far.No}) &&
             mates[0].Count==2 && mates[0].First==older && mates[0].Last==latest &&
             mates[1].Count==1 && mates.Last().Status.Contains("洛阳"),"rank, career continuity, zero-kill participation and casualty evidence");
        Check(mates[0].Status.Contains("同伴阵亡") && book.Comrades(partner).Single(x=>x.Person==p).Count==2 &&
             book.Comrades(reserve).Count==0 && book.Comrades(estimated).Count==0,"exclude estimates, accompaniment and inferred deaths alone");
        Check(!book.Comrades(new Person{No=p.No}).Any() &&
             !book.Comrades(p).Any(x=>x.Person==p),"stale or self matches rejected");
        string pair=ReadTablet27(book.ComradeHistory(p,partner));
        Check(pair.Contains("7 杀") && !pair.Contains("估算") && !pair.Contains("未亲历") &&
              pair.IndexOf("虎牢关")<pair.IndexOf("襄阳"),"double-entry report proof in reverse order");
        Check(ReadTablet27(book.ComradeHistory(p,far)).Contains("推定负伤") &&
            ReadTablet27(book.ComradeHistory(p,far)).Contains("别部"),"uncertain outcome, proven participation");
        Check(ReadTablet27(book.ComradePages(p,mates)).Contains("同场参战 3 人") &&
            book.ComradeCohort(p).Contains(partner),"same admission survives promotion");
        Check(book.Fallen("").Select(x=>x.No).SequenceEqual(new[]{regular.No,partner.No,estimated.No}) &&
              book.Fallen("#0002").Single()==partner && book.Fallen("虎牢卫士").Single()==partner &&
              book.Fallen("虎牢关").Count==2 && book.Fallen("离队").Count==0,"only final combat deaths, exact serial and site lookup");
        string memorial=ReadTablet27(book.MemorialPages(partner));
        Check(memorial.Contains("虎牢卫士") && memorial.Contains("虎牢关") && memorial.Contains("册封同伴") &&
              memorial.Contains("魂归故里") && memorial.Contains("二十 阵亡") && memorial.Contains(a.Label) &&
              memorial.Contains("斩敌 7") && !memorial.Contains("估算") && !memorial.Contains("未录"),"commissioned hero, battle fate, title, epitaph and old troop");
        string partial=ReadTablet27(book.MemorialPages(regular));
        Check(partial.Contains("未能核对阵亡地点") && partial.Contains("襄阳") &&
              !partial.Contains("假战场"),"last battle does not establish cause or place");
        Check(ReadTablet27(book.MemorialPages(estimated)).Contains("按兵种伤亡推定") &&
              ReadTablet27(book.MemorialPages(estimated)).Contains("无可核对的参战记录"),"do not upgrade casualty inference");
        Check(ReadTablet27(book.ShrinePages("")).Contains("阵亡 3 人") &&
              ReadTablet27(book.ShrinePages("#0070")).Contains("未查到"),"shrine overview and empty search");
        var saved=ViaSave(book);
        Check(ReadTablet27(saved.MemorialPages(saved.All[1]))==memorial &&
             ReadTablet27(saved.ComradeHistory(saved.All[0],saved.All[1]))==pair &&
             saved.Comrades(saved.All[0]).First().Count==2,"recomputed from saved immutable report rows");
        var legacy=Storage.Unpack(new[]{Fixture241});
        Check(legacy.All.All(q=>legacy.Comrades(q).Count==0),"no matching by similar narrative in legacy histories");
        var old=new Book(9);
        old.Reconcile(Stock(a,1));
        var lone=old.All[0];lone.Exit="阵亡";lone.LeftDay=42;
        lone.Note("初八","参战 · 江陵 · 守城战");
        lone.Note("初八","阵亡 · 江陵 · 守城战 · "+lone.Unit);
        Check(ReadTablet27(old.MemorialPages(lone)).Contains("江陵 · 守城战"),"legacy death note fallback");
        var bulk=new Book(57);
        var regiment=Stock(b,700);
        var report=new WarReport{Day=50,Date="廿二",Title=new string('张',22)+"\ud840\udc00"+new string('骑',180)};
        for(int i=1;i<=700;i++)
        {
            regiment.Get(b).Received.Add("村庄招募 · 蓟");
            report.Rows.Add(new WarRow{No=i,Fought=true,Unit=b.Label});
        }
        bulk.Reconcile(regiment);
        bulk.Reports.Add(report);
        Check(bulk.Comrades(bulk.All[0]).Count==699 && ReadTablet27(bulk.ComradePages(bulk.All[0])).Contains("0700") &&
            ReadTablet27(bulk.ComradeHistory(bulk.All[0],bulk.All[1])).Contains(report.Title),"dense battle pages, long names and distant ranks");
        Console.WriteLine("PASS comrades and shrine: verified participation, career and garrison, unknown fates, estimates, migration and pages.");
    }
}
