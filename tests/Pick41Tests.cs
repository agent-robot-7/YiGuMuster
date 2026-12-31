using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using YiGuMuster;

internal static partial class Scenarios
{
    internal static void CheckPick41()
    {
        var old=UnitFacet.Provider;
        try
        {
            UnitFacet.Provider=k=>k=="tk_new_army_0"?
                new UnitFacet{Tier=7,CultureId="wei",CultureName="魏"}:
                new UnitFacet{Tier=3,CultureId="calradia",CultureName="卡拉德"};
            var b=new Book(217);
            for(int i=1;i<=29;i++)
            {
                var p=BindingSoldier(i);
                p.Exit="";p.Name="陈"+i;p.Kind="tk_new_army_"+(i<=18?0:i%9);
                p.Unit=i<=18?"长枪兵":"卫士"+(i%9);
                p.Favorite=i==1 || i==6;p.Squad=i==2 || i==28;
                p.Battles=i==3?42:1;p.Kills=i==5?50:3;
                for(int j=0;j<8;j++)p.Note("初一","从军"+j);
                b.Register(p);
            }
            var vm=new RosterVM(b,90,"今日","主公",x=>{},(k,n)=>k+n);
            var original=vm.Card;
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var single=typeof(RosterVM).GetMethod("PickOne41",flags);
            var multiple=typeof(RosterVM).GetMethod("PickMany41",flags);
            var people=b.All.Skip(1).Reverse().ToList();
            int calls=0;
            List<Person> result=null;
            Action<List<Person>> finish=list=>{
                Check(!vm.PickOpen && vm.Card==original,"parent restored before selection callback");
                calls++;result=list;
            };
            Action<Person> choose=p=>finish(new List<Person>{p});
            Func<Person,string> info=p=>p.No==2?"部曲待补":new string('令',40);
            Action many=()=>multiple.Invoke(vm,new object[]{"补入",people.Concat(new Person[]{null,people[0]}),finish,"确认补入",info});
            Action one=()=>single.Invoke(vm,new object[]{"兵甲",people,choose,"查看兵甲",info});
            one();
            Check(vm.PickOpen && !vm.PickMulti && vm.PickRows.Count==8 && vm.PickGroups.Count==7 &&
                vm.PickName && vm.PickRows[0].Person==people[0] && vm.PickRows[0].Active &&
                vm.PickCard.Person==people[0] && vm.PickRows[0].HasPortrait && vm.PickInfo.Length==27 &&
                !vm.PickRows.Any(x=>x.SelectedTroop) && !vm.PickCanAccept,"first card is preview only, independent of squad");
            vm.ExecutePickAccept();vm.ExecutePickAll();
            Check(vm.PickOpen && !vm.PickCanAccept && calls==0,"single needs explicit click");
            vm.PickCard.ExecuteOlder();
            Check(vm.PickCard.CanNewer && !original.CanNewer,"independent history paging");
            vm.PickRows[1].ExecuteChoose();
            Check(vm.PickSummary.Contains(people[1].Number) && vm.PickCanAccept,"show exact service number before a single order");
            vm.ExecutePickNext();vm.ExecutePickAccept();
            Check(vm.PickOpen && !vm.PickCanAccept && calls==0 && vm.PickCard.Person==people[8] &&
                vm.PickRows.All(row=>!row.SelectedTroop),"next page cannot submit an off-page choice");
            vm.PickRows[0].ExecuteChoose();vm.ExecutePickPrev();vm.ExecutePickAccept();
            Check(vm.PickOpen && !vm.PickCanAccept && calls==0 && vm.PickCard.Person==people[0],
                "previous page cannot restore or reuse a hidden single choice");
            vm.PickRows[2].ExecuteChoose();vm.ExecutePickReverse();vm.ExecutePickAccept();
            Check(vm.PickOpen && !vm.PickCanAccept && calls==0,"reversing order cannot retain a hidden target");
            vm.ExecutePickReverse();
            vm.PickSearch="#0001";
            Check(vm.PickEmpty && !vm.PickHasCard && !vm.PickNext,"search never adds people outside the supplied candidates");
            vm.PickSearch="部曲待补";
            Check(vm.PickRows.Single().Person.No==2 && vm.PickInfo=="部曲待补","custom candidate note searchable");
            vm.PickRows[0].ExecuteChoose();
            Check(vm.PickCanAccept && vm.PickRows[0].SelectedTroop && calls==0,"single confirmation required");
            vm.PickSearch="收藏";
            Check(vm.PickRows.Single().Person.No==6 && !vm.PickCanAccept,"single hidden by new search not submitted");
            vm.ExecutePickClear();vm.ExecutePickSort();vm.ExecutePickCombat();
            Check(vm.PickRows[0].Person.No==3,"sort by battles");
            vm.ExecutePickSort();vm.ExecutePickKills();Check(vm.PickRows[0].Person.No==5,"sort by kills");
            vm.ExecutePickSort();vm.ExecutePickNumber();Check(vm.PickSortLabel=="军籍" && vm.PickDown,"military number order");
            vm.ExecutePickReverse();
            Check(vm.PickUp && vm.PickRows[0].Person.No==2 && !vm.PickCanAccept,"reverse military numbers without selecting");
            vm.ExecutePickSort();vm.ExecutePickOriginal();Check(vm.PickSortLabel=="原序" && vm.PickRows[0].Person==people[0],"return to original order");
            var oldRow=vm.PickRows[1];
            oldRow.ExecuteChoose();vm.PickRows[2].ExecuteChoose();oldRow.ExecuteChoose();
            Check(vm.PickRows.Count(x=>x.SelectedTroop)==1 && vm.PickCard.Person==people[2],"safe single replacement and stale row");
            vm.ExecutePickAccept();vm.ExecutePickAccept();
            Check(!vm.PickOpen && calls==1 && result.Single()==people[2],"single exact person, only once");

            many();oldRow.ExecuteChoose();
            var oldGroup=vm.PickGroups[1];
            vm.ExecutePickGroupNext();oldGroup.ExecuteChoose();
            Check(vm.PickGroupPrev && !vm.PickCanAccept && vm.PickRows[0].Person==people[0],"ignore stale groups and rows");
            vm.ExecutePickGroupPrev();vm.ExecutePickRole();
            Check(vm.PickRole && vm.PickGroups[1].Title=="长杆步兵" && vm.PickGroupNext,"nine troop categories");
            vm.ExecutePickGroupNext();Check(vm.PickGroups.Count==4,"last three roles and all");
            vm.ExecutePickRank();
            Check(vm.PickRank && vm.PickGroups[1].Title=="7 阶","rank descending");
            vm.ExecutePickCulture();
            Check(vm.PickCulture && vm.PickGroups.Last().Title=="其他","combine unassigned cultures");
            vm.ExecutePickName();vm.PickGroups.First(g=>g.Key=="tk_new_army_0").ExecuteChoose();
            vm.PickSearch="#0029";vm.ExecutePickAll();
            Check(vm.PickEmpty && !vm.PickCanAccept,"failed group query cannot widen all");
            vm.PickSearch="长枪兵";vm.ExecutePickAll();
            Check(vm.PickRows.All(x=>x.SelectedTroop) && vm.PickNext,"select all filtered, not just this page");
            vm.ExecutePickNext();vm.ExecutePickNext();
            Check(!vm.PickNext && vm.PickPrev && vm.PickRows.Single().SelectedTroop,"all seventeen across three pages");
            vm.ExecutePickNone();vm.ExecutePickPrev();
            var stale=vm.PickRows[3];stale.ExecuteChoose();stale.ExecuteChoose();
            Check(vm.PickRows.Count(x=>x.SelectedTroop)==1,"stale click cannot toggle again");
            vm.ExecutePickAll();
            vm.PickGroups[0].ExecuteChoose();vm.PickSearch="#29";vm.PickRows.Single().ExecuteChoose();
            vm.PickSearch="已选";
            Check(vm.PickSummary.Contains("18 人") && vm.PickRows.All(x=>x.SelectedTroop),"multi retains selections across groups");
            vm.ExecutePickAccept();
            Check(calls==2 && result.SequenceEqual(people.Where(p=>p.No==29 || p.No<=18)),"filtered picks returned once in source order");
            many();vm.PickSearch="自选队";vm.ExecutePickAll();vm.ExecutePickCancel();vm.ExecutePickAccept();
            Check(vm.Card==original && calls==2 && !vm.PickOpen && vm.PickRows.Count==0 &&
                b.All.Where(p=>p.Squad).Select(p=>p.No).SequenceEqual(new[]{2,28}),"cancel preserves parent and squad");
            multiple.Invoke(vm,new object[]{"空",new Person[0],finish,"确定",null});
            Check(vm.PickEmpty && !vm.PickCanAccept && !vm.PickNext,"empty candidates");
            vm.ExecutePickCancel();

            many();vm.ExecutePickRole();
            Check(!vm.PickFiltered42 && vm.PickFilters42=="" && vm.PickGroups[0].Active,"fresh modal has no prior filters");
            vm.PickGroups[1].ExecuteChoose();
            Check(vm.PickGroups[2].Count=="2 人" && vm.PickSummary.Contains("筛中 18 人"),"sibling counts ignore the current dimension");
            vm.PickGroups[2].ExecuteChoose();
            Check(vm.PickGroups.Count(g=>g.Active)==2 && vm.PickSummary.Contains("筛中 20 人") &&
                !vm.PickCanAccept && vm.PickFilters42=="类别 2","two roles form a union without selecting soldiers");
            vm.ExecutePickGroupNext();vm.PickGroups[1].ExecuteChoose();
            Check(vm.PickSummary.Contains("筛中 21 人") && vm.PickFilters42=="类别 3","group selection spans pages");
            vm.ExecutePickCulture();vm.PickGroups.Single(g=>g.Title=="其他").ExecuteChoose();
            Check(vm.PickFilters42=="类别 3 · 文化 1" && vm.PickRows.Select(x=>x.Person.No).SequenceEqual(new[]{28,24,19}),
                "other culture intersects three roles");
            vm.ExecutePickAll();vm.ExecutePickRank();
            Check(vm.PickGroups[1].Count=="0 人" && vm.PickGroups[2].Count=="3 人","counts reflect all other dimensions");
            vm.PickGroups[1].ExecuteChoose();vm.ExecutePickAll();
            Check(vm.PickEmpty && vm.PickEmptyText42.Contains("筛选") && vm.PickCanAccept &&
                vm.PickSummary.Contains("已选 3 人"),"empty intersection never widens a bulk order");
            vm.PickGroups[2].ExecuteChoose();
            Check(vm.PickRows.Count==3 && vm.PickRows.All(x=>x.SelectedTroop),"adding another rank widens only that dimension");
            vm.PickGroups[2].ExecuteChoose();
            Check(vm.PickEmpty && vm.PickGroups[1].Active && !vm.PickGroups[2].Active,"repeat click removes just one filter");
            vm.PickGroups[0].ExecuteChoose();vm.ExecutePickRole();
            Check(vm.PickGroupPrev && vm.PickGroups[1].Active && vm.PickFilters42=="类别 3 · 文化 1" &&
                vm.PickRows.Count==3,"all clears only one tab and previous tab retains its page");
            vm.PickGroups[0].ExecuteChoose();
            Check(vm.PickFilters42=="文化 1" && vm.PickSummary.Contains("筛中 10 人"),"all roles retains culture filter");
            vm.PickSearch="#2";
            Check(vm.PickEmpty,"search and grouping intersect");
            vm.ExecutePickReset42();
            Check(!vm.PickFiltered42 && vm.PickSearch=="#2" && vm.PickRows.Single().Person.No==2 &&
                !vm.PickRows[0].SelectedTroop && vm.PickCanAccept,"reset groups preserves search and hidden multi-selection");
            vm.PickGroups[2].ExecuteChoose();vm.ExecutePickClear();
            Check(!vm.PickFiltered42 && vm.PickSearch=="" && vm.PickSummary.Contains("筛中 28 人") &&
                vm.PickSummary.Contains("已选 3 人"),"clear all criteria leaves the chosen roster alone");
            vm.ExecutePickAccept();
            Check(calls==3 && result.Select(p=>p.No).SequenceEqual(new[]{28,24,19}),"multi-filter returns chosen people once in source order");

            one();vm.ExecutePickRank();vm.PickGroups[1].ExecuteChoose();
            vm.PickRows[0].ExecuteChoose();vm.ExecutePickCulture();vm.PickGroups.Single(g=>g.Title=="其他").ExecuteChoose();
            vm.ExecutePickAccept();
            Check(vm.PickOpen && !vm.PickCanAccept && vm.PickEmpty && calls==3,"hidden single order cannot survive a second dimension");
            vm.ExecutePickClear();vm.ExecutePickAccept();
            Check(vm.PickOpen && !vm.PickCanAccept && calls==3,"clearing cannot reactivate a hidden single order");
            vm.ExecutePickCancel();

            var report=new Dictionary<int,WarRow>{
                {2,new WarRow{No=2,Kills=9,Unit="初战步卒",Officers=new[]{"徐晃"}}},
                {5,new WarRow{No=5,Kills=1,Unit="初战弓手",Dead=true}}};
            typeof(RosterVM).GetMethod("PickBattle41",flags).Invoke(vm,new object[]{"论功行赏",people,choose,"封赏",null,report});
            Check(vm.PickRows.Count==2 && vm.PickRows[0].Count=="本场 1 杀" && vm.PickRows[0].Status=="阵亡" &&
                vm.PickRows[0].Subtitle=="战时 初战弓手" && vm.PickCard.Kills!="1","battle snapshot and career remain distinct");
            Check(vm.PickGroups[0].Title.Contains("现军籍") && vm.PickGroups.Count==2 && vm.PickGroups[1].Title=="长枪兵",
                "historical labels do not create imaginary troop groups");
            vm.PickGroups[1].ExecuteChoose();vm.PickSearch="初战步卒";
            Check(vm.PickRows.Single().Person.No==2 && vm.PickCard.Unit=="长枪兵","search by the battlefield troop name");
            vm.PickSearch="长枪兵";
            Check(vm.PickRows.Count==2,"current unit searchable alongside both historical names");
            vm.PickSearch="";
            vm.ExecutePickRank();vm.PickGroups[1].ExecuteChoose();
            Check(vm.PickFilters42.Contains("名称 1") && vm.PickFilters42.Contains("阶数 1") && !vm.PickCanAccept,
                "historical reports use the same dimensional intersection without preselection");
            vm.ExecutePickSort();vm.ExecutePickKills();
            Check(vm.PickRows[0].Person.No==2 && vm.PickRows[0].Status=="破将 1","battle kills outrank higher career kills");
            vm.PickSearch="阵亡";Check(vm.PickRows.Single().Person.No==5,"filter on battle casualties");
            vm.ExecutePickCancel();
        }
        finally{UnitFacet.Provider=old;}
    }
}
