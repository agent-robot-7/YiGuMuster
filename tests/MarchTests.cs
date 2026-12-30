using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;

internal static partial class Scenarios
{
    private static MarchPlan Plan31(IEnumerable<Person> people,string to="c/zhao",int room=42,string label="赵云所部")
    {
        var plan=new MarchPlan{Hour=600,To=to,Leader=to==March.Main?"":"leader_"+to,Name=to==March.Main?"主队":label};
        foreach(var p in people)
        {
            if(March.Location(p)==to){plan.InPlace++;continue;}
            plan.People.Add(p);plan.Travel[March.Location(p)]=p.Stationed?72:48;
        }
        plan.Capacity(120-room,120,0);
        return plan;
    }
    private static void CheckMarch(UnitKind a,UnitKind b)
    {
        var ledger=new Book(310);
        ledger.Reconcile(Stock(a,8,1));
        var captain=ledger.All[0];captain.Kills=51;captain.CustomTitle="虎牢卫士";captain.Favorite=true;captain.Squad=true;
        var patient=ledger.All.First(p=>p.Wounded);
        if(patient==captain){patient.Wounded=false;patient=ledger.All[1];patient.Wounded=true;}
        var chosen=new[]{captain,patient};
        Check(ledger.CreateCorps("长风营","昨日",chosen)==null,"company for march");
        Check(!ledger.GiveOrders(Plan31(chosen,"c/zhao",1),"今日") && ledger.Marching.Count==0,"no partial overbooking");
        var preview=Plan31(chosen);preview.Capacity(114,120,5);
        Check(!preview.Ready && preview.Free==1,"reserved inbound slots");
        Check(!ledger.GiveOrders(Plan31(new[]{captain,captain}),"今日"),"duplicate ID rejected");
        Check(MarchPlan.Duration(0)==1 && MarchPlan.Duration(96)==24 && MarchPlan.Duration(96.01f)==48 &&
            MarchPlan.Duration(float.NaN)==0 && MarchPlan.Duration(-1)==0,"distance and unreachable routes");
        Check(ledger.GiveOrders(Plan31(chosen),"今日") && captain.Active && captain.Squad && patient.Wounded &&
            ledger.Marching.Count==2 && !ledger.GiveOrders(Plan31(chosen),"今日") && !Commission.Eligible(captain),"orders pin identity");
        var old=Storage.Unpack(Storage.Pack(ledger));
        Check(old.Marching.Count==0 && old.All[0].Active && old.All[0].Kills==51 && old.Corps.Count==1,"standalone 3.0 base");
        string[] parts=MarchStorage.Pack(ledger);
        bool bad=false;
        try {MarchStorage.Restore(old,new[]{parts[0].Substring(0,parts[0].Length/2)});}catch{bad=true;}
        Check(bad && old.Marching.Count==0 && Sound(old),"truncated order block cannot move anyone");
        MarchStorage.Load(new MemoryStore(),old);
        Check(old.Marching.Count==0,"3.0 missing key");
        int no=patient.No;
        ledger=ViaSave(ledger);captain=ledger.All[0];patient=ledger.All[no-1];
        int calls=0;
        Func<Person,March,string> hold=(p,o)=>{calls++;return "满员";};
        Check(!ledger.DeliverMarch(captain,647,"明日",hold) && calls==0 && captain.Marching.Due==648,"time survives reload");
        Check(!ledger.DeliverMarch(captain,648,"明日",hold) && calls==1 && ledger.Active[a.Id].Count==8 &&
            captain.Marching.Wait=="满员","full destination defers");
        ledger=ViaSave(ledger);captain=ledger.All[0];patient=ledger.All[no-1];
        Check(captain.Marching.Wait=="满员" && captain.OnMarch && patient.OnMarch && captain.Marching.Batch==patient.Marching.Batch,"wait state");
        var troop=BattleObject<CharacterObject>();
        var left=TroopRoster.CreateDummyTroopRoster();var right=TroopRoster.CreateDummyTroopRoster();
        left.AddToCounts(troop,8,false,1,420);
        right.AddToCounts(troop,7,false,2,139);
        Func<Person,March,string> transfer=(p,o)=>{
            bool lost;bool home=o.To==March.Main;
            var result=RecallTransfer.MoveLimited(home?right:left,home?left:right,troop,p.Wounded,(r,t)=>100,out lost);
            Check(!lost,"verified native transfer");return result;
        };
        Check(ledger.DeliverMarch(captain,649,"后日",transfer) && !ledger.DeliverMarch(captain,650,"后日",transfer) &&
            ledger.DeliverMarch(patient,649,"后日",transfer) && ledger.Columns["zhao"].Count==2 &&
            !captain.Squad && captain.Kills==51 && captain.Favorite && captain.Detached && patient.Wounded &&
            right.TotalManCount==9 && left.TotalManCount==6 && right.TotalWounded==3 &&
            left.GetElementXp(troop)+right.GetElementXp(troop)==559 && Sound(ledger),"same-kind handoff with XP");
        Check(ledger.GiveOrders(Plan31(new[]{captain,patient},March.Main),"今日"),"return order");
        ledger=ViaSave(ledger);captain=ledger.All[0];patient=ledger.All[no-1];
        Check(ledger.DeliverMarch(patient,650,"归日",transfer) && ledger.DeliverMarch(captain,650,"归日",transfer) &&
            ledger.Columns.Count==0 && ledger.Active[a.Id].Count==8 && ledger.All.Count==8 &&
            ledger.CorpsOf(captain).Name=="长风营" && captain.CustomTitle=="虎牢卫士" && captain.Kills==51 &&
            captain.History.Last().Contains("赵云所部 至 主队") && left.TotalWounded==1 && right.TotalWounded==2 &&
            left.TotalManCount==8 && right.TotalManCount==7 && Sound(ledger),"return person, company and roster");
        var mix=new Book(311);mix.Reconcile(Stock(a,5));
        mix.Reconcile(Stock(a,3),ToColumn(Stock(a,3),Stock(a,5)));
        mix.Reconcile(Stock(a,2),Move("洛阳",Stock(a,2),Stock(a,3)));
        var all=Plan31(mix.All);
        Check(mix.GiveOrders(all,"今日") && mix.Marching.Count==5,"dispersed company order");
        var at=mix.Posts.Values.Single().Single();
        Check(at.OnMarch && !at.Ordered && !mix.Orders().Any(),"garrison has only one order");
        mix=ViaSave(mix);
        var saved=mix.Marching.ToArray();
        foreach(var p in saved)mix.DeliverMarch(p,648,"明日",(person,move)=>null);
        Check(mix.Columns["zhao"].Count==4 && mix.Marching.Count==1 && mix.Posts.Count==1 && Sound(mix),"grouped handoffs with different distances");
        Check(mix.DeliverMarch(mix.Marching.Single(),672,"后日",(p,o)=>null) && mix.Posts.Count==0 &&
            mix.Columns["zhao"].Count==5 && mix.Active.Count==0 && Sound(mix),"last member and site removed");
        Check(mix.GiveOrders(Plan31(mix.All,March.Main),"今日"),"entire return pending");
        var target=mix.All[0];mix.ColumnUpgrade("zhao",target.ColumnLeader,a.Id,b,5,5,5,"昨日");
        Check(target.OnMarch && target.Kind==b.Id,"promotion keeps order");
        mix.All[1].ColumnLeader="new";
        mix.ColumnCaptured(mix.All[2],12,"今日","foe","敌军");
        mix.AuditMarches("今日");
        Check(mix.Marching.Count==3 && !mix.All[2].OnMarch && !mix.All[1].OnMarch,"leader change and capture");
        mix.EndColumn("zhao",Stock(b,0),"解散");
        mix.AuditMarches("今日");Check(mix.Marching.Count==0 && Sound(mix),"disband cleans pending orders");
        var manual=new Book(312);manual.Reconcile(Stock(a,1));
        manual.GiveOrders(Plan31(manual.All),"今日");
        manual.Reconcile(Stock(a,0),ToColumn(Stock(a,1),Stock(a,2)));manual.AuditMarches("今日");
        Check(manual.Marching.Count==0 && manual.All.Single().Detached && Sound(manual),"native handoff wins");
        var early=new Book(314);early.Reconcile(Stock(a,6));
        var first=early.All[0];var next=early.All[1];
        var send=Plan31(new[]{first,next},"c/col");send.Leader="zhao";early.GiveOrders(send,"今");
        early.Reconcile(Stock(a,5),ToColumn(Stock(a,0),Stock(a,1)));
        Check(first.Detached && !first.OnMarch && next.Active && next.OnMarch && first.History.Last().Contains("提前交接"),
            "manual dispatch prefers matching order inside same kind");
        Check(early.LeaderRelief("c/col","zhao","明")==0 && early.LeaderRelief("c/col","ma","明")==1 &&
            !next.OnMarch && next.Active && early.Marching.Count==0,"replacement leader revokes inbound orders");
        early.Reconcile(Stock(a,4),ToColumn(Stock(a,1),Stock(a,2)));
        var last=early.All.Last();
        Check(last.Detached && early.GiveOrders(Plan31(new[]{last},March.Main),"明"),"recall last member");
        early.Reconcile(Stock(a,5),ToColumn(Stock(a,2),Stock(a,1)));
        Check(first.Detached && last.Active && early.Marching.Count==0 && Sound(early),"manual recall respects named person");
        var many=new Book(313);many.Reconcile(Stock(a,800));
        many.GiveOrders(Plan31(many.All,"c/zhao",800),"今日");
        Check(ViaSave(many).Marching.Count==800,"large dispatch roundtrip");
        var stressed=new Book(316);stressed.Reconcile(Stock(a,120,13));
        var rng=new Random(310);
        var graph=new Dictionary<string,TroopRoster>();
        foreach(var key in new[]{"main","c/zhao","c/ma","c/guan"})graph[key]=TroopRoster.CreateDummyTroopRoster();
        graph["main"].AddToCounts(troop,120,false,13,9712);
        foreach(var key in graph.Keys.Where(k=>k!="main"))graph[key].AddToCounts(troop,7,false,2,331);
        for(int turn=0;turn<100;turn++)
        {
            var dest=graph.Keys.ElementAt(rng.Next(4));
            var group=stressed.All.Where(p=>March.Location(p)!=dest).OrderBy(p=>rng.Next()).Take(1+rng.Next(12)).ToList();
            var plan=Plan31(group,dest,50);
            Check(stressed.GiveOrders(plan,"出发"),"stress dispatch");
            if(turn%10==0)stressed=ViaSave(stressed);
            foreach(var x in stressed.Marching.ToArray())
            {
                if(rng.Next(8)==0){stressed.CancelMarch(x,"留队","撤令");continue;}
                if(!stressed.DeliverMarch(x,700,"抵达",(soldier,o)=>{
                    bool uncertain;
                    return RecallTransfer.MoveLimited(graph[o.From],graph[o.To],troop,soldier.Wounded,
                        (roster,unit)=>100,out uncertain);
                }))throw new InvalidOperationException("stress movement failed");
            }
            Check(Sound(stressed) && stressed.Marching.Count==0 && stressed.All.Count==120 &&
                graph.Sum(pair=>pair.Value.GetElementXp(troop))==10705 &&
                graph.All(pair=>pair.Value.TotalManCount==stressed.All.Count(p=>March.Location(p)==pair.Key)+(pair.Key=="main"?0:7) &&
                pair.Value.TotalWounded==stressed.All.Count(p=>March.Location(p)==pair.Key && p.Wounded)+(pair.Key=="main"?0:2)),
                "mixed AI and registered soldiers preserve all health, XP and identities");
        }
        Console.WriteLine("PASS delayed named transfers, native counts, reserve, wound, recall, garrison, promotion, cancellation & reload.");
    }
}
