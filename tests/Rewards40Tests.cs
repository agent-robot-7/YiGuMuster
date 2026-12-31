using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static byte[] RewardArchive40(Book b)
    {
        using(var ms=new MemoryStream())
        using(var w=new BinaryWriter(ms)){b.WriteRewards40(w);w.Flush();return ms.ToArray();}
    }
    private static void RestoreRewards40(Book b,byte[] bytes)
    {
        using(var ms=new MemoryStream(bytes))
        using(var reader=new BinaryReader(ms))b.ReadRewards40(reader);
    }
    internal static void CheckRewards40()
    {
        var b=Soldiers40(12);var a=b.All[0];var dead=b.All[10];
        dead.Exit="阵亡";dead.LeftDay=42;dead.Note("昨日","阵亡 · 许昌");
        b.All[8].Post="fort";b.All[8].PostName="许昌";
        b.All[9].ColumnId="det";b.All[9].ColumnName="赵云所部";
        b.All[11].Exit=Commission.Granted;
        int gold=99,debits=0;
        var purse=new Purse40{Balance=()=>gold,Take=n=>{gold-=n;debits++;},Restore=n=>gold=n};
        Check(b.QuoteReward40(a,Grant40.Relief)==null && b.QuoteReward40(dead,Grant40.Silver)==null &&
            b.QuoteReward40(b.All[11],Grant40.Silver)==null,"rewards require the right service status");
        var invoice=b.QuoteReward40(a,Grant40.Silver);
        int memo=a.History.Count;
        b.PayReward40(invoice,purse,"今日");
        Check(!a.Inspired40 && a.History.Count==memo && gold==99 && debits==0,"not enough money");
        gold=2000;
        var bad=new Purse40{Balance=()=>gold,Take=n=>gold-=n-1,Restore=n=>gold=n};
        b.PayReward40(b.QuoteReward40(a,Grant40.Silver),bad,"今日");
        Check(gold==2000 && a.History.Count==memo && !a.Inspired40,"wrong gold delta rolled back");
        bad.Take=n=>{gold-=n;throw new InvalidOperationException();};
        b.PayReward40(b.QuoteReward40(a,Grant40.Silver),bad,"今日");
        Check(gold==2000 && a.History.Count==memo && !a.Inspired40,"exception after charging rolled back");
        var stale=b.QuoteReward40(a,Grant40.Feast);
        invoice=b.QuoteReward40(a,Grant40.Silver);
        b.PayReward40(invoice,purse,"今日");b.PayReward40(invoice,purse,"今日");
        Check(a.Inspired40 && gold==1900 && a.Silver40==1 && a.History.Count==memo+1 &&
            b.QuoteReward40(a,Grant40.Silver)==null,"one receipt, no repeated payments");
        b.PayReward40(stale,purse,"今日");
        Check(gold==1900 && debits==1,"changed feast list requires a new quote");
        var dinner=b.QuoteReward40(a,Grant40.Feast);
        Check(dinner.People.Count==7 && dinner.Cost==140 && !dinner.People.Contains(a),"count eligible unpaid camp regulars only");
        b.PayReward40(dinner,purse,"今日");
        Check(gold==1760 && debits==2 && b.All.Take(8).All(x=>x.Inspired40) &&
            b.All.Skip(8).All(x=>!x.Inspired40) && b.QuoteReward40(a,Grant40.Feast)==null,
            "one group debit, no off-party feast and no double charge");
        invoice=b.QuoteReward40(dead,Grant40.Relief);
        var other=b.QuoteReward40(dead,Grant40.Relief);
        b.PayReward40(invoice,purse,"今日");b.PayReward40(other,purse,"今日");
        Check(dead.Compensated40 && gold==1460 && debits==3 && b.QuoteReward40(dead,Grant40.Relief)==null,
            "one posthumous relief payment");
        var report=new WarReport{Day=43,Date="今日",Title="许昌 · 野战进攻",Own=true};
        report.Rows.Add(new WarRow{No=a.No,Unit=a.Unit,Fought=true,Kills=5});
        report.Rows.Add(new WarRow{No=2,Unit=a.Unit,Fought=false});
        report.Rows.Add(new WarRow{No=3,Unit=a.Unit,Fought=true,Officers=new[]{"吕布"}});
        report.Rows.Add(new WarRow{No=4,Unit=a.Unit,Fought=true});
        report.Rows.Add(new WarRow{No=dead.No,Unit=dead.Unit,Fought=true,Dead=true,Kills=2});
        a.Bolstered40=b.All[2].Bolstered40=true;
        b.Reports.Add(report);b.SettleRewards40(report);
        Check(!a.Inspired40 && !a.Bolstered40 && b.All[1].Inspired40 && !b.All[2].Inspired40 && b.All[3].Inspired40,
            "only live recipients consume inspiration, never simulation or absence");
        b.PayReward40(b.QuoteReward40(a,Grant40.Silver),purse,"今日");b.SettleRewards40(report);
        Check(a.Inspired40 && a.Silver40==2 && gold==1360,"old report cannot consume the next award");
        var archive=RewardArchive40(b);
        a.Inspired40=dead.Compensated40=false;a.Silver40=0;
        RestoreRewards40(b,archive);
        Check(a.Inspired40 && dead.Compensated40 && a.Silver40==2 && b.All[5].Feasts40==1 && gold==1360,
            "load receipts without replaying costs");
        bool refused=false;
        try{RestoreRewards40(b,archive.Take(archive.Length-1).ToArray());}catch(InvalidDataException){refused=true;}
        Check(refused && RewardArchive40(b).SequenceEqual(archive),"broken reward block rejected atomically");
        var vm=new RosterVM(b,45,"今日","主公",_=>{},(k,n)=>"");
        vm.RewardPurse40=()=>purse;
        vm.OpenReport(report);
        vm.ExecuteSettings42();vm.ExecuteArmory42();vm.ExecuteDossierReward();
        Check(vm.ReportTools42 && !vm.CampaignTools42 && !vm.HallOpen && !vm.PickOpen,
            "a battle summary has no implicit personal recipient");
        vm.ExecuteRelief42();
        Check(vm.PickOpen && !vm.PickMulti && vm.PickRows.Single().Person==dead && vm.PickInfo.Contains("已抚恤"),
            "one-click fallen list uses the battle snapshot and current relief receipt");
        vm.ExecutePickCancel();
        Check(!vm.HallOpen && !vm.PickOpen && vm.Brief,"cancel returns directly to the battle summary");
        vm.ExecuteRelief42();
        vm.PickRows.Single().ExecuteChoose();vm.ExecutePickAccept();
        Check(!vm.PickOpen && vm.HallBrowse && vm.HallSubject==dead.Name && vm.HallBack=="返回军报" &&
            vm.HallRows.Any(x=>x.Title=="追授称号"),"enter the chosen casualty's honors directly");
        vm.ExecuteHallBack();
        Check(!vm.HallOpen && vm.Brief,"one step back from relief to the battle summary");
        vm.ExecuteDebrief42();
        Check(vm.PickOpen && !vm.PickCanAccept && vm.PickRows.Count==4 && vm.PickRows[0].Person==b.All[2] &&
            vm.PickRows[1].Person==a && vm.PickInfo.Contains("破将 1"),"officer victory takes priority on the battle page");
        vm.ExecutePickSort();vm.ExecutePickKills();
        Check(vm.PickRows[0].Person==a && vm.PickRows[0].Count=="本场 5 杀" && vm.PickRows[1].Person==dead,
            "ranking by kills uses the chosen battle's results");
        vm.PickSearch="本场阵亡";
        Check(vm.PickRows.Single().Person==dead && vm.PickInfo.Contains("2 杀"),"search casualties by report, not career");
        vm.PickSearch="破将";
        vm.PickRows.Single().ExecuteChoose();vm.ExecutePickAccept();
        Check(!vm.PickOpen && vm.HallBrowse && vm.HallSubject==b.All[2].Name && vm.HallBack=="返回军报",
            "reward the chosen soldier");
        CommandClick40(vm,"赏赐军资");
        Check(vm.HallAsk && gold==1360,"review does not spend money");
        vm.ExecuteHallBack();Check(gold==1360 && !b.All[2].Inspired40,"cancel payment");
        CommandClick40(vm,"赏赐军资");gold=1380;vm.ExecuteHallYes();
        Check(gold==1380 && !b.All[2].Inspired40,"recheck player money on confirmation");
        CommandClick40(vm,"赏赐军资");vm.ExecuteHallYes();vm.ExecuteHallYes();
        Check(gold==1280 && b.All[2].Inspired40,"command confirms exact person once");
        vm.ExecuteSwitchPerson42();
        Check(vm.PickOpen && vm.PickRows.Count==4 && vm.PickRows.All(x=>x.Person!=b.All[1]),
            "switching recipients keeps the award roster scoped to this battle");
        vm.PickRows.Single(x=>x.Person==a).ExecuteChoose();vm.ExecutePickAccept();
        Check(!vm.PickOpen && vm.HallSubject==a.Name && vm.HallBack=="返回军报" && gold==1280,
            "a new recipient replaces the prior page without replaying payment");
        vm.ExecuteHallBack();
        Check(!vm.HallOpen && vm.Brief,"return to the report after paying an individual award");
        vm.Sections[3].ExecuteChoose();
        vm.ExecuteSettings42();
        Check(vm.HallBrowse && vm.HallBack=="返回名册" && !vm.PickOpen,"open army settings without a recipient");
        CommandClick40(vm,"详细战况");
        bool previous=b.Training40;
        CommandClick40(vm,"军官与师承加成");
        Check(b.HeraldMode40==2 && b.Training40!=previous,"configure feed and training");
        vm.ExecuteHallBack();
        Check(!vm.HallOpen && vm.ShowCard && vm.Card.Person==dead,"settings return directly to the casualty roster");
        vm.ExecuteDossierReward();
        Check(!vm.PickOpen && vm.HallSubject==dead.Name && vm.HallBack=="返回军籍",
            "a casualty's own dossier enters posthumous honors directly");
        CommandClick40(vm,"追授称号");vm.HallAnswer="许昌义士";vm.ExecuteHallYes();
        Check(dead.CustomTitle=="许昌义士" && dead.History.Last().Contains("追授") && dead.Compensated40,
            "posthumous custom title and existing relief remain independent");
        vm.ExecuteHallBack();
        var quiet=new WarReport{Day=46,Date="明日",Title="许昌 · 守卫",Own=true};
        quiet.Rows.Add(new WarRow{No=a.No,Unit=a.Unit,Fought=false});
        b.Reports.Add(quiet);vm.OpenReport(quiet);
        vm.ExecuteRelief42();
        Check(vm.Brief && !vm.PickOpen && !vm.HallOpen && vm.Footer.Contains("阵亡"),
            "no casualties leaves the report visible and explains why");
        vm.ExecuteDebrief42();
        Check(vm.Brief && !vm.PickOpen && !vm.HallOpen && vm.Footer.Contains("军籍"),
            "a nonparticipant cannot be selected when nobody fought");
        vm.OnFinalize();
        CheckCommissionArchive40();
    }
    private static void CheckCommissionArchive40()
    {
        var book=new Book(4012);
        book.Reconcile(Stock(new UnitKind{Id="command_spear",Label="长枪兵"},10));
        Check(book.CreateCorps("丹阳营","今日",book.All)==null,"first camp on legacy roster");
        var camp=book.Corps.Single();
        book.Arrange40(camp,book.Pending40(camp),"今日");
        var unit=book.Commands40[camp];
        book.Appoint40(unit,1,book.All[0],0,"今日");
        int money=300;
        var purse=new Purse40{Balance=()=>money,Take=n=>money-=n,Restore=n=>money=n};
        book.PayReward40(book.QuoteReward40(book.All[0],Grant40.Feast),purse,"今日");
        var store=new MemoryStore{IsSaving=true};
        Check(money==100 && book.Save40(store,true),"full campaign section with receipts and command");
        var fresh=Storage.Unpack(Storage.Pack(book));
        Check(fresh.Duty40(fresh.All[0])=="" && !fresh.All[0].Inspired40,"base archive has no invented officers");
        store.IsSaving=false;fresh.Load40(store,false);
        Check(!fresh.Lock40 && fresh.Duty40(fresh.All[0])=="什长" && fresh.CommandBonus40(fresh.All[1])==2 &&
            fresh.All.All(p=>p.Inspired40 && p.Feasts40==1 && !p.Bolstered40) && money==100,
            "campaign extension restores officers and paid inspiration without double spending");
        var away=new WarReport{Day=2,Date="明日",Own=false};
        away.Rows.Add(new WarRow{No=1,Fought=true,Away=true});
        fresh.Reports.Add(away);fresh.Audit40("明日");
        Check(fresh.All[0].Inspired40,"remote encounter cannot spend inspiration");
        var final=new WarReport{Day=3,Date="后日",Own=true};
        final.Rows.Add(new WarRow{No=1,Fought=true,Dead=true});
        fresh.Reports.Add(final);fresh.Audit40("后日");
        Check(!fresh.All[0].Inspired40,"death clears outstanding inspiration");
    }
}
