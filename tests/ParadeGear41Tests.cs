using System;
using System.Runtime.Serialization;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using YiGuMuster;

internal static partial class Scenarios
{
    private static EquipmentElement ParadeItem41(ItemObject.ItemTypeEnum type)
    {
        var item=(ItemObject)FormatterServices.GetUninitializedObject(typeof(ItemObject));
        item.Type=type;
        return new EquipmentElement(item);
    }

    internal static void CheckParadeGear41()
    {
        var b=new Book(218);
        b.Reconcile(Stock(new UnitKind{Id="tk_new_army_7",Label="白马义从"},4));
        var first=b.All[0];var hurt=b.All[1];var wearer=b.All[2];var guard=b.All[3];
        var bag=new MockBag40{Qty=3};
        var scarf=new Arm40{Item="scarf",Slot=9,Name="围巾"};
        Check(b.Issue40(wearer,scarf,bag,"初一")==null && b.Issue40(hurt,Blade40(),bag,"初一")==null &&
            b.Issue40(guard,Blade40(),bag,"初一")==null,"parade gear setup");
        first.Name=wearer.Name="吕阳";
        hurt.Wounded=true;guard.Post="城";
        wearer.Inspired40=true;
        int notes=wearer.History.Count,trail=scarf.Trail.Count;
        var draw=new ParadeRoll(b);
        var gear=new ParadeGear41(b);
        string kind=first.Kind;
        Check(draw.Next(kind)==first && gear.Take(first,kind)==null && gear.Take(hurt,kind)==null &&
            gear.Take(guard,kind)==null,"same name never borrows gear, wounded and post excluded");
        var named=draw.Next(kind);
        Check(named==wearer && draw.Next(kind)==null && gear.Take(named,"wrong")==null &&
            gear.Take(new Person{No=wearer.No,Kind=kind},kind)==null,"only the actual named body");
        var kit=gear.Take(named,kind);
        Check(kit!=null && kit.Count==1 && kit[0]==scarf && gear.Take(named,kind)==null,"single issue per parade");

        var original=new Equipment();
        var old=ParadeItem41(ItemObject.ItemTypeEnum.Cape);
        var cloth=ParadeItem41(ItemObject.ItemTypeEnum.Cape);
        cloth.Item.StringId="scarf";old.Item.StringId="old";
        Check((int)EquipmentIndex.Cape==9 && Equipment.IsItemFitsToSlot(EquipmentIndex.Cape,cloth.Item) &&
            !Equipment.IsItemFitsToSlot(EquipmentIndex.Body,cloth.Item),"native scarf uses shoulder slot 9");
        var masked=new Equipment();
        masked[9]=new EquipmentElement(cloth.Item,null,old.Item,false);
        var unmasked=Stock40.Personal(masked,kit,g=>cloth,(item,n)=>true);
        Check(masked[9].IsEqualTo(cloth) && masked[9].CosmeticItem==old.Item && unmasked!=null &&
            unmasked[9].CosmeticItem==null && unmasked[9].Item==cloth.Item,
            "an old cosmetic override cannot hide an issued scarf on the same base item");
        var spear=ParadeItem41(ItemObject.ItemTypeEnum.Polearm);
        var sword=ParadeItem41(ItemObject.ItemTypeEnum.OneHandedWeapon);
        original[0]=sword;original[9]=old;
        original[4]=ParadeItem41(ItemObject.ItemTypeEnum.Banner);
        original[10]=ParadeItem41(ItemObject.ItemTypeEnum.Horse);
        original[11]=ParadeItem41(ItemObject.ItemTypeEnum.HorseHarness);
        var personal=Stock40.Personal(original,kit,g=>cloth,(item,n)=>ParadeGear41.Permits(original,item,n));
        Check(personal!=null && personal[9].IsEqualTo(cloth) && original[9].IsEqualTo(old) &&
            personal[0].IsEqualTo(sword),"parade scarf visible only on the personal copy");
        foreach(int slot in new[]{4,10,11})
            Check(!ParadeGear41.Permits(original,cloth,slot) && personal[slot].IsEqualTo(original[slot]),
                "protect YiGu flag and mount");
        Check(!ParadeGear41.Permits(original,spear,0) && ParadeGear41.Permits(original,sword,1),
            "flag bearers retain one-handed weapons");
        var drill=new Equipment();drill[0]=spear;
        Check(!ParadeGear41.Permits(drill,sword,0) && ParadeGear41.Permits(drill,spear,0) &&
            ParadeGear41.Permits(drill,sword,1),"reserve ceremonial polearm slot");
        Check(Stock40.Personal(original,kit,g=>default(EquipmentElement),(item,n)=>true)==null &&
            Stock40.Personal(personal,kit,g=>cloth,(item,n)=>true)==null,"missing or same item requires no refresh");
        Check(bag.Qty==0 && b.Gear40.Count==3 && scarf.Owner==wearer.No && scarf.Fights==0 &&
            scarf.Trail.Count==trail && wearer.History.Count==notes && wearer.Inspired40 && !wearer.Bolstered40,
            "parade leaves inventory, receipt, history and fight bonuses alone");
        var next=new ParadeGear41(b);
        b.Lock40=true;
        Check(next.Take(wearer,kind)==null && new ParadeGear41(b).Take(wearer,kind)==null,"locked gear skipped");
        b.Lock40=false;
        Check(new ParadeGear41(b).Take(wearer,kind)[0]==scarf,"eligible again on a fresh parade");
        CheckCombatGear41(scarf,original,personal,masked);
    }
    private static void CheckCombatGear41(Arm40 scarf,Equipment original,Equipment personal,Equipment masked)
    {
        Check(CombatGear41.Trace(personal,scarf)=="9=scarf ok" &&
            CombatGear41.Trace(masked,scarf).Contains("visual=old") &&
            CombatGear41.Trace(original,scarf).Contains("actual=old"),"diagnose actual item and cosmetic override");
        Check(CombatGear41.MayRepair(MissionMode.Deployment,false,false) &&
            !CombatGear41.MayRepair(MissionMode.Deployment,true,false) &&
            !CombatGear41.MayRepair(MissionMode.Deployment,false,true) &&
            !CombatGear41.MayRepair(MissionMode.Battle,false,false) &&
            !CombatGear41.MayRepair(MissionMode.Stealth,false,false),"deployment correction only, never reinforcements or combat");
        var kit=new MissionWeapon[5];
        for(int i=0;i<5;i++)kit[i]=new MissionWeapon(original[i].Item,null,null);
        int refreshes=0;
        Func<Equipment,bool> apply=copy=>{refreshes++;return copy==personal;};
        Func<EquipmentIndex,MissionWeapon> read=i=>kit[(int)i];
        Check(CombatGear41.Verify(original,personal,false,null,apply)=="late" &&
            CombatGear41.Verify(personal,null,true,null,apply)=="checked" &&
            CombatGear41.Verify(null,personal,true,null,apply)=="missing" && refreshes==0,
            "no native refresh in battle, on a match, or when an agent has no kit");
        var item=original[0].Item;
        kit[0]=new MissionWeapon(item,null,null,2);
        Check(CombatGear41.Verify(original,personal,true,read,apply)=="in-use" &&
            kit[0].RawDataForNetwork==2,"never reset ammo or shield durability");
        kit[0]=new MissionWeapon(item,null,null,0,1,null);
        Check(CombatGear41.Verify(original,personal,true,read,apply)=="in-use","preserve reload phase");
        kit[0]=MissionWeapon.Invalid;
        Check(CombatGear41.Verify(original,personal,true,read,apply)=="in-use" && refreshes==0,
            "no restoration of dropped weapons");
        kit[0]=new MissionWeapon(item,null,null);
        Check(CombatGear41.Verify(original,personal,true,read,apply)=="restored" && refreshes==1,
            "one safe refresh while deploying when another spawn behavior replaced personal armor");
    }
}
