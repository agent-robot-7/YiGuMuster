using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Roster;

namespace YiGuMuster
{
    // The campaign roster only counts troops. Within one engagement the engine
    // supplies a unique descriptor per combatant, including simulated combat.
    // Draw without replacement from the WHOLE healthy stack. A null seat is a
    // native troop for which the player has no record. Never redraw that seat.
    internal sealed class ColumnBattle
    {
        private sealed class Seat
        {
            internal Person Member;
            internal bool Present, Fought, Inferred;
            internal RosterTroopState Outcome;
            internal string Attacker;
            internal int Kills;
            internal List<string> Officers;
            internal readonly List<EliteKill> Elites=new List<EliteKill>();
            internal List<EliteKill> OtherVictims;
        }
        private sealed class Stack
        {
            internal readonly List<Seat> Seats=new List<Seat>();
            private readonly Dictionary<int,Seat> bound=new Dictionary<int,Seat>();
            internal Stack(List<Person> known,int healthy,Random random)
            {
                foreach(var p in known)Seats.Add(new Seat{Member=p});
                while(Seats.Count<healthy)Seats.Add(new Seat());
                for(int i=Seats.Count-1;i>0;i--)
                {
                    int j=random.Next(i+1);
                    var swap=Seats[j];Seats[j]=Seats[i];Seats[i]=swap;
                }
                if(Seats.Count>healthy)Seats.RemoveRange(healthy,Seats.Count-healthy);
            }
            internal Seat Resolve(int seed)
            {
                Seat seat;
                if(bound.TryGetValue(seed,out seat))return seat;
                if(bound.Count>=Seats.Count)return null;
                seat=Seats[bound.Count];
                bound.Add(seed,seat);
                return seat;
            }
            // The final party totals can reverse a mission casualty. Conversely
            // a troop list refresh can discard a descriptor. In that case use
            // only confirmed deficits and include the anonymous seats too.
            internal void Confirm(int killed,int wounded,Random random)
            {
                var open=new List<Seat>();
                var missing=new List<Seat>();
                foreach(var seat in Seats)
                {
                    if(seat.Outcome==RosterTroopState.Killed && killed>0){killed--;continue;}
                    if(seat.Outcome==RosterTroopState.WoundedInThisBattle && wounded>0){wounded--;continue;}
                    seat.Attacker=null;
                    seat.Outcome=RosterTroopState.Active;
                    if(seat.Present)open.Add(seat);else missing.Add(seat);
                }
                while((missing.Count>0 || open.Count>0) && (killed>0||wounded>0))
                {
                    var pool=missing.Count>0?missing:open;
                    int n=random.Next(pool.Count);
                    var seat=pool[n];
                    pool[n]=pool[pool.Count-1];pool.RemoveAt(pool.Count-1);
                    seat.Inferred=seat.Present=true;
                    if(killed>0){seat.Outcome=RosterTroopState.Killed;killed--;}
                    else{seat.Outcome=RosterTroopState.WoundedInThisBattle;wounded--;}
                }
            }
        }
        private readonly Random random;
        private readonly Dictionary<string,Stack> stacks=new Dictionary<string,Stack>();
        private readonly string column;
        internal readonly string Name;
        private bool done;

        internal ColumnBattle(List<Person> members,MapEventParty entry,int seed)
        {
            random=new Random(seed);
            column=members[0].ColumnId;
            Name=members[0].ColumnName;
            // Rejoining a saved battle may rebuild the flattened roster from
            // survivors only. Recover the original size without double-counting
            // dead or wounded descriptors still present in the flattened view.
            var counts=Totals(entry.DiedInBattle);
            foreach(var injured in Totals(entry.WoundedInBattle))
            {
                int n;counts.TryGetValue(injured.Key,out n);
                counts[injured.Key]=n+injured.Value;
            }
            if(entry.Troops!=null)
                foreach(var troop in entry.Troops)
                {
                    if(troop.State==RosterTroopState.Wounded || !MusterBehavior.Regular(troop.Troop))continue;
                    if(troop.IsKilled && entry.DiedInBattle!=null)continue;
                    if(troop.State==RosterTroopState.WoundedInThisBattle && entry.WoundedInBattle!=null)continue;
                    string id=troop.Troop.StringId;
                    int count;counts.TryGetValue(id,out count);
                    counts[id]=count+1;
                }
            foreach(var group in members.Where(p=>p.Detached && p.ColumnId==column && !p.Wounded).GroupBy(p=>p.Kind))
            {
                int n;
                if(counts.TryGetValue(group.Key,out n))
                    stacks[group.Key]=new Stack(group.OrderBy(p=>p.No).ToList(),n,random);
            }
        }
        private Seat Find(string kind,int seed)
        {
            Stack group;
            if(done || kind==null || !stacks.TryGetValue(kind,out group))return null;
            return group.Resolve(seed);
        }
        internal Person Act(string kind,int seed,bool kill=false,EliteKill victim=null,string officer=null)
        {
            var slot=Find(kind,seed);
            if(slot==null || slot.Member==null)return null;
            slot.Present=slot.Fought=true;
            if(officer!=null)(slot.Officers??(slot.Officers=new List<string>())).Add(officer);
            if(kill)
            {
                slot.Kills++;
                if(victim!=null)victim.Count(slot.Elites,ref slot.OtherVictims,false);
            }
            return slot.Member;
        }
        internal void LastHit(string kind,int seed,string attacker)
        {
            var slot=Find(kind,seed);
            if(slot!=null && slot.Member!=null)slot.Attacker=attacker;
        }
        private static Dictionary<string,int> Totals(TroopRoster roster)
        {
            var counts=new Dictionary<string,int>();
            if(roster!=null)
                for(int i=0;i<roster.Count;i++)
                {
                    var unit=roster.GetCharacterAtIndex(i);
                    if(MusterBehavior.Regular(unit))counts[unit.StringId]=roster.GetElementNumber(i);
                }
            return counts;
        }
        internal void Finish(MapEventParty entry,BattleLedger ledger,Action<Person> origin)
        {
            if(done)return;
            if(entry.Troops!=null)
                foreach(var troop in entry.Troops)
                {
                    if(!MusterBehavior.Regular(troop.Troop) || troop.State==RosterTroopState.Wounded)continue;
                    var seat=Find(troop.Troop.StringId,troop.Descriptor.UniqueSeed);
                    if(seat==null)continue;
                    seat.Present=true;
                    seat.Outcome=troop.State;
                    if(troop.IsKilled || troop.IsRouted || troop.State==RosterTroopState.WoundedInThisBattle)
                        seat.Fought=true;
                }
            done=true;
            var deaths=Totals(entry.DiedInBattle);
            var injuries=Totals(entry.WoundedInBattle);
            foreach(var pair in stacks)
            {
                var stack=pair.Value;
                int killed,wounded;
                deaths.TryGetValue(pair.Key,out killed);injuries.TryGetValue(pair.Key,out wounded);
                if(entry.DiedInBattle==null)killed=stack.Seats.Count(x=>x.Outcome==RosterTroopState.Killed);
                if(entry.WoundedInBattle==null)wounded=stack.Seats.Count(x=>x.Outcome==RosterTroopState.WoundedInThisBattle);
                stack.Confirm(killed,wounded,random);
                foreach(var seat in stack.Seats)
                {
                    var p=seat.Member;
                    if(!seat.Present || p==null || !p.Detached || p.ColumnId!=column || p.Kind!=pair.Key)continue;
                    origin(p);
                    ledger.ColumnResult(p,seat.Fought,seat.Kills,seat.Elites,
                        seat.Outcome==RosterTroopState.Killed,seat.Outcome==RosterTroopState.WoundedInThisBattle,
                        seat.Inferred,seat.Attacker,seat.Officers,seat.OtherVictims);
                }
            }
        }
    }
}
