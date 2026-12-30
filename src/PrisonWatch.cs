using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Lives only for the duration of a watched battle. Never patches or changes
    // native prisoner rules. The event-side rosters include anonymous soldiers
    // and allied parties, all of whom must be accounted for before inferring fate.
    internal sealed class PrisonWatch
    {
        private sealed class Entry
        {
            internal MapEventParty EventParty;
            internal BattleSideEnum Side;
            internal Dictionary<string,int> Members,Deaths,Prisoners;
            internal PartyBase Recipient;
            internal TroopRoster Prison;
            internal Dictionary<string,int> Before;
            internal Person[] Known;
            internal string Column;
        }
        private readonly Dictionary<PartyBase,Entry> entries=new Dictionary<PartyBase,Entry>();
        private bool disabled;
        private static Dictionary<string,int> Totals(TroopRoster roster)
        {
            if(roster==null)throw new InvalidOperationException("Unavailable battle roster");
            var result=new Dictionary<string,int>();
            for(int i=0;i<roster.Count;i++)
            {
                var c=roster.GetCharacterAtIndex(i);
                if(!MusterBehavior.Regular(c))continue;
                string id=c.StringId;
                result[id]=checked(Get(result,id)+roster.GetElementNumber(i));
            }
            return result;
        }
        private static int Get(Dictionary<string,int> totals,string id)
        {
            int n;return totals.TryGetValue(id,out n)?n:0;
        }
        private void ObserveSide(MapEventSide side)
        {
            if(side==null || side.Parties==null)return;
            foreach(var item in side.Parties)
            {
                var party=item.Party;
                Entry old;
                if(entries.TryGetValue(party,out old))
                {
                    if(old.EventParty!=item || old.Side!=side.MissionSide)disabled=true;
                    continue;
                }
                var row=new Entry{Side=side.MissionSide,EventParty=item,Members=Totals(party.MemberRoster),
                    Deaths=Totals(item.DiedInBattle),Prisoners=Totals(party.PrisonRoster)};
                // The player's loot picker is temporary, not a confirmed prison.
                if(item.IsNpcParty)
                {
                    var prison=item.RosterToReceiveLootPrisoners;
                    var recipient=party;
                    if(!ReferenceEquals(party.PrisonRoster,prison))
                    {
                        var town=party.IsMobile?party.MobileParty.HomeSettlement:null;
                        recipient=town==null?null:town.Party;
                    }
                    if(recipient!=null && prison!=null && ReferenceEquals(recipient.PrisonRoster,prison))
                    {
                        row.Recipient=recipient;row.Prison=prison;row.Before=Totals(prison);
                    }
                }
                entries.Add(party,row);
            }
        }
        internal void Observe(MapEvent battle,PartyBase column=null,List<Person> members=null)
        {
            if(disabled)return;
            try
            {
                ObserveSide(battle.AttackerSide);ObserveSide(battle.DefenderSide);
                if(column==null || members==null || members.Count==0)return;
                Entry row;
                if(!entries.TryGetValue(column,out row)){disabled=true;return;}
                row.Column=column.Id;row.Known=members.ToArray();
            }
            catch(Exception e){disabled=true;Debug.Print("[YiGuMuster] Prison baseline: "+e);}
        }
        private bool Complete(MapEventSide side)
        {
            return side!=null && side.Parties!=null && side.Parties.All(x=>{
                Entry old;
                return x!=null && x.Party!=null && entries.TryGetValue(x.Party,out old) &&
                    old.EventParty==x && old.Side==side.MissionSide;
            });
        }
        internal void Finish(MapEvent battle,Book book,int day,string date)
        {
            if(disabled)return;
            disabled=true;
            try
            {
                if(battle.RetreatingSide!=BattleSideEnum.None || battle.DefeatedSide==BattleSideEnum.None ||
                    !Complete(battle.AttackerSide) || !Complete(battle.DefenderSide))return;
                var defeated=entries.Values.Where(x=>x.Side==battle.DefeatedSide).ToArray();
                var tracked=defeated.Where(x=>x.Known!=null)
                    .SelectMany(x=>x.Known.Where(p=>p.Detached && p.ColumnId==x.Column)).ToList();
                if(tracked.Count==0)return;
                var winning=entries.Values.Where(x=>x.Side==battle.WinningSide).ToArray();
                // Garrison and militia may share the same prison. Count it once.
                if(winning.Any(x=>x.Prison==null || !ReferenceEquals(x.Recipient.PrisonRoster,x.Prison)))return;
                var prisons=winning.GroupBy(x=>x.Prison).Select(g=>g.First()).ToList();
                var gained=prisons.ToDictionary(x=>x,x=>Totals(x.Prison));
                var deaths=defeated.ToDictionary(x=>x,x=>Totals(x.EventParty.DiedInBattle));
                var left=defeated.ToDictionary(x=>x,x=>Totals(x.EventParty.Party.MemberRoster));
                foreach(var group in tracked.GroupBy(p=>p.Kind))
                {
                    string kind=group.Key;
                    int alive=0;
                    bool ambiguous=false;
                    foreach(var x in defeated)
                    {
                        // Loot can also move pre-existing prisoners of this kind.
                        // Never confuse them with the defeated party's own survivors.
                        int dead=Get(deaths[x],kind)-Get(x.Deaths,kind);
                        int n=Get(x.Members,kind)-dead;
                        if(dead<0 || n<0 || Get(x.Prisoners,kind)!=0 || Get(left[x],kind)!=0 ||
                            (x.Known!=null && x.Known.Count(p=>p.Detached && p.ColumnId==x.Column && p.Kind==kind)>n))
                        {ambiguous=true;break;}
                        alive=checked(alive+n);
                    }
                    if(ambiguous || alive<group.Count())continue;
                    PartyBase destination=null;
                    foreach(var x in prisons)
                    {
                        int delta=Get(gained[x],kind)-Get(x.Before,kind);
                        if(delta==0)continue;
                        if(destination!=null || delta!=alive){ambiguous=true;break;}
                        destination=x.Recipient;
                    }
                    if(ambiguous || destination==null || String.IsNullOrEmpty(destination.Id))continue;
                    string name=Intake.Text(destination.Name);
                    if(name.Length==0)continue;
                    foreach(var p in group)book.ColumnCaptured(p,day,date,destination.Id,name);
                }
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Prison settlement: "+e);}
        }
    }
}
