using System;
using Debug=TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        // A drag from the bag selects one particular item and quality. The
        // destination must still have the exact receipt shown on the screen.
        internal string Equip41(Person p,Arm40 expectedOld,Arm40 gear,IStock40 stock,string date)
        {
            if(moving40 || Lock40 || !Known40(p) || !p.Active || stock==null || gear==null ||
                !Arm40.ValidSlot(gear.Slot) || gear.Id!=0 || gear.Owner!=0 || gear.Modifier==null ||
                String.IsNullOrEmpty(gear.Name) || String.IsNullOrEmpty(gear.Item) ||
                lastArm40==Int32.MaxValue || Slot40(p,gear.Slot)!=expectedOld)
                return "军籍、背包或装备栏已变，请重新选择。";
            if(expectedOld==null)
            {
                // A template item has no receipt and can never be returned.
                try{return Issue40(p,gear,stock,date);}
                catch(Exception error)
                {
                    Debug.Print("[YiGuMuster] Issue: "+error);
                    return "无法核对背包，请先检查物品和品质。";
                }
            }
            if(expectedOld.Item==gear.Item && expectedOld.Modifier==gear.Modifier)
                return "已佩戴同一件兵甲，品质相同，保留原随军记。";

            moving40=true;
            try
            {
                int oldCount=Count41(stock,expectedOld),newCount=Count41(stock,gear);
                if(oldCount<0 || oldCount==Int32.MaxValue || newCount<0)
                    return "兵甲或品质无法核对，未换装。请检查物品模组，再单独收回旧件。";
                if(newCount==0)return "背包中已无此件。";

                // Debit first. A listener may throw after a successful write, so
                // decide from BOTH exact stacks rather than the call's return.
                Change41(stock,gear,-1);
                int oldNow=Count41(stock,expectedOld),newNow=Count41(stock,gear);
                if(oldNow!=oldCount)return FreezeEquip41();
                if(newNow==newCount)return "背包没有变化，原兵甲保留。请核对物品锁和使用条件。";
                if(newNow!=newCount-1)return FreezeEquip41();

                if(!Lock40 && Holds40(p,expectedOld) && p.Active)
                {
                    Change41(stock,expectedOld,1);
                    oldNow=Count41(stock,expectedOld);
                    newNow=Count41(stock,gear);
                }
                if(newNow!=newCount-1)return FreezeEquip41();
                if(oldNow==oldCount)
                {
                    // No refund occurred. This is the only unambiguous state in
                    // which the debit can safely be undone. Never retry a write.
                    Change41(stock,gear,1);
                    if(Count41(stock,expectedOld)!=oldCount || Count41(stock,gear)!=newCount)
                        return FreezeEquip41();
                    return "旧件未能收回，新件已退回。请先单独收回旧件。";
                }
                if(oldNow!=oldCount+1 || Lock40 || !Holds40(p,expectedOld) || !p.Active)
                    return FreezeEquip41();

                // Only publish the new receipt after the two stacks balance.
                Gear40.Remove(expectedOld);
                gear.Id=++lastArm40;gear.Owner=p.No;gear.Start=Reports.Count;
                Gear40.Add(gear);
                gear.Note(date,"初赐 "+p.Number+" "+p.Name);
                p.Note(date,"缴还 · "+expectedOld.Label+" · 随历 "+expectedOld.Fights+" 战");
                p.Note(date,"赐装 · "+gear.Label+" · "+Arm40.Place(gear.Slot));
                return null;
            }
            finally{moving40=false;}
        }

        private static int Count41(IStock40 stock,Arm40 gear)
        {
            try{return stock.Count(gear);}
            catch(Exception error){Debug.Print("[YiGuMuster] Swap count: "+error);return -1;}
        }
        private static void Change41(IStock40 stock,Arm40 gear,int delta)
        {
            try{stock.Change(gear,delta);}
            catch(Exception error){Debug.Print("[YiGuMuster] Swap listener: "+error);}
        }
        private string FreezeEquip41()
        {
            Lock40=true;
            return "背包变动与军械簿不符，已停办。请勿继续保存，读回上次完整存档。";
        }
    }
}
