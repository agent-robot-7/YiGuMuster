using System;
using System.Collections.Generic;

namespace YiGuMuster
{
    // Rebuild merit from the same immutable rows as the casualty and kill
    // ledgers. Neither rank, title, current unit nor later promotions enter it.
    internal sealed partial class WarMerit51
    {
        internal readonly WarReport Report;
        internal readonly List<KeyValuePair<string,long>> Breakdown=new List<KeyValuePair<string,long>>();
        internal long Points;
        internal WarMerit51(WarReport report){Report=report;}

        internal struct Encounter
        {
            internal readonly bool Won;
            internal readonly string Siege,Odds;
            internal readonly int Extra;
            internal Encounter(WarReport report):this()
            {
                if(report==null)return;
                // The old Title is the original event snapshot. Name43 and
                // Decision43 are player annotations and must not modify merit.
                var h=new ReportHeading(report);
                Won=Book.Victory50(h);
                if(h.Action=="攻城" || h.Action=="攻城战")Siege="攻城出战";
                if(h.Action=="守城" || h.Action=="守城战")Siege="守城出战";
                var f=report.Field;
                if(!Won || f==null || f.Ours<=0 || f.Enemy<=f.Ours)return;
                long ours=f.Ours,enemy=f.Enemy;
                if(enemy>=ours*3){Odds="以少胜多 · 敌军三倍以上";Extra=8;}
                else if(enemy>=ours*2){Odds="以少胜多 · 敌军两倍以上";Extra=5;}
                else if(enemy*2>=ours*3){Odds="以少胜多 · 敌军一倍半以上";Extra=3;}
                else {Odds="以少胜多";Extra=1;}
            }
        }

        // YiGu's troop templates run from tier 0 to tier 7. An unfamiliar
        // higher tier can never pay more than the best documented soldier.
        private static readonly int[] Value={1,1,2,3,5,8,11,15};
        internal static int CreditTier(int tier){return Math.Min(tier,Value.Length-1);}
        internal static long[] Bins(){return new long[Value.Length];}
        private static long Line(WarMerit51 item,string label,long n)
        {
            if(n>0 && item!=null)
            {
                item.Breakdown.Add(new KeyValuePair<string,long>(label,n));
                item.Points+=n;
            }
            return n;
        }
        internal static WarMerit51 Earlier(long count)
        {
            var item=new WarMerit51(null);
            Line(item,"早年斩敌 "+count+" 人",count);
            return item;
        }
        internal static WarMerit51 Score(WarReport r,WarRow row)
        {
            var item=new WarMerit51(r);
            if(row!=null && r!=null)Evaluate(new Encounter(r),row,0,Bins(),item);
            return item;
        }

        // Same standard as a campaign recommendation. Reserve rows neither
        // count toward the sequence nor break it, a quiet deployment does.
        internal static int Streak(WarRow row,int prior)
        {return !Book.Actual50(row)?prior:row.TotalKills>10?Math.Min(3,prior+1):0;}

        // Distinct campaign IDs win, including two heroes using one name. A
        // name-only takedown which matches either ID is already accounted for.
        // For nameless legacy IDs prefer overlap over inventing another hero.
        private static int Victories(WarRow row,out long deaths,out int extraNames)
        {
            deaths=0;extraNames=0;
            if(row.Officers.Length==0 && (row.OtherVictims==null ||
                !row.OtherVictims.Exists(v=>v.Tier==-1 && v.TotalKills>0)))return 0;
            var names=new HashSet<string>(StringComparer.Ordinal);
            var ids=new HashSet<string>(StringComparer.Ordinal);
            var identified=new HashSet<string>(StringComparer.Ordinal);
            var aliases=new HashSet<string>(StringComparer.Ordinal);
            if(row.OtherVictims!=null)foreach(var v in row.OtherVictims)
            {
                if(v.Tier!=-1 || v.TotalKills<=0)continue;
                deaths+=v.TotalKills;
                string id=(v.Id??"").Trim(),name=(v.Name??"").Trim();
                if(id.Length>0)
                {
                    ids.Add(id);
                    if(name.Length>0){aliases.Add(name);identified.Add(id);}
                }
                else if(name.Length>0)names.Add(name);
            }
            names.ExceptWith(aliases);
            int dead=Math.Max(ids.Count,identified.Count+names.Count);
            foreach(string name in row.Officers)
                if(!String.IsNullOrWhiteSpace(name) && !aliases.Contains(name.Trim()))names.Add(name.Trim());
            int total=Math.Max(ids.Count,identified.Count+names.Count);
            extraNames=total-dead;
            return total;
        }
        internal static long Evaluate(Encounter fight,WarRow row,int streak,long[] tiers,WarMerit51 item)
        {
            long points=0,deaths;int extraNames;
            long victories=Victories(row,out deaths,out extraNames);
            if(victories>0 || row.Prizes52!=null)points+=OfficerPoints52(row,item,ref victories);

            // Only confirmed hero deaths consume known kills. When an old
            // record lacks a victim list, use its officer evidence to cover
            // the unknown balance first instead of charging for the hero twice.
            long balance=Math.Max(0L,(long)row.TotalKills-deaths);
            if(balance>0)
            {
                Array.Clear(tiers,0,tiers.Length);
                Count(row.Elites,tiers,ref balance);
                if(balance>0 && row.OtherVictims!=null)Count(row.OtherVictims,tiers,ref balance);
                for(int i=tiers.Length-1;i>=0;i--)
                {
                    if(tiers[i]==0)continue;
                    string reason=item==null?null:i+" 阶 × "+tiers[i];
                    points+=Line(item,reason,tiers[i]*Value[i]);
                }
                long unknown=Math.Max(0L,balance-extraNames);
                if(unknown>0)points+=Line(item,item==null?null:"未详 × "+unknown,unknown);
            }
            if(!Book.Actual50(row))return points;

            // Additive awards, never multipliers. The most exceptional
            // possible result adds 2+8+2+2+5+3=22; cap all bonuses at twenty.
            long extra=0;
            if(fight.Won)extra+=Line(item,"参战得胜",2);
            if(fight.Extra>0)extra+=Line(item,fight.Odds,fight.Extra);
            if(fight.Siege!=null)extra+=Line(item,fight.Siege,2);
            if(row.Wounded && row.TotalKills>0)extra+=Line(item,"本场负伤并斩敌",2);
            if(victories>=2)extra+=Line(item,"一战击破多将",5);
            if(streak>=3)extra+=Line(item,extra>17?"连三战斩敌过十 · 加分封顶":"连三战斩敌过十",Math.Min(3,20-extra));
            return points+extra;
        }
        private static void Count(List<EliteKill> victims,long[] tiers,ref long balance)
        {
            foreach(var v in victims)
            {
                if(balance==0)break;
                if(v.Tier<0 || v.TotalKills<=0)continue;
                long n=Math.Min(balance,v.TotalKills);
                tiers[CreditTier(v.Tier)]+=n;
                balance-=n;
            }
        }
    }

    internal sealed partial class Book
    {
        internal Dictionary<int,long> Merits51(){return MeritRoll51(null,null,null);}
        internal Dictionary<int,long> BattleMerits51(WarReport r)
        {return r==null?new Dictionary<int,long>():MeritRoll51(r,null,null);}
        internal IEnumerable<WarMerit51> Awards51(Person p)
        {
            var list=new List<WarMerit51>();
            if(Known40(p))MeritRoll51(null,p,list);
            list.Reverse();
            return list;
        }
        // Both ranking and personal detail traverse the same rows in historical
        // order. The aggregate path reuses its tier counters and creates no
        // individual labels. A battle view needs only streaks from older rows.
        private Dictionary<int,long> MeritRoll51(WarReport target,Person person,List<WarMerit51> details)
        {
            var totals=new Dictionary<int,long>();
            int[] streak=new int[All.Count+1];
            long[] known=target==null?new long[All.Count+1]:null;
            long[] tiers=WarMerit51.Bins();
            bool detached=target!=null && !Reports.Contains(target);
            foreach(var report in detached?new List<WarReport>{target}:Reports)
            {
                bool score=target==null || target==report;
                var fight=score?new WarMerit51.Encounter(report):default(WarMerit51.Encounter);
                foreach(var row in report.Rows)
                {
                    int n=row.No;
                    if(n<1 || n>All.Count || (person!=null && person.No!=n))continue;
                    streak[n]=WarMerit51.Streak(row,streak[n]);
                    if(!score)continue;
                    if(known!=null)known[n]+=row.TotalKills;
                    var item=details==null?null:new WarMerit51(report);
                    long points=WarMerit51.Evaluate(fight,row,streak[n],tiers,item);
                    long prior;totals.TryGetValue(n,out prior);totals[n]=prior+points;
                    if(item!=null && points>0)details.Add(item);
                    if(person!=null)break;
                }
                if(report==target)break;
            }
            if(target==null)
            {
                foreach(var p in All)
                {
                    if(person!=null && person!=p)continue;
                    long earliest=Math.Max(0L,p.TotalKills-known[p.No]);
                    long prior;totals.TryGetValue(p.No,out prior);totals[p.No]=prior+earliest;
                    if(details!=null && earliest>0)details.Insert(0,WarMerit51.Earlier(earliest));
                }
            }
            return totals;
        }
    }
}
