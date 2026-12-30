using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // Snapshots of the garrison side, not prisoner stacks and not the world map's
    // entire garrison. An identity exists only if it ever served in the main party.
    internal sealed class Transfer
    {
        internal string Id,Name,Owner="";
        internal bool Column;
        internal Roll Before,After;
    }

    internal sealed partial class Book
    {
        internal readonly Dictionary<string,List<Person>> Posts=new Dictionary<string,List<Person>>();
        private List<Person> At(string site)
        {
            List<Person> list;
            if(!Posts.TryGetValue(site,out list)) Posts.Add(site,list=new List<Person>());
            return list;
        }
        private static int Number(Roll roll,string id,bool wounded)
        {
            Group g;
            if(!roll.Groups.TryGetValue(id,out g)) return 0;
            return wounded?g.Wounded:g.Count-g.Wounded;
        }
        private static void Unpost(Person p)
        {
            p.ClearOrder();
            p.Posting=null;
            p.Post=""; p.PostName=""; p.PostOwner="";
        }
        private static void EndPosting(Person p,Roll now,string reason)
        {
            p.Note(now.Date,"离队 · "+p.PostName+" · "+reason);
            p.Exit="离队"; p.LeftDay=now.Day; p.Wounded=false;p.Squad=false;
            Unpost(p);
        }

        // The native stock may include unnamed troops that never served the
        // player. Retain at most the observed headcount (and injury capacity).
        internal void CheckPost(string site,string owner,Roll stock,Roll now)
        {
            List<Person> list;
            if(!Posts.TryGetValue(site,out list) || stock==null) return;
            foreach(var p in list)
            {
                if(!String.IsNullOrEmpty(owner) && p.PostOwner.Length!=0 && p.PostOwner!=owner)
                    EndPosting(p,now,"驻地易主，去向未明");
            }
            list.RemoveAll(p=>!p.Stationed);
            foreach(var bucket in list.GroupBy(p=>p.Kind))
            {
                int healthy=Number(stock,bucket.Key,false), hurt=Number(stock,bucket.Key,true);
                // Allocate known healthy/injured first. Heal/injure others only
                // if a matching slot is no longer available for them.
                var overflow=new List<Person>();
                foreach(var p in bucket.OrderBy(p=>p.No))
                {
                    if(p.Wounded && hurt>0) hurt--;
                    else if(!p.Wounded && healthy>0) healthy--;
                    else overflow.Add(p);
                }
                foreach(var p in overflow)
                {
                    if(healthy+hurt==0)
                    {
                        EndPosting(p,now,"驻军编制变动，去向未明");continue;
                    }
                    p.Wounded=hurt>0;
                    if(p.Wounded) hurt--; else healthy--;
                    p.Note(now.Date,p.PostName+(p.Wounded?" · 驻防负伤":" · 驻防伤愈"));
                }
            }
            list.RemoveAll(p=>!p.Stationed);
            if(list.Count==0) Posts.Remove(site);
        }

        // Reverse the effect of any upgrades to compare like with like. Only
        // accept the intersection of complementary main party/garrison changes.
        private Dictionary<string,int> PrepareTransfer(Transfer t,Roll main,Dictionary<string,int> flow)
        {
            var outgoing=new Dictionary<string,int>();
            if(t==null) return outgoing;
            if(t.Column)CheckColumn(t.Id,t.Owner,t.Before,main);
            else CheckPost(t.Id,t.Owner,t.Before,main);
            foreach(string id in t.Before.Groups.Keys.Union(t.After.Groups.Keys).OrderBy(k=>k,StringComparer.Ordinal))
            {
                int dh=Number(t.After,id,false)-Number(t.Before,id,false);
                int dw=Number(t.After,id,true)-Number(t.Before,id,true);
                if(dh==0 && dw==0) continue;
                Group source;
                if(!t.Before.Groups.TryGetValue(id,out source)) source=t.After.Groups[id];
                var g=main.Get(source.Kind);
                int delta=g.Count-Members(id).Count-Amount(flow,id);
                if(t.Column)delta-=g.Hired;
                int take=Math.Max(0,-dh)+Math.Max(0,-dw);
                int send=Math.Max(0,dh)+Math.Max(0,dw);
                // If the garrison counts vary for another reason, leave any
                // unmatched roster difference to normal recruitment/exit logic.
                if(take-send>delta) take=Math.Max(0,delta+send);
                if(send-take> -delta) send=Math.Max(0,take-delta);
                if(take>0)
                {
                    int injured=Math.Min(take,Math.Max(0,-dw));
                    Withdraw(t,main,g,injured,true);
                    Withdraw(t,main,g,take-injured,false);
                }
                if(send>0) outgoing[id]=send;
            }
            return outgoing;
        }
        private void Withdraw(Transfer t,Roll main,Group g,int n,bool wounded)
        {
            if(n==0) return;
            var list=t.Column?Column(t.Id):At(t.Id);
            // Priority affects only which existing identities fill the slots
            // confirmed by the native transfer, never their number or status.
            var selected=list.Where(p=>p.Kind==g.Kind.Id && p.Wounded==wounded)
                .OrderBy(p=>p.Ordered?p.DueHour:long.MaxValue).ThenBy(p=>ManualRank(p,null))
                .ThenBy(p=>p.OnMarch?p.Marching.Due:long.MaxValue).ThenBy(p=>p.No).Take(n).ToList();
            var taken=new HashSet<Person>(selected);
            list.RemoveAll(taken.Contains);
            if(list.Count==0) (t.Column?Columns:Posts).Remove(t.Id);
            foreach(var p in selected)
            {
                bool early=ManualMarch(p,null,main.Date);
                if(t.Column)p.ClearColumn();
                else Unpost(p);
                Members(p.Kind).Add(p);
                if(!early)p.Note(main.Date,"从"+t.Name+"调回主队 · "+p.Unit);
            }
            for(int i=selected.Count;i<n;i++)
            {
                var p=Hire(g,main,0,"从"+t.Name+(t.Column?"调入":"驻军调入"));
                p.Wounded=wounded;
                if(wounded) p.Note(main.Date,"登记负伤");
            }
        }
        private void FinishTransfer(Transfer t,Roll main,Dictionary<string,int> outgoing,int transferLimit)
        {
            PostBatch posting=null;
            foreach(var pair in outgoing)
            {
                var soldiers=Members(pair.Key);
                int hurt=Math.Max(0,Number(t.After,pair.Key,true)-Number(t.Before,pair.Key,true));
                // Prefer transferring newcomers out, preserving veterans in
                // the field. Match wound status before comparing serial numbers.
                var ordered=soldiers.OrderBy(p=>t.Column && p.No>transferLimit)
                    .ThenBy(p=>ManualRank(p,t))
                    .ThenBy(p=>p.OnMarch?p.Marching.Due:long.MaxValue)
                    .ThenBy(p=>p.OnMarch?p.No:-p.No);
                var picked=new HashSet<Person>(ordered.Where(p=>p.Wounded).Take(Math.Min(hurt,pair.Value)));
                foreach(var p in ordered.Where(p=>!p.Wounded)
                    .Take(pair.Value-picked.Count)) picked.Add(p);
                foreach(var p in soldiers.OrderByDescending(p=>p.No))
                {
                    if(picked.Count>=pair.Value) break;
                    picked.Add(p);
                }
                soldiers.RemoveAll(picked.Contains);
                foreach(var p in picked.OrderBy(p=>p.No))
                {
                    bool early=ManualMarch(p,t,main.Date);
                    if(t.Column)
                    {
                        p.ColumnId=t.Id;p.ColumnLeader=t.Owner;p.ColumnName=t.Name;
                        p.Squad=false;
                        Column(t.Id).Add(p);
                        if(!early)p.Note(main.Date,"调入"+t.Name+" · "+p.Unit);
                    }
                    else
                    {
                        p.Post=t.Id; p.PostName=t.Name; p.PostOwner=t.Owner??"";
                        At(t.Id).Add(p);
                        EnlistPost(ref posting,p,main.Date,"主队",p.Unit);
                    }
                }
            }
            if(t.Column)CheckColumn(t.Id,t.Owner,t.After,main);
            else CheckPost(t.Id,t.Owner,t.After,main);
        }
    }
}
