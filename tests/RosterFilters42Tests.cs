using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    internal static void CheckRosterFilters42()
    {
        var book=new Book(4207);
        var roll=new Roll{Day=1,Date="今日"};
        var info=new Dictionary<string,UnitFacet>();
        Action<string,string,int,string,int> add=(id,category,tier,culture,count)=>{
            roll.Get(new UnitKind{Id=id,Label=id}).Count=count;
            info.Add(id,new UnitFacet{Tier=tier,Category=category,CultureId=culture,CultureName=culture});
        };
        add("甲","长杆骑兵",6,"幽州",13);
        add("乙","长杆骑兵",7,"兖州",11);
        add("丙","弓骑兵",6,"幽州",10);
        add("丁","弓箭手",6,"兖州",4);
        add("戊","弓箭手",7,"幽州",3);
        book.Reconcile(roll);
        var selected=book.All.Where(p=>p.Kind=="甲" || p.Kind=="丙").ToList();
        Check(book.CreateCorps("前锋营","今日",selected.Concat(book.All.Where(p=>p.Kind=="乙")).ToList())==null,
            "roster filter company setup");
        var old=UnitFacet.Provider;
        UnitFacet.Provider=id=>info.ContainsKey(id)?info[id]:null;
        try
        {
            var vm=new RosterVM(book,6,"今日","主公",_=>{},(id,no)=>"");
            Action<string> pick=key=>vm.Groups.Single(g=>g.Key==key).ExecuteChoose();
            vm.ExecuteGroupRole();
            var stale=vm.Groups.Single(x=>x.Key=="弓箭手");
            pick("长杆骑兵");pick("弓骑兵");
            Check(vm.RosterFilters42=="类别 2" && vm.Groups.Count(x=>x.Active)==2 && vm.ListHeader.Contains("34 人"),
                "same dimension is an inclusive union");
            vm.ExecuteGroupCulture();
            stale.ExecuteChoose();
            Check(vm.Groups[0].Active && vm.GroupFiltered && vm.RosterFilters42=="类别 2" && vm.Groups.Count==3,
                "a fresh dimension is unrestricted, other choices stay visible and stale rows are inert");
            pick("幽州");
            Check(vm.ListHeader.Contains("23 人") && vm.RosterFilters42=="类别 2 · 文化 1" && vm.HaveNext,
                "intersection across dimensions");
            vm.ExecuteMarchPick();vm.ExecuteNext();vm.ExecuteMarchAll();
            Check(vm.Picking31 && vm.MarchSendLabel=="调遣 23 人" && vm.Soldiers.All(x=>x.SelectedTroop),
                "march selection across pages only includes the filtered set");
            vm.ExecuteGroupRank();pick("6");vm.ExecuteGroupName();pick("甲");pick("丙");
            Check(vm.ListHeader.Contains("23 人") && vm.RosterFilters42=="类别 2 · 阶数 1 · 文化 1 · 名称 2",
                "four dimensions and multiple active IDs");
            vm.SearchText="特殊筛选无结果";vm.ExecuteMarchAll();
            Check(vm.IsEmpty && vm.Groups.Count(x=>x.Active && x.Subtitle=="0 人")==2 && vm.MarchSendLabel=="调遣 23 人",
                "all selected missing rows remain visible without widening");
            vm.ExecuteClear();pick("甲");
            Check(vm.ListHeader.Contains("10 人") && vm.Soldiers.All(x=>x.SelectedTroop && x.Person.Kind=="丙"),
                "toggle one choice off");
            pick("");vm.ExecuteGroupRole();pick("长杆骑兵");pick("弓骑兵");pick("弓箭手");
            Check(vm.IsEmpty && vm.RosterFilters42=="类别 1 · 阶数 1 · 文化 1" && vm.MarchSendLabel=="调遣 23 人",
                "conflicting criteria yield an empty result");
            vm.ExecuteGroupRank();pick("");
            Check(vm.Soldiers.Count==3 && vm.Soldiers.All(x=>x.Person.Kind=="戊" && !x.SelectedTroop),
                "clear only the current dimension, picks do not leak");
            vm.ExecuteAll();
            Check(vm.ListHeader.Contains("41 人") && !vm.GroupFiltered && !vm.RosterFiltered42 &&
                vm.RosterFilters42=="" && vm.MarchSendLabel=="调遣 23 人","global clear retains marching selection");
            vm.ExecuteMarchPick();vm.ExecuteGroupRole();pick("长杆骑兵");pick("弓骑兵");vm.ExecuteGroupCulture();pick("幽州");
            vm.ExecuteBatch();vm.ExecuteSelectAll();
            Check(book.All.All(p=>p.Squad==selected.Contains(p)), "bulk squad command uses the same intersection");
            vm.ExecuteBatch();
            var focus=vm.Card.Person;
            vm.ExecuteOwnCamp();Command27(vm,"现役成员");
            Check(!vm.RosterFiltered42 && vm.ListHeader.Contains("34 人"),"company starts unfiltered");
            pick("甲");pick("乙");vm.ExecuteGroupRank();pick("7");
            Check(vm.ListHeader.Contains("11 人") && vm.Soldiers.All(x=>x.Person.Kind=="乙"),"filters in camp roster");
            vm.ExecuteFriendBack();vm.ExecuteArchiveBack();
            Check(vm.RosterFilters42=="类别 2 · 文化 1" && vm.Card.Person==focus && vm.ListHeader.Contains("23 人"),
                "return from company restores the previous combination and person");
            vm.ExecuteReports();
            Check(vm.ReportTabs && !vm.RosterFiltered42 && !vm.GroupFiltered,"no troop filters applied to battle selection");
            vm.Sections[0].ExecuteChoose();
            Check(!vm.RosterFiltered42 && vm.ListHeader.Contains("41 人"),"section switch clears the old combination");
            vm.OnFinalize();
            var wide=new Book(4208);
            var many=new Roll{Day=1,Date="今日"};
            for(int i=0;i<20;i++)
                many.Get(new UnitKind{Id="wide"+i,Label="将士"+i.ToString("00")}).Count=1;
            wide.Reconcile(many);
            vm=new RosterVM(wide,10,"今日","主公",_=>{},(id,no)=>"");
            var first=vm.Groups[1];first.ExecuteChoose();vm.ExecuteGroupNext();
            var second=vm.Groups[2];second.ExecuteChoose();
            Check(vm.Soldiers.Count==2 && vm.Soldiers.All(x=>x.Person.Kind==first.Key || x.Person.Kind==second.Key),
                "group union across multiple left pages");
            vm.ExecuteGroupBack();Check(vm.Groups[1].Active && !vm.Groups[0].Active,"prior group remains checked");
            vm.Groups[0].ExecuteChoose();
            Check(!vm.RosterFiltered42 && vm.ListHeader.Contains("20 人"),"clear one dimension across group pages");
            vm.OnFinalize();
        }
        finally{UnitFacet.Provider=old;}
    }
}
