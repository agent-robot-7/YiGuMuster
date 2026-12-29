using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;

internal static partial class Scenarios
{
    // Preview fiction. The game supplies its current localized event text at run time.
    private static IncidentStory SampleStory264(string label,int n)
    {
        return new IncidentStory("lz201_road_event_bai_zu","败卒",
            "雨停了，桑树下的几个军士把湿透的弓弦解下来，搁在石头上晾着。领头的老兵说，他们打官渡一路走到这里，已三日没有生火。",
            "添一口锅，请他们留下。","陈留附近",label,n);
    }

    private static Book SampleOrigins264()
    {
        var k=new UnitKind{Id="sample264",Label="幽州募兵"};
        var b=new Book(635);
        var r=Stock(k,5);
        r.Date="建安九年六月十二";r.Day=259;
        r.Get(k).Receive(SampleStory264(k.Label,5),5);
        b.Reconcile(r);
        r=Stock(k,7);r.Date="建安九年七月初九";r.Day=286;
        new Tavern.Receipt{Town="洛阳",Conversation=true}.Describe(r.Get(k),2);
        b.Reconcile(r);
        return b;
    }

    private static void CheckOrigins264(UnitKind a,UnitKind b)
    {
        var book=ViaSave(SampleOrigins264());
        Check(book.All.Take(5).Select(p=>p.Bio).Distinct().Count()==5 &&
            book.All.Take(5).All(p=>p.Bio.Contains("官渡") && p.Source.Contains("陈留附近")) &&
            book.All.Skip(5).All(p=>p.Source.Contains("洛阳") && p.Bio.Contains("酒馆") && p.History.Count==1),
            "biography matches specific journey and tavern with no leaked story");
        var vm=new RosterVM(book,400,"今日","主公",x=>{},(k,n)=>"");
        vm.Soldiers.Single(s=>s.Person==book.All[0]).ExecuteChoose();
        vm.Card.ExecuteOrigin();
        Check(vm.Panel && vm.TextPanel && !vm.Confirmable && vm.Body.Contains("败卒") &&
            vm.Body.Contains("添一口锅") && vm.Body.Contains("幽州募兵 × 5"),"one click admission record");
        vm.ExecuteBack();
        Check(vm.ShowCard && vm.Card.Person==book.All[0],"return to the same card");
        vm.SearchText="弓弦";
        Check(vm.Soldiers.Count==5,"search story text");
        vm.SearchText="酒馆招募";
        Check(vm.Soldiers.Count==2,"search tavern");
        vm.Card.ExecuteOrigin();
        Check(vm.Body.Contains("洛阳") && !vm.Body.Contains("败卒"),"no cross-wiring to same troop");
        vm.OnFinalize();

        var mix=new Book(456);
        var r=Stock(a,6);
        var g=r.Get(a);
        g.Arrivals.Add("村庄招募");g.Captives=1;
        g.Received.Add("军需官领兵");
        g.Receive(SampleStory264(a.Label,2),2);
        g.Received.Add("酒馆招募 · 许昌");
        mix.Reconcile(r);
        Check(mix.All.Select(p=>p.History.Count).SequenceEqual(new[]{1,1,1,2,2,1}),"mixed recruitment receipts by index");
        var archive=new Book(623);
        r=Stock(a,1);r.Date="建安四年初一";
        r.Get(a).Receive(SampleStory264(a.Label,1),1);
        archive.Reconcile(r);
        var veteran=archive.All.Single();
        string original=veteran.History[1];
        var move=Stock(b,1);move.Date="初二";move.Change(a,b,1);
        archive.Reconcile(move);
        var roster=TroopRoster.CreateDummyTroopRoster();
        var unit=BattleObject<CharacterObject>();
        roster.AddToCounts(unit,1,false,0,75,true);
        bool uncertain;
        Check(veteran.Kind==b.Id && Commission.Run(archive,veteran,veteran.Kind,80,"初三",new SoldierStack(roster,unit),
            new SimulatedRecruit(),out uncertain)==null && !uncertain,"promote former event recruit");
        archive=ViaSave(archive);
        veteran=archive.All.Single();
        Check(veteran.History[1]==original && veteran.Initial==a.Label && veteran.Exit==Commission.Granted &&
              Commission.Biography(veteran).Contains("官渡"),"admission preserved in career and encyclopedia");
        vm=new RosterVM(archive,400,"今日","主公",x=>{},(k,n)=>"");
        vm.Sections[7].ExecuteChoose();
        vm.Card.ExecuteOrigin();
        Check(vm.Body.Contains(a.Label) && vm.Body.Contains("败卒") && vm.Body.Contains("添一口锅"),
            "promoted soldier original body and choice");
        vm.OnFinalize();
        var legacy=new Book(152);
        legacy.Reconcile(Stock(a,1));
        var man=legacy.All.Single();
        man.Note("翌日","备注 · 入伍纪事\n未曾发生");
        Check(RosterVM.OriginPages(man).Single().Contains("来源未记录") &&
              !RosterVM.OriginPages(man).Single().Contains("未曾发生"),"unknown origin remains unknown");
        var story=new string('战',400)+"末句。";
        var longBook=new Book(671);
        r=Stock(a,1);
        r.Get(a).Receive(new IncidentStory("lz201_road_event_later","长文",story,"带走。","",a.Label,1),1);
        longBook.Reconcile(r);
        var pages=RosterVM.OriginPages(longBook.All.Single()).ToList();
        Check(pages.Count>1 && pages.All(page=>page.Split('\n').Length<=14) &&
            String.Concat(pages).Replace("\n","").Contains(story),"paginate complete text");
    }
}
