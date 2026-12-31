using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using YiGuMuster;

internal static partial class Scenarios
{
    private static readonly FieldInfo savedBook42=typeof(MusterBehavior).GetField("book",BindingFlags.Instance|BindingFlags.NonPublic);
    private static Book ReadLedger42(MemoryStore data)
    {
        data.IsSaving=false;
        var reader=new MusterBehavior();
        reader.SyncData(data);
        return (Book)savedBook42.GetValue(reader);
    }

    private static void CheckCommandSave42()
    {
        // No campaign is attached to these save callbacks. This exercises the
        // same fallback as a map event preventing the normal party scan.
        foreach(string action in new[]{"调离","复入","阵亡","离队",Commission.Granted,"负伤"})
        {
            var b=Soldiers40(11);var u=b.Corps[0];var p=b.All[0];
            b.Arrange40(u,b.Pending40(u),"初一");
            b.Appoint40(b.Commands40[u],0,p,0,"初一");
            b.Appoint40(b.Commands40[u],1,p,0,"初一");
            var bag=new MockBag40();
            Check(b.Issue40(p,Blade40(9),bag,"初一")==null && bag.Qty==0,"issue before roster transition");
            if(action=="调离" || action=="复入")
            {
                Check(b.LeaveCorps(u,"初二",new[]{p})==null,"close previous service term");
                if(action=="复入")Check(b.EnlistCorps(u,"初二",new[]{p})==null,"same day new term");
            }
            else if(action=="负伤")p.Wounded=true;
            else
            {
                b.Members(p.Kind).Remove(p);p.Exit=action;p.LeftDay=2;
                if(action==Commission.Granted){p.HeroId="45@hero";Commission.NoteCommission(p,"初二");}
            }
            var saved=ViaSave(b);var camp=saved.Corps[0];var soldier=saved.All[0];
            Check(!saved.Lock40 && saved.Commands40.ContainsKey(camp) && saved.Gear40.Single().Owner==soldier.No,
                "saving without map capture keeps military and gear records readable "+action);
            var command=saved.Commands40[camp];
            if(action=="负伤")
                Check(command.Seats.Count==11 && command.Posts[0].Chief==1 && command.Posts[0].Acting>0 &&
                    command.Posts[1].Acting>0,"assign acting officers without touching inventory");
            else
                Check(command.Seats.Count==10 && !command.Seats.ContainsKey(1) && command.Posts[0].Chief==0 &&
                    command.Posts[1].Former==1 && saved.Pending40(camp).Count==(action=="复入"?1:0),
                    "no old seat or previous appointment carried into a different service term "+action);
            var notes=soldier.History.ToArray();
            var again=ViaSave(saved);
            Check(!again.Lock40 && notes.SequenceEqual(again.All[0].History) && bag.Qty==0,"idempotent save audit "+action);
            var gear=again.Gear40.Single();
            Check(again.Recover40(again.All[0],gear,bag,"初三")==null && again.Recover40(again.All[0],gear,bag,"初三")!=null &&
                bag.Qty==1,"one release of held equipment after fallback reconciliation "+action);
        }
        // An unavailable campaign must not be taken as permission to rebuild
        // a previously frozen ledger or mark its receipts usable again.
        var guarded=Soldiers40(10);
        guarded.ApplyPlan41(guarded.Plan41(guarded.Corps[0]),"昨日");
        var holder=guarded.All[0];
        var stock=new MockBag40();
        Check(guarded.Issue40(holder,Blade40(),stock,"昨日")==null &&
            guarded.LeaveCorps(guarded.Corps[0],"今日",new[]{holder})==null,"frozen save fixture");
        var before=CommandArchive40(guarded);
        int count=holder.History.Count;guarded.Lock40=true;
        var writer=new MusterBehavior();savedBook42.SetValue(writer,guarded);
        var memory=new MemoryStore{IsSaving=true};writer.SyncData(memory);
        Check(before.SequenceEqual(CommandArchive40(guarded)) && count==holder.History.Count &&
            stock.Qty==0 && (int)memory.Values["yg_muster_40_frozen"]==1 && ReadLedger42(memory).Lock40,
            "fallback neither reassigns a frozen command nor reopens a frozen receipt");
    }

    private const string GeneralStorePrefix42="yg_muster_generals_420_";
    private sealed class RejectGeneral42:IDataStore
    {
        internal readonly MemoryStore Store=new MemoryStore{IsSaving=true};
        internal bool Throw,Rejected;
        public bool IsSaving {get{return true;}}
        public bool IsLoading {get{return false;}}
        public bool SyncData<T>(string key,ref T value)
        {
            if(key==GeneralStorePrefix42+"1")
            {
                Rejected=true;
                if(Throw)throw new IOException("Interrupted former generals section");
                return false;
            }
            return Store.SyncData(key,ref value);
        }
    }
    private static void CheckOptionalGenerals42()
    {
        var b=Soldiers40(11);
        b.ApplyPlan41(b.Plan41(b.Corps[0]),"今日");
        var bag=new MockBag40();
        Check(b.Issue40(b.All[0],Blade40(),bag,"今日")==null,"optional section test receipt");
        for(int i=1;i<=950;i++)b.RememberGeneral42(i+"@hero"+i,"将领"+i);
        var writer=new MusterBehavior();savedBook42.SetValue(writer,b);
        foreach(bool throws in new[]{false,true})
        {
            var data=new RejectGeneral42{Throw=throws};
            writer.SyncData(data);
            Check(data.Rejected && b.SeenGenerals42.Count==950 && !b.Lock40,"optional section write failure is isolated");
            foreach(int count in new[]{(int)data.Store.Values[GeneralStorePrefix42+"count"],-1,Int32.MaxValue})
            {
                var damaged=new MemoryStore{Values=new Dictionary<string,object>(data.Store.Values)};
                damaged.Values[GeneralStorePrefix42+"count"]=count;
                var read=ReadLedger42(damaged);
                Check(read.SeenGenerals42.Count==0 && !read.Lock40 && read.Gear40.Count==1 &&
                    CommandArchive40(read).SequenceEqual(CommandArchive40(b)),
                    "incomplete former generals never partially applied or confused with appointments");
            }
        }
        var ok=new MemoryStore{IsSaving=true};writer.SyncData(ok);
        var clean=ReadLedger42(ok);
        Check(clean.SeenGenerals42.Count==950 && !clean.Lock40 && clean.Gear40.Count==1 && bag.Qty==0,
            "retry from original live state saves all generals without replaying an item debit");
    }
}
