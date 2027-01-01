using System.Linq;
using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckOrderInquiries52()
    {
        var data=new Book(520);data.HeraldMode40=1;
        var h=new Herald40(data);var orders=new PrizeBook52();
        var action=new FieldOrders52(orders,h,null,null);
        var foes=new List<FieldOrders52.Target>{
            new FieldOrders52.Target{Id="a",Name="张辽"},new FieldOrders52.Target{Id="b",Name="典韦"}};
        MultiSelectionInquiryData selection=null;
        TaleWorlds.Library.TextInquiryData prompt=null;
        int steps=0;
        System.Action<MultiSelectionInquiryData,bool,bool> choose=(q,pause,priority)=>{
            Check(pause && !priority && q.IsSeachAvailable && q.MinSelectableOptionCount==1 && q.MaxSelectableOptionCount==1,
                "native enemy selection is searchable, pauses and does not override");selection=q;steps++;};
        System.Action<TaleWorlds.Library.TextInquiryData,bool,bool> enter=(q,pause,priority)=>{
            Check(pause && !priority && q.TitleText.Contains("典韦") && !q.IsInputObfuscated,"native total prompt for chosen hero");
            prompt=q;steps++;};
        MBInformationManager.OnShowMultiSelectionInquiry+=choose;
        TaleWorlds.Library.InformationManager.OnShowTextInquiry+=enter;
        try
        {
            System.Action<bool> tick=available=>action.Advance(available,()=>foes,()=>"徐凤年");
            System.Action pick=()=>selection.AffirmativeAction(selection.InquiryElements.Where(x=>(string)x.Identifier=="b").ToList());
            tick(false);Check(steps==0,"no inquiry while blocked");
            tick(true);pick();tick(false);tick(false);Check(steps==1,"let selection release focus");
            tick(true);Check(steps==2 && !prompt.TextCondition("49").Item1 && !prompt.TextCondition("0").Item1 &&
                prompt.TextCondition("150").Item1 && prompt.DefaultInputText=="","first order validation");
            var stale=prompt;prompt.AffirmativeAction("１５０");tick(true);
            Check(orders.Current("b").Total==150 && h.Next(0).Text=="徐凤年传令：拿下典韦者，记 150 军功！",
                "dispatch under player name");
            tick(true);Check((string)selection.InquiryElements.First().Identifier=="b","active order at the top");
            pick();tick(true);Check(prompt.DefaultInputText=="150" && prompt.TextCondition("0").Item1,"edit and revoke enabled");
            prompt.AffirmativeAction("280");tick(true);stale.AffirmativeAction("450");
            Check(orders.Current("b").Total==280,"stale callbacks do not change an amended order");
            tick(true);pick();tick(true);prompt.NegativeAction();Check(orders.Current("b").Total==280,"cancel edit");
            tick(true);pick();tick(true);prompt.AffirmativeAction("０");tick(true);
            Check(orders.Current("b")==null && h.Next(3).Text.Contains("撤回") && h.Next(3)==null,
                "revocation replaces pending dispatch");
            tick(true);pick();tick(true);action.Stop();prompt.AffirmativeAction("700");tick(true);
            Check(orders.Current("b")==null,"mission end disarms pending callback");
        }
        finally
        {
            MBInformationManager.OnShowMultiSelectionInquiry-=choose;
            TaleWorlds.Library.InformationManager.OnShowTextInquiry-=enter;
            h.Stop();
        }
    }
    private static void CheckPrizes52()
    {
        CheckOrderInquiries52();
        int amount;
        foreach(var invalid in new[]{null,"","0","49","１.５","-61","+100","10000","5\0","⑤⓪","１２０功","39000000000"})
            Check(!Prize52.Read(invalid,out amount),"invalid order "+invalid);
        Check(Prize52.Read(" ５0 ",out amount) && amount==50 && Prize52.Read("9999",out amount) && amount==9999,
            "amount boundaries and mixed keyboards");
        Check(!FieldOrders52.Validate("０",false).Item1 && FieldOrders52.Validate("０",true).Item1 &&
            !FieldOrders52.Validate("30",true).Item1,"only an existing order can be revoked");
        for(int mask=0;mask<16;mask++)
            Check(FieldOrders52.Shortcut((mask&1)!=0,(mask&2)!=0,(mask&4)!=0,(mask&8)!=0)==(mask==1),
                "unmodified M only "+mask);

        var kind=Horseman50();var b=new Book(523);b.Reconcile(Stock(kind,5));
        var ledger=new BattleLedger(b,22);var body=new object();var p=ledger.Bind(body,kind.Id);
        var details=new BattleDetails();var report=details.Report;report.Own=true;report.Day=42;
        report.Witness=new Witness50();
        var orders=report.Witness.Orders52;
        Check(!orders.Order("","张辽",120) && !orders.Order("a","张辽",49) && orders.Order("a","张辽",98) &&
            orders.Order("a","张辽",120) && orders.Current("a").Total==120,"latest valid amount wins");
        Check(orders.Order("c","徐晃",140) && orders.Cancel("c") && orders.Resolve("c",p.No,"徐晃")==null,
            "revocation leaves base amount");
        Check(orders.Order("d","张辽",99) && orders.Resolve("d",0,"张辽")==null && orders.Closed("d") &&
            !orders.Order("d","张辽",300) && orders.Current("a")!=null,"untracked ally cannot transfer an order by name");
        var paid=orders.Resolve("a",p.No,"张辽");
        Check(paid!=null && paid.Total==120 && orders.Resolve("a",p.No,"张辽")==null && !orders.Order("a","张辽",240),
            "no duplicate order or repeat payment on the same hero");
        orders.Order("x","张郃",100);orders.ClearOrders();
        Check(orders.Current("x")==null,"leaving the scene drops pending orders");
        var fake=new WarRow{No=p.No,Officers=new[]{"张辽"},Fought=true,Inferred=true};
        orders.CopyTo(fake);Check(fake.Prizes52==null,"no inferred award");
        fake.Inferred=false;fake.Officers=new[]{"吕布"};orders.CopyTo(fake);
        Check(fake.Prizes52==null,"require matching combat defeat");

        b.HeraldMode40=1;
        var h=new Herald40(b);h.Listen52();h.Listen52();
        try
        {
            h.Command52("a","旧令");h.Command52("a","拿下张辽者，记 120 军功！");
            MBInformationManager.AddQuickInformation(new TextObject("{=!}敌军退却"),0,null,null,"");
            Check(h.Next(2.4f)==null && h.Next(.2f).Text.Contains("120") && h.Next(3)==null,
                "native notices go first, replaced orders never echo");
            h.Command52("a","旧令");h.Victory(p,false,null,"张辽",0,0,paid);
            MBInformationManager.AddQuickInformation(new TextObject("{=!}某人击败张辽"),0,null,null,"");
            var brief=h.Next(2.6f);
            Check(brief!=null && brief.Text.Contains(p.Name) && brief.Text.Contains("120") &&
                !brief.Text.Contains("张辽") && h.Next(3)==null,"one receipt when YiGu announced target");
            MBInformationManager.AddQuickInformation(new TextObject("{=!}张辽阵斩敌方徐晃"),0,null,null,"");
            h.Victory(p,true,null,"张辽",1,1,paid);
            Check(h.Next(2.6f).Text.Contains("奉令拿下张辽") && h.Next(2)==null,
                "subject is not a defeated enemy and no separate first kill announcement");
            b.HeraldMode40=0;h.Command52("a","传令");h.Victory(p,false,null,"张辽",0,0,paid);
            Check(h.Next(3)==null,"silent order and receipt");
        }
        finally{h.Stop();}
        ledger.Tally(body,kind.Id,null,"张辽",false);
        ledger.Tally(body,kind.Id,null,"徐晃",false);
        ledger.Commit(Stock(kind,5),"初一","樊城 · 野战进攻 · 战败",null,details);
        b.Audit40("初一");
        var row=report.Rows.Single(x=>x.No==p.No);orders.CopyTo(row);
        Check(row.Prizes52!=null && row.Prizes52.Count==1 && row.TotalKills==0 && b.Merits51()[p.No]==175 &&
            b.BattleMerits51(report)[p.No]==175,"muted nonlethal takedowns: 120+50+5 even after repeat copy");
        var restored=ViaSave(b);
        Check(!restored.Lock40 && restored.Merits51()[p.No]==175 &&
            restored.Reports.Single().Rows.Single(x=>x.No==p.No).Prizes52.Single().Key=="a",
            "order attached to recipient across save and reload");
        var twins=new PrizeBook52();
        foreach(var key in new[]{"tw1","tw2"})
        {
            twins.Order(key,"王忠",key=="tw1"?105:99);
            twins.Resolve(key,p.No,"王忠");
        }
        fake.Officers=new[]{"王忠","王忠"};twins.CopyTo(fake);
        Check(WarMerit51.Score(report,fake).Points==209,"two namesakes with distinct IDs and orders");
        var split=new PrizeBook52();
        split.Resolve("first",p.No,"王忠");split.Order("other","王忠",120);
        split.Resolve("other",p.No,"王忠");split.Resolve("third",p.No,"马超");
        fake.Prizes52=null;fake.Officers=new[]{"王忠","王忠","马超"};split.CopyTo(fake);
        Check(fake.Prizes52.Count==2 && fake.Prizes52.Single(x=>x.Ordinary).Key=="first" &&
            WarMerit51.Score(report,fake).Points==225,"one ordered among namesakes and a third officer");
        fake.Kills=2;fake.OtherVictims=new System.Collections.Generic.List<EliteKill>{
            new EliteKill{Name="王忠",Id="a",Kills=1,Tier=-1},new EliteKill{Name="王忠",Id="b",Kills=1,Tier=-1}};
        Check(WarMerit51.Score(report,fake).Points==225,"named death evidence does not double a namesake");
        var plain=new PrizeBook52();plain.Resolve("free",p.No,"张辽");
        fake.Prizes52=null;fake.Officers=new[]{"张辽"};plain.CopyTo(fake);
        Check(fake.Prizes52==null,"normal officer record does not upgrade save format");
    }
}
