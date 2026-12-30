using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Transfer ToColumn(Roll from,Roll to,string id="col")
    {
        return new Transfer{Column=true,Id=id,Name="赵云所部",Owner="zhao",Before=from,After=to};
    }
    private static void CheckColumnService(UnitKind a,UnitKind b)
    {
        var book=new Book(300);
        book.Reconcile(Stock(a,8,1));
        var veteran=book.All.Last();
        veteran.CustomTitle="白马先锋";veteran.Favorite=true;veteran.Kills=9;veteran.Memo="白马故人";
        veteran.Squad=true;
        string source=veteran.Source;
        Check(book.CreateCorps("先登营","今日",book.All)==null,"company prior to detachment");
        book.Reconcile(Stock(a,4),ToColumn(Stock(a,3),Stock(a,7,1)));
        Check(book.Columns["col"].Count==4 && veteran.Detached && !veteran.Squad && !veteran.Ordered &&
            !Commission.Eligible(veteran) && book.Columns["col"].Count(p=>p.Wounded)==1 &&
            book.All.Count==8 && book.Posts.Count==0 && Sound(book),"detachment preserves existing IDs and wounds only");
        book.CheckColumn("col","zhao",Stock(a,50,1),Stock(a,0));
        Check(book.All.Count==8 && book.Columns["col"].Count==4,"independent hires add no records");
        book=ViaSave(book);
        veteran=book.All.Last();
        Check(veteran.Detached && veteran.ColumnLeader=="zhao" && book.CorpsOf(veteran).Name=="先登营" &&
            book.Columns.Single().Value.Contains(veteran) && !book.Orders().Any() && Sound(book),"separate mobile index restored");
        // Withdrawing only our own contingent first, then accepting an unknown recruit.
        book.Reconcile(Stock(a,8,1),ToColumn(Stock(a,50,1),Stock(a,46)));
        Check(book.All.Count==8 && book.Columns.Count==0 && veteran.Active && veteran.Source==source &&
            veteran.Memo=="白马故人" && veteran.CustomTitle=="白马先锋" && veteran.Kills==9 && veteran.Favorite &&
            veteran.History.Last().Contains("从赵云所部调回") && Sound(book),"return original identities and service");
        book.Reconcile(Stock(a,9,1),ToColumn(Stock(a,46),Stock(a,45)));
        var fresh=book.All.Last();
        Check(book.All.Count==9 && fresh.Source=="从赵云所部调入" && fresh.Battles==0 && fresh.TotalKills==0 &&
            fresh.History.Count==1 && Sound(book),"first entry starts at transfer without retroactive credit");
        // Garrison and field assignments may contain the same troop. A native
        // withdrawal must use the ordered garrison identity, not a field soldier.
        book.Reconcile(Stock(a,7,1),Move("洛阳",Stock(a,3),Stock(a,5)));
        var post=book.Posts["id洛阳"].Last();post.DueHour=1250;
        book.Reconcile(Stock(a,5,1),ToColumn(Stock(a,10),Stock(a,12)));
        int no=post.No;
        book=ViaSave(book);
        book.Reconcile(Stock(a,6,1),Move("洛阳",Stock(a,5),Stock(a,4)));
        Check(book.All[no-1].Active && !book.All[no-1].Ordered && !book.Orders().Any() &&
            book.Columns["col"].Count==2 && book.Posts["id洛阳"].Count==1 && Sound(book),"manual garrison transfer cancels order only for matched ID");
        book=ViaSave(book);
        Check(book.All[no-1].Active && !book.Orders().Any() && book.All.Count==9 && Sound(book),
            "manual withdrawal stays final after reload");
        book.Reconcile(Stock(a,9,1),Move("洛阳",Stock(a,4),Stock(a,1)));
        Check(book.Posts.Count==0 && book.All.Count==11 && book.All.Skip(9).All(p=>p.Active &&
            p.Source=="从洛阳驻军调入" && p.Battles==0) && book.Columns["col"].Count==2 && Sound(book),
            "manual garrison withdrawal reuses last veteran then enrolls previously unknown recruits");
        var swap=new Book(301);
        swap.Reconcile(Stock(a,1));
        var same=Stock(a,1);same.Get(a).Captives=1;
        swap.Reconcile(same,ToColumn(Stock(a,0),Stock(a,1)));
        Check(swap.All.Count==2 && swap.All[0].Detached && swap.All[1].Active && swap.All[1].Source.Contains("收编") &&
            Sound(swap),"simultaneous captive recruitment and same-kind transfer");
        var ai=new Book(302);
        ai.Reconcile(Stock(a,3));
        ai.Reconcile(Stock(a,0),ToColumn(Stock(a,2,2),Stock(a,5,2)));
        ai.ColumnUpgrade("col","zhao",a.Id,b,5,3,3,"昨日");
        ai.CheckColumn("col","zhao",RecallStock(a,2,2,b,3),Stock(a,0));
        Check(ai.All.All(p=>p.Detached && p.Kind==b.Id && !p.Wounded && p.History.Last().Contains("晋升")) &&
            Sound(ai),"upgrades exclude AI wounded");
        ai.CheckColumn("col","zhao",Stock(b,3,1),Stock(a,0));
        Check(ai.All.Count(p=>p.Wounded)==1,"field injury");
        ai.CheckColumn("col","zhao",Stock(b,3),Stock(a,0));
        Check(ai.All.All(p=>!p.Wounded) && ai.All.Count(p=>p.History.Last().Contains("伤愈"))==1,"field recovery");
        ai.ColumnCaptured(ai.All[0],50,"今日","enemy","袁绍所部");
        ai=ViaSave(ai);
        Check(ai.All[0].Exit=="被俘" && ai.Held["enemy"].Single()==ai.All[0] && !ai.All[0].Active &&
            ai.Columns["col"].Count==2 && Sound(ai),"confirmed prisoners stored separately");
        ai.CheckPrisoners("enemy",Stock(b,1),Stock(a,0));
        Check(ai.Held.Count==1,"same-kind prisoner still present");
        var uncertain=ViaSave(ai);
        uncertain.ColumnCaptured(uncertain.All[1],50,"今日","enemy","袁绍所部");
        uncertain.CheckPrisoners("enemy",Stock(b,0),Stock(a,0),b.Id);
        Check(uncertain.All.Count(p=>p.History.Last().Contains("脱俘"))==1 && uncertain.Held.Count==0 &&
            uncertain.All.Count(p=>p.Exit=="离队")==2,"one escape signal cannot explain two missing prisoners");
        ai.CheckPrisoners("enemy",Stock(b,0),Stock(a,0),b.Id);
        Check(ai.Held.Count==0 && ai.All[0].History.Last().Contains("脱俘") && !ai.All[0].Active,"escape does not invent a reunion");
        ai.CheckColumn("col","zhao",Stock(b,1),Stock(a,0));
        Check(ai.Columns["col"].Count==1 && ai.All.All(p=>!Book.IsMartyr(p)),"unknown loss not recorded as death");
        ai.CheckColumn("col","other",Stock(b,20),Stock(a,0));
        Check(ai.Columns.Count==0 && ai.All.Count==3 && Sound(ai),"recycled party key cannot inherit old records");
        Console.WriteLine("PASS family transfers, native garrison, AI recruits, promotion, wound, custody and save continuity.");
    }
}
