using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckPromotion55(UpgradeTree55 tree)
    {
        const string region="lz_jingzhou_Infantry_";
        var baseUnit=new UnitKind{Id=region+"T2_junshi",Label="荆州军士",Tier=2};
        var spear=new UnitKind{Id=region+"T3_chimaojiashi",Label="荆州持矛甲士",Tier=3};
        var sword=new UnitKind{Id=region+"T3_chijianjiashi",Label="荆州持剑甲士",Tier=3};
        var blade=new UnitKind{Id=region+"T4_changjianruishi",Label="荆州长刀锐士",Tier=4};
        var pike=new UnitKind{Id=region+"T4_changmaoruishi",Label="荆州长矛锐士",Tier=4};
        var officer=new UnitKind{Id=region+"T7_xiaodaoshou",Label="校刀手",Tier=7};
        var guard=new UnitKind{Id=region+"T5_jiandunwuwei",Label="荆州剑盾武卫",Tier=5};
        Func<Book> prepare=()=>{
            var b=TrainingBook50(12);var u=b.Corps[0];
            b.Appoint40(b.Commands40[u],Command40.Key(5,0),b.All[5],0,"初九");
            foreach(var p in b.All)
            {
                var k=p.No==1?officer:p.No==6?guard:baseUnit;
                b.Members(p.Kind).Remove(p);
                p.Kind=k.Id;p.Unit=p.Initial=k.Label;b.Members(k.Id).Add(p);
            }
            b.Active.Remove(Horseman50().Id);
            b.All[1].Kills=12;b.All[1].CustomTitle="前锋";b.All[1].Memo="初二入伍";
            return b;
        };
        Func<int,int,Roll> purchase=(spears,swords)=>{
            var r=Stock(baseUnit,10-spears-swords);
            r.Tree55=tree;r.Get(sword).Count=swords;r.Get(spear).Count=spears;
            r.Get(officer).Count=1;r.Get(guard).Count=1;
            r.Change(baseUnit,sword,swords);r.Change(baseUnit,spear,spears);
            return r;
        };

        var one=prepare();var two=prepare();
        var veteran=one.All[1];
        var beforeNotes=veteran.History.Count;
        var roster=new Promotion55(tree,one.OfficerLines55(one.All));
        var hint=roster.For(veteran);
        Check(hint.Goal==officer.Id && hint.Next.Single()==spear.Id &&
            roster.For(one.All[6]).Next.Single()==sword.Id &&
            roster.For(one.All[10])==null,"actual fork, two file leaders and unassigned men");
        var labels=new[]{baseUnit,spear,sword,blade,pike,officer,guard}.ToDictionary(k=>k.Id,k=>k.Label);
        var advice=one.PromotionGuide55(veteran,tree,id=>labels[id]);
        Check(advice.First().Contains("荆州持矛甲士") && advice[1].Contains("校刀手") &&
            advice.Any(x=>x.Contains("荆州持剑甲士    4 人")) && advice.Any(x=>x.Contains("荆州持矛甲士    4 人")) &&
            advice.Any(x=>x.Contains("未定兵系    2 人")) && advice.Any(x=>x.Contains("可战 10 人")),
            "personal route and real branch headcounts before purchasing");
        one.Reconcile(purchase(4,4));
        var reverse=purchase(4,4);reverse.Changes.Reverse();two.Reconcile(reverse);
        Check(Sound(one) && Sound(two) && one.All.Count==12 && one.All.Select(x=>x.Kind).SequenceEqual(two.All.Select(x=>x.Kind)) &&
            one.All.Skip(1).Take(4).All(p=>p.Kind==spear.Id) && one.All.Skip(6).Take(4).All(p=>p.Kind==sword.Id) &&
            one.Members(baseUnit.Id).Select(p=>p.No).SequenceEqual(new[]{11,12}),"split four spears and four swords in either click order");
        Check(one.All[1]==veteran && veteran.History.Count==beforeNotes+1 && veteran.History.Last().Contains("荆州军士 → 荆州持矛甲士") &&
            veteran.Kills==12 && veteran.CustomTitle=="前锋" && veteran.Memo=="初二入伍" && one.CorpsOf(veteran)==one.Corps[0],
            "upgrade keeps original soldier, deeds, title, name, company and a single dated record");
        var saved=ViaSave(one);
        Check(Sound(saved) && saved.All[1].Kind==spear.Id && saved.All[1].No==veteran.No &&
            saved.PromotionGuide55(saved.All[1],tree,id=>labels[id]).First().Contains(blade.Label),"assigned line survives save and follows next fork");

        var shortfall=prepare();shortfall.Reconcile(purchase(2,5));
        Check(shortfall.Members(spear.Id).Select(p=>p.No).SequenceEqual(new[]{2,3}) &&
            shortfall.Members(sword.Id).Select(p=>p.No).SequenceEqual(new[]{7,8,9,10,11}) &&
            shortfall.Members(baseUnit.Id).Select(p=>p.No).SequenceEqual(new[]{4,5,12}),"seniority after route, neutral before conflict");
        var forced=prepare();forced.Reconcile(purchase(0,10));
        Check(forced.Members(sword.Id).Count==10 && !forced.Active.ContainsKey(spear.Id) && Sound(forced),
            "no unauthorized reroute when all are upgraded as swords");
        var partial=prepare();partial.Reconcile(purchase(0,2));
        Check(partial.Members(sword.Id).Select(p=>p.No).SequenceEqual(new[]{7,8}),
            "sword-only purchase leaves older spear candidates for later");
        var wounded=prepare();wounded.All[1].Wounded=true;
        var small=purchase(1,1);small.Get(baseUnit).Wounded=1;
        wounded.Reconcile(small);
        Check(wounded.All[1].Wounded && wounded.All[1].Kind==baseUnit.Id && wounded.All[2].Kind==spear.Id &&
            wounded.All[6].Kind==sword.Id,"wounded veterans do not take healthy slots");

        var mixed=prepare();var chain=purchase(5,4);
        chain.Get(spear).Count=0;chain.Get(blade).Count=4;chain.Get(pike).Count=1;
        chain.Changes.Clear();chain.Change(spear,pike,1);chain.Change(spear,blade,4);
        chain.Change(baseUnit,spear,1);chain.Change(baseUnit,sword,4);chain.Change(baseUnit,spear,4);
        mixed.Reconcile(chain);
        Check(mixed.All.Count==12 && mixed.All.Skip(1).Take(4).All(p=>p.Kind==blade.Id) &&
            mixed.All[10].Kind==pike.Id && mixed.All[11].Kind==baseUnit.Id && Sound(mixed) &&
            mixed.All[1].History.Count(x=>x.Contains(" · 晋升 · "))==2,"out-of-order chain and merged duplicate receipts");
        var next=prepare();
        var noChange=purchase(0,0);next.Reconcile(noChange);
        Check(next.All[1].Kind==baseUnit.Id && next.All[1].History.Count==beforeNotes && Sound(next),"cancelled panel does not promote anyone");

        var detached=prepare();
        var arrival=Stock(baseUnit,12);arrival.Get(officer).Count=1;arrival.Get(guard).Count=1;
        detached.Reconcile(Stock(baseUnit,0),ToColumn(Stock(baseUnit,2),arrival));
        Check(Sound(detached) && detached.Columns["col"].Count==12,"two staffed files and two anonymous native men");
        detached.ColumnUpgrade("col","zhao",baseUnit.Id,sword,12,12,4,"初九",tree);
        Check(detached.All.Count(p=>p.Kind==sword.Id)==2 && detached.All[6].Kind==sword.Id &&
            detached.All[7].Kind==sword.Id && detached.All[1].Kind==baseUnit.Id && Sound(detached),
            "AI promotes the matching file only for the two verified names, never the anonymous remainder");
        var reserve=prepare();var shift=purchase(4,4);shift.Get(sword).Count=2;
        reserve.Reconcile(shift,Move("新野",Stock(sword,0),Stock(sword,2)));
        Check(reserve.Posts["id新野"].Count==2 && reserve.Posts["id新野"].All(p=>p.No>=7 && p.No<=10 && p.Kind==sword.Id)
            && reserve.All.Count==12 && Sound(reserve),"promoted army transfers only assigned sword veterans to garrison");
        var g=new Dictionary<string,string[]>{
            {"a",new[]{"b","c","d"}},{"b",new[]{"ambiguous","onlyB"}},{"c",new[]{"ambiguous"}}
        };
        var merge=new UpgradeTree55(k=>g.ContainsKey(k)?g[k]:null);
        var a=new Person{No=1,Kind="a"};var b2=new Person{No=2,Kind="a"};var c=new Person{No=3,Kind="a"};
        var planner=new Promotion55(merge,new Dictionary<int,string[]>{{1,new[]{"ambiguous"}},{2,new[]{"archer","onlyB"}}});
        var seats=new[]{new Promotion{To="b",Count=1},new Promotion{To="c",Count=1}};
        var assigned=planner.Split(new[]{a,b2,c},seats);
        Check(assigned["b"].Single()==b2 && assigned["c"].Single()==a,"shared downstream path cannot take only compatible seat");
        a.Wounded=true;b2.Wounded=true;
        assigned=planner.Split(new[]{a,b2,c},seats);
        Check(assigned.Values.SelectMany(x=>x).Contains(c),"healthy candidates remain first even without a related officer");
        Console.WriteLine("PASS Jingzhou officer paths, reverse click order, shortages, reserve, conflicting orders, save and two-tier flow");
    }
}
