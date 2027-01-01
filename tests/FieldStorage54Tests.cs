using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static MemoryStore SaveDispatch54(Book book)
    {
        var data=new MemoryStore{IsSaving=true};
        FieldStorage54.Save(data,book);
        data.IsSaving=false;
        return data;
    }
    private static Book PartyBook54()
    {
        var b=new Book(5454);
        b.Mail53.Next=7;
        b.Mail53.Letters.Add(new Letter53{Number=6,Kind=0,Policy=3,Trail="enemy_2",From="吕阳",Hour=73});
        return b;
    }
    private static void CheckFieldStorage54()
    {
        const string key=FieldStorage54.Prefix;
        var b=PartyBook54();
        b.Reconcile(Stock(Horseman50(),5));
        var old=WriteCourier53(b);
        FieldStorage54.Load(old,b);
        var d=b.Mail53.Field;
        Check(!d.Locked && !d.Manual && d.Orders.Count==0 && d.Sources.Count==0 &&
            d.Cooldown.Count==0 && b.Mail53.Letters.Single().Number==6,"5.3 inbox has no invented dispatches");
        d.Manual=true;
        d.Sources.Add(6,new Source54{Number=6,Kind=12,Party="captain",Trail="enemy_2",Battle="event_373"});
        d.Orders.Add("captain",new March54{Number=6,Action=8,Hour=74,Until=98,Own=52,Party="captain",
            From="吕阳",Area="新野",Target="enemy_2",Destination="pass3",Subject="探路"});
        d.Orders.Add("captain2",new March54{Number=0,Action=1,Hour=0,Until=1,Own=0,Party="captain2"});
        d.Cooldown.Add("captain2",100);d.Cooldown.Add("other",0);
        var after=WriteCourier53(b);
        Check(old.Values.Count==after.Values.Count && old.Values.All(x=>Object.Equals(x.Value,after.Values[x.Key])),
            "field orders never change bytes of the older courier archive");
        var loaded=ViaSave(b);
        var field=loaded.Mail53.Field;
        Check(!field.Locked && !loaded.Mail53.Locked && !loaded.Lock40 && field.Manual && field.Sources.Count==1 &&
            field.Sources[6].Number==6 && field.Sources[6].Party=="captain" && field.Sources[6].Kind==12 &&
            field.Sources[6].Trail==loaded.Mail53.Letters.Single().Trail && field.Sources[6].Battle=="event_373",
            "campaign save links a battlefield and a source by number and trail");
        var o=field.Orders["captain"];
        Check(o.Number==6 && o.Action==8 && o.Hour==74 && o.Until==98 && o.Own==52 && o.From=="吕阳" &&
            o.Area=="新野" && o.Target=="enemy_2" && o.Destination=="pass3" && o.Subject=="探路" &&
            field.Orders["captain2"].Number==0 && field.Orders["captain2"].Target=="" &&
            field.Orders["captain2"].Destination=="" && field.Cooldown["captain2"]==100 &&
            field.Cooldown["other"]==0 && !field.Orders.ContainsKey("Captain"),"manual and self-protection orders survive");
        var saved=SaveDispatch54(b);
        var missing=PartyBook54();
        missing.Mail53.Next=81;missing.Mail53.Letters.Clear();missing.Reports.Add(new WarReport());
        FieldStorage54.Load(saved,missing);
        Check(!missing.Mail53.Field.Locked && missing.Mail53.Field.Sources.Count==0 &&
            missing.Mail53.Field.Orders.Count==2,"inbox pruning and new reports do not cancel marching parties");
        var otherTrail=PartyBook54();otherTrail.Mail53.Letters[0].Trail="enemy_3";
        FieldStorage54.Load(saved,otherTrail);
        Check(!otherTrail.Mail53.Field.Locked && otherTrail.Mail53.Field.Sources.Count==0,
            "a different trail cannot inherit old authority by letter number");
        b.Mail53.Letters.Clear();
        var compact=SaveDispatch54(b);
        var restored=PartyBook54();FieldStorage54.Load(compact,restored);
        Check(restored.Mail53.Field.Sources.Count==0 && restored.Mail53.Field.Orders.Count==2,
            "stale source not serialized even if a letter later reappears");
        var fresh=new Book(540);fresh.Mail53.Field.Manual=true;
        var copy=new Book(540);FieldStorage54.Load(SaveDispatch54(fresh),copy);
        Check(copy.Mail53.Field.Manual && !copy.Mail53.Field.Locked,"manual setting retained without orders");
        var wrong=new Book(999);FieldStorage54.Load(saved,wrong);
        Check(wrong.Mail53.Field.Locked && !wrong.Mail53.Locked && !wrong.Lock40 && wrong.Mail53.Field.Orders.Count==0,
            "different roster cannot receive orders");
        var blocked=PartyBook54();blocked.Mail53.Locked=true;
        FieldStorage54.Load(saved,blocked);
        Check(blocked.Mail53.Field.Locked && blocked.Mail53.Field.Orders.Count==0 &&
            Object.Equals(SaveDispatch54(blocked).Values[key+"0"],saved.Values[key+"0"]),
            "a frozen inbox preserves but does not resume its field archive");

        var many=PartyBook54();
        for(int i=0;i<512;i++)
        {
            string id="party_"+i;
            many.Mail53.Field.Orders.Add(id,new March54{Party=id,Action=1,Until=100,Subject=new string('行',22)});
            many.Mail53.Field.Cooldown.Add(id,i);
        }
        var chunks=SaveDispatch54(many);
        Check((int)chunks.Values[key+"count"]>=3 && chunks.Values.All(x=>x.Key.StartsWith(key) &&
            (x.Value is int || x.Value is string && ((string)x.Value).Length<=Storage.Size)),
            "bounded independent 5.4 chunks");
        var max=PartyBook54();FieldStorage54.Load(chunks,max);
        Check(max.Mail53.Field.Orders.Count==512 && max.Mail53.Field.Cooldown["party_511"]==511,
            "full dispatch capacity round-trips");
        max.Mail53.Field.Cooldown.Add("over",13);SaveDispatch54(max);
        Check(max.Mail53.Field.Locked && !max.Mail53.Locked,"cooldown overflow isolated");
        many.Mail53.Field.Orders.Add("over",new March54{Party="over",Action=1,Until=10});SaveDispatch54(many);
        Check(many.Mail53.Field.Locked && !many.Mail53.Locked,"order overflow isolated");
        string piece=(string)chunks.Values[key+"1"];
        chunks.Values[key+"1"]=(piece[0]=='A'?"B":"A")+piece.Substring(1);
        var damaged=PartyBook54();FieldStorage54.Load(chunks,damaged);
        Check(damaged.Mail53.Field.Locked && damaged.Mail53.Field.Orders.Count==0 &&
            !damaged.Mail53.Locked && !damaged.Lock40 && damaged.Mail53.Letters.Single().From=="吕阳",
            "corruption affects orders alone and never partially applies");
        var preserved=SaveDispatch54(damaged);
        Check((int)preserved.Values[key+"frozen"]==1 &&
            chunks.Values.All(x=>x.Key==key+"frozen" || Object.Equals(preserved.Values[x.Key],x.Value)),
            "retain failed chunks on save");
        preserved.Values[key+"1"]=piece;
        FieldStorage54.Load(preserved,damaged);
        Check(damaged.Mail53.Field.Locked,"do not replay saved frozen orders");
        chunks.Values.Remove(key+"1");
        FieldStorage54.Load(chunks,damaged);
        Check(damaged.Mail53.Field.Locked && Object.Equals(SaveDispatch54(damaged).Values[key+"2"],chunks.Values[key+"2"]),
            "preserve the tail of an incomplete order table");
        var invalid=PartyBook54();
        invalid.Mail53.Field.Orders.Add("a",new March54{Party="a",Hour=12,Until=12,Action=2});
        SaveDispatch54(invalid);
        Check(invalid.Mail53.Field.Locked && !invalid.Mail53.Locked,"until must be later than issue time");
        var bounds=PartyBook54();
        var scout=new Source54{Number=6,Kind=3,Party="captain",Trail="enemy_2"};
        bounds.Mail53.Field.Sources.Add(6,scout);
        var scoutCopy=PartyBook54();
        FieldStorage54.Load(SaveDispatch54(bounds),scoutCopy);
        Check(scoutCopy.Mail53.Field.Sources[6].Battle=="","scouting without a battle identifier");
        scout.Battle=new string('x',1024);
        FieldStorage54.Load(SaveDispatch54(bounds),scoutCopy);
        Check(scoutCopy.Mail53.Field.Sources[6].Battle==scout.Battle,"full-length battle identifier");
        scout.Battle+="x";SaveDispatch54(bounds);
        Check(bounds.Mail53.Field.Locked && !bounds.Mail53.Locked,"oversized battle identifier isolated");
    }
}
