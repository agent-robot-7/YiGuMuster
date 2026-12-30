using System;
using System.Linq;
using TaleWorlds.MountAndBlade;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        private static string Owner(Settlement town)
        {
            return town!=null && town.OwnerClan!=null ? town.OwnerClan.StringId??"" : "";
        }
        internal void AcceptTransfer(Transfer transfer)
        {
            if(!live || failed || transfer==null || transfer.Before==null || transfer.After==null ||
               String.IsNullOrEmpty(transfer.Id)) return;
            // Only called after a successful DoneLogic. Apply while the actual
            // main roster is still that of this transaction, even on a paused map.
            if(!transfer.Column)transfer.Owner=Owner(Settlement.Find(transfer.Id));
            pendingTransfer=transfer;
            dirty=true;
            try { Capture(true); if(!transfer.Column)RememberGuard(Settlement.Find(transfer.Id)); }
            catch(Exception e) { pendingTransfer=null; Warn(e); }
        }
        private void CheckPosts()
        {
            CheckColumns();
            if(!live || failed || book.Posts.Count==0 || pendingTransfer!=null) return;
            try
            {
                var now=new Roll {Day=Today,Date=Date};
                foreach(var id in book.Posts.Keys.ToList())
                {
                    var site=Settlement.Find(id);
                    if(site==null || site.Town==null || site.IsUnderSiege) continue;
                    var garrison=site.Town.GarrisonParty;
                    if(garrison!=null && (!garrison.IsActive || garrison.MapEvent!=null)) continue;
                    var stock=new Roll();
                    if(garrison!=null)
                    {
                        var roster=garrison.MemberRoster;
                        if(roster==null) continue;
                        var tracked=new System.Collections.Generic.HashSet<string>(book.Posts[id].Select(p=>p.Kind));
                        for(int i=0;i<roster.Count;i++)
                        {
                            var troop=roster.GetCharacterAtIndex(i);
                            if(!Regular(troop) || !tracked.Contains(troop.StringId) || roster.GetElementNumber(i)<=0) continue;
                            var g=stock.Get(Kind(troop));
                            g.Count+=roster.GetElementNumber(i);
                            g.Wounded+=roster.GetElementWoundedNumber(i);
                        }
                    }
                    book.CheckPost(id,Owner(site),stock,now);
                    RememberGuard(site);
                }
            }
            catch(Exception e) { Warn(e); }
        }
        internal Book ParadeBook()
        {
            if(!live || failed || MobileParty.MainParty==null || MobileParty.MainParty.MapEvent!=null) return null;
            Capture(true);
            return book;
        }
        internal int LiveKills(Person p)
        {
            return ledger==null?0:ledger.LiveKills(p);
        }
    }
}
