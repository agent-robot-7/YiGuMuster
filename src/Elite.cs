using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // Keep the name and tier seen at the battle. A troop type may be renamed
    // or rebalanced before the next load, and separate IDs can share a label.
    internal sealed class EliteKill
    {
        internal const int MinimumTier=6;
        internal string Id, Name;
        internal int Tier, Kills, Estimated;
        internal int TotalKills {get{return KillText.Sum(Kills,Estimated);}}

        internal static EliteKill Identify(CharacterObject victim)
        {
            try
            {
                if(!MusterBehavior.Regular(victim))return null;
                // Campaign models, including YiGu's, decide the displayed tier.
                int tier=victim.Tier;
                if(tier<MinimumTier)return null;
                string name=Intake.Text(victim.Name);
                return new EliteKill {Id=victim.StringId,Name=name.Length==0?victim.StringId:name,Tier=tier};
            }
            catch(Exception error)
            {
                // An unavailable modded troop must not suppress the normal kill.
                TaleWorlds.Library.Debug.Print("[YiGuMuster] Troop tier: "+error);
                return null;
            }
        }
        private EliteKill Bucket(List<EliteKill> list)
        {
            foreach(var entry in list)
                if(entry.Id==Id && entry.Tier==Tier)return entry;
            var created=new EliteKill {Id=Id,Name=Name,Tier=Tier};
            list.Add(created);
            return created;
        }
        internal void Count(List<EliteKill> list,bool estimated)
        {
            if(Tier<MinimumTier || String.IsNullOrWhiteSpace(Id) || String.IsNullOrWhiteSpace(Name))return;
            var bucket=Bucket(list);
            if(estimated)bucket.Estimated++;else bucket.Kills++;
        }
        internal void Accumulate(List<EliteKill> list)
        {
            var bucket=Bucket(list);
            bucket.Kills=checked(bucket.Kills+Kills);
            bucket.Estimated=checked(bucket.Estimated+Estimated);
        }
        internal static string Summary(List<EliteKill> list)
        {
            var groups=list.Where(x=>x.TotalKills>0)
                .GroupBy(x=>x.Name).Select(g=>g.Key+"×"+g.Sum(x=>(long)x.TotalKills));
            string line=String.Join("、",groups);
            return line.Length==0?"":" · 高阶斩杀 "+line;
        }
    }
    internal sealed partial class WarRow
    {
        internal readonly List<EliteKill> Elites=new List<EliteKill>();
    }
    internal sealed partial class Person
    {
        internal readonly List<EliteKill> Elites=new List<EliteKill>();
        internal string CustomTitle="";
    }
}
