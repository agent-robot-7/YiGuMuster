using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void Views42(Dictionary<string,object> views)
    {
        var previous=UnitFacet.Provider;
        try
        {
            var book=new Book(420);
            var roll=new Roll{Day=2,Date="建安七年二月初六"};
            var records=new Dictionary<string,UnitFacet>();
            Action<string,string,string,int,string,int> add=(id,kind,role,tier,culture,number)=>{
                roll.Get(new UnitKind{Id=id,Label=kind}).Count=number;
                records.Add(id,new UnitFacet{Category=role,Tier=tier,CultureId=culture,CultureName=culture});
            };
            add("r42","西凉铁骑","长杆骑兵",6,"雍凉",4);
            add("s42","白马义从","弓骑兵",7,"幽州",4);
            add("t42","虎豹骑","长杆骑兵",7,"兖州",2);
            add("u42","幽州义勇","单手步兵",2,"幽州",1);
            book.Reconcile(roll);
            UnitFacet.Provider=id=>records.ContainsKey(id)?records[id]:null;
            foreach(var p in book.All){p.Kills=p.No*7%19;p.CombatCount=p.No*3%11+1;}
            Check(book.CreateCorps("同甘营","今日",book.All)==null,"company preview");
            var vm=new RosterVM(book,45,"建安七年七月初四","刘备",x=>{},(k,n)=>"");
            UseGeneralDemo42(vm);
            OpenDuty42(vm);
            vm.DutyPosts.Single(x=>x.Title=="第1伍").ExecuteChoose();
            views["hall-start"]=CaptureDesk(vm);
            vm.ExecuteDutyRank();
            vm.PickGroups.First(r=>r.Title=="6 阶").ExecuteChoose();
            vm.PickGroups.First(r=>r.Title=="7 阶").ExecuteChoose();
            vm.ExecutePickCulture();
            vm.PickGroups.First(r=>r.Title=="雍凉").ExecuteChoose();
            vm.PickGroups.First(r=>r.Title=="幽州").ExecuteChoose();
            vm.PickRows.First().ExecuteChoose();
            views["pick-multi"]=CaptureDesk(vm);
            vm.ExecutePickCancel();
            vm.DutyPeople.First().ExecuteChoose();PickSkill50(vm);
            vm.DutyPosts.Single(x=>x.Title=="主将").ExecuteChoose();
            vm.DutySearch="关羽";vm.DutyPeople.Single().ExecuteChoose();PickSkill50(vm);
            vm.DutyPosts.Single(x=>x.Title=="副将").ExecuteChoose();
            vm.DutySearch="张飞";vm.DutyPeople.Single().ExecuteChoose();PickSkill50(vm);
            vm.ExecuteDutyClear();
            views["hall-general"]=CaptureDesk(vm);
            vm.ExecuteDutyTeams();vm.DutyPosts.First().ExecuteChoose();
            views["camp-teams"]=CaptureDesk(vm);
            vm.DutyPosts.Last().ExecuteChoose();
            views["camp-add"]=CaptureDesk(vm);
            vm.ExecuteDutyBack();vm.ExecuteDutyBack();
            Command27(vm,"现役成员");
            views["camp-leaders"]=CaptureDesk(vm);
            vm.CampLeaders42.First().ExecuteChoose();
            Check(vm.GeneralOpen42 && vm.GeneralName42=="关羽","open commander by portrait");
            views["generals"]=CaptureDesk(vm);
        }
        finally{UnitFacet.Provider=previous;}
    }
}
