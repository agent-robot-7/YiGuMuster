using System;
using System.Linq;
using System.Runtime.Serialization;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using YiGuMuster;

internal static partial class Scenarios
{
    private sealed class SwapBag41:IStock40
    {
        internal int Plain=1,Rare=1,Writes,Fail,Extra;
        internal bool ThrowAfter,Unknown;
        internal Action During;
        public int Count(Arm40 g)
        {
            if(Unknown)throw new InvalidOperationException("count unavailable");
            return g.Modifier=="rare"?Rare:Plain;
        }
        public void Change(Arm40 g,int delta)
        {
            Writes++;
            if(Fail==Writes)throw new InvalidOperationException("write rejected");
            if(During!=null)During();
            if(Extra==Writes)delta*=2;
            if(g.Modifier=="rare")Rare+=delta;else Plain+=delta;
            if(ThrowAfter)throw new InvalidOperationException("listener after update");
        }
    }
    private static Arm40 Plain41(){return new Arm40{Item="blade",Slot=0,Name="环首刀"};}
    internal static void CheckEquip41()
    {
        var b=Soldiers40(2);
        var p=b.All[0];var q=b.All[1];
        var bag=new SwapBag41();
        var first=Plain41();var next=Blade40();
        Check(b.Equip41(p,null,first,bag,"初一")==null && bag.Plain==0 && bag.Rare==1 && bag.Writes==1,
            "empty destination debits one real item without refunding a template");
        b.NameArm40(p,first,"归燕","初二");
        int notes=p.History.Count;
        Check(b.Equip41(p,null,next,bag,"初二")!=null && b.Equip41(q,first,next,bag,"初二")!=null &&
            b.Equip41(p,first,Blade40(4),bag,"初二")!=null && b.Equip41(p,first,Blade40(1),bag,"初二")!=null &&
            b.Equip41(p,first,Plain41(),bag,"初二")!=null && first.Alias=="归燕" && bag.Writes==1,
            "reject stale target, wrong owner, banner, other slot and identical quality");
        bag.Unknown=true;
        Check(b.Equip41(p,first,next,bag,"初二")!=null && bag.Writes==1 && !b.Lock40,"ambiguous preflight never writes");
        bag.Unknown=false;bag.Rare=0;
        Check(b.Equip41(p,first,next,bag,"初二")!=null && bag.Writes==1,"stale bag stack");
        bag.Rare=1;bag.Fail=2;
        Check(b.Equip41(p,first,next,bag,"初二")!=null && bag.Plain==0 && bag.Rare==1 && !b.Lock40,
            "failed debit leaves original receipt");
        bag.Fail=4;
        Check(b.Equip41(p,first,next,bag,"初二")!=null && bag.Writes==5 && bag.Rare==1 && bag.Plain==0 &&
            b.Slot40(p,0)==first && p.History.Count==notes && next.Id==0 && !b.Lock40,
            "failed return rolls back a confirmed debit exactly once");
        int blocked=0;
        bag.ThrowAfter=true;
        bag.During=()=>{
            if(b.Equip41(p,first,next,bag,"重入")!=null && b.Recover40(p,first,bag,"重入")!=null &&
                !b.NameArm40(p,first,"误名","重入"))blocked++;
        };
        Check(b.Equip41(p,first,next,bag,"初三")==null && blocked==2 && bag.Writes==7 && bag.Rare==0 &&
            bag.Plain==1 && b.Gear40.Single()==next && next.Id==first.Id+1 && next.Owner==p.No &&
            next.Trail.Count==1 && p.History.Count==notes+2 && !b.Lock40,
            "throw-after-write and reentrant callers do not duplicate equipment");
        Check(b.Equip41(p,first,Plain41(),bag,"初三")!=null && b.Recover40(p,first,bag,"初三")!=null &&
            bag.Writes==7,"stale confirmation and old refund rejected");
        bag.ThrowAfter=false;bag.During=null;
        b=ViaSave(b);p=b.All[0];
        var restored=b.Slot40(p,0);
        Check(restored.Modifier=="rare" && restored.Id==next.Id && restored.Owner==p.No &&
            b.Recover40(p,restored,bag,"初四")==null && bag.Rare==1 && bag.Plain==1 && !b.Gear40.Any(),
            "save reload and refund preserve both qualities");

        var native=new ItemRoster();
        var item=(ItemObject)FormatterServices.GetUninitializedObject(typeof(ItemObject));
        var modifier=(ItemModifier)FormatterServices.GetUninitializedObject(typeof(ItemModifier));
        var plain=new EquipmentElement(item);
        var rare=new EquipmentElement(item,modifier);
        native.AddToCounts(rare,1);native.AddToCounts(plain,2);
        var stock=new Stock40(native,g=>g.Modifier=="rare"?rare:plain,()=>new string[0]);
        var given=Blade40();var replace=Plain41();
        Check(b.Equip41(p,null,given,stock,"初五")==null && b.Equip41(p,given,replace,stock,"初五")==null &&
            stock.Count(given)==1 && stock.Count(replace)==1 && b.Recover40(p,replace,stock,"初五")==null &&
            stock.Count(given)==1 && stock.Count(replace)==2,"native ItemRoster restores exact original modifier");

        foreach(int problem in new[]{2,3})
        {
            var broken=Soldiers40(1);var wearer=broken.All[0];var faulty=new SwapBag41{Extra=problem};
            var old=Plain41();
            Check(broken.Equip41(wearer,null,old,faulty,"初一")==null &&
                broken.Equip41(wearer,old,Blade40(),faulty,"初二")!=null && broken.Lock40 &&
                broken.Equip41(wearer,old,Blade40(),faulty,"初二")!=null && faulty.Writes==problem,
                "freeze on ambiguous debit or refund, no second change");
        }
    }
}
