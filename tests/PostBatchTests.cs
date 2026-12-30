using System;
using System.Linq;
using System.IO;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckPostBatches(UnitKind a,UnitKind b)
    {
        var book=new Book(32004);
        var empty=Stock(a,0);
        book.Reconcile(RecallStock(a,12,2,b,5));
        book.Reconcile(RecallStock(a,12,2,b,5),Move("洛阳",empty,empty));
        Check(book.LastPosting==0 && PostBatchStorage.Pack(book).Length==0,"no batch for no-op");
        book.Reconcile(RecallStock(a,7,1,b,2),Move("洛阳",empty,RecallStock(a,5,1,b,3)));
        var site="id洛阳";
        var g=book.Posts[site];
        var one=g[0].Posting;
        Check(one.Count==8 && one.Id==1 && one.From=="主队" && g.All(p=>p.Posting==one &&
            p.History.Last().Contains("第1批")),"one receipt covers healthy, wounded and different kinds");
        book.Reconcile(RecallStock(a,4,1,b,2),Move("洛阳",RecallStock(a,5,1,b,3),RecallStock(a,8,1,b,3)));
        Check(book.LastPosting==2 && g.Count(p=>p.Posting!=one)==3 && g.Last().Posting.Count==3,
            "two identical dates at one site are distinct");
        var recalled=g.First(p=>p.Kind==b.Id);
        recalled.DueHour=1222;
        var assigned=g.Last();
        book.GiveOrders(Plan31(new[]{assigned}),"今天");
        Check(assigned.OnMarch,"separate dispatch pending");
        var saved=ViaSave(book);
        var post=saved.Posts[site];
        Check(saved.LastPosting==2 && post.Count(p=>p.Posting.Id==1)==8 &&
            post.Select(x=>x.Posting).Distinct().Count()==2 &&
            saved.All[recalled.No-1].Ordered && saved.All[assigned.No-1].OnMarch,
            "batch identity preserved independently of both order types");
        var original=saved.All[recalled.No-1];
        Check(!saved.TryArrive(original,1234,"翌日",p=>"满员") && original.Posting.Id==1,"delayed recall stays in posting");
        Check(saved.TryArrive(original,1234,"翌日",p=>null) && original.Posting==null &&
            post.Count(p=>p.Posting.Id==1)==7 && post.First(p=>p.Posting.Id==1).Posting.Count==8,
            "original count retained after partial return");
        var legacy=Storage.Unpack(Storage.Pack(saved));
        PostBatchStorage.Load(new MemoryStore(),legacy);
        Check(legacy.LastPosting==2 && legacy.Posts[site].All(p=>p.Posting==null),
            "older re-save preserves serial floor via history but creates no assumed group");
        var block=PostBatchStorage.Pack(saved);
        var wrong=Storage.Unpack(Storage.Pack(saved));
        wrong.Posts[site].Last().Name="另一个人";
        bool refused=false;
        try{PostBatchStorage.Restore(wrong,block);}catch(InvalidDataException){refused=true;}
        Check(refused && wrong.LastPosting==0 && wrong.All.All(p=>p.Posting==null),"stale link cannot partly attach");
        var test=Storage.Unpack(Storage.Pack(saved));
        refused=false;
        try{PostBatchStorage.Restore(test,new[]{block[0].Substring(0,12)});}catch{refused=true;}
        Check(refused && test.All.All(p=>p.Posting==null),"truncated postings cannot change the roster");

        var again=new Book(32006);
        again.Reconcile(Stock(a,1));
        for(int i=1;i<=12;i++)
        {
            again.Reconcile(Stock(a,0),Move("陈留",Stock(a,0),Stock(a,1)));
            Check(again.All[0].Posting.Id==i,"new posting after return on same day");
            again.Reconcile(Stock(a,1),Move("陈留",Stock(a,1),Stock(a,0)));
            Check(again.All[0].Posting==null && again.Posts.Count==0 && again.All.Count==1,"native withdrawal releases posting");
            if(i==6)again=ViaSave(again);
        }
        Check(again.All[0].History.Any(h=>h.Contains("第1批")) &&
            again.All[0].History.Any(h=>h.Contains("第12批")),"service history retains former posting IDs");
        var watch=Sent311(a,7);
        var gift=Fort311();gift.AfterField=Stock(a,3);gift.AfterPost=Stock(a,4);gift.Receipt(Stock(a,4));
        Check(watch.FollowGarrison(gift,empty)==4 && watch.FollowGarrison(gift,empty)==0 &&
            watch.Posts[site].All(p=>p.Posting.Id==1 && p.Posting.From=="赵云所部") && watch.LastPosting==1,
            "field donation registered only once");
        var merge=Fort311();merge.Disband=true;merge.BeforeField=Stock(a,3);merge.AfterField=empty;
        merge.BeforePost=Stock(a,4);merge.AfterPost=Stock(a,7);
        Check(watch.FollowGarrison(merge,empty)==3 && watch.Posts[site].Count(p=>p.Posting.Id==2)==3,
            "disbanding into same post is a new batch");
        var withdraw=Fort311(true);withdraw.BeforeField=empty;withdraw.AfterField=Stock(a,2);
        withdraw.BeforePost=Stock(a,7);withdraw.AfterPost=Stock(a,5);
        Check(watch.FollowGarrison(withdraw,empty)==2 && watch.Columns["col"].All(p=>p.Posting==null),
            "another field withdrawal cannot still recall from the garrison");
        watch.ReassignPost(site,"owner","enemy",empty,empty,false,false);
        Check(watch.All.All(p=>p.Posting==null),"conquest clears current posting");

        var many=new Book(32009);many.Reconcile(Stock(a,2400));
        many.Reconcile(empty,Move("洛阳",empty,Stock(a,2400)));
        Check(PostBatchStorage.Pack(many).Length>1,"multiple posting chunks");
        var back=ViaSave(many);
        Check(back.Posts[site].Select(x=>x.Posting).Distinct().Single().Count==2400,"large posting keeps one key on load");
    }
}
