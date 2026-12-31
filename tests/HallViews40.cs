using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckHallViews40(Dictionary<string,object> views)
    {
        // Use the same command appointments, school contracts and battle rows as a
        // campaign. No preview writes into the main sample or opens a native trader.
        var b=new Book(407);
        b.Reconcile(Stock(new UnitKind{Id="tk_new_army_7",Label="白马义从"},15));
        var chief=b.All[0];var teacher=b.All[1];
        chief.Name="吴延年";teacher.Name="陈衡";
        b.All[2].Name="韩昭";b.All[3].Name="许安";b.All[4].Name="杨钧";
        const string first="建安六年二月十三";
        Check(b.CreateCorps("同甘营",first,b.All)==null,"preview camp");
        var camp=b.Corps.Single();
        b.Arrange40(camp,b.Pending40(camp),first);
        var c=b.Commands40[camp];
        b.Appoint40(c,Command40.Key(c.Seats[chief.No].Slot,1),chief,0,first);
        Check(b.Duty40(chief)=="什长" && b.Apprentice40(teacher,chief,5,first)=="","preview mentor and command");
        b.RenameSchool40(teacher,"飞羽门",first);
        var arms=new MockBag40{Qty=3};
        Check(b.Issue40(chief,new Arm40{Item="sample_spear",Name="精制长槊",Slot=0},arms,first)==null &&
            b.Issue40(chief,new Arm40{Item="sample_bow",Name="角弓",Slot=1},arms,first)==null &&
            b.Issue40(chief,new Arm40{Item="sample_armor",Name="玄铁札甲",Slot=6},arms,first)==null &&
            b.NameArm40(chief,b.Slot40(chief,0),"破阵",first) && arms.Qty==0,"three issued preview items");
        for(int i=1;i<=15;i++)
        {
            var report=new WarReport{Day=50+i,Date="建安六年三月"+i+"日",Own=true,
                Title="博望附近 · 野战防守 · 对阵张辽 · 胜利"};
            foreach(var p in b.All)
            {
                var row=new WarRow{No=p.No,Unit=p.Unit,Fought=true,Kills=p==chief?4:p.No%3};
                if(p==chief && i==15)row.Officers=new[]{"张辽"};
                row.Credit(p,false);p.Battles++;report.Rows.Add(row);
            }
            b.Reports.Add(report);b.Audit40(report.Date);
        }
        const string today="建安六年三月十六";
        Check(b.Apprentice40(chief,b.All[2],0,today)=="" && b.Apprentice40(chief,b.All[3],4,today)=="",
            "preview school has three generations");
        var vm=new RosterVM(b,66,today,"徐凤年",x=>{},(k,n)=>"");
        vm.OpenReport(b.Reports.Last());
        Check(vm.HallEntry && vm.HallEntryLabel=="论功行赏" && vm.Card.Person==chief,"entry from battle");
        vm.ExecuteHall40();
        Action<string> snapshot=key=>{
            Check(vm.HallBrowse && vm.HallRows.Count>0 && vm.HallDuty=="什长" && vm.HallSubject==chief.Name,
                "hall preview "+key+" loaded: "+vm.HallHint);
            views["hall-"+key]=CaptureDesk(vm);
        };
        Action<string> pick=label=>vm.HallRows.Single(x=>x.Title==label).ExecuteChoose();
        snapshot("home");
        pick("军职与编伍");snapshot("duty");
        vm.ExecuteHallMentor();snapshot("mentor");
        pick("师门谱系");snapshot("school");
        vm.ExecuteHallBack();pick("收徒");
        vm.HallSearch=b.All[4].Number;pick(b.All[4].Name);
        Check(vm.HallRows.Count==7,"preview all seven disciplines");
        snapshot("lesson");
        vm.ExecuteHallGear();snapshot("gear");
        pick("兵器一");pick("收回背包");
        Check(vm.HallAsk && vm.HallInfo.Contains("破阵"),"receipt before reclaim");
        vm.ExecuteHallBack();pick("为兵甲赐名");
        vm.HallAnswer="虎啸";vm.ExecuteHallYes();vm.ExecuteHallYes();
        Check(b.Gear40[0].Alias=="虎啸" && b.Gear40[0].Fights==15 && b.Gear40.Count==3 &&
            b.Gear40[0].Trail.Count(x=>x.Contains("虎啸"))==1,"edit once, no transfer");
        vm.ExecuteHallReward();snapshot("grant");
        vm.ExecuteHallHome();vm.ExecuteHallClose();
        Check(!vm.HallOpen && vm.Brief && vm.Card.Person==chief,"browsing the hall preserves the selected battle");
        vm.OnFinalize();
    }
}
