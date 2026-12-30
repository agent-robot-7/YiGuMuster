using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        internal bool ColumnEventsReady;
        private void ColumnLeaderChanged(MobileParty party,Hero previousLeader)
        {
            if(!live || failed || previousLeader==null || party==null || party.LeaderHero==null)return;
            try
            {
                string id,name,owner;
                List<Person> list;
                if(book.Marching.Count>0)
                {
                    int revoked=book.LeaderRelief("c/"+party.StringId,party.LeaderHero.StringId,Date);
                    if(revoked>0)Message("分队换将，已撤销 "+revoked+" 份调令。",TaleWorlds.Library.Colors.Yellow);
                }
                if(!TryColumn(party,out id,out name,out owner) || !book.Columns.TryGetValue(id,out list))return;
                foreach(var p in list)
                {
                    if(p.ColumnLeader!=previousLeader.StringId || owner==p.ColumnLeader)continue;
                    p.Note(Date,"调入"+name+" · 原"+p.ColumnName+"换将");
                    p.ColumnLeader=owner;p.ColumnName=name;
                }
            }
            catch(Exception e){Warn(e);}
        }
        internal bool TryColumn(MobileParty party,out string id,out string name,out string owner)
        {
            id=name=owner="";
            if(!live || failed || party==null || party==MobileParty.MainParty || !party.IsLordParty ||
                String.IsNullOrEmpty(party.StringId) || Clan.PlayerClan==null)return false;
            id=party.StringId;
            Hero hero=party.LeaderHero;
            if(hero==null)
            {
                // During disbanding and just after defeat the leader can have
                // been removed. An existing assignment can still be reconciled.
                List<Person> known;
                if(!book.Columns.TryGetValue(id,out known)||known.Count==0 ||
                    (party.ActualClan!=null && party.ActualClan!=Clan.PlayerClan))return false;
                owner=known[0].ColumnLeader;name=known[0].ColumnName;
                return true;
            }
            if(hero==Hero.MainHero || String.IsNullOrEmpty(hero.StringId) || party.ActualClan!=Clan.PlayerClan ||
                (hero.Clan!=Clan.PlayerClan && hero.CompanionOf!=Clan.PlayerClan))return false;
            owner=hero.StringId;name=Intake.Text(hero.Name)+"所部";
            return true;
        }
        internal List<Person> ColumnMembers(PartyBase party)
        {
            List<Person> list;
            if(book.Columns.Count==0 || party==null || !party.IsMobile || party.MobileParty==null ||
                String.IsNullOrEmpty(party.MobileParty.StringId) || !book.Columns.TryGetValue(party.MobileParty.StringId,out list) || list.Count==0)return null;
            string id,name,owner;
            if(!TryColumn(party.MobileParty,out id,out name,out owner)||list[0].ColumnLeader!=owner)return null;
            return list;
        }
        private static Roll ColumnClock(){return new Roll{Day=Today,Date=Date};}
        private Roll ColumnStock(TroopRoster roster,List<Person> list)
        {
            var result=new Roll();
            var kinds=new HashSet<string>(list.Select(p=>p.Kind));
            for(int i=0;i<roster.Count;i++)
            {
                CharacterObject t=roster.GetCharacterAtIndex(i);
                if(!Regular(t)||!kinds.Contains(t.StringId)||roster.GetElementNumber(i)<=0)continue;
                var g=result.Get(Kind(t));
                g.Count+=roster.GetElementNumber(i);
                g.Wounded+=roster.GetElementWoundedNumber(i);
            }
            return result;
        }
        private bool CanInspectColumns {get{return live && !failed && pendingTransfer==null && MobileParty.MainParty!=null;}}
        private void CheckColumns()
        {
            if(!CanInspectColumns || book.Columns.Count==0)return;
            try
            {
                var now=ColumnClock();
                foreach(var party in MobileParty.AllLordParties)
                {
                    List<Person> list;
                    if(party==null || String.IsNullOrEmpty(party.StringId) || !book.Columns.TryGetValue(party.StringId,out list) || !party.IsActive ||
                        party.MapEvent!=null || ColumnBusy(party) || party.MemberRoster==null)continue;
                    string id,name,owner;
                    if(!TryColumn(party,out id,out name,out owner))continue;
                    book.CheckColumn(id,owner,ColumnStock(party.MemberRoster,list),now);
                    foreach(var p in list)p.ColumnName=name;
                }
            }
            catch(Exception e){Warn(e);}
        }
        // Do not close an assignment just because a party was unavailable on
        // the loading frame. Only the daily world pass can close missing parties.
        private void DailyColumns()
        {
            if(!CanInspectColumns || (book.Columns.Count==0 && book.Held.Count==0))return;
            try
            {
                var now=ColumnClock();
                var missing=new HashSet<string>(book.Columns.Keys);
                var prisons=new HashSet<string>(book.Held.Keys);
                foreach(var party in MobileParty.All)
                {
                    string key=party.StringId;
                    if(missing.Contains(key))
                    {
                        string id,name,leader;
                        if(party.MapEvent!=null || ColumnBusy(party) || TryColumn(party,out id,out name,out leader))
                            missing.Remove(key);
                    }
                    if(prisons.Remove(key) && party.MapEvent==null && party.PrisonRoster!=null)
                        book.CheckPrisoners(key,ColumnStock(party.PrisonRoster,book.Held[key]),now);
                }
                foreach(string id in missing)book.EndColumn(id,now,"分队解散或已不属本家，去向未明");
                foreach(string id in prisons)
                {
                    var site=Settlement.Find(id);
                    if(site==null)book.CheckPrisoners(id,null,now);
                    else if(!site.IsUnderSiege && site.Party.PrisonRoster!=null)
                        book.CheckPrisoners(id,ColumnStock(site.Party.PrisonRoster,book.Held[id]),now);
                }
            }
            catch(Exception e){Warn(e);}
        }
    }
}
