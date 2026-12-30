using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;

internal static partial class Scenarios
{
    private static GarrisonLink Fort311(bool taking=false,string id="col")
    {
        return new GarrisonLink{ColumnId=id,Leader=id=="col"?"zhao":"ma",ColumnName=id=="col"?"赵云所部":"马超所部",
            Site="id洛阳",SiteName="洛阳",Owner="owner",Taking=taking};
    }
    private static Book Sent311(UnitKind a,int count,int hurt=0)
    {
        var b=new Book(3111);b.Reconcile(Stock(a,count,hurt));
        b.Reconcile(Stock(a,0),ToColumn(Stock(a,0),Stock(a,count,hurt)));
        return b;
    }
    private static void CheckGarrisonLinks(UnitKind a,UnitKind other)
    {
        var now=Stock(a,0);
        var troop=BattleObject<CharacterObject>();troop.StringId=a.Id;
        var post=TroopRoster.CreateDummyTroopRoster();var party=TroopRoster.CreateDummyTroopRoster();
        var donated=TroopRoster.CreateDummyTroopRoster();
        post.AddToCounts(troop,26,false,2,86);
        party.AddToCounts(troop,25,false,1,170);
        donated.AddToCounts(troop,5,false,1,0);
        var b=Sent311(a,20,2);
        var vet=b.All.First(p=>!p.Wounded);
        vet.Kills=30;vet.CustomTitle="白马先锋";vet.Favorite=true;
        string original=vet.Source;
        Check(b.CreateCorps("先登营","昨日",b.All)==null,"company assigned to detachment");
        var leave=Fort311();leave.AfterPost=MusterBehavior.Inventory(post);leave.AfterField=MusterBehavior.Inventory(party);
        Check(leave.Receipt(MusterBehavior.Inventory(donated)) && leave.BeforePost.Groups[a.Id].Count==21 &&
            leave.BeforeField.Groups[a.Id].Count==30 && leave.BeforeField.Groups[a.Id].Wounded==2,"native wounded receipt");
        Check(b.FollowGarrison(leave,now)==5 && b.Posts["id洛阳"].Count==5 && b.Posts["id洛阳"].Count(p=>p.Wounded)==1 &&
            b.Columns["col"].Count==15 && b.All.Count==20 && vet.Stationed && vet.History.Last().Contains("赵云所部") &&
            vet.History.Last().Contains("洛阳") && b.FollowGarrison(leave,now)==0 && Sound(b),"donation follows known people once");
        Check(post.GetTroopCount(troop)==26 && post.GetElementXp(troop)==86 && party.GetTroopCount(troop)==25 &&
            party.GetElementXp(troop)==170 && donated.TotalWounded==1,"observer does not edit native roster");
        b=ViaSave(b);
        vet=b.All[vet.No-1];
        Check(vet.Stationed && b.CorpsOf(vet).Name=="先登营" && vet.Source==original && vet.Favorite && vet.Kills==30,
            "service survives save");
        var receive=Fort311(true,"second");
        var assign=Plan31(new[]{vet},"c/second",20,"马超所部");assign.Leader="ma";
        Check(b.GiveOrders(assign,"今日"),"pre-existing field order");
        receive.BeforeField=Stock(a,4);receive.AfterField=Stock(a,6);
        var left=receive.Allocate(leave.AfterPost,Stock(a,24,2));
        Check(left.Groups[a.Id].Count==24 && b.FollowGarrison(receive,now)==2 && vet.Detached && vet.ColumnId=="second" &&
            !vet.OnMarch && b.Marching.Count==0 && vet.History.Last().Contains("提前交接") &&
            b.Columns["second"].Count==2 && b.All.Count==20 && Sound(b),"withdrawal to new commander settles pending order");
        var zero=Fort311(true);zero.BeforeField=Stock(a,25,1);zero.AfterField=Stock(a,28,1);
        Check(zero.Allocate(left,Stock(a,24,2))==left && b.FollowGarrison(zero,now)==0,"army withdrawal cannot reuse the same loss");
        var same=Fort311(true);
        same.BeforeField=Stock(a,25,1);same.AfterField=Stock(a,40,3);
        same.Allocate(left,Stock(a,9,0));
        Check(b.FollowGarrison(same,now)==3 && b.Posts.Count==0 && b.Columns["col"].Count==18 && b.All.Count==20 &&
            b.Columns["col"].Count(p=>p.Wounded)==2 && Sound(b),"withdrawal excludes 12 anonymous soldiers");
        var merge=Fort311();merge.Disband=true;
        merge.BeforeField=Stock(a,40,3);merge.AfterField=Stock(a,0);merge.BeforePost=Stock(a,0);merge.AfterPost=Stock(a,40,3);
        Check(b.FollowGarrison(merge,now)==18 && !b.Columns.ContainsKey("col") && b.Posts["id洛阳"].Count==18 &&
            b.Posts["id洛阳"].All(p=>p.History.Last().Contains("解散")) && Sound(b),"disband to new garrison");
        b.Reconcile(Stock(a,18,2),Move("洛阳",Stock(a,40,3),Stock(a,22,1)));
        Check(b.All.Count==20 && b.All.Count(p=>p.Active)==18 && b.Posts.Count==0 && Sound(b),"no new IDs on native return");
        b=ViaSave(b);
        Check(b.CorpsMembers(b.Corps[0]).Count==20 && b.All[vet.No-1].CustomTitle=="白马先锋","company and title after full chain");
        b=Sent311(a,2);
        var fake=Fort311();fake.AfterPost=Stock(a,1);fake.AfterField=Stock(a,0);
        Check(!fake.Receipt(Stock(a,2)) && b.FollowGarrison(fake,now)==0,"impossible donation ignored");
        var otherGift=Fort311();otherGift.AfterField=Stock(a,2);otherGift.AfterPost=Stock(other,10);
        Check(otherGift.Receipt(Stock(other,10)) && b.FollowGarrison(otherGift,now)==0 && b.Posts.Count==0,"AI-only troop creates no record");
        var gone=Fort311();gone.Disband=true;
        gone.BeforeField=Stock(a,2);gone.AfterField=Stock(a,0);gone.BeforePost=gone.AfterPost=Stock(a,0);
        Check(b.FollowGarrison(gone,now)==0 && b.Posts.Count==0,"cleared army without receipt is not a fort merge");
        var real=Fort311();real.AfterField=Stock(a,0);real.AfterPost=Stock(a,2);real.Receipt(Stock(a,2));
        Check(b.FollowGarrison(real,now)==2 && Sound(b),"move into fresh garrison");
        b.All[0].DueHour=1234;
        b.GiveOrders(Plan31(new[]{b.All[1]}),"昨日");
        var siege=ViaSave(b);
        b.ReassignPost("id洛阳","owner","other",Stock(a,2),now,true,false);
        Check(b.Posts["id洛阳"].All(p=>p.PostOwner=="other" && !p.Ordered && !p.OnMarch) &&
            b.Marching.Count==0 && Sound(b),"same guard under new lord keeps records and cancels orders");
        siege.ReassignPost("id洛阳","owner","enemy",Stock(a,2),now,false,false);
        Check(siege.Posts.Count==0 && !siege.Orders().Any() && siege.Marching.Count==0 &&
            siege.All.All(p=>p.Exit=="离队" && !Book.IsMartyr(p)) && Sound(siege),"conquered fort cannot inherit IDs");
        var recall=Sent311(a,3);
        var order=Plan31(recall.All.Take(1),March.Main);recall.GiveOrders(order,"昨日");
        var part=Fort311();part.AfterPost=Stock(a,2);part.AfterField=Stock(a,2);part.Receipt(Stock(a,2));
        Check(recall.FollowGarrison(part,now)==2 && recall.All[0].OnMarch,"unrelated recall remains when alternatives exist");
        var forced=Fort311();forced.AfterPost=Stock(a,4);forced.AfterField=Stock(a,0);forced.Receipt(Stock(a,2));
        Check(recall.FollowGarrison(forced,now)==1 && !recall.All[0].OnMarch && recall.Marching.Count==0 &&
            recall.All.All(p=>p.Stationed) && Sound(recall),"cancel incompatible order when entire stack moves");
        var pull=Fort311(true);pull.BeforeField=Stock(a,0);pull.AfterField=Stock(a,4);
        pull.BeforePost=Stock(a,4);pull.AfterPost=Stock(a,0);
        recall.All[1].DueHour=900;
        Check(recall.FollowGarrison(pull,now)==3 && !recall.Orders().Any() && recall.All.All(p=>p.DueHour==0) &&
            ViaSave(recall).Columns["col"].Count==3,"autonomous withdrawal removes stale garrison recall");
        Console.WriteLine("PASS AI donation, army collection, fort merger, different commander, orders, ownership and native return.");
    }
}
