using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;
using Side=TaleWorlds.Core.BattleSideEnum;

namespace YiGuMuster
{
    // The campaign can detach a defeated party before the final notification.
    // Keep each party entry once for the life of this map event only.
    internal sealed class FieldForces
    {
        internal readonly HashSet<MapEventParty> Attack=new HashSet<MapEventParty>(),Defense=new HashSet<MapEventParty>();
        internal void Observe(MapEvent battle)
        {
            try
            {
                Include(Attack,battle.AttackerSide);
                Include(Defense,battle.DefenderSide);
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Field parties: "+e.Message);}
        }
        private static void Include(HashSet<MapEventParty> entries,MapEventSide group)
        {
            if(group==null || group.Parties==null)return;
            foreach(var member in group.Parties)if(member!=null)entries.Add(member);
        }
        private static int Count(TroopRoster roster)
        {
            int n=0;
            for(int i=0;i<roster.Count;i++)n=checked(n+roster.GetElementNumber(i));
            return n;
        }
        internal static void Tally(HashSet<MapEventParty> members,out int parties,out int strength,out int loss,out int dead)
        {
            parties=strength=loss=dead=-1;
            if(members.Count==0)return;
            parties=members.Count;
            try
            {
                int n=0;
                // The campaign may wrap the same party again when it rejoins.
                // Keep distinct casualty rolls, but count its starting strength once.
                var maxima=new Dictionary<TaleWorlds.CampaignSystem.Party.PartyBase,int>();
                foreach(var e in members)
                {
                    int count=e.HealthyManCountAtStart;
                    if(count<0)return;
                    int previous;
                    if(e.Party!=null)
                    {
                        if(maxima.TryGetValue(e.Party,out previous))
                        {
                            parties--;
                            if(count<=previous)continue;
                            n-=previous;
                        }
                        maxima[e.Party]=count;
                    }
                    n=checked(n+count);
                }
                strength=n;
                // MapEventSide.TroopCasualties also includes routed troops.
                // Use the campaign's dedicated killed and wounded rolls instead.
                int deaths=0,wounds=0;
                foreach(var e in members)
                {
                    if(e.DiedInBattle==null || e.WoundedInBattle==null)return;
                    deaths=checked(deaths+Count(e.DiedInBattle));
                    wounds=checked(wounds+Count(e.WoundedInBattle));
                }
                loss=checked(deaths+wounds);dead=deaths;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Field figures: "+e.Message);}
        }
    }

    internal sealed partial class BattleContext
    {
        private string enemyId="",ourCommander="";
        internal FieldRecord FinishField(FieldForces forces)
        {
            if(side!=Side.Attacker && side!=Side.Defender)return null;
            var record=new FieldRecord{FoeId=enemyId??"",Foe=enemy??"",Leader=ourCommander??""};
            bool attacking=side==Side.Attacker;
            FieldForces.Tally(attacking?forces.Attack:forces.Defense,out record.OurParties,out record.Ours,out record.OurLoss,out record.OurDead);
            FieldForces.Tally(attacking?forces.Defense:forces.Attack,out record.EnemyParties,out record.Enemy,out record.EnemyLoss,out record.EnemyDead);
            return record;
        }
    }
}
