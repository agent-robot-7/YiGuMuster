using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static MemoryStore SaveLevyBlock55(Book b)
    {
        var data=new MemoryStore{IsSaving=true};
        LevyStorage55.Save(data,b);
        data.IsSaving=false;return data;
    }
    private static Book LevyStorageBook55(int seed=555)
    {
        var b=new Book(seed);
        b.Corps.Add(new CorpsUnit{Name="同甘营",ChiefId="chief"});
        for(int i=1;i<=7;i++)b.All.Add(new Person{No=i});
        return b;
    }
    private static Book LevyStorageOrder55()
    {
        var b=LevyStorageBook55();
        var s=b.Mail53.Levy;
        s.Next=18;s.Filled.Add(7);
        var o=new Levy55{Batch=17,Camp=0,Count=3,Budget=99999999,Days=90,Until=8040,Next=7901,
            Pending=42,Cursor=1,Handed=1,Hold=7841,Temporary=true,Back=true,Roving=true,Similar=true,Refill=true,
            Chief="chief",ChiefName="吕阳",Name="同甘营",Party="p1",Site="town",Place="新野",Kind="guard",
            Unit="西凉重骑",Note="奉令回师",Guards={1,2},Gaps={3,4,5},Waiting={2},Route={"town","village"}};
        s.Orders.Add(o);o.Record(s,6,450);
        return b;
    }
    internal static void CheckLevyStorage55()
    {
        const string key=LevyStorage55.Prefix;
        var blank=LevyStorageBook55();
        var old=new MemoryStore();
        old.Values["yg_muster_field_54_count"]=1;
        LevyStorage55.Load(old,blank);
        Check(!blank.Mail53.Levy.Locked && blank.Mail53.Levy.Next==1 &&
            blank.Mail53.Levy.Orders.Count==0 && blank.Mail53.Levy.Filled.Count==0 &&
            (int)SaveLevyBlock55(blank).Values[key+"count"]==0,"pre-levy save starts with no orders or invented gaps");
        var source=LevyStorageOrder55();
        var data=SaveLevyBlock55(source);
        Check(data.Values.Keys.All(k=>k.StartsWith(key,StringComparison.Ordinal)) && (int)data.Values[key+"count"]==1 &&
            (int)data.Values[key+"frozen"]==0,"levy writes a separate optional block");
        var b=LevyStorageBook55();LevyStorage55.Load(data,b);
        var s=b.Mail53.Levy;
        Check(!s.Locked && s.Next==18 && s.Filled.SetEquals(new[]{3,7}) && s.Orders.Count==1 &&
            b.All.Count==7 && b.Mail53.Letters.Count==0,"levy load restores receipts without replay");
        var o=s.Orders.Single();
        Check(o.Batch==17 && o.Camp==0 && o.Count==3 && o.Budget==99999999 && o.Spent==450 &&
            o.Days==90 && o.Until==8040 && o.Next==7901 && o.Pending==42 && o.Cursor==1 && o.Handed==1 && o.Hold==7841 &&
            o.Temporary && o.Back && o.Roving && o.Similar && o.Refill && o.Party=="p1" && o.Chief=="chief" &&
            o.ChiefName=="吕阳" && o.Name=="同甘营" && o.Site=="town" && o.Place=="新野" && o.Kind=="guard" &&
            o.Unit=="西凉重骑" && o.Note=="奉令回师" && o.Guards.SequenceEqual(new[]{1,2}) &&
            o.Hired.SequenceEqual(new[]{6}) && o.Waiting.SequenceEqual(new[]{2,6}) &&
            o.Gaps.SequenceEqual(new[]{3,4,5}) && o.Route.SequenceEqual(new[]{"town","village"}),
            "levy preserves location, orders, roster identities, payments and partial deliveries");
        Check(Object.Equals(SaveLevyBlock55(b).Values[key+"0"],data.Values[key+"0"]),
            "levy block byte stable after round trip");
        s.Orders.Clear();
        var complete=LevyStorageBook55();LevyStorage55.Load(SaveLevyBlock55(b),complete);
        Check(!complete.Mail53.Levy.Locked && complete.Mail53.Levy.Next==18 &&
            complete.Mail53.Levy.Filled.SetEquals(new[]{3,7}) && complete.Mail53.Levy.Orders.Count==0,
            "completed orders retain sequence and filled vacancies");
        var wrong=LevyStorageBook55(556);LevyStorage55.Load(data,wrong);
        Check(wrong.Mail53.Levy.Locked && !wrong.Mail53.Locked && !wrong.Lock40,
            "levy rejects foreign roster without freezing other systems");
        var lost=LevyStorageBook55();lost.All.RemoveAt(6);
        LevyStorage55.Load(data,lost);
        Check(lost.Mail53.Levy.Locked && lost.Mail53.Levy.Orders.Count==0,"levy rejects missing historical soldier");
        var frozen=LevyStorageBook55();frozen.Mail53.Locked=true;
        LevyStorage55.Load(data,frozen);
        var kept=SaveLevyBlock55(frozen);
        Check(frozen.Mail53.Levy.Locked && frozen.Mail53.Levy.Orders.Count==0 &&
            Object.Equals(kept.Values[key+"0"],data.Values[key+"0"]) && (int)kept.Values[key+"frozen"]==1,
            "frozen inbox cannot silently resume levy");
        LevyStorage55.Load(kept,blank);
        Check(blank.Mail53.Levy.Locked && !blank.Mail53.Locked,"frozen orders stay frozen even with a valid inbox");

        var many=LevyStorageOrder55();
        many.Mail53.Levy.Orders[0].Note=new string('令',8000);
        var chunks=SaveLevyBlock55(many);
        Check((int)chunks.Values[key+"count"]>=3 && chunks.Values.Values.OfType<string>().All(x=>x.Length<=Storage.Size),
            "levy uses bounded chunks");
        var copy=LevyStorageBook55();LevyStorage55.Load(chunks,copy);
        Check(!copy.Mail53.Levy.Locked && copy.Mail53.Levy.Orders.Single().Note.Length==8000,
            "multi-chunk levy loads atomically");
        string piece=(string)chunks.Values[key+"1"];
        chunks.Values[key+"1"]=(piece[0]=='A'?"B":"A")+piece.Substring(1);
        LevyStorage55.Load(chunks,copy);
        var archived=SaveLevyBlock55(copy);
        Check(copy.Mail53.Levy.Locked && copy.Mail53.Levy.Orders.Count==0 &&
            chunks.Values.All(x=>x.Key==key+"frozen" || Object.Equals(archived.Values[x.Key],x.Value)),
            "damaged levy retained without partial application");
        chunks.Values.Remove(key+"1");LevyStorage55.Load(chunks,copy);
        Check(copy.Mail53.Levy.Locked && Object.Equals(chunks.Values[key+"2"],SaveLevyBlock55(copy).Values[key+"2"]),
            "missing middle chunk retains intact tail");
        foreach(var invalid in new Action<Levy55>[]{
            x=>x.Count=501,x=>x.Camp=1,x=>x.Batch=18,x=>x.Budget=100000000,x=>x.Days=91,
            x=>x.Cursor=x.Route.Count,x=>x.Waiting.Add(5),x=>x.Hired.Add(6),x=>x.Spent=x.Budget+1,
            x=>x.Route.Add("town"),x=>x.Gaps.Clear(),x=>x.Gaps.Reverse(),x=>x.Handed=5,x=>x.Site=""})
        {
            var bad=LevyStorageOrder55();invalid(bad.Mail53.Levy.Orders.Single());
            Check((int)SaveLevyBlock55(bad).Values[key+"frozen"]==1 && bad.Mail53.Levy.Locked &&
                !bad.Mail53.Locked && !bad.Lock40,"out-of-range or inconsistent levy is sealed");
        }
    }
}
