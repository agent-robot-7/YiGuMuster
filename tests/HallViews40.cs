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
        const int veterans=25;
        var roll=Stock(new UnitKind{Id="tk_new_army_7",Label="白马义从",Mounted=true},veterans);
        foreach(string unit in new[]{"西凉铁骑","青州弓手","并州飞骑","中原锐士","荆州枪兵"})
            roll.Get(new UnitKind{Id="zz_preview_"+unit,Label=unit}).Count=3;
        b.Reconcile(roll);
        string[] names={
            "吴延年","陈衡","韩昭","许安","杨钧","冯烈","孟平","魏子韬","董峻","刘恺",
            "薛朗","杜宁","孙策之","沈忠","白敬","程望","蒋通","李清河","黄俭","谢铮",
            "裴绍","周闻","何济","唐信","曹骏","耿平","陆钧","田松","邓勉","郭安国",
            "赵毅","卫朔","宋攸","秦放","方仲达","罗维","林嵩","梁澈","陶令","徐武"
        };
        foreach(var p in b.All)p.Name=names[p.No-1];
        var chief=b.All[0];var teacher=b.All[1];
        teacher.CustomTitle="飞羽教头";b.All[2].CustomTitle="白马先锋";
        b.All[5].Favorite=true;
        var generals=new Dictionary<string,string>{
            {"lord","徐凤年"},{"zhao","赵云"},{"guan","关羽"},{"zhang","张飞"},{"chen","陈到"},
            {"zhou","周仓"},{"liao","廖化"},{"ping","关平"},{"ma","马超"}
        };
        const string first="建安六年二月十三";
        Check(b.CreateCorps("同甘营",first,b.All.Take(veterans))==null,"preview camp");
        var camp=b.Corps.Single();
        // Preview an actual unorganised camp before adding any seats or officers.
        var start=new RosterVM(b,41,first,"徐凤年",x=>{},(k,n)=>"");
        start.OfficerSource=()=>generals;
        start.SearchText="#"+chief.Number;
        start.ExecuteCorps();Command27(start,"军职任免");
        Check(start.DutyOpen && !start.HallBrowse && !b.Commands40.ContainsKey(camp),"first formation has no appointments");
        views["hall-start"]=CaptureDesk(start);
        start.ExecuteDutyBack();start.ExecuteHallClose();start.OnFinalize();
        Check(b.OfficerCorps(camp,false,"zhao","赵云")==null,"preview commanding general");
        b.Arrange40(camp,b.Pending40(camp),first);
        var c=b.Commands40[camp];
        b.Appoint40(c,Command40.Key(c.Seats[chief.No].Slot,1),chief,0,first);
        foreach(int i in new[]{1,10,20})
            b.Appoint40(c,Command40.Key(c.Seats[b.All[i].No].Slot,0),b.All[i],0,first);
        Check(b.Duty40(chief)=="什长" && b.Apprentice40(teacher,chief,5,first)=="","preview mentor and command");
        b.RenameSchool40(teacher,"飞羽门",first);
        var arms=new MockBag40{Qty=3};
        Check(b.Issue40(chief,new Arm40{Item="sample_spear",Name="精制长槊",Slot=0},arms,first)==null &&
            b.Issue40(chief,new Arm40{Item="sample_bow",Name="角弓",Slot=1},arms,first)==null &&
            b.Issue40(chief,new Arm40{Item="sample_armor",Name="玄铁札甲",Slot=6},arms,first)==null &&
            b.NameArm40(chief,b.Slot40(chief,0),"破阵",first) && arms.Qty==0,"three issued preview items");
        string[] fields={"宛县附近 · 迎击敌袭 · 对阵曹仁","新野附近 · 野战进攻 · 对阵李典",
            "樊城 · 守城 · 对阵于禁","叶县附近 · 野战进攻 · 对阵乐进","博望附近 · 野战防守 · 对阵张辽"};
        for(int i=1;i<=15;i++)
        {
            var report=new WarReport{Day=50+i,Date="建安六年三月"+i+"日",Own=true,
                Title=fields[(i-1)%fields.Length]+" · 胜利"};
            foreach(var p in b.All.Take(veterans))
            {
                if(p!=teacher && i<=((p.No-1)*3)%8)continue;
                var row=new WarRow{No=p.No,Unit=p.Unit,Fought=true,Kills=p==chief?4:(p.No+3*i)%4,CommandSource40="main"};
                if(p==chief && i==15)row.Officers=new[]{"张辽"};
                if(row.Kills>0 && (p.No+i)%5==0){
                    var kill=new EliteKill{Id="tiger",Name="虎豹骑",Tier=6,Kills=1};
                    row.Elites.Add(kill);kill.Accumulate(p.Elites);
                }
                row.Credit(p,i%5==3);p.Battles++;report.Rows.Add(row);
                p.Note(report.Date,"参战 · "+report.Title+(row.Kills>0?" · 斩敌 "+row.Kills+" 人":""));
            }
            b.Reports.Add(report);b.Audit40(report.Date);
        }
        const string today="建安六年三月十六";
        Check(b.EnlistCorps(camp,today,b.All.Skip(veterans))==null && b.Pending40(camp).Count==15,"new troops awaiting formation");
        Check(b.Apprentice40(chief,b.All[2],0,today)=="" && b.Apprentice40(chief,b.All[3],4,today)=="",
            "preview school has three generations");
        var vm=new RosterVM(b,66,today,"徐凤年",x=>{},(k,n)=>"");
        vm.OfficerSource=()=>generals;
        vm.OpenReport(b.Reports.Last());
        Check(vm.ReportTools42 && vm.Card.Person==chief,"entry from battle");
        vm.ExecuteDebrief42();
        Action<string> snapshot=key=>{
            Check(vm.HallBrowse && vm.HallRows.Count>0 && vm.HallDuty=="什长" && vm.HallSubject==chief.Name,
                "hall preview "+key+" loaded: "+vm.HallHint);
            views["hall-"+key]=CaptureDesk(vm);
        };
        Action<string> pick=label=>vm.HallRows.Single(x=>x.Title==label).ExecuteChoose();
        Check(vm.PickOpen && vm.PickRows.First().Person==chief && vm.PickInfo.Contains("破将 1"),
            "battle-specific merits appear before career totals");
        vm.PickRows[0].ExecuteChoose();
        views["pick-grant"]=CaptureDesk(vm);
        vm.ExecutePickCancel();
        vm.ExecuteCorps();Command27(vm,"军职任免");
        Check(vm.HallOpen && vm.DutyOpen && !vm.DutyPlan && !vm.HallBrowse &&
            vm.DutyPosts.Count>0 && vm.DutyPeople.Count>=6,"incumbent sergeant and candidates");
        views["hall-duty"]=CaptureDesk(vm);
        vm.ExecuteDutyAuto();
        Check(vm.DutyOpen && vm.DutyPlan && c.Seats.Count==veterans,"reinforcements preview before confirmation");
        views["hall-plan"]=CaptureDesk(vm);
        vm.ExecuteDutyBack();
        Check(vm.DutyOpen && !vm.DutyPlan && b.Pending40(camp).Count==15 &&
            c.Posts.Values.Count(x=>x.Chief!=0)==4,"cancel proposed appointments without changing camp");
        vm.ExecuteDutyGenerals();
        var principal=vm.DutyPosts.FirstOrDefault(x=>x.Title.Contains("主将"));
        if(principal!=null && !principal.Active)principal.ExecuteChoose();
        Check(vm.DutyOpen && vm.DutyPosts.Count>0 && vm.DutyPeople.Count>=6,"choose the camp general");
        views["hall-general"]=CaptureDesk(vm);
        vm.ExecuteDutyBack();
        Check(vm.AtCamp && !vm.DutyOpen && camp.ChiefName=="赵云","return to camp");
        vm.DismissDetail();
        vm.SearchText="#"+chief.Number;
        if(!vm.ShowCard){vm.Sections[0].ExecuteChoose();vm.SearchText="#"+chief.Number;}
        Check(vm.ShowCard && vm.Card.Person==chief,"selected soldier");
        vm.ExecuteDossierMentor();snapshot("mentor");
        pick("师门谱系");snapshot("school");
        vm.ExecuteHallBack();pick("收徒");
        Check(vm.PickOpen && vm.PickRows.Count>1,"apprentice candidates in the common picker");
        vm.PickRows[1].ExecuteChoose();
        views["pick-person"]=CaptureDesk(vm);
        vm.PickSearch=b.All[4].Number;
        Check(vm.PickOpen && vm.PickRows.Count==1,"choose an apprentice by service number");
        vm.PickRows[0].ExecuteChoose();vm.ExecutePickAccept();
        Check(vm.HallRows.Count==7,"preview all seven disciplines");
        snapshot("lesson");
        vm.ExecuteHallClose();vm.ExecuteDossierReward();pick("赐予装备");
        var items41=(List<KeyValuePair<Arm40,int>>)typeof(RosterVM).GetField("kitStock",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(vm);
        var names41=new[]{"大汉围巾","玄色兜鍪","两当铠","精制环首刀","步弓","雕翎箭","坚固的精铁护臂","牛皮战靴","虎纹重甲"};
        int[] slots41={9,5,6,0,0,0,8,7,6};
        for(int i=0;i<names41.Length;i++)
            items41.Add(new KeyValuePair<Arm40,int>(new Arm40{Item="example"+i,Name=names41[i],Slot=slots41[i]},1+i%3));
        typeof(RosterVM).GetMethod("BagRows41",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(vm,null);
        Check(vm.KitOpen41 && vm.KitBag41.Count==8 && vm.KitNext,"paginated kit");
        int receipts=b.Gear40.Count;
        // The in-game inventory provider is absent here. Clear its empty-bag
        // notice after loading the mock items used by this proof.
        typeof(RosterVM).GetField("kitTip",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(vm,"");
        views["kit-name"]=CaptureDesk(vm);
        vm.KitBag41[2].ExecuteChoose();
        Check(vm.KitReady && vm.KitAction=="确认换装" && vm.KitDetail.Contains("玄铁札甲") && vm.KitBody41[2].Status=="试穿","issued armor replacement preview");
        vm.ExecuteKitCancel();
        vm.TrackKit41(1150,275,true,true,false);vm.TrackKit41(330,345,false,true,false);
        Check(vm.KitDragging && !vm.KitReady,"drag is not an order");
        vm.TrackKit41(100,351,false,false,true);
        Check(!vm.KitDragging && vm.KitReady && vm.KitDeal.Contains("大汉围巾") && vm.KitBody41[1].Status=="试穿" &&
            b.Gear40.Count==receipts && b.Slot40(chief,9)==null,"shoulder preview without item loss");
        snapshot("gear");
        vm.ExecuteKitCancel();
        vm.KitBag41[3].ExecuteChoose();vm.KitWeapons41[3].ExecuteChoose();
        Check(vm.KitReady && vm.KitWeapons41[3].Status=="试穿","move before confirming");
        Check(vm.DismissDetail() && vm.KitOpen41 && !vm.KitReady && b.Gear40.Count==receipts,"escape clears pending gear");
        vm.TrackKit41(1150,275,true,true,false);vm.TrackKit41(100,200,false,false,true);
        Check(!vm.KitReady && vm.KitNote.Contains("不符") && b.Gear40.Count==receipts,"wrong slot declines");
        vm.KitBag41[0].ExecuteChoose();vm.ExecuteKitGive();vm.ExecuteKitGive();
        Check(!vm.KitReady && b.Gear40.Count==receipts && b.Slot40(chief,9)==null,"a missing live bag blocks a double click");
        Check(vm.KitMayName42,"direct naming entry");
        vm.ExecuteKitName42();pick("兵器一");
        Check(vm.HallEdit && vm.HallInfo.Contains("兵器一"),"pick issued item");
        vm.HallAnswer="流光";vm.ExecuteHallYes();
        Check(vm.KitOpen41 && vm.KitMayName42 && b.Gear40.Count==receipts && b.Slot40(chief,0).Alias=="流光",
            "named item returns to the same soldier with no transfer");
        vm.ExecuteKitName42();pick("兵器一");vm.HallAnswer="破阵";vm.ExecuteHallYes();
        pick("兵器一");pick("收回背包");
        Check(vm.HallAsk && vm.HallInfo.Contains("破阵"),"receipt before reclaim");
        vm.ExecuteHallBack();pick("为兵甲赐名");
        vm.HallAnswer="虎啸";vm.ExecuteHallYes();vm.ExecuteHallYes();
        Check(b.Gear40[0].Alias=="虎啸" && b.Gear40[0].Fights==15 && b.Gear40.Count==3 &&
            b.Gear40[0].Trail.Count(x=>x.Contains("虎啸"))==1,"edit once, no transfer");
        vm.ExecuteHallClose();vm.ExecuteDossierReward();snapshot("grant");
        pick("授予军职");
        Check(vm.HallSubject==chief.Name && !vm.PickOpen,"appointment already has a recipient");
        views["personal-post"]=CaptureDesk(vm);
        vm.ExecuteHallBack();vm.ExecuteHallClose();
        Check(!vm.HallOpen && vm.ShowCard && vm.Card.Person==chief,"return to the selected veteran");
        b.VeteranBonus=true;chief.Silver40++;chief.SilverCost43=300;chief.SilverDay43=64;chief.Inspired40=true;
        PreviewAttributes43(vm);vm.ExecuteDossierAttributes43();
        Check(vm.AttributesOpen43 && vm.MoraleGain43=="+5","personal attributes with active award");
        views["attributes"]=CaptureDesk(vm);
        vm.ExecuteHallBack();
        vm.OnFinalize();
    }
}
