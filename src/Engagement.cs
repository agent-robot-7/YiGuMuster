using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace YiGuMuster
{
    // A map event may span multiple deployments. Keep only the last one's
    // evidence; an old recorder cannot mark a new deployment as withdrawn.
    internal sealed class MissionWithdrawal
    {
        private bool resolved;
        internal bool Confirmed {get;private set;}
        internal void Cancel(){resolved=true;Confirmed=false;}
        internal void Result(TaleWorlds.Core.MissionResult result)
        {
            if(result!=null && (result.BattleResolved || result.EnemyRetreated ||
                result.BattleState!=TaleWorlds.Core.BattleState.None))Cancel();
        }
        internal void Retreat(TaleWorlds.Core.MissionResult result)
        {
            Result(result);
            if(!resolved)Confirmed=true;
        }
    }

    public sealed partial class MusterBehavior
    {
        // One event can contain several missions. It can also be reported through
        // both end callbacks. The weak keys let completed world events disappear.
        private sealed class Fight
        {
            internal BattleLedger Ledger;
            internal readonly Witness50 Witness=new Witness50();
            internal readonly Dictionary<PartyBase,BattleContext> Sides=new Dictionary<PartyBase,BattleContext>();
            internal readonly Dictionary<PartyBase,MapEventParty> Parties=new Dictionary<PartyBase,MapEventParty>();
            internal readonly Dictionary<PartyBase,ColumnBattle> Columns=new Dictionary<PartyBase,ColumnBattle>();
            internal PrisonWatch Prison;
            internal readonly Dictionary<Person,PartyBase> Origins=new Dictionary<Person,PartyBase>();
            internal bool Live,Simulated,Done,Deployed;
            internal MissionWithdrawal Withdrawal;
            internal readonly FieldForces Forces=new FieldForces();
        }
        private readonly ConditionalWeakTable<MapEvent,Fight> fights=new ConditionalWeakTable<MapEvent,Fight>();
        private sealed class ColumnWatch
        {
            internal MapEvent Battle;
            internal double Detached=-1;
        }
        private readonly ConditionalWeakTable<MobileParty,ColumnWatch> columnWatches=new ConditionalWeakTable<MobileParty,ColumnWatch>();
        internal bool ColumnBusy(MobileParty party)
        {
            if(party==null)return false;
            var battle=party.MapEvent;
            Fight fight;
            if(battle!=null && !battle.IsFinalized)
                return !fights.TryGetValue(battle,out fight) || !fight.Done;
            // A defeated party can be detached before the end notification.
            // Bound this grace period if an event is abandoned by a mod.
            ColumnWatch watch;
            if(!columnWatches.TryGetValue(party,out watch))return false;
            if(!watch.Battle.IsFinalized && fights.TryGetValue(watch.Battle,out fight) && !fight.Done && Campaign.Current!=null)
            {
                double now=CampaignTime.Now.ToHours;
                if(watch.Detached<0)watch.Detached=now;
                if(now>=watch.Detached && now-watch.Detached<1)return true;
            }
            columnWatches.Remove(party);
            return false;
        }
        private void RegisterBattles()
        {
            CampaignEvents.MapEventStarted.AddNonSerializedListener(this,Started);
            CampaignEvents.OnPartyAddedToMapEventEvent.AddNonSerializedListener(this,Added);
        }
        private void ResumeBattles()
        {
            try
            {
                var events=new HashSet<MapEvent>();
                if(MapEvent.PlayerMapEvent!=null)events.Add(MapEvent.PlayerMapEvent);
                if(Campaign.Current!=null && book.Posts.Count>0)
                    foreach(string id in book.Posts.Keys)
                    {
                        var fort=TaleWorlds.CampaignSystem.Settlements.Settlement.Find(id);
                        var guards=fort==null || fort.Town==null?null:fort.Town.GarrisonParty;
                        if(guards!=null && guards.MapEvent!=null)events.Add(guards.MapEvent);
                    }
                if(book.Columns.Count!=0 && Campaign.Current!=null)
                    foreach(var mobile in MobileParty.All)
                        if(mobile!=null && mobile.MapEvent!=null && ColumnMembers(mobile.Party)!=null)
                            events.Add(mobile.MapEvent);
                foreach(var pair in heroes.Entries)
                {
                    var party=pair.Key.PartyBelongedTo;
                    if(party!=null && party.MapEvent!=null)events.Add(party.MapEvent);
                }
                foreach(var e in events)Started(e,null,null);
            }
            catch(Exception error){Warn(error);}
        }
        private List<Person> Garrison(PartyBase party)
        {
            List<Person> post;
            if(book.Posts.Count==0 || !party.IsMobile || !party.MobileParty.IsGarrison)return null;
            var town=party.MobileParty.CurrentSettlement??party.MobileParty.HomeSettlement;
            return town!=null && book.Posts.TryGetValue(town.StringId,out post)?post:null;
        }
        private bool Relevant(PartyBase party)
        {
            if(party==null)return false;
            if(party==PartyBase.MainParty || Garrison(party)!=null)return true;
            if(book.Columns.Count!=0 && party.IsMobile && ColumnMembers(party)!=null)return true;
            if(tracking && party.IsMobile)
                foreach(var pair in heroes.Entries)
                    if(pair.Key.PartyBelongedTo==party.MobileParty)return true;
            return false;
        }
        private Fight Join(MapEvent battle,PartyBase party,bool refresh=false)
        {
            if(!live||failed||battle==null||party==null)return null;
            Fight f;
            if(!fights.TryGetValue(battle,out f))
            {
                f=new Fight {Ledger=new BattleLedger(book,Guid.NewGuid().GetHashCode())};
                fights.Add(battle,f);
            }
            if(f.Done)return null;
            if(refresh||!f.Sides.ContainsKey(party)||!f.Parties.ContainsKey(party))
            {
                f.Sides[party]=BattleContext.Capture(battle,party);
                f.Forces.Observe(battle);
                var side=party.MapEventSide;
                if(side!=null && side.MapEvent==battle && side.Parties!=null)
                    foreach(var item in side.Parties)
                        if(item.Party==party){f.Parties[party]=item;break;}
                if(party==PartyBase.MainParty)
                {
                    if(currentBattle!=null && currentBattle!=battle)Settle(currentBattle,false);
                    currentBattle=battle;ledger=f.Ledger;dirty=true;
                    RememberAnnalFoe(battle,party);
                }
                if(tracking && party.IsMobile)
                    foreach(var pair in heroes.Entries)
                        if(pair.Key.PartyBelongedTo==party.MobileParty)f.Origins[pair.Value]=party;
                if(book.Columns.Count!=0 && party.IsMobile && party!=PartyBase.MainParty && !f.Columns.ContainsKey(party))
                {
                    MapEventParty entry;
                    var members=ColumnMembers(party);
                    if(members!=null && members.Count!=0 && f.Parties.TryGetValue(party,out entry))
                    {
                        f.Columns.Add(party,new ColumnBattle(members,entry,Guid.NewGuid().GetHashCode()));
                        if(f.Prison==null)f.Prison=new PrisonWatch();
                        f.Prison.Observe(battle,party,members);
                        columnWatches.Remove(party.MobileParty);
                        columnWatches.Add(party.MobileParty,new ColumnWatch{Battle=battle});
                    }
                }
            }
            return f;
        }
        internal ColumnBattle ColumnFor(MapEvent battle,PartyBase party)
        {
            Fight f;
            ColumnBattle column;
            return battle!=null && party!=null && fights.TryGetValue(battle,out f) && !f.Done &&
                f.Columns.TryGetValue(party,out column)?column:null;
        }
        private void Started(MapEvent battle,PartyBase attacker,PartyBase defender)
        {
            if(!live||failed||battle==null)return;
            try
            {
                foreach(var party in battle.InvolvedParties)
                    if(Relevant(party))Join(battle,party,true);
            }
            catch(Exception e){Warn(e);}
        }
        private void Added(PartyBase party)
        {
            if(!live||failed||party==null)return;
            try
            {
                var battle=party.MapEvent;
                if(battle==null)return;
                if(Relevant(party))Join(battle,party);
                // An untracked reinforcement can carry the same troop type or
                // receive prisoners. Include it in both before/after totals.
                Fight f;
                if(fights.TryGetValue(battle,out f) && !f.Done)
                {
                    f.Forces.Observe(battle);
                    if(f.Prison!=null)f.Prison.Observe(battle);
                }
            }
            catch(Exception e){Warn(e);}
        }
        internal void BeginMission(MapEvent battle)
        {
            var f=Join(battle,PartyBase.MainParty);
            if(f!=null){ f.Deployed=true; f.Withdrawal=null; f.Ledger.BeginMission(); }
        }
        internal void ObserveWithdrawal(MapEvent battle,MissionWithdrawal withdrawal)
        {
            Fight f;
            if(battle!=null && fights.TryGetValue(battle,out f) && f.Deployed && !f.Done)f.Withdrawal=withdrawal;
        }
        internal void Fighting(MapEvent battle)
        {
            Fight f;
            if(battle!=null && fights.TryGetValue(battle,out f) && f.Deployed && !f.Done)f.Live=true;
        }
        internal Person Bind(MapEvent battle,Agent soldier,CharacterObject troop)
        {
            if(battle!=currentBattle || ledger==null || !Regular(troop))return null;
            bool bonus=book.VeteranBonus && !ledger.AlreadyBound(soldier);
            var p=ledger.Bind(soldier,troop.StringId);
            if(bonus && p!=null)
            {
                try {ApplyVeteran(soldier,p);}
                catch(Exception error){Debug.Print("[YiGuMuster] Veteran: "+error.Message);}
            }
            return p;
        }
        internal void Lost(MapEvent battle,Agent victim,CharacterObject troop,bool died,string by=null)
        {
            if(battle!=currentBattle || ledger==null || !Regular(troop))return;
            ledger.Lost(victim,troop.StringId,died,by);
            roll.Get(Kind(troop));
        }
        internal void HeroBlow(MapEvent battle,CharacterObject victim,string by)
        {
            if(battle==currentBattle && ledger!=null)ledger.HeroBlow(Tracked(victim),by);
        }
        internal void Tally(MapEvent battle,Agent killer,CharacterObject troop,EliteKill victim=null,string officer=null,bool kill=true)
        {
            if(battle==currentBattle && ledger!=null && Regular(troop)) ledger.Tally(killer,troop.StringId,victim,officer,kill);
        }
        internal bool Simulating(MapEvent battle)
        {
            Fight f;
            if(!fights.TryGetValue(battle,out f))
            {
                if(battle!=MapEvent.PlayerMapEvent)return false;
                f=Join(battle,PartyBase.MainParty);
            }
            if(f==null||f.Done)return false;
            f.Withdrawal=null;
            f.Simulated=true;
            return true;
        }
        internal void HeroHit(MapEvent battle,PartyBase party,CharacterObject unit,bool kill,bool simulated,EliteKill victim=null,string officer=null)
        {
            var p=Tracked(unit);
            Fight f;
            if(p==null||!fights.TryGetValue(battle,out f)||f.Done)return;
            if(party==null&&!f.Origins.TryGetValue(p,out party))return;
            if(!f.Sides.ContainsKey(party))Join(battle,party);
            f.Origins[p]=party;
            f.Ledger.HeroAction(p,kill,simulated,victim,spawned:!kill && !simulated && officer==null,officer:officer);
        }

        // Only credit a stack as accompanying when every eligible soldier fits.
        // This prevents e.g. a limited hideout detachment being copied to reserves.
        internal static void Escort(BattleLedger log,IEnumerable<Person> candidates,
            Dictionary<string,int> sizes,Action<Person> accepted)
        {
            foreach(var group in candidates.Where(x=>!x.Wounded).GroupBy(x=>x.Kind))
            {
                int count;
                if(!sizes.TryGetValue(group.Key,out count)||count<group.Count())continue;
                foreach(var p in group){log.Accompany(p);if(accepted!=null)accepted(p);}
            }
        }
        private void Participants(Fight f,MapEventParty entry)
        {
            var party=entry.Party;
            if(entry.Troops==null)return;
            var counts=new Dictionary<string,int>();
            foreach(var slot in entry.Troops)
            {
                var unit=slot.Troop;
                if(unit==null||slot.State==RosterTroopState.Wounded)continue;
                if(unit.IsHero)
                {
                    var p=Tracked(unit);
                    if(p==null)continue;
                    f.Origins[p]=party;
                    if(slot.IsKilled||slot.State==RosterTroopState.WoundedInThisBattle)
                        f.Ledger.HeroLoss(p,slot.IsKilled);
                    else if(slot.IsRouted)f.Ledger.HeroAction(p,false,false);
                    else f.Ledger.Accompany(p);
                }
                else if(Regular(unit))
                {
                    int n;
                    counts.TryGetValue(unit.StringId,out n);
                    counts[unit.StringId]=n+1;
                }
            }
            if(party==PartyBase.MainParty)
                Escort(f.Ledger,book.Active.Values.SelectMany(x=>x),counts,null);
            else
            {
                var post=Garrison(party);
                if(post!=null)Escort(f.Ledger,post,counts,p=>f.Origins[p]=party);
            }
        }
        private void BattleOver(MapEvent battle)
        {
            if(!live||failed||battle==null)return;
            try {Settle(battle,true);}
            catch(Exception e){Warn(e);}
        }
        private static void Totals(BattleDetails details,TroopRoster roster,bool died)
        {
            if(roster==null)return;
            int total=0;
            for(int i=0;i<roster.Count;i++)
            {
                int n=roster.GetElementNumber(i);
                if(n<=0)continue;
                total+=n;
                var troop=roster.GetCharacterAtIndex(i);
                if(Regular(troop))details.Losses.Expect(troop.StringId,n,died);
            }
            if(died){details.Report.Dead=total;details.KnownDeaths=true;}
            else {details.Report.Wounded=total;details.KnownWounds=true;}
        }
        // YiGu's January is the last month of the native calendar year. Ask
        // the loaded calendar directly so annual totals match the battle date.
        internal static int CalendarYear(CampaignTime time)
        {
            try
            {
                var mod=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>
                    String.Equals(a.GetName().Name,"YiGu.ThreeKingdoms",StringComparison.OrdinalIgnoreCase));
                var type=mod==null?null:mod.GetType("YiGu.ThreeKingdoms.Modules.TKEra.ThreeKingdomsEraConverter");
                var method=type==null?null:type.GetMethod("GetCalendarYear",new[]{typeof(CampaignTime)});
                if(method!=null && method.IsStatic && method.ReturnType==typeof(int))
                    return (int)method.Invoke(null,new object[]{time});
            }
            catch(Exception){ /* Another version may use a different calendar. */ }
            try {return time.GetYear;} catch(DivideByZeroException){return 0;}
        }
        private void Settle(MapEvent battle,bool reconcile,Func<string> clock=null)
        {
            Fight f;
            if(!fights.TryGetValue(battle,out f))
            {
                Started(battle,null,null);
                if(!fights.TryGetValue(battle,out f))return;
            }
            if(f.Done)return;
            f.Done=true;
            var main=PartyBase.MainParty;
            bool own=main!=null&&f.Sides.ContainsKey(main);
            if(currentBattle==battle){ledger=null;currentBattle=null;}
            try
            {
                bool casualties=(battle.AttackerSide!=null&&battle.AttackerSide.TroopCasualties>0)||
                                (battle.DefenderSide!=null&&battle.DefenderSide.TroopCasualties>0);
                if(!casualties&&!f.Simulated&&!f.Live&&!f.Ledger.Contact)
                {
                    if(f.Prison!=null && battle.DefeatedSide!=TaleWorlds.Core.BattleSideEnum.None)
                        f.Prison.Finish(battle,book,clock==null?Today:roll.Day,clock==null?Date:clock());
                    return;
                }
                var titles=new Dictionary<PartyBase,string>();
                var withdrawn=own && f.Live && f.Withdrawal!=null && f.Withdrawal.Confirmed?f.Sides[main]:null;
                foreach(var pair in f.Sides)
                {
                    try {titles[pair.Key]=pair.Value.Describe(battle,f.Live,f.Simulated,withdrawn);}
                    catch(Exception error){Debug.Print("[YiGuMuster] Battle: "+error);titles[pair.Key]="交战（详情未明）";}
                }
                string title=own?titles[main]:"";
                PartyBase perspective=own?main:null;
                if(own)
                {
                    foreach(var pair in f.Columns)titles[pair.Key]=pair.Value.Name+" · "+title;
                }
                else if(f.Columns.Count!=0)
                {
                    var ids=f.Columns.Keys.OrderBy(x=>f.Columns[x].Name,StringComparer.Ordinal).ToList();
                    string labels=String.Join("、",ids.Select(x=>f.Columns[x].Name).Distinct());
                    title=labels+" · "+titles[ids[0]];
                    perspective=ids[0];
                    foreach(var id in ids)titles[id]=title;
                }
                var details=new BattleDetails();
                details.Report.Own=own;
                details.Report.Witness=f.Witness;
                details.Report.Capture43(battle);
                if(perspective==null && f.Sides.Count==1)perspective=f.Sides.Keys.First();
                if(perspective!=null && f.Sides.ContainsKey(perspective))
                {
                    f.Forces.Observe(battle);
                    details.Report.Field=f.Sides[perspective].FinishField(f.Forces);
                }
                details.Report.Day=roll.Day;
                if(clock==null && Campaign.Current!=null)
                {
                    var now=CampaignTime.Now;
                    details.Report.Day=(int)now.ToDays;
                    details.Report.Year=CalendarYear(now);
                }
                details.Defending=delegate(Person p){
                    PartyBase origin;
                    if(!f.Origins.TryGetValue(p,out origin))origin=main;
                    BattleContext context;
                    return origin!=null && f.Sides.TryGetValue(origin,out context) && context.DefendingFort;
                };
                details.Away=delegate(Person p){
                    PartyBase origin;
                    return !own || (f.Origins.TryGetValue(p,out origin) && origin!=main);
                };
                // Defeated parties may already have been detached. Keep the
                // original roster unless a newer entry for that party exists.
                foreach(var side in new[]{battle.AttackerSide,battle.DefenderSide})
                {
                    if(side==null || side.Parties==null)continue;
                    foreach(var entry in side.Parties)
                        if(entry.Party!=null && titles.ContainsKey(entry.Party))f.Parties[entry.Party]=entry;
                }
                foreach(var pair in f.Parties)
                {
                    var entry=pair.Value;
                    if(pair.Key==main)
                    {
                        Losses(entry.DiedInBattle,title,true);
                        Totals(details,entry.DiedInBattle,true);
                        Totals(details,entry.WoundedInBattle,false);
                    }
                    try {Participants(f,entry);}
                    catch(Exception error){Debug.Print("[YiGuMuster] Participants: "+error);}
                    ColumnBattle column;
                    if(f.Columns.TryGetValue(pair.Key,out column))
                    {
                        try {column.Finish(entry,f.Ledger,p=>f.Origins[p]=pair.Key);}
                        catch(Exception error){Debug.Print("[YiGuMuster] Column participants: "+error);}
                    }
                }
                string date=clock==null?Date:clock();
                f.Ledger.Commit(roll,date,title,delegate(Person p){
                    PartyBase origin;
                    string text;
                    return f.Origins.TryGetValue(p,out origin)&&titles.TryGetValue(origin,out text)?text:null;
                },details);
                LinkCourier53(battle,details.Report);
                if(f.Prison!=null)f.Prison.Finish(battle,book,details.Report.Day,date);
                if(own)RecordAnnalBattle(battle,details.Report,f.Live);
            }
            finally
            {
                foreach(var party in f.Columns.Keys)
                {
                    ColumnWatch watch;
                    var mobile=party.MobileParty;
                    if(mobile!=null && columnWatches.TryGetValue(mobile,out watch) && watch.Battle==battle)
                        columnWatches.Remove(mobile);
                }
                f.Prison=null;f.Columns.Clear();f.Sides.Clear();f.Origins.Clear();f.Parties.Clear();f.Ledger=null;
                if(own && reconcile)Capture(true);
                if(book!=null && !failed)book.Audit40(clock==null?Date:clock());
            }
        }
    }
}
