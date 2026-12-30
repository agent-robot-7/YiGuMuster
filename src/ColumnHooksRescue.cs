using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem.Party;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        // Rescuing a companion can precede FinalizeBattle. Keep the observed
        // transaction until the next normal reconciliation, never in save data.
        private readonly Dictionary<MobileParty,Transfer> rescuedParties=new Dictionary<MobileParty,Transfer>();
        internal void QueueRescue(MobileParty party,Transfer change)
        {
            if(!live || failed || party==null || rescuedParties.ContainsKey(party))return;
            rescuedParties.Add(party,change);
            dirty=true;
        }
        private void ReconcileWithRescues(Roll main,Transfer ordinary)
        {
            if(rescuedParties.Count==0){book.Reconcile(main,ordinary);return;}
            var confirmed=new List<Transfer>();
            foreach(var pair in rescuedParties)
            {
                try
                {
                    var party=pair.Key;
                    var t=pair.Value;
                    string id,name,leader;
                    if(!party.IsActive || party.MemberRoster==null || !TryColumn(party,out id,out name,out leader) ||
                        id!=t.Id || leader!=t.Owner || book.Columns.ContainsKey(id))continue;
                    // Never let a later increase expand the original handoff.
                    var current=TransferHooks.Snapshot(this,party.MemberRoster);
                    foreach(var entry in t.After.Groups)
                    {
                        var g=entry.Value;
                        var liveGroup=current.Get(g.Kind);
                        int healthy=Math.Min(g.Count-g.Wounded,liveGroup.Count-liveGroup.Wounded);
                        g.Wounded=Math.Min(g.Wounded,liveGroup.Wounded);
                        g.Count=healthy+g.Wounded;
                    }
                    confirmed.Add(t);
                }
                catch(Exception e){Warn(e);}
            }
            rescuedParties.Clear();
            // Do not merge unrelated, simultaneous screen transactions.
            if(confirmed.Count==0 || ordinary!=null)book.Reconcile(main,ordinary);
            else book.ReconcileRescues(main,confirmed);
        }
    }

    internal sealed partial class Book
    {
        private sealed class RescueBasis
        {
            internal int Count,Wounded,Signals,Fresh;
        }
        // Restore only proven departures to the casualty pass. Its normal
        // death and injury matching runs once, before selecting survivors.
        internal void ReconcileRescues(Roll main,IEnumerable<Transfer> confirmed)
        {
            int oldLimit=All.Count;
            var staged=new List<KeyValuePair<Transfer,Dictionary<string,int>>>();
            var original=new Dictionary<Group,RescueBasis>();
            var seen=new HashSet<string>();
            try
            {
                foreach(var t in confirmed)
                {
                    if(!seen.Add(t.Id) || Columns.ContainsKey(t.Id))continue;
                    var sent=new Dictionary<string,int>();
                    foreach(var row in t.After.Groups)
                    {
                        string key=row.Key;
                        List<Person> pool;
                        if(!Active.TryGetValue(key,out pool) || pool.Count==0 ||
                            main.Changes.Any(c=>c.From==key || c.To==key))continue;
                        int hurt=Math.Max(0,Number(t.After,key,true)-Number(t.Before,key,true));
                        int healthy=Math.Max(0,Number(t.After,key,false)-Number(t.Before,key,false));
                        if(hurt+healthy==0)continue;
                        var g=main.Get(row.Value.Kind);
                        // An explicit post-battle receipt can replace an old
                        // soldier of the same kind without a net headcount gain.
                        RescueBasis basis;
                        int fresh=original.TryGetValue(g,out basis)?basis.Fresh:
                            Math.Min(g.Count,Math.Max(g.Hired,g.Received.Count));
                        int surplus=pool.Count-Math.Max(g.Deaths,g.Fallen.Count)-g.Desertions-(g.Count-fresh);
                        int n=Math.Min(hurt+healthy,surplus);
                        if(n<=0)continue;
                        if(basis==null)
                        {
                            original.Add(g,new RescueBasis{Count=g.Count,Wounded=g.Wounded,
                                Signals=g.UnitSignals.Count,Fresh=fresh});
                            while(g.Hired<fresh)g.UnitSignals.Add(g.Received[g.UnitSignals.Count]);
                        }
                        sent[key]=n;
                        g.Count+=n;
                        g.Wounded+=Math.Min(n,hurt);
                    }
                    if(sent.Count!=0)staged.Add(new KeyValuePair<Transfer,Dictionary<string,int>>(t,sent));
                }
                Reconcile(main);
                foreach(var pair in staged)FinishTransfer(pair.Key,main,pair.Value,oldLimit);
            }
            finally
            {
                foreach(var row in original)
                {
                    var g=row.Key;
                    g.Count=row.Value.Count;g.Wounded=row.Value.Wounded;
                    g.UnitSignals.RemoveRange(row.Value.Signals,g.UnitSignals.Count-row.Value.Signals);
                    List<Person> list;
                    if(Active.TryGetValue(g.Kind.Id,out list) && list.Count==0)Active.Remove(g.Kind.Id);
                }
            }
        }
    }
}
