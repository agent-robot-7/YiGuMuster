using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // These figures belong to an individual service number. A wounded flag is a
    // state; Wounds counts transitions, not days spent in that state.
    internal sealed partial class Person
    {
        internal bool Favorite, Squad, Founder;
        // Derived from the officer index on load, never added to the v5 save layout.
        internal bool OfficerVictory;
        internal string Memo="";
        internal int Peak, CombatCount, Defenses, Wounds, Streak;

        // A player title is a display choice. Only earned titles affect an
        // optional veteran bonus. Use the last (most distinguished) entry.
        internal List<string> Badges
        {
            get
            {
                var titles=new List<string>();
                long elite=EliteTotal;
                if(CombatCount>=10)titles.Add("沙场健卒");
                if(elite>=1)titles.Add("初破强敌");
                if(TotalKills>=10)titles.Add("初露锋芒");
                if(CombatCount>=30 && Wounds>=3)titles.Add("浴血老兵");
                if(Peak>=15)titles.Add("陷阵先锋");
                if(elite>=10)titles.Add("摧锋锐士");
                if(Defenses>=10)titles.Add("铁壁卫士");
                if(Wounds>=10)titles.Add("九死一生");
                if(OfficerVictory)titles.Add("折将先锋");
                if(Elites.Where(e=>e.TotalKills>0).Select(e=>e.Id).Distinct().Count()>=5)titles.Add("破军骁将");
                if(CombatCount>=100)titles.Add("百战老卒");
                if(TotalKills>=100)titles.Add("百人斩");
                if(Defenses>=30)titles.Add("孤城磐石");
                if(Peak>=30)titles.Add("万夫莫敌");
                if(elite>=50)titles.Add("精锐克星");
                if(Founder)titles.Add("开国元勋");
                if(TotalKills>=1000)titles.Add("千人斩");
                titles.AddRange(Extra40);
                return titles;
            }
        }
        internal string Honors {get{return String.Join(" · ",Badges);}}
        internal string DisplayTitle {get{return String.IsNullOrWhiteSpace(CustomTitle)?Badges.LastOrDefault()??"":CustomTitle;}}
    }

    internal sealed partial class Book
    {
        internal bool VeteranBonus, MuteReports;
        internal readonly List<WarReport> Reports=new List<WarReport>();
    }

    // The troop name and feats are snapshots. Promotions, death or a subsequent
    // commission must not change a past battle's roster or its recommendations.
    internal sealed partial class WarRow
    {
        internal int No, Kills, Estimated;
        private static readonly string[] None=new string[0];
        internal string[] Officers=None;
        internal string OfficerLine {get{return Officers.Length==0?"":"击败敌将 "+String.Join("、",Officers);}}
        internal string Unit="";
        internal bool Fought, Dead, Wounded, First, Recommended, Inferred, Away;
        internal void Credit(Person person,bool defense)
        {
            if(Officers.Length!=0)person.OfficerVictory=true;
            First=TotalKills>0 && person.TotalKills==0;
            person.Kills+=Kills;
            person.EstimatedKills+=Estimated;
            person.Peak=Math.Max(person.Peak,TotalKills);
            if(!Fought)return;
            person.CombatCount++;
            if(defense)person.Defenses++;

            person.Streak=TotalKills>10 ? person.Streak+1 : 0;
            Recommended=person.Streak>=3 && !Dead && person.Active;
        }
    }

    internal sealed partial class WarReport
    {
        internal FieldRecord Field;
        internal string Date="", Title="";
        internal int Day, Year, Dead, Wounded;
        internal bool Own;
        internal bool EliteKnown=true;
        internal readonly List<WarRow> Rows=new List<WarRow>();
    }

    // The engine reports per-stack losses in automated battles. Only after
    // reconciling the party do we learn which *simulated* identities received
    // those losses. Never let a roster-only inference qualify for combat honors.
    internal sealed class PendingLosses
    {
        private readonly Dictionary<string,int> fatalities=new Dictionary<string,int>();
        private readonly Dictionary<string,int> injuries=new Dictionary<string,int>();
        private readonly Dictionary<int,WarRow> members=new Dictionary<int,WarRow>();
        private readonly HashSet<string> revised=new HashSet<string>();
        internal readonly Dictionary<Person,string> Slayers=new Dictionary<Person,string>();
        internal bool Revised(string kind){return revised.Contains(kind);}
        internal void Expect(string kind,int count,bool died)
        {
            if(count>0)(died?fatalities:injuries)[kind]=count;
        }
        private bool Consume(string kind,bool died)
        {
            var pool=died?fatalities:injuries;
            int count;
            if(!pool.TryGetValue(kind,out count) || count<=0)return false;
            pool[kind]=count-1;
            return true;
        }
        internal void Register(Person person,WarRow row,bool knownDeaths,bool knownWounds)
        {
            if(row.Away || !person.Active)return;
            // The campaign may revise an apparent battlefield death. A confirmed
            // count of zero must win over an earlier AgentState.Killed callback.
            if(row.Dead && knownDeaths && !Consume(person.Kind,true))
            {row.Dead=false;revised.Add(person.Kind);}
            if(row.Wounded && knownWounds && !Consume(person.Kind,false))row.Wounded=false;
            if(!row.Dead && !row.Wounded)members[person.No]=row;
        }
        internal void Match(Person person,bool died)
        {
            WarRow row;
            if(!members.TryGetValue(person.No,out row) || !Consume(person.Kind,died))return;
            members.Remove(person.No);
            row.Dead=died;
            row.Wounded=!died;
            row.Inferred=true;
            if(died)row.Recommended=false;
        }
    }

    internal sealed class BattleDetails
    {
        internal readonly WarReport Report=new WarReport();
        internal readonly PendingLosses Losses=new PendingLosses();
        internal Func<Person,bool> Defending, Away;
        internal bool KnownDeaths, KnownWounds;
    }
}
