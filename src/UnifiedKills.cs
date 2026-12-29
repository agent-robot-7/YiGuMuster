using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace YiGuMuster
{
    // Keep the v5 on-disk counters so 2.7 and 2.7.1 can still read a campaign.
    // All score consumers use a single sum. Never draw another recipient on load.
    internal sealed partial class Person
    {
        internal int TotalKills {get{return KillText.Sum(Kills,EstimatedKills);}}
        internal long EliteTotal {get{return Elites.Sum(x=>(long)x.TotalKills);}}
        internal int BeforeTotal {get{return Career==null?TotalKills:KillText.Sum(Career.Before,EstimatedKills);}}
    }
    internal sealed partial class WarRow
    {
        internal int TotalKills {get{return KillText.Sum(Kills,Estimated);}}
    }
    internal static class KillText
    {
        internal static int Sum(int a,int b){return (int)Math.Min(Int32.MaxValue,(long)a+b);}
        static readonly Regex Bio=new Regex(@"册封前实战击杀 (\d{1,10})，估算击杀 (\d{1,10})。");
        static readonly Regex Grant=new Regex(@" · 确认击杀 (\d{1,10}) · 估算 (\d{1,10}) · 高阶确认 (\d{1,10}) · 高阶估算 (\d{1,10})$");
        static long Pair(Match m,int start)
        {
            return Int64.Parse(m.Groups[start].Value,CultureInfo.InvariantCulture)+Int64.Parse(m.Groups[start+1].Value,CultureInfo.InvariantCulture);
        }
        internal static string CleanBio(string text)
        {
            return text.Contains("册封前实战击杀 ")?Bio.Replace(text,m=>"册封前击杀 "+Pair(m,1)+"。"):text;
        }
        // Only reformat known system-generated suffixes, never names or player notes.
        internal static string Clean(string line)
        {
            if(String.IsNullOrEmpty(line))return line;
            if(!line.Contains("估算") && !line.Contains("实战击杀 ") && !line.Contains("自动击杀 "))return line;
            int sep=line.IndexOf(" · ",StringComparison.Ordinal);
            if(sep<0)return line;
            if(line.IndexOf(" · 册封为同伴 · ",StringComparison.Ordinal)==sep)
                return Grant.Replace(line,m=>" · 击杀 "+Pair(m,1)+" · 高阶斩杀 "+Pair(m,3));
            bool early=line.IndexOf(" · 参战 · ",StringComparison.Ordinal)!=sep &&
                line.IndexOf(" · 随军 · ",StringComparison.Ordinal)!=sep &&
                line.IndexOf(" · 随驻军 · ",StringComparison.Ordinal)!=sep;
            if(early && (line.Contains("\n") || line.Contains(" · 备注") || line.Contains(" · 改名") ||
                line.Contains(" · 赐号") || line.Contains(" · 册封") || line.Contains(" · 入伍")))return line;
            var segments=line.Split(new[]{" · "},StringSplitOptions.None);
            var kept=new List<string>();
            var names=new List<string>();
            var totals=new Dictionary<string,long>();
            long kills=0;
            int where=-1;
            for(int i=0;i<segments.Length;i++)
            {
                string field=segments[i];
                int n;
                if(i>=2 && (field.StartsWith("实战击杀 ")||field.StartsWith("估算击杀 ")||field.StartsWith("自动击杀 ")) &&
                    Int32.TryParse(field.Substring(5),out n) && n>=0)
                {
                    if(where<0)where=kept.Count;
                    kills+=n;continue;
                }
                if(i>2 && (field.StartsWith("高阶斩杀 ")||field.StartsWith("高阶估算 ")))
                {
                    foreach(string spec in field.Substring(5).Split('、'))
                    {
                        int sep2=spec.LastIndexOf('×');
                        if(sep2<1 || !Int32.TryParse(spec.Substring(sep2+1),out n) || n<0)
                            return line.Replace("高阶估算 ","高阶斩杀 ").Replace("估算击杀 ","击杀 ");
                        string name=spec.Substring(0,sep2);
                        if(!totals.ContainsKey(name)){names.Add(name);totals.Add(name,0);}
                        totals[name]+=n;
                    }
                    if(where<0)where=kept.Count;
                    continue;
                }
                kept.Add(field);
            }
            if(where<0 || (early && kept.Count!=where))return line;
            if(names.Count>0)kept.Insert(where,"高阶斩杀 "+String.Join("、",names.Select(x=>x+"×"+totals[x])));
            if(kills!=0)kept.Insert(where,"击杀 "+kills);
            return String.Join(" · ",kept);
        }

        // Lifetime counters can predate the oldest surviving report. Don't invent
        // a first kill when old records are incomplete. No changes to participation.
        internal static void RestoreRecords(Book book)
        {
            var remaining=new Dictionary<int,long>();
            foreach(var p in book.All)
                if(p.EstimatedKills>0)remaining[p.No]=(long)p.Kills+p.EstimatedKills;
            if(remaining.Count==0)return;
            foreach(var report in book.Reports)foreach(var r in report.Rows)
            {
                long n;
                if(!remaining.TryGetValue(r.No,out n))continue;
                remaining[r.No]=n-r.TotalKills;
                var p=book.All[r.No-1];
                p.Peak=Math.Max(p.Peak,r.TotalKills);
            }
            var streaks=new Dictionary<int,int>();
            var complete=new HashSet<int>(remaining.Where(x=>x.Value==0).Select(x=>x.Key));
            foreach(var report in book.Reports)foreach(var r in report.Rows)
            {
                long n;
                if(!remaining.TryGetValue(r.No,out n))continue;
                if(complete.Contains(r.No) && r.TotalKills>0)
                {
                    r.First=n==0;remaining[r.No]=n+r.TotalKills;
                }
                if(!r.Fought || !complete.Contains(r.No))continue;
                int prior;
                streaks.TryGetValue(r.No,out prior);
                streaks[r.No]=r.TotalKills>10?prior+1:0;
            }
            foreach(var item in streaks)
                book.All[item.Key-1].Streak=Math.Max(book.All[item.Key-1].Streak,item.Value);
        }
    }
}
