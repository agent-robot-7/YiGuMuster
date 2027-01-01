using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Book ReunionBook51()
    {
        var b=TrainingBook50(20);
        var battle=Joint50(b,r=>{
            r.Rows[1].Officers=new[]{"张辽"};
            r.Rows[5].Kills=4;
            r.Rows[19].Fought=false;r.Rows[19].Kills=0;
        });
        var g=b.Posts["luoyang"]=new List<Person>();
        var c=b.Columns["col"]=new List<Person>();
        foreach(var p in b.All.Skip(1).Take(16))
        {
            b.Members(p.Kind).Remove(p);
            if(p.No==11 || p.No==12)
            {
                p.Exit=Commission.Granted;p.HeroId="90@warrior"+p.No;
                p.Career=new Career{Family=true,Main=true};
                if(p.No==12){p.Career.End=60;p.Career.Fate="阵亡";}
            }
            else if(p.No==13 || p.No==14)p.Exit=p.No==13?"阵亡":"离队";
            else if(p.No%2==0)
            {
                p.Post="luoyang";p.PostOwner="own";p.PostName="洛阳";g.Add(p);
            }
            else
            {
                p.ColumnId="col";p.ColumnName="赵云所部";p.ColumnLeader="zhao";c.Add(p);
            }
        }
        b.All[0].Squad=true;b.All[1].Favorite=true;
        b.All[1].Unit="西凉铁骑";b.All[1].Kind="heavy";
        b.All[3].Wounded=true;
        b.All[7].DueHour=710;
        Check(b.GiveOrders(Plan31(new[]{b.All[8]},March.Main),"昨日"),"preexisting family party order");
        Check(battle.Rows.Count==20 && battle.Rows.Count(x=>x.Fought)==19,"reserve present in raw report");
        return b;
    }
    private static RosterVM ReunionDesk51(Book b)
    {
        var vm=new RosterVM(b,80,"建安六年三月初一","徐凤年",_=>{},(identity,no)=>"");
        vm.ReadHour=()=>600;
        vm.PlanMarch=list=>new List<MarchPlan>{Plan31(list,"c/zhao"),Plan31(list,March.Main,20)};
        vm.OpenReport(b.Reports[0]);vm.ExecuteMerits50();
        return vm;
    }
    private static void ReunionExamples51(Dictionary<string,object> views)
    {
        var b=ReunionBook51();var vm=ReunionDesk51(b);
        vm.Reunion51(b.Reports[0],null);
        Check(vm.Desk50 && vm.Head50.Contains("19") && vm.Entries50.Count==6,"reunion example includes deployed only");
        views["reunion51"]=CaptureDesk(vm);
        vm.ExecuteFirst50();vm.ExecutePickAll();
        Check(vm.PickMulti && vm.PickCanAccept && vm.PickSummary.Contains("10 人"),"reunion example all eligible chosen");
        views["reunion-pick51"]=CaptureDesk(vm);
        vm.OnFinalize();
    }
    private static void CheckReunion51()
    {
        var b=ReunionBook51();var r=b.Reports[0];var l=b.Officer50(b.All[0]);var vm=ReunionDesk51(b);
        Action<string> tab=s=>vm.Sections50.Single(x=>x.Title.StartsWith(s,StringComparison.Ordinal)).ExecuteChoose();
        vm.Reunion51(r,null);
        Check(vm.Head50.Contains("19") && vm.Next50 && vm.First50,"deployed only, multi-page roll");
        var old=vm.Entries50.First();
        tab("主队");
        Check(vm.Entries50.Count==3 && !vm.First50 && !vm.Entries50.Any(x=>x.Person==b.All[19]),"no reserve, main party not recallable");
        old.ExecuteChoose();Check(vm.Desk50,"stale reunion row ignored");
        tab("奉调");Check(vm.Entries50.Count==2 && !vm.First50 && vm.Entries50.All(x=>x.Person.OnMarch || x.Person.Ordered),
            "garrison and column orders each appear only once");
        tab("册封");Check(vm.Entries50.Single().Person==b.All[10] && !vm.First50,"fallen companions belong to memorial");
        vm.ExecuteSecond50();Check(vm.Entries50.Count==2 && vm.Entries50.All(x=>Book.IsMartyr(x.Person)),"hero and soldier deaths");
        vm.ExecutePrior50();vm.ExecuteThird50();
        Check(vm.Entries50.Single().Person==b.All[13],"left service");
        vm.ExecutePrior50();tab("驻军");
        var veteran=vm.Entries50.Single(x=>x.Person==b.All[1]);
        Check(veteran.Subtitle.Contains("白马义从") && veteran.Status.Contains("西凉铁骑") && veteran.Status.Contains("洛阳"),
            "historical troop snapshot and current location");
        vm.ExecuteFirst50();
        Check(vm.PickRows.Count==5 && vm.PickRows.All(x=>x.Person.Stationed && !x.Person.Ordered),"garrison filter excludes standing orders");
        vm.ExecutePickCancel();tab("分队");vm.ExecuteFirst50();
        Check(vm.PickRows.Count==5 && vm.PickRows.All(x=>x.Person.Detached && !x.Person.OnMarch),"column-only recall");
        vm.ExecutePickCancel();tab("全员");
        vm.Search50="洛阳";vm.ExecuteFirst50();
        Check(vm.PickRows.Count==5 && vm.PickRows.All(x=>x.Person.Stationed),"picker honors filtered full roster");
        vm.ExecutePickCancel();vm.ExecuteClear50();
        vm.ExecuteFirst50();vm.ExecutePickAll();vm.ExecutePickAccept();
        Check(vm.MarchReview && vm.Confirmable && vm.MarchRows.Count==6 && vm.MorePages &&
            b.Marching.Count==1 && b.Orders().Count()==1,"all eligible soldiers across pages, explicit confirmation");
        vm.ExecuteCommit();
        Check(b.Marching.Count==11 && b.Orders().Count()==1 && b.All[1].Marching.Due==672 && b.All[2].Marching.Due==648 &&
            b.All[1].Marching.Batch==b.All[2].Marching.Batch && b.All[8].Marching.Batch!=b.All[1].Marching.Batch &&
            b.All[1].Stationed && b.All[2].Detached && b.All[0].Squad && b.All[1].Favorite,
            "review dispatch only, honors travel, squad, favorite and previous orders");
        vm.OnFinalize();

        b=ReunionBook51();r=b.Reports[0];l=b.Officer50(b.All[0]);vm=ReunionDesk51(b);
        vm.Reunion51(r,l);
        Check(vm.Entries50.Select(x=>x.Person.No).OrderBy(n=>n).SequenceEqual(new[]{2,3,4,5}),"only the captain's battle-specific subordinates");
        var command=r.Commanders50.First(x=>x.Id==l.Id);
        var oldIds=command.Served51;command.Served51=null;
        vm.ExecuteFirst50();Check(!vm.PickOpen && vm.Desk50 && !vm.First50,"missing historical list cannot use present-day roster");
        vm.ExecutePrior50();command.Served51=oldIds;vm.Gather51(l);
        Check(vm.Entries50.Count==4 && vm.Entries50.All(x=>l.Followers.ContainsKey(x.Person.No)),"all former followers only");
        vm.ExecuteFirst50();vm.PickSearch="#2";vm.ExecutePickAll();
        string previousOwner=b.All[1].PostOwner;b.All[1].PostOwner="changed";
        vm.ExecutePickAccept();
        Check(vm.Desk50 && !vm.MarchReview && b.Marching.Count==1,"stale garrison owner blocked");
        b.All[1].PostOwner=previousOwner;
        vm.ExecutePrior50();vm.Gather51(l);
        int room=1;
        vm.PlanMarch=list=>new List<MarchPlan>{Plan31(list,March.Main,room)};
        vm.ExecuteFirst50();vm.ExecutePickAll();vm.ExecutePickAccept();
        Check(vm.PickMulti && vm.PickCanAccept && vm.PickTitle.Contains("余 1 席") && b.Marching.Count==1,"overbook keeps selection");
        vm.ExecutePickNone();vm.PickSearch="#3";vm.ExecutePickAll();vm.ExecutePickAccept();
        Check(vm.MarchReview && vm.MarchRows.Single().Person==b.All[2],"manual choice by service number");
        room=0;vm.ExecuteCommit();
        Check(!vm.MarchReview && b.Marching.Count==1,"changed capacity blocks confirmation");
        vm.OnFinalize();
        vm=ReunionDesk51(b);vm.Reunion51(r,null);
        vm.PlanMarch=list=>new List<MarchPlan>{Plan31(list,"c/zhao")};
        vm.ExecuteFirst50();vm.ExecutePickAll();vm.ExecutePickAccept();
        Check(vm.Desk50 && !vm.MarchReview && b.Marching.Count==1,"no fallback to another party");
        vm.PlanMarch=list=>{var home=Plan31(list,March.Main);home.Error="交战或围城中";return new List<MarchPlan>{home};};
        vm.ExecuteFirst50();vm.ExecutePickAll();vm.ExecutePickAccept();
        Check(vm.PickOpen && vm.PickTitle.Contains("围城") && b.Marching.Count==1,"blocked march cannot place orders");
        vm.ExecutePickCancel();tab("驻军");vm.Entries50.First(x=>x.Person==b.All[1]).ExecuteChoose();
        Check(vm.ShowCard && vm.Card.Person==b.All[1] && !vm.Desk50,"current soldier record opens from report");
        vm.OnFinalize();
    }
}
