using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Observer-only patches. A missing patch cannot change the outcome of
    // upgrades, battles or prisoner escapes. Never mutate the native rosters.
    internal static class ColumnEvents
    {
        internal static bool Install(Harmony h)
        {
            bool ok=true;
            foreach(var spec in new[]{
                new[]{"PartyUpgraderCampaignBehavior","UpgradeTroop","Upgrade"},
                new[]{"PrisonerReleaseCampaignBehavior","ApplyEscapeChanceToExceededPrisoners","Escape"},
                new[]{"MapEvent","CaptureDefeatedPartyMembers","Capture"}})
            {
                try
                {
                    var type=spec[0]=="MapEvent"?typeof(MapEvent):typeof(Campaign).Assembly.GetType(
                        "TaleWorlds.CampaignSystem.CampaignBehaviors."+spec[0],true);
                    var target=AccessTools.DeclaredMethod(type,spec[1]);
                    if(target==null)throw new MissingMethodException(spec[1]);
                    if(spec[2]=="Upgrade")
                    {
                        var args=target.GetParameters()[2].ParameterType;
                        targetTroop=AccessTools.Field(args,"Target");
                        upgradeTarget=AccessTools.Field(args,"UpgradeTarget");
                        if(targetTroop==null || upgradeTarget==null)throw new MissingFieldException(spec[1]);
                    }
                    h.Patch(target,new HarmonyMethod(typeof(ColumnEvents),"Before"+spec[2]),
                        new HarmonyMethod(typeof(ColumnEvents),"After"+spec[2]));
                }
                catch(Exception e){ok=false;Log(e);}
            }
            return ok;
        }
        private static void Log(Exception e){Debug.Print("[YiGuMuster] Column events: "+e);}
        private static FieldInfo targetTroop,upgradeTarget;
        private sealed class Upgrade
        {
            internal CharacterObject From,To;
            internal int Old,New,Healthy;
        }
        private static void BeforeUpgrade(PartyBase __0,object __2,out Upgrade __state)
        {
            __state=null;
            try
            {
                var owner=MusterBehavior.Live;
                if(owner==null || owner.ColumnMembers(__0)==null)return;
                var a=targetTroop.GetValue(__2) as CharacterObject;
                var b=upgradeTarget.GetValue(__2) as CharacterObject;
                if(!MusterBehavior.Regular(a)||!MusterBehavior.Regular(b))return;
                var list=__0.MemberRoster;
                int index=list.FindIndexOfTroop(a);
                if(index<0)return;
                int old=list.GetElementNumber(index);
                __state=new Upgrade{From=a,To=b,Old=old,New=list.GetTroopCount(b),
                    Healthy=old-list.GetElementWoundedNumber(index)};
            }
            catch(Exception e){Log(e);}
        }
        private static void AfterUpgrade(PartyBase __0,Upgrade __state)
        {
            if(__state==null)return;
            try
            {
                var owner=MusterBehavior.Live;
                var list=__0.MemberRoster;
                int moved=Math.Min(__state.Old-list.GetTroopCount(__state.From),list.GetTroopCount(__state.To)-__state.New);
                if(owner!=null && moved>0)owner.ColumnPromoted(__0,__state.From,__state.To,__state.Old,__state.Healthy,moved);
            }
            catch(Exception e){Log(e);}
        }
        private static void BeforeEscape(CharacterObject __0,MobileParty __1,out int __state)
        {
            __state=0;
            try
            {
                var owner=MusterBehavior.Live;
                if(owner!=null && MusterBehavior.Regular(__0) && owner.HasPrisoners(__1))
                    __state=__1.PrisonRoster.GetTroopCount(__0);
            }
            catch(Exception e){Log(e);}
        }
        private static void AfterEscape(CharacterObject __0,MobileParty __1,int __state)
        {
            if(__state<=0)return;
            try
            {
                var owner=MusterBehavior.Live;
                if(owner!=null && __state>__1.PrisonRoster.GetTroopCount(__0))owner.ColumnEscaped(__1,__0);
            }
            catch(Exception e){Log(e);}
        }
        internal sealed class Captures
        {
            internal readonly Dictionary<string,int> Defeated=new Dictionary<string,int>();
            internal readonly Dictionary<string,List<Person>> Members=new Dictionary<string,List<Person>>();
            internal readonly Dictionary<TroopRoster,Dictionary<string,int>> Before=new Dictionary<TroopRoster,Dictionary<string,int>>();
            internal readonly Dictionary<TroopRoster,PartyBase> Prisons=new Dictionary<TroopRoster,PartyBase>();
            internal readonly Dictionary<string,PartyBase> Verified=new Dictionary<string,PartyBase>();
            internal void AddLosses(TroopRoster troops)
            {
                for(int i=0;i<troops.Count;i++)
                {
                    var troop=troops.GetCharacterAtIndex(i);
                    if(!MusterBehavior.Regular(troop)||!Members.ContainsKey(troop.StringId))continue;
                    int n;Defeated.TryGetValue(troop.StringId,out n);
                    Defeated[troop.StringId]=n+troops.GetElementNumber(i);
                }
            }
            internal Dictionary<string,int> Counts(TroopRoster roster)
            {
                var data=new Dictionary<string,int>();
                for(int i=0;i<roster.Count;i++)
                {
                    var c=roster.GetCharacterAtIndex(i);
                    if(MusterBehavior.Regular(c) && Members.ContainsKey(c.StringId))
                        data[c.StringId]=roster.GetElementNumber(i);
                }
                return data;
            }
            internal void Check(string kind,int added,PartyBase captor)
            {
                int total;
                if(added>0 && Defeated.TryGetValue(kind,out total) && total==added && captor!=null)
                    Verified[kind]=captor;
            }
        }
        private static void BeforeCapture(MBReadOnlyList<MapEventParty> __0,MBReadOnlyList<MapEventParty> __1,out Captures __state)
        {
            __state=null;
            try
            {
                var owner=MusterBehavior.Live;
                if(owner==null || !owner.HasColumns)return;
                var state=new Captures();
                foreach(var entry in __1)
                {
                    var members=owner.ColumnMembers(entry.Party);
                    if(members==null)continue;
                    foreach(var p in members)
                    {
                        List<Person> list;
                        if(!state.Members.TryGetValue(p.Kind,out list))state.Members.Add(p.Kind,list=new List<Person>());
                        list.Add(p);
                    }
                }
                if(state.Members.Count==0)return;
                foreach(var entry in __1)state.AddLosses(entry.Party.MemberRoster);
                foreach(var entry in __0)
                {
                    var roster=entry.RosterToReceiveLootPrisoners;
                    if(roster==null || entry.Party==null)continue;
                    var prison=entry.Party;
                    if(!ReferenceEquals(prison.PrisonRoster,roster))
                    {
                        var site=prison.IsMobile?prison.MobileParty.HomeSettlement:null;
                        if(site==null || !ReferenceEquals(site.Party.PrisonRoster,roster))continue;
                        prison=site.Party;
                    }
                    state.Before[roster]=state.Counts(roster);
                    state.Prisons[roster]=prison;
                }
                __state=state;
            }
            catch(Exception e){Log(e);}
        }
        private static void AfterCapture(MapEvent __instance,Captures __state)
        {
            if(__state==null)return;
            try
            {
                var owner=MusterBehavior.Live;
                if(owner==null)return;
                foreach(var pair in __state.Before)
                {
                    foreach(var group in __state.Counts(pair.Key))
                    {
                        int n;pair.Value.TryGetValue(group.Key,out n);
                        __state.Check(group.Key,group.Value-n,__state.Prisons[pair.Key]);
                    }
                }
                owner.RememberPrisoners(__instance,__state);
            }
            catch(Exception e){Log(e);}
        }
    }

    public sealed partial class MusterBehavior
    {
        internal bool HasColumns {get{return book.Columns.Count!=0;}}
        internal void ColumnPromoted(PartyBase party,CharacterObject from,CharacterObject to,int oldCount,int healthy,int count)
        {
            var list=ColumnMembers(party);
            if(list==null || ColumnBusy(party.MobileParty))return;
            book.ColumnUpgrade(party.Id,list[0].ColumnLeader,from.StringId,Kind(to),oldCount,healthy,count,Date);
        }
        internal bool HasPrisoners(MobileParty party){return party!=null && book.Held.ContainsKey(party.StringId);}
        internal void ColumnEscaped(MobileParty party,CharacterObject unit)
        {
            if(HasPrisoners(party))book.CheckPrisoners(party.StringId,
                ColumnStock(party.PrisonRoster,book.Held[party.StringId]),ColumnClock(),unit.StringId);
        }
        private readonly ConditionalWeakTable<MapEvent,ColumnEvents.Captures> captures=
            new ConditionalWeakTable<MapEvent,ColumnEvents.Captures>();
        internal void RememberPrisoners(MapEvent battle,ColumnEvents.Captures state)
        {
            if(state.Verified.Count>0){captures.Remove(battle);captures.Add(battle,state);}
        }
        private void AfterColumnBattle(MapEvent battle)
        {
            ColumnEvents.Captures state;
            if(!captures.TryGetValue(battle,out state))return;
            captures.Remove(battle);
            // Do not guess between several possible captors. Only the entire
            // surviving stack going to one prison can prove an individual's fate.
            foreach(var pair in state.Verified)
            {
                var survivors=state.Members[pair.Key].Where(p=>p.Detached).ToList();
                if(survivors.Count>state.Defeated[pair.Key])continue;
                foreach(var p in survivors)book.ColumnCaptured(p,Today,Date,pair.Value.Id,Intake.Text(pair.Value.Name));
            }
        }
    }
}
