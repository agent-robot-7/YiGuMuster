using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Reflection;
using TaleWorlds.Core;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;

internal static partial class Scenarios
{
    internal sealed class MockBag40:IStock40
    {
        internal int Qty=1;
        internal bool Missing,Before,After,Extra;
        internal Action Listener;
        public int Count(Arm40 g){return Missing?-1:Qty;}
        public void Change(Arm40 g,int delta)
        {
            if(Before)throw new Exception("before");
            if(Listener!=null)Listener();
            Qty+=delta;
            if(Extra)Qty+=delta;
            if(After)throw new Exception("after");
        }
    }
    private static Arm40 Blade40(int slot=0)
    {return new Arm40{Item="blade",Modifier="rare",Name="精制环首刀",Slot=slot};}
    private static void CheckGear40()
    {
        var b=new Book(207);
        b.Reconcile(Stock(new UnitKind{Id="tk_new_army_7",Label="白马义从"},8));
        var p=b.All[0];var q=b.All[1];
        var g=Blade40();
        var bag=new MockBag40();
        bag.Before=true;
        Check(b.Issue40(p,g,bag,"初一")!=null && bag.Qty==1 && b.Gear40.Count==0,"exception before debit");
        bag.Before=false;bag.After=true;
        bool blocked=false;
        bag.Listener=()=>blocked=b.Issue40(q,Blade40(),bag,"初一")!=null;
        Check(b.Issue40(p,g,bag,"初一")==null && blocked && bag.Qty==0 && b.Gear40.Count==1,"reentry and exception after debit");
        bag.Listener=null;
        Check(b.Issue40(q,g,bag,"初一")!=null && b.Issue40(p,Blade40(),bag,"初一")!=null &&
            b.Recover40(q,g,bag,"初一")!=null,"no duplicate, slot overwrite or wrong claimant");
        Check(b.NameArm40(p,g,"定军","初二") && b.Apprentice40(p,q,1,"初二")=="","name and apprentice");
        var r=new WarReport{Day=43,Date="初三",Title="虎牢关",Own=true};
        r.Rows.Add(new WarRow{No=1,Fought=true,Unit=p.Unit});r.Rows.Add(new WarRow{No=2,Fought=true,Unit=q.Unit});
        b.Reports.Add(r);b.Audit40("初三");b.Audit40("初三");
        Check(g.Fights==1 && !b.Lock40 && b.Study40(q).Practice==0,"new report advances gear once and freezes the legacy apprenticeship");
        b=ViaSave(b);p=b.All[0];q=b.All[1];g=b.Gear40.Single();
        Check(!b.Lock40 && g.Modifier=="rare" && g.Alias=="定军" && b.IsPupil40(q,p),"quality and school survive");
        Check(b.Transfer40(p,q,g,"初四")!=null,"living mentor cannot be looted");
        p.Exit="阵亡";p.LeftDay=44;b.Members(p.Kind).Remove(p);
        CheckGearHeirs41(ViaSave(b));
        Check(b.Transfer40(p,b.All[2],g,"初四")!=null && b.Transfer40(p,q,g,"初四")==null &&
            b.Transfer40(p,q,g,"初四")!=null && bag.Qty==0 && b.Gear40.Count==1 && g.Owner==2,"one inherited receipt");
        b=ViaSave(b);q=b.All[1];g=b.Gear40.Single();
        Check(!b.Lock40 && q.Extra40.Contains("遗甲传心") && g.Trail.Count>=4 && g.Owner==2,"inheritance saved");
        bag.Missing=true;
        Check(b.Recover40(q,g,bag,"初五")!=null && b.Gear40.Count==1,"missing item stays held");
        bag.Missing=false;
        Check(b.Recover40(q,g,bag,"初五")==null && b.Recover40(q,g,bag,"初五")!=null && bag.Qty==1 &&
            ViaSave(b).Gear40.Count==0,"one refund with throwing listener");
        bag.After=false;
        for(int i=0;i<100;i++)
        {
            g=Blade40(i%4);
            Check(b.Issue40(q,g,bag,"初六")==null && g.Id==2+i && bag.Qty==0,"monotonic issue");
            Check(b.Recover40(q,g,bag,"初六")==null && bag.Qty==1 && b.Gear40.Count==0,"balanced issue return cycle");
        }
        CheckRealBag40(b);
        g=Blade40(6);Check(b.Issue40(q,g,bag,"初七")==null,"body armor");
        CheckMirrors40(b);
        q.Exit=Commission.Granted;
        int writes=0;
        Check(!b.GiveHero40(q,g,"初七",()=>false) && b.Gear40.Contains(g),"failed handoff held");
        Check(b.GiveHero40(q,g,"初七",()=>++writes==1) && !b.GiveHero40(q,g,"初七",()=>++writes==1) &&
            writes==1 && b.Gear40.Count==0 && b.Recover40(q,g,bag,"初七")!=null && bag.Qty==0,"no second companion handoff or refund");
        bag.Qty=3;bag.Extra=true;
        Check(b.Issue40(b.All[2],Blade40(),bag,"初八")!=null && b.Lock40,"ambiguous inventory is frozen");
    }
    private static void CheckGearHeirs41(Book b)
    {
        var teacher=b.All[0];var heir=b.All[1];var g=b.Gear40.Single();
        b.All[2].Name=heir.Name;
        var vm=new RosterVM(b,44,"初四","主公",_=>{},(k,n)=>"");
        vm.ExecuteArmory42();
        Check(vm.HallBrowse && vm.HallTitle=="全军军械簿" && vm.HallBack=="返回名册" &&
            !vm.PickOpen,"open the full armory without picking a soldier");
        vm.HallRows.Single(x=>x.Count=="遗物").ExecuteChoose();
        Check(vm.HallBack=="返回上页","relic inspection returns to the equipment ledger");
        Action choose=()=>{
            CommandClick40(vm,"传给旧部");
            Check(vm.PickOpen && !vm.PickMulti && !vm.PickCanAccept && vm.PickRows.Single().Person==heir &&
                vm.PickInfo.Contains("定军"),"only the actual pupil can inherit a relic, not a namesake");
            vm.PickRows[0].ExecuteChoose();
        };
        choose();vm.ExecutePickCancel();
        Check(!vm.PickOpen && g.Owner==teacher.No && vm.HallTitle.EndsWith("兵器一"),"cancel returns to the inspected relic");
        choose();heir.Post="guard";vm.ExecutePickAccept();
        Check(!vm.HallAsk && g.Owner==teacher.No,"recheck service when accepting a pupil");
        heir.Post="";
        var spare=Blade40();var bag=new MockBag40();
        Check(b.Issue40(heir,spare,bag,"初四")==null,"fill the intended slot");
        CommandClick40(vm,"传给旧部");
        Check(!vm.PickOpen && vm.HallHint.Contains("已占用"),"occupied slots prevent inheritance");
        Check(b.Recover40(heir,spare,bag,"初四")==null,"free the slot");
        choose();vm.ExecutePickAccept();
        Check(vm.HallAsk && vm.HallInfo.Contains(heir.Number) && g.Owner==teacher.No,"review does not change custody");
        vm.ExecuteHallBack();
        choose();vm.ExecutePickAccept();vm.ExecuteHallYes();vm.ExecuteHallYes();
        Check(!vm.HallAsk && vm.HallTitle=="全军军械簿" && g.Owner==heir.No && b.Gear40.Count==1 &&
            bag.Qty==1 && g.Trail.Count(x=>x.Contains("传予"))==1,"inherit once, then return to the equipment ledger");
        vm.ExecuteHallBack();
        Check(!vm.HallOpen && vm.NormalView,"one step back from the armory to the roster");
        vm.OnFinalize();
    }
    private static void CheckRealBag40(Book b)
    {
        var item=(ItemObject)FormatterServices.GetUninitializedObject(typeof(ItemObject));
        var modifier=(ItemModifier)FormatterServices.GetUninitializedObject(typeof(ItemModifier));
        var rare=new EquipmentElement(item,modifier);
        var plain=new EquipmentElement(item);
        var kit=new Equipment();
        kit[0]=plain;kit[4]=plain;kit[10]=plain;
        var personal=Stock40.Personal(kit,new[]{Blade40(),Blade40(6),Blade40(4),Blade40(10)},a=>rare,(e,n)=>true);
        Check(personal[0].IsEqualTo(rare) && personal[6].IsEqualTo(rare) && personal[4].IsEqualTo(plain) &&
            personal[10].IsEqualTo(plain) && kit[0].IsEqualTo(plain) && kit[6].IsEmpty,"cloned kit, no troop, horse or banner mutation");
        var native=new ItemRoster();
        native.AddToCounts(rare,1);native.AddToCounts(plain,3);
        var locks=new HashSet<string>{"bladerare"};
        var stock=new Stock40(native,a=>rare,()=>locks);
        var p=b.All[2];var g=Blade40();
        Check(!Stock40.Unlocked(new Arm40{Item="lz201_shenqi_zhongpingjian"},locks) &&
            b.Issue40(p,g,stock,"锁")!=null && stock.Count(g)==1,"locked stack stays");
        locks.Clear();
        Check(b.Issue40(p,g,stock,"赐")==null && stock.Count(g)==0 && native.GetItemNumber(item)==3,"modifier stack only");
        p.Post="guard";Check(b.Issue40(p,Blade40(2),stock,"守")!=null && b.Slot40(p,0)==g,"garrison preserves receipt");
        Check(b.Recover40(p,g,stock,"还")==null && stock.Count(g)==1 && native.Count==2 &&
            native[native.FindIndexOfElement(plain)].Amount==3,"exact modifier restored");
        p.Post="";
    }
    private static void CheckMirrors40(Book b)
    {
        var field=typeof(MusterBehavior).GetField("book",BindingFlags.NonPublic|BindingFlags.Instance);
        var store=new MemoryStore{IsSaving=true};
        var behavior=new MusterBehavior();field.SetValue(behavior,b);behavior.SyncData(store);store.IsSaving=false;
        Func<Book> load=()=>{var x=new MusterBehavior();x.SyncData(store);return (Book)field.GetValue(x);};
        var saved=new Dictionary<string,object>(store.Values);
        Check(!Equals(saved["yg_muster_40_0_0"],saved["yg_muster_40_1_0"]),"reserve survives engine string deduplication");
        store.Values["yg_muster_40_0_0"]="damaged";
        var one=load();
        Check(!one.Lock40 && one.Gear40.Count==1 && ViaSave(one).Gear40.Count==1,"recover from reserve once");
        store.Values.Remove("yg_muster_40_1_0");
        var frozen=load();
        Check(frozen.Lock40 && frozen.Gear40.Count==0 && ViaSave(frozen).Lock40,"both copies bad stay locked on save");
        store.Values=new Dictionary<string,object>(saved);
        store.Values.Remove("yg_muster_1_count");
        Check(load().Lock40,"missing core locks escrow");
        store.Values=new Dictionary<string,object>(saved);
        store.Values["yg_muster_40_id"]="previous";
        Check(load().Lock40,"wrong generation blocked");
        store.Values=saved.Where(x=>!x.Key.StartsWith("yg_muster_40_")).ToDictionary(x=>x.Key,x=>x.Value);
        var old=load();
        Check(!old.Lock40 && old.Gear40.Count==0 && old.All.Count==b.All.Count,"legacy save empty armory");
    }
}
