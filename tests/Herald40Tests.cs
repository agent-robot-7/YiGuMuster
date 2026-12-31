using System.Linq;
using TaleWorlds.MountAndBlade;
using YiGuMuster;

internal static partial class Scenarios
{
    private static string quickText42;
    private static int quickCount42;
    private static void HearQuick42(string message,int time,TaleWorlds.Core.BasicCharacterObject source,
        TaleWorlds.Core.Equipment equipment,string sound)
    {
        quickCount42++;
        quickText42=message;
    }
    private static void CheckQuick42(Book b,Person p)
    {
        var ev=typeof(TaleWorlds.Core.MBInformationManager).GetEvent("FiringQuickInformation");
        var handler=System.Delegate.CreateDelegate(ev.EventHandlerType,typeof(Scenarios).GetMethod("HearQuick42",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static));
        quickCount42=0;quickText42="";
        ev.AddEventHandler(null,handler);
        try
        {
            var live=new Herald40(b);
            live.Victory(p,false,null,"<张辽>{X}",0,0);
            live.Victory(p,false,null,"徐晃",0,0);
            live.Tick(.1f);live.Tick(1.9f);
            Check(quickCount42==1 && quickText42.Contains(p.Name) && quickText42.Contains("击败敌将 张辽") &&
                !quickText42.Contains("<") && !quickText42.Contains("{"),"native milestone feed, personal name and cooldown");
            live.Tick(.6f);
            Check(quickCount42==2 && quickText42.Contains("徐晃"),"second commander's notice follows");
            live.Victory(p,false,null,"张郃",0,0);live.Stop();live.Tick(3);
            Check(quickCount42==2,"stop clears only our pending notices");
        }
        finally{ev.RemoveEventHandler(null,handler);}
    }
    private static void CheckHerald40()
    {
        var kind=new UnitKind{Id="herald40",Label="西凉铁骑"};
        var b=new Book(7440);b.Reconcile(Stock(kind,12));
        var p=b.All[0];var apprentice=b.All[1];var ordinary=b.All[2];
        var actor=BattleObject<Agent>();var other=BattleObject<Agent>();
        b.HeraldMode40=0;
        var h=new Herald40(b);
        h.Bind(actor,p);h.Victory(p,false,null,"徐晃",0,0);
        Check(h.Witness(actor)==null && h.Next(1)==null,"muted herald binds nobody");
        b.HeraldMode40=1;CheckQuick42(b,p);h.Bind(actor,new Person{No=p.No});
        Check(h.Witness(actor)==null,"do not bind stale records with identical service numbers");
        h.Bind(actor,p);
        Check(h.Witness(actor)==p && h.Witness(other)==null,"field messages require the actual body");
        h.Victory(p,true,Tiger,null,1,1);h.Victory(p,false,null,null,1,1);
        Check(h.Next(1)==null,"important mode suppresses anonymous ordinary milestones");
        h.Victory(p,false,null,"张辽",0,0);
        var notice=h.Next(0);
        Check(notice!=null && notice.Text.Contains("击败敌将 张辽") && !notice.Text.Contains("斩") &&
            p.TotalKills==0 && p.History.Count==1,"knockout never announces a death or writes the record");
        h.Victory(p,true,null,"徐晃",1,1);
        Check(h.Next(.1f)==null && h.Next(2).Text.Contains("斩杀敌将 徐晃"),"officer kill is distinct, feed throttled");
        h.Victory(p,true,null,null,5,5);h.Victory(p,true,null,null,10,10);
        Check(h.Next(2).Text.Contains("本场斩敌 10 人") && h.Next(2)==null,"new milestone replaces an unread lesser one");
        h.Victory(p,true,null,null,5,5);
        Check(h.Next(1).Text.Contains("本场斩敌 5 人"),"fifth personal kill in a mission");
        b.CreateCorps("前军","初一",b.All);
        var camp=b.Corps.Single();
        b.Arrange40(camp,b.Pending40(camp),"初一");
        var cmd=b.Commands40[camp];
        b.Appoint40(cmd,Command40.Key(cmd.Seats[p.No].Slot,0),p,0,"初二");
        Check(b.Duty40(p)=="伍长" && Herald40.Label(p,5,"伍长").Contains("伍长 "+p.Name) &&
            Herald40.Label(p,5,"")==LabelRules.BattleTitle(p,5),"ranked markers retain original names and live score");
        h.Down(actor);notice=h.Next(2);
        Check(notice.Warning && notice.Text.Contains("伍长") && !notice.Text.Contains("阵亡") &&
            Herald40.Obituary(b,p)=="" && p.Active && !p.Wounded,"officer down is never final campaign death");
        Check(b.Apprentice40(p,apprentice,0,"初三")=="","herald apprentice");
        h.Victory(apprentice,true,null,null,1,1);
        Check(h.Next(2).Text.Contains("师从"+p.Name),"important pupil first kill");
        b.HeraldMode40=2;h=new Herald40(b);
        h.Victory(ordinary,true,null,null,1,1);h.Victory(p,false,null,"乐进",0,0);
        Check(h.Next(0).Text.Contains("乐进") && h.Next(1.2f).Text.Contains("首次斩敌"),"priority over ordinary messages");
        h.Victory(ordinary,true,Tiger,null,2,2);
        Check(h.Next(1.2f).Text.Contains("虎豹骑"),"elite kill in expanded feed");
        h.Victory(p,true,null,null,2,2);h.Victory(apprentice,true,null,null,2,2);
        Check(h.Next(1.2f).Text.Contains("与弟子"+apprentice.Name),"master and apprentice fight together");
        foreach(var soldier in b.All)h.Victory(soldier,true,Tiger,null,3,3);
        h.Victory(p,false,null,"吕布",3,3);
        Check(h.Next(1.2f).Text.Contains("吕布") && h.Next(10)==null,"mass combat retains priority and discards stale messages");
        h.Stop();Check(!h.Enabled && h.Witness(actor)==null,"scene cleanup");
        var ledger=new BattleLedger(b,402);
        var veteran=ledger.Bind(actor,kind.Id);
        veteran.Kills=98;
        ledger.Tally(actor,kind.Id);ledger.BeginMission();
        var rebound=new object();
        Check(ledger.Bind(rebound,kind.Id)==veteran,"return to original service record");
        ledger.Tally(rebound,kind.Id);
        h=new Herald40(b);
        h.Victory(veteran,true,null,null,ledger.LiveKills(veteran),ledger.WitnessedKills40(veteran));
        Check(h.Next(1).Text.Contains("累计斩敌 100 人") && veteran.TotalKills==98,"same engagement re-entry includes earlier live kills without double writing");
        veteran.Exit="阵亡";veteran.LeftDay=82;veteran.CombatCount=34;
        LastBlow.Write(veteran,"今日","武将 张辽");
        string note=Herald40.Obituary(b,veteran);
        Check(note.Length<=52 && note.Contains(veteran.Name) && note.Contains("参战34场") && note.Contains("张辽"),
            "short biography only after confirmed casualty");
    }
}
