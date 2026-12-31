using System.Collections.Generic;
using TaleWorlds.Core;

namespace YiGuMuster
{
    // A short-lived index for one batch of already identified parade bodies.
    // Never run a second draw from ParadeRoll, including for men with no gear.
    internal sealed class ParadeGear41
    {
        private readonly Book book;
        private readonly Dictionary<int,List<Arm40>> issues=new Dictionary<int,List<Arm40>>();

        internal ParadeGear41(Book roster)
        {
            book=roster;
            if(book==null || book.Lock40)return;
            foreach(var g in book.Gear40)
            {
                if(g==null || g.Owner<=0 || !Arm40.ValidSlot(g.Slot))continue;
                List<Arm40> kit;
                if(!issues.TryGetValue(g.Owner,out kit))issues.Add(g.Owner,kit=new List<Arm40>());
                kit.Add(g);
            }
        }

        internal List<Arm40> Take(Person p,string kind)
        {
            List<Arm40> kit;
            if(book==null || book.Lock40 || !book.Known40(p) || !p.Active || p.Wounded ||
                string.IsNullOrEmpty(kind) || p.Kind!=kind || !issues.TryGetValue(p.No,out kit))return null;
            issues.Remove(p.No);
            return kit;
        }

        // EncampParadeLogic.GiveBanner only flags one-handed troops and
        // KeepArmed remembers the original polearm slot for ceremonial drills.
        internal static bool Permits(Equipment original,EquipmentElement item,int slot)
        {
            if(!Arm40.ValidSlot(slot) || item.Item==null)return false;
            if(slot>=5)return true;
            if(!original[4].IsEmpty)return item.Item.ItemType==ItemObject.ItemTypeEnum.OneHandedWeapon;
            var old=original[slot].Item;
            return old==null || old.ItemType!=ItemObject.ItemTypeEnum.Polearm ||
                item.Item.ItemType==ItemObject.ItemTypeEnum.Polearm;
        }
    }
}
