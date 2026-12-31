using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    internal static void CheckDossierLinks41()
    {
        var book=new Book(410);
        book.Reconcile(Stock(new UnitKind{Id="tk_new_army_7",Label="白马义从"},23));
        foreach(var p in book.All)
            for(int i=1;i<=20;i++)p.Note("三月"+i+"日","驻防 · 襄阳");
        var fallen=book.All[0];var posted=book.All[1];var wounded=book.All[2];var other=book.All[3];
        fallen.Name="吴延年";wounded.Name="陈衡";other.Name="韩昭";
        Check(book.Issue40(fallen,Blade40(),new MockBag40(),"初一")==null,"issued a blade before death");
        fallen.Exit="阵亡";fallen.LeftDay=58;
        posted.Post="fort";posted.PostName="襄阳";
        wounded.Wounded=true;

        var vm=new RosterVM(book,65,"建安六年三月十六","徐凤年",_=>{},(k,n)=>"");
        vm.SearchText="白马";
        vm.ExecuteNext();vm.Soldiers[2].ExecuteChoose();
        var card=vm.Card;var page=vm.SoldierPage;
        Check(vm.HavePrevious && card.HistoryRows.Count==5 && card.Person!=other,"start from a paged and filtered roster");
        card.ExecuteToggleHistory();card.ExecuteOlder();
        string oldPage=card.HistoryPage,oldLine=card.Entry1;
        Action backAtCard=()=>{
            Check(!vm.HallOpen && !vm.PickOpen && vm.ShowCard && vm.Card==card && vm.SoldierPage==page &&
                vm.SearchText=="白马" && !card.ShowLife && card.HistoryRows.Count==8 && card.HistoryPage==oldPage &&
                card.Entry1==oldLine,"one step back to the original expanded history");
        };
        Action<Person,string> personal=(p,label)=>{
            Check(!vm.PickOpen && vm.HallBrowse && vm.HallTitle.EndsWith(label) &&
                vm.HallSubject==p.Name && vm.HallRole.StartsWith(p.Number) && vm.HallBack=="返回军籍",
                "personal page belongs to the expected soldier: "+label);
        };
        Action<Person,string> accept=(p,label)=>{
            Check(vm.PickOpen && vm.HallOpen && !vm.PickMulti,"switch soldiers within "+label);
            var before=vm.HallRole;
            vm.PickSearch=p.Number;
            Check(vm.PickRows.Count==1,"one result for "+p.Number);
            vm.PickRows[0].ExecuteChoose();
            Check(vm.PickOpen && vm.HallRole==before,"selecting a row does not commit "+label);
            vm.ExecutePickAccept();
            personal(p,label);
        };

        Check(vm.CampaignTools42 && !vm.ReportTools42,"campaign tools are distinct from debrief actions");
        vm.ExecuteChangeGear42();vm.ExecuteChangeMentor42();vm.ExecuteChangeReward42();
        vm.ExecuteDebrief42();vm.ExecuteRelief42();
        backAtCard();
        vm.ExecuteDossierAttributes43();personal(card.Person,"个人属性");
        Check(vm.AttributesOpen43 && !vm.HallShown41 && !vm.KitOpen41,"attributes replace the equipment shortcut");
        vm.ExecuteHallBack();backAtCard();
        vm.ExecuteDossierReward();personal(card.Person,"封赏");
        vm.HallRows.Single(x=>x.Title=="赐予装备").ExecuteChoose();
        Check(vm.KitOpen41 && vm.KitPersonInfo.Contains(card.Person.Number),"the current soldier wears the preview");
        vm.ExecuteChangeMentor42();vm.ExecuteChangeReward42();
        Check(!vm.PickOpen,"only equipment switching is available on the equipment screen");
        vm.ExecuteChangeGear42();
        vm.PickSearch=other.Number;vm.PickRows.Single().ExecuteChoose();vm.ExecutePickCancel();
        Check(vm.KitOpen41 && vm.HallBack=="返回上页" && vm.HallSubject==card.Person.Name,
            "cancel switching keeps the kit under this soldier's rewards");
        vm.ExecuteChangeGear42();
        vm.PickSearch=posted.Number;
        Check(vm.PickOpen && vm.PickRows.Count==0,"exclude a garrison soldier with no issued equipment");
        accept(fallen,"个人兵甲");
        Check(vm.KitOpen41 && vm.KitPersonInfo.Contains(fallen.Number),"the fallen owner's equipment can be inspected");
        vm.KitWeapons41.Single(x=>x.Title=="兵器一").ExecuteChoose();
        Check(vm.HallBack=="返回上页" && vm.HallRows.Any(x=>x.Title=="传给弟子"),"open the actual relic in the weapon slot");
        vm.ExecuteChangeGear42();
        Check(!vm.PickOpen,"a nested gear inspection cannot change its owner");
        vm.ExecuteHallBack();personal(fallen,"个人兵甲");
        vm.ExecuteHallBack();backAtCard();

        vm.ExecuteDossierMentor();personal(card.Person,"师承");
        Check(vm.MaySwitch42,"mentor page exposes the switch-person button");
        vm.ExecuteSwitchPerson42();accept(wounded,"师承");
        vm.HallRows.Single(x=>x.Title=="传习章程").ExecuteChoose();
        vm.ExecuteChangeMentor42();
        Check(vm.HallBack=="返回上页" && !vm.MaySwitch42 && !vm.PickOpen,"nested rules have one parent and no picker");
        vm.ExecuteHallBack();personal(wounded,"师承");
        Check(vm.DismissDetail(),"escape from direct mentor page");backAtCard();

        vm.ExecuteDossierReward();personal(card.Person,"封赏");
        vm.ExecuteSwitchPerson42();accept(fallen,"封赏");
        Check(vm.HallRows.Any(x=>x.Title=="发放抚恤") && vm.HallRows.Any(x=>x.Title=="追授称号"),
            "honor or compensate a fallen soldier");
        vm.ExecuteHallBack();backAtCard();

        vm.ExecuteDossierReward();personal(card.Person,"封赏");
        vm.ExecuteChangeReward42();accept(other,"封赏");
        vm.HallRows.Single(x=>x.Title=="赐予称号").ExecuteChoose();
        vm.ExecuteChangeReward42();
        Check(!vm.PickOpen && vm.HallEdit,"a pending title edit cannot change its recipient");
        vm.HallAnswer="白马先锋";vm.ExecuteHallBack();
        Check(vm.HallBrowse && other.CustomTitle=="","cancel edits without leaving the direct page");
        vm.ExecuteHallBack();backAtCard();

        vm.ExecuteDossierReward();personal(card.Person,"封赏");
        vm.ExecuteChangeReward42();accept(other,"封赏");
        vm.HallRows.Single(x=>x.Title=="赐予称号").ExecuteChoose();
        vm.HallAnswer="白马先锋";vm.ExecuteHallYes();vm.ExecuteHallBack();
        Check(other.CustomTitle=="白马先锋" && card.Person.CustomTitle=="" && !vm.HallOpen &&
            vm.Card.Person==card.Person && vm.SearchText=="白马" && vm.SoldierPage==page,
            "a successful edit affects the chosen recipient and keeps the previous roster focus");

        vm.SearchText="查无此人";
        vm.ExecuteDossierAttributes43();vm.ExecuteDossierMentor();vm.ExecuteDossierReward();
        Check(!vm.HaveCard && !vm.PickOpen && !vm.HallOpen,"no actions through a blank card");
        vm.ExecuteArmory42();
        Check(vm.IsArmory42 && vm.HallBack=="返回名册" && vm.HallRows.Single().Count=="遗物",
            "the full armory still works with an empty search result");
        vm.ExecuteHallBack();
        Check(!vm.HallOpen && !vm.HaveCard && vm.SearchText=="查无此人","armory preserves an empty roster search");
        vm.OnFinalize();
    }
}
