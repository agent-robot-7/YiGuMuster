using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    internal static void CheckCommandPlan41()
    {
        var book=Soldiers40(102);
        var camp=book.Corps[0];
        var histories=book.All.Select(x=>x.History.Count).ToArray();
        var plan=book.Plan41(camp);
        Check(plan.Pending==102 && plan.Members==102 && plan.Open==33 && plan.Nominations.Count==33 &&
            plan.Remaining==0 && plan.Available,"project new offices through captain before enrolling");
        Check(book.Commands40.Count==0 && book.All.Select(x=>x.History.Count).SequenceEqual(histories),
            "preview does not create offices, seats or history");
        book.ApplyPlan41(plan,"今日");
        var command=book.Commands40[camp];
        Check(command.Seats.Count==102 && command.Posts.Count==33 &&
            plan.Nominations.All(n=>command.Posts[n.Key].Chief==n.Value.No && command.Holds(n.Key,n.Value.No)),
            "one click assigns exactly the previewed people to the previewed offices");
        var saved=CommandArchive40(book);
        histories=book.All.Select(x=>x.History.Count).ToArray();
        book.ApplyPlan41(plan,"重试");
        book.ApplyPlan41(book.Plan41(camp),"次日");
        Check(!book.Plan41(camp).Available && CommandArchive40(book).SequenceEqual(saved) &&
            book.All.Select(x=>x.History.Count).SequenceEqual(histories),"repeat and double click are inert");
        RestoreCommand40(book,saved);
        Check(CommandArchive40(book).SequenceEqual(saved) && !book.Plan41(camp).Available,
            "one-click formation persists in original command format");

        var small=Soldiers40(4);
        var u=small.Corps[0];
        var shortPlan=small.Plan41(u);
        Check(shortPlan.Pending==4 && shortPlan.Open==0 && shortPlan.Available,"partial file can still form");
        small.ApplyPlan41(shortPlan,"今晨");
        var c=small.Commands40[u];
        Check(c.Seats.Count==4 && c.Posts.Count==0,"no premature officer in a partial file");
        for(int i=5;i<=10;i++)
        {
            var p=BindingSoldier(i);p.Exit="";p.Name="陈"+i;p.LeftDay=-1;
            small.Register(p);
        }
        Check(small.EnlistCorps(u,"今日",small.All.Skip(4))==null,"reinforce partial file");
        foreach(var p in small.All)p.Wounded=true;
        var hurt=small.Plan41(u);
        Check(hurt.Open==3 && hurt.Nominations.Count==0 && hurt.Remaining==3,"vacant offices retained without healthy nominees");
        small.ApplyPlan41(hurt,"今日");
        Check(c.Seats.Count==10 && c.Posts.Values.All(x=>x.Chief==0) && !small.Plan41(u).Available,
            "wounded enlisted but not appointed");
        small.All[0].Wounded=small.All[1].Wounded=false;
        small.Appoint40(c,0,small.All[0],0,"今日");
        var fill=small.Plan41(u);
        Check(fill.Pending==0 && fill.Open==2 && fill.Nominations.Count==1 && fill.Nominations[0].Key==1 &&
            fill.Nominations[0].Value==small.All[1],"only open positions considered for existing formation");
        small.ApplyPlan41(fill,"今日");
        Check(c.Posts[0].Chief==1 && c.Posts[1].Chief==2 && c.Posts[20].Chief==0,"protect incumbent and leave unavailable file vacant");

        var previous=small.All[0];
        Check(small.LeaveCorps(u,"次日",new[]{previous})==null,"old post holder left");
        var prior=CommandArchive40(small);int notes=previous.History.Count;
        var vacancy=small.Plan41(u);
        Check(vacancy.Open==2 && vacancy.Nominations.Count==1 && c.Posts[0].Chief==1 &&
            previous.History.Count==notes && prior.SequenceEqual(CommandArchive40(small)),
            "preview a pending succession without discharging anyone");
        small.ApplyPlan41(vacancy,"次日");
        Check(c.Posts[0].Chief==2 && !c.Seats.ContainsKey(1) && c.Seats[2].Slot==1,"replace former chief, preserve slots");
        Check(small.EnlistCorps(u,"次日",new[]{previous})==null,"former member reenlisted");
        var reinforcement=small.Plan41(u);
        small.ApplyPlan41(reinforcement,"次日");
        Check(c.Seats[1].Slot==0 && c.Posts[0].Chief==2 && c.Seats[2].Slot==1,
            "fill hole without recovering former office");

        var fresh=Soldiers40(10);var unit=fresh.Corps[0];
        var target=fresh.All[9];
        var changed=fresh.Plan41(unit);
        target.Wounded=true;
        fresh.ApplyPlan41(changed,"今日");
        Check(!fresh.Commands40.Any(),"a changed non-nominee also invalidates the plan");
        target.Wounded=false;
        var oldTerm=fresh.Plan41(unit);
        fresh.LeaveCorps(unit,"今日",new[]{target});fresh.EnlistCorps(unit,"今日",new[]{target});
        fresh.ApplyPlan41(oldTerm,"今日");
        Check(!fresh.Commands40.Any(),"same-day discharge and reenlistment prevents stale confirmation");
        var proposed=fresh.Plan41(unit);
        proposed.Nominations.RemoveAt(0);
        fresh.ApplyPlan41(proposed,"今日");
        Check(!fresh.Commands40.Any(),"tampered nomination list cannot partially enroll");
        var beforeOrder=fresh.Plan41(unit);
        Check(fresh.GiveOrders(Plan31(new[]{target}),"今日"),"real pending dispatch");
        var order=target.Marching;
        fresh.ApplyPlan41(beforeOrder,"今日");
        Check(!fresh.Commands40.Any(),"new dispatch invalidates pending arrangement");
        fresh.Lock40=true;
        fresh.ApplyPlan41(fresh.Plan41(unit),"今日");
        Check(!fresh.Commands40.Any(),"frozen hall prohibits appointments");
        fresh.Lock40=false;
        var arranged=fresh.Plan41(unit);
        fresh.ApplyPlan41(arranged,"今日");
        Check(fresh.Commands40[unit].Seats.Count==10 && target.OnMarch && target.Marching==order &&
            fresh.Marching.Single()==target && fresh.All.All(x=>x.Active),"orders preserved and party membership untouched");
        var current=fresh.Commands40[unit];
        int chief=current.Posts[0].Chief;
        fresh.Appoint40(current,0,null,chief,"今日");
        var vacant=fresh.Plan41(unit);
        fresh.Appoint40(current,0,fresh.All[4],0,"今日");
        var safe=CommandArchive40(fresh);
        fresh.ApplyPlan41(vacant,"今日");
        Check(safe.SequenceEqual(CommandArchive40(fresh)) && current.Posts[0].Chief==5,
            "manual appointment made after preview takes precedence");
    }
}
