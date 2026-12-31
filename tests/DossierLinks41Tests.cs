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
        Action<Person,string> accept=(p,label)=>{
            bool nested=vm.HallOpen;
            Check(vm.PickOpen,"choose a person before entering "+label);
            vm.PickSearch=p.Number;
            Check(vm.PickRows.Count==1,"one result for "+p.Number);
            vm.PickRows[0].ExecuteChoose();
            Check(vm.PickOpen && vm.HallOpen==nested,"selecting a row does not commit "+label);
            vm.ExecutePickAccept();
            Check(!vm.PickOpen && vm.HallBrowse && vm.HallTitle.EndsWith(label) && vm.HallSubject==p.Name,
                "shortcut targets the selected service number for "+label);
        };

        vm.ExecuteDossierGear();
        Check(vm.PickOpen && !vm.HallOpen,"a shortcut begins with selection");
        vm.PickRows[0].ExecuteChoose();vm.ExecutePickCancel();backAtCard();
        vm.ExecuteDossierGear();
        vm.PickSearch=posted.Number;
        Check(vm.PickOpen && vm.PickRows.Count==0,"exclude a garrison soldier with no issued equipment");
        accept(fallen,"个人兵甲");
        Check(vm.HallRows.Any(x=>x.Title=="兵器一"),"the fallen owner's equipment can be inspected");
        vm.ExecuteDossierReward();accept(other,"封赏");
        vm.ExecuteHallBack();backAtCard();

        vm.ExecuteDossierMentor();accept(wounded,"师承");
        vm.HallRows.Single(x=>x.Title=="传习章程").ExecuteChoose();
        vm.ExecuteHallBack();
        Check(vm.HallBrowse && vm.HallTitle.EndsWith("师承"),"return one level from nested rules");
        Check(vm.DismissDetail(),"escape from direct mentor page");backAtCard();

        vm.ExecuteDossierReward();accept(fallen,"封赏");
        Check(vm.HallRows.Any(x=>x.Title=="发放抚恤") && vm.HallRows.Any(x=>x.Title=="追授称号"),
            "honor or compensate a fallen soldier");
        vm.ExecuteHallBack();backAtCard();

        vm.ExecuteDossierReward();accept(other,"封赏");
        vm.HallRows.Single(x=>x.Title=="赐予称号").ExecuteChoose();
        vm.HallAnswer="白马先锋";vm.ExecuteHallBack();
        Check(vm.HallBrowse && other.CustomTitle=="","cancel edits without leaving the direct page");
        vm.ExecuteHallBack();backAtCard();
        vm.ExecuteHall40();
        vm.ExecuteDossierGear();accept(other,"个人兵甲");
        vm.ExecuteHallBack();
        Check(vm.HallBrowse && vm.HallTitle=="军府" && vm.HallSubject==other.Name,
            "ordinary hall navigation changes its subject and does not inherit the shortcut");
        vm.ExecuteHallClose();backAtCard();

        vm.ExecuteDossierReward();accept(other,"封赏");
        vm.HallRows.Single(x=>x.Title=="赐予称号").ExecuteChoose();
        vm.HallAnswer="白马先锋";vm.ExecuteHallYes();vm.ExecuteHallBack();
        Check(other.CustomTitle=="白马先锋" && card.Person.CustomTitle=="" && !vm.HallOpen &&
            vm.Card.Person==card.Person && vm.SearchText=="白马" && vm.SoldierPage==page,
            "a successful edit affects the chosen recipient and keeps the previous roster focus");

        vm.SearchText="查无此人";
        vm.ExecuteDossierGear();vm.ExecuteDossierMentor();vm.ExecuteDossierReward();
        Check(!vm.HaveCard && !vm.PickOpen && !vm.HallOpen,"no actions through a blank card");
        vm.OnFinalize();
    }
}
