using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;

internal static partial class Scenarios
{
    internal static void CheckLevyLedger55()
    {
        const string id="party_lu",leader="lu",chief="45@lu",name="吕阳所部";
        var kind=Horseman50();
        var now=Stock(kind,4);
        var b=new Book(955);
        b.Reconcile(now);
        Check(b.CreateCorps("同甘营",now.Date,b.All)==null &&
            b.OfficerCorps(b.Corps.Single(),false,chief,"吕阳")==null,"levy camp setup");
        var u=b.Corps.Single();
        var a=b.All[0];var second=b.All[1];
        var bag=new MockBag40();
        Check(b.Issue40(a,Blade40(),bag,now.Date)==null,"equip escort");
        a.Squad=true;a.Kills=15;
        second.Wounded=true;
        Check(b.CanGuard55(a) && !b.CanGuard55(second) && !b.CanGuard55(new Person{No=a.No}),"fit exact identity only");
        second.Wounded=false;
        u.DeputyId="ygm:deputy51:2";
        Check(!b.CanGuard55(second),"deputy stays");
        u.DeputyId="";
        Check(b.GiveOrders(Plan31(new[]{second}),now.Date) && !b.CanGuard55(second),"no double dispatch");
        b.CancelMarch(second,now.Date,"测试");

        var troop=BattleObject<CharacterObject>();
        var main=TroopRoster.CreateDummyTroopRoster();
        var field=TroopRoster.CreateDummyTroopRoster();
        main.AddToCounts(troop,4,false,0,250);
        bool interrupt=true,blockUndo=false;
        Func<Person,bool,string> move=delegate(Person p,bool home)
        {
            if(interrupt && p.No==2 && !home || blockUndo && home)return "暂缓";
            bool uncertain;
            string reason=RecallTransfer.MoveLimited(home?field:main,home?main:field,troop,p.Wounded,(r,t)=>100,out uncertain);
            Check(!uncertain,"known native stock after levy");
            return reason;
        };
        var guards=new[]{1,2};
        int moved,number;
        int past=a.History.Count;
        Check(b.HandoffLevy55(id,leader,name,new[]{1,1},7,now.Date,false,2,move,out moved)!=null &&
            b.HandoffLevy55(id,leader,name,guards,7,now.Date,false,1,move,out moved)!=null &&
            b.HandoffLevy55(id,leader,name,guards,7,now.Date,false,2,move,out moved)!=null &&
            moved==0 && a.Active && a.Squad && a.History.Count==past && main.TotalManCount==4 &&
            main.GetElementXp(troop)==250 && field.TotalManCount==0 && Sound(b),"atomic escort rollback");
        blockUndo=true;
        Check(b.HandoffLevy55(id,leader,name,guards,7,now.Date,false,2,move,out moved)!=null &&
            moved==1 && a.Detached && second.Active && field.TotalManCount==1 && Sound(b),"blocked rollback stays accountable");
        blockUndo=false;
        Check(b.HandoffLevy55(id,leader,name,guards,7,now.Date,true,1,move,out moved)==null &&
            moved==1 && a.Active && field.TotalManCount==0 && Sound(b),"recall incomplete escort");
        interrupt=false;
        Check(b.HandoffLevy55(id,leader,name,guards,7,now.Date,false,2,move,out moved)==null &&
            moved==2 && a.Detached && !a.Squad && b.CorpsOf(a)==u && !b.CanGuard55(a) &&
            field.GetElementXp(troop)==200 && main.GetElementXp(troop)==50 && Sound(b),"escort leaves with original gear and rank");
        b.Reconcile(Stock(kind,2));
        Check(b.RegisterLevy55(u,chief,id,leader,name,kind,now,7,"新野",2,2,0,out number)!=null &&
            b.RegisterLevy55(u,chief,id,leader,name,kind,now,7,"新野",2,4,0,out number)!=null &&
            b.RegisterLevy55(u,"45@other",id,leader,name,kind,now,7,"新野",2,3,0,out number)!=null &&
            b.RegisterLevy55(u,chief,id,leader,name,kind,now,7,"新野",1,2,0,out number)!=null &&
            number==0 && b.All.Count==4,"no phantom hire, repeated receipt, extra transfer or replaced leader");
        field.AddToCounts(troop,2); // Independently enlisted in the same company.
        int before=field.GetTroopCount(troop);
        field.AddToCounts(troop,1);
        Check(b.RegisterLevy55(u,chief,id,leader,name,kind,now,7,"新野",before,field.GetTroopCount(troop),0,out number)==null &&
            number==5 && b.Columns[id].Count==3 && b.All.Count==5 && b.CorpsOf(b.All[4])==u &&
            b.All[4].Source.Contains("吕阳") && b.All[4].Source.Contains("新野") && b.All[4].Source.Contains("第7批") &&
            b.All[4].History.Any(x=>x.Contains("编入同甘营")) && Sound(b),"only paid levy joins the camp at recruitment");
        field.AddToCountsAtIndex(0,0,1,0,true);
        a.Wounded=true;
        b=ViaSave(b);
        Check(b.Columns[id].Count==3 && b.CorpsOf(b.All[4])==b.Corps[0] && b.Gear40.Single().Owner==1 &&
            b.All[0].Wounded && b.All[0].Kills==15 && Sound(b),"levy identity survives save");
        var crew=new[]{1,2,number};
        Check(b.HandoffLevy55(id,"other",name,crew,7,now.Date,true,3,move,out moved)!=null && moved==0 &&
            b.HandoffLevy55(id,leader,name,crew,7,now.Date,true,1,move,out moved)!=null && moved==1 &&
            b.All[0].Active && b.All[0].Wounded && main.TotalWounded==1 && field.TotalWounded==0 &&
            b.Columns[id].Count==2 && Sound(b),"return the actual wounded, keep overflow in column");
        b.Reconcile(Stock(kind,3,1));
        b=ViaSave(b);
        Check(b.HandoffLevy55(id,leader,name,crew,7,now.Date,true,2,move,out moved)==null && moved==2 &&
            b.HandoffLevy55(id,leader,name,crew,7,now.Date,true,2,move,out moved)==null && moved==0 &&
            field.TotalManCount==2 && main.TotalManCount==5 && main.GetElementXp(troop)+field.GetElementXp(troop)==250 &&
            b.Columns.Count==0 && Sound(b),"idempotent return leaves unrelated troops and conserves XP");
        b.Reconcile(Stock(kind,5,1));
        Check(b.All.Count==5 && b.All.All(p=>p.Active && b.CorpsOf(p)==b.Corps.Single()) &&
            b.Gear40.Single().Owner==1 && bag.Qty==0 && b.All[4].Source.Contains("新野") && Sound(b),
            "no second enrollment, duplicate gear or missing history");
    }
}
