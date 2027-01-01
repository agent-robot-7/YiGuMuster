using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static MemoryStore WriteCourier53(Book book)
    {
        var data=new MemoryStore{IsSaving=true};
        CourierStorage53.Save(data,book);
        data.IsSaving=false;
        return data;
    }
    private static void CheckCourierStorage53()
    {
        const string key=CourierStorage53.Prefix;
        var b=new Book(530);
        CourierStorage53.Load(new MemoryStore(),b);
        Check(!b.Lock40 && !b.Mail53.Locked && b.Mail53.Next==1 && b.Mail53.Orders.Count==0 &&
            b.Mail53.Letters.Count==0 && !b.Mail53.Quiet53 && b.Mail53.Scouts.Count==0,
            "5.2 roster has no fabricated military orders or intelligence");
        var order=new FortOrder53{Id="city_a",Name="樊城",Camp="同甘营",Chief="x",Deputy="y",
            Enemy="invader",Relief="helper",ReliefName="赵云所部",Commander="吕阳",Low=true,InBattle=true,
            Policy=3,Mode=2,Serial=18,Started=72,ReliefAt=91,Alarm=2};
        Check(order.Limit==500 && order.Food==7,"new fort defaults");
        order.Limit=910;order.Food=4;
        b.Mail53.Orders.Add(order.Id,order);
        b.Mail53.Orders.Add("city_b",new FortOrder53{Id="city_b",Name=order.Name});
        b.Mail53.Letters.Add(new Letter53{Number=20,Serial=18,Place=order.Id,Name=order.Name,
            From="吕阳",Date="建安七年夏",Subject="请示",Body="可否调兵？",Reply="坚守",
            Kind=12,Hour=83,Own=510,Foes=1301,Grain=-1,Policy=2,Read=true,Closed=true});
        string news="援军将至\n"+new string('兵',12800);
        b.Mail53.Letters.Add(new Letter53{Number=19,Serial=18,Place=order.Id,Body=news});
        b.Mail53.Next=21;
        var save=WriteCourier53(b);
        Check((int)save.Values[key+"count"]>=3 && save.Values.All(x=>x.Key.StartsWith(key) &&
            (x.Value is int || x.Value is string && ((string)x.Value).Length<=Storage.Size)),
            "independent bounded courier chunks");
        var r=new Book(530);CourierStorage53.Load(save,r);
        Check(!r.Mail53.Locked && r.Mail53.Next==21 && r.Mail53.Orders.Count==2 &&
            r.Mail53.Orders["city_b"].Name==order.Name,"fort identities do not rely on names or native objects");
        var o=r.Mail53.Orders["city_a"];
        Check(o.Name=="樊城" && o.Chief=="x" && o.Deputy=="y" && o.Camp=="同甘营" && o.Enemy=="invader" &&
            o.Relief=="helper" && o.ReliefName=="赵云所部" && o.Commander=="吕阳" && o.Low && o.InBattle &&
            o.Policy==3 && o.Mode==2 && o.Serial==18 && o.Started==72 && o.ReliefAt==91 && o.Alarm==2 &&
            o.Limit==910 && o.Food==4,"pending defense decision and relief arrival preserved");
        var letter=r.Mail53.Letters.First();
        Check(letter.Number==20 && letter.Serial==18 && letter.Place=="city_a" && letter.Name=="樊城" &&
            letter.From=="吕阳" && letter.Date=="建安七年夏" && letter.Subject=="请示" && letter.Body=="可否调兵？" &&
            letter.Reply=="坚守" && letter.Kind==12 && letter.Hour==83 && letter.Own==510 && letter.Foes==1301 &&
            letter.Grain==-1 && letter.Policy==2 && letter.Read && letter.Closed &&
            r.Mail53.Letters.Count==2 && r.Mail53.Letters.Last().Number==19 && !r.Mail53.Letters.Last().Read &&
            !r.Mail53.Letters.Last().Closed && r.Mail53.Letters.Last().Body==news,"read, closed and pending dispatches round-trip");
        var foreign=new Book(531);CourierStorage53.Load(save,foreign);
        Check(foreign.Mail53.Locked && !foreign.Lock40 && foreign.Mail53.Letters.Count==0,
            "wrong roster freezes only couriers");
        var changed=new Book(530);changed.Reports.Add(new WarReport());
        CourierStorage53.Load(save,changed);
        Check(changed.Mail53.Locked && changed.Reports.Count==1 && !changed.Lock40,"ledger generation mismatch");
        string second=(string)save.Values[key+"1"];
        save.Values[key+"1"]=(second[0]=='A'?"B":"A")+second.Substring(1);
        var damaged=new Book(530);CourierStorage53.Load(save,damaged);
        Check(!damaged.Lock40 && damaged.Mail53.Locked && damaged.Mail53.Orders.Count==0 &&
            damaged.Mail53.Letters.Count==0,"checksum mismatch never executes partial orders");
        var frozen=WriteCourier53(damaged);
        Check((int)frozen.Values[key+"frozen"]==1 &&
            save.Values.All(x=>x.Key==key+"frozen" || Object.Equals(x.Value,frozen.Values[x.Key])),
            "damaged data preserved without a silent reset");
        frozen.Values[key+"1"]=second;
        CourierStorage53.Load(frozen,damaged);
        Check(damaged.Mail53.Locked,"frozen mail never replays automatically");
        var orphan=WriteCourier53(b);orphan.Values.Remove(key+"count");
        CourierStorage53.Load(orphan,damaged);
        Check(damaged.Mail53.Locked && Object.Equals(WriteCourier53(damaged).Values[key+"1"],second),
            "an orphaned payload does not look like a clean pre-courier save");
        save.Values.Remove(key+"1");CourierStorage53.Load(save,damaged);
        var partial=WriteCourier53(damaged);
        Check(damaged.Mail53.Locked && !partial.Values.ContainsKey(key+"1") &&
            Object.Equals(save.Values[key+"2"],partial.Values[key+"2"]),"missing middle chunk retains surviving tail");
        save.Values[key+"count"]=Int32.MaxValue;
        CourierStorage53.Load(save,damaged);
        Check(damaged.Mail53.Locked && !damaged.Lock40,"malformed count is bounded");
        r.Mail53.Letters[1].Number=letter.Number;
        var rejected=WriteCourier53(r);
        Check(r.Mail53.Locked && !r.Lock40 && (int)rejected.Values[key+"frozen"]==1 &&
            Object.Equals(rejected.Values[key+"1"],second),"invalid duplicate preserves last valid chunks as frozen");
        b.Mail53.Letters.Clear();b.Mail53.Orders.Clear();
        var retired=new Book(530);CourierStorage53.Load(WriteCourier53(b),retired);
        Check(retired.Mail53.Next==21 && retired.Mail53.Letters.Count==0,"pruning mail never reuses sequence numbers");

        // Exercise the real campaign serializer with a pending reply and its receipt.
        var campaign=new Book(5353);campaign.Reconcile(Stock(Horseman50(),5));
        var watch=new Watch53{Id="city_c",Name="新野",Date="初五",Commander="吕阳",Enemy="曹仁",
            Foes=760,Own=501,Hour=200,Started=198,Grain=10,Siege=true};
        campaign.Mail53.Observe(watch);
        var sighting=new Sighting53{Id="east_a",From="同甘营",Area="新野东",Summary="发现围兵",
            Hour=201,Seen=199,Size=760,Rank=3,Kind=12,Focus=244};
        campaign.Mail53.Scouts.Add(sighting.Id,sighting);
        campaign.Mail53.Letters.Single().Trail=sighting.Id;
        var loaded=ViaSave(campaign);
        var pending=loaded.Mail53;
        Check(!pending.Locked && pending.Letters.Single().Due && pending.Unread==1,
            "pending petition survives campaign save");
        var query=loaded.Mail53.Letters.Single();
        var scout=pending.Scouts[query.Trail];
        Check(scout.Id=="east_a" && scout.From=="同甘营" && scout.Area=="新野东" && scout.Summary=="发现围兵" &&
            scout.Hour==201 && scout.Seen==199 && scout.Size==760 && scout.Rank==3 && scout.Kind==12 &&
            scout.Focus==244 && !pending.Scouts.ContainsKey("EAST_A"),"letter references exact scout identity and absolute time");
        pending.Scouts.Clear();
        pending.Quiet53=true;
        Check(loaded.Mail53.ReplyTo(query,watch,1),"reply to an existing petition after loading");
        var answered=ViaSave(loaded).Mail53;
        var sent=answered.Letters.Single(x=>x.Number==query.Number);
        Check(!answered.Locked && answered.Order(watch.Id).Mode==1 && sent.Read && sent.Closed &&
            sent.Trail=="east_a" && answered.Scouts.Count==0 && answered.Quiet53 &&
            !answered.ReplyTo(sent,watch,2) && answered.Letters.Count==2 &&
            answered.Letters.Last().Kind==Letter53.Receipt,"receipt persists, second reply cannot reverse orders");
        answered.Observe(watch);
        Check(answered.Letters.Count==2,"re-observing the same siege after reload does not repeat the petition");
        var history=new Book(5354);history.Reports.Add(new WarReport());
        var dispatch=history.Mail53;
        dispatch.Letters.Add(new Letter53{Number=1,Kind=Letter53.Battle,Report=1});
        dispatch.Letters.Add(new Letter53{Number=2,Kind=Letter53.End});
        dispatch.Next=3;
        var copy=new Book(5354);copy.Reports.Add(new WarReport());
        CourierStorage53.Load(WriteCourier53(history),copy);
        Check(!copy.Mail53.Locked && copy.Mail53.Letters.First().Report==1 && copy.Mail53.Letters.Last().Report==0,
            "only battle letters with a known report carry its one-based reference");
        dispatch.Letters[0].Report=2;
        WriteCourier53(history);
        Check(dispatch.Locked && !history.Lock40,"out-of-range battle reference is rejected independently");
        var lone=new Book(5355);lone.Mail53.Quiet53=true;
        var standalone=new Book(5355);CourierStorage53.Load(WriteCourier53(lone),standalone);
        Check(!standalone.Mail53.Locked && standalone.Mail53.Quiet53,"quiet choice survives an otherwise empty inbox");
        lone.Mail53.Quiet53=false;
        lone.Mail53.Scouts.Add("watch",new Sighting53{Id="watch"});
        CourierStorage53.Load(WriteCourier53(lone),standalone);
        Check(!standalone.Mail53.Locked && standalone.Mail53.Scouts["watch"].Focus==0 &&
            !standalone.Mail53.Quiet53,"zero-valued observation before any correspondence");
        lone.Mail53.Scouts["watch"].Focus=-1;
        WriteCourier53(lone);
        Check(lone.Mail53.Locked && !lone.Lock40,"invalid scout time freezes only couriers");
        var atCapacity=new Book(5356);
        for(int i=0;i<8192;i++)
        {
            var id="s"+i;
            atCapacity.Mail53.Scouts.Add(id,new Sighting53{Id=id,Focus=i});
        }
        var maximum=new Book(5356);
        CourierStorage53.Load(WriteCourier53(atCapacity),maximum);
        Check(maximum.Mail53.Scouts.Count==8192 && maximum.Mail53.Scouts["s8191"].Focus==8191,
            "full scout ledger survives multi-chunk decoding");
        maximum.Mail53.Scouts.Add("over",new Sighting53{Id="over"});
        WriteCourier53(maximum);
        Check(maximum.Mail53.Locked && !maximum.Lock40,"scout ledger rejects the 8193rd entry");
    }
}
