using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal class CorpsScore
    {
        internal long Kills,Estimated,Elite,EliteEstimated,Wounded,Deaths,Inferred;
        internal long TotalKills {get{return Kills+Estimated;}}
        internal long TotalElite {get{return Elite+EliteEstimated;}}
        internal long Fought,Rows;
        internal void Credit(WarRow r)
        {
            Rows++;
            if(r.Fought)Fought++;
            if(r.Wounded)Wounded++;
            if(r.Dead)Deaths++;
            if(r.Inferred && (r.Wounded || r.Dead))Inferred++;
            Kills+=r.Kills;
            Estimated+=r.Estimated;
            foreach(var victim in r.Elites)
            {
                Elite+=victim.Kills;
                EliteEstimated+=victim.Estimated;
            }
        }
    }

    internal sealed class CorpsBattle:CorpsScore
    {
        internal WarReport Battle;
        internal WarRow Best;
        internal readonly List<EliteKill> Victims=new List<EliteKill>();
        internal void Add(WarRow r,bool detail)
        {
            Credit(r);
            if(!detail)return;
            if(r.TotalKills>0 && (Best==null || Best.TotalKills<r.TotalKills))Best=r;
            if(r.Elites.Count>0)Victims.AddRange(r.Elites);
        }
    }

    internal sealed class CorpsHistory:CorpsScore
    {
        internal int Battles,Unknown;
        internal readonly List<CorpsBattle> Actions=new List<CorpsBattle>();
        internal readonly Dictionary<int,CorpsScore> Scores=new Dictionary<int,CorpsScore>();
    }

    internal sealed partial class Book
    {
        // Scan once when a panel opens, never on campaign ticks. A soldier who
        // returns to a former unit contributes only inside the separate terms.
        internal CorpsHistory CorpsStats(CorpsUnit u,bool detail=true)
        {
            var result=new CorpsHistory();
            if(u==null || !Corps.Contains(u) || u.Terms.Count==0)return result;
            var termByPerson=new Dictionary<int,CorpsTerm>();
            int term=0;
            for(int i=u.Terms[0].From;i<Reports.Count;i++)
            {
                while(term<u.Terms.Count && u.Terms[term].From<=i)
                {
                    var start=u.Terms[term++];
                    termByPerson[start.No]=start;
                }
                var report=Reports[i];
                CorpsBattle fight=null;
                foreach(var r in report.Rows)
                {
                    CorpsTerm stint;
                    if(!termByPerson.TryGetValue(r.No,out stint) || (stint.Until>=0 && i>=stint.Until))continue;
                    if(fight==null)fight=new CorpsBattle{Battle=report};
                    fight.Add(r,detail);
                    result.Credit(r);
                    CorpsScore score;
                    if(!result.Scores.TryGetValue(r.No,out score))result.Scores.Add(r.No,score=new CorpsScore());
                    score.Credit(r);
                }
                if(fight==null)continue;
                if(fight.Fought>0)result.Battles++;
                if(!report.EliteKnown)result.Unknown++;
                result.Actions.Add(fight);
            }
            return result;
        }

        private static string CorpsLabel(Person p)
        {
            return p.Exit==Commission.Granted?"册封 · "+p.CompanionStatus:p.Detached?p.ColumnName:p.Stationed?p.PostName+"驻军":p.State;
        }
        private static bool CorpsMatch(string text,string query)
        {
            return String.IsNullOrEmpty(query) || (text!=null && text.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0);
        }
        private static string CorpsShort(string s,int n)
        {
            s=(s??"").Replace('\n',' ').Replace('\r',' ').Trim();
            if(s.Length<=n)return s;
            return s.Substring(0,Char.IsHighSurrogate(s[n-2])?n-2:n-1)+"…";
        }
        private static void CorpsPage(List<string> pages,IEnumerable<string> blocks)
        {
            var page=new List<string>();
            foreach(var block in blocks)
            {
                int at=0;
                do
                {
                    if(page.Count==13){pages.Add(String.Join("\n",page));page.Clear();}
                    int count=Math.Min(23,block.Length-at);
                    if(count>0 && Char.IsHighSurrogate(block[at+count-1]) && at+count<block.Length)count--;
                    page.Add(block.Substring(at,count));
                    at+=count;
                }while(at<block.Length);
            }
            if(page.Count!=0)pages.Add(String.Join("\n",page));
        }

        private string CorpsOfficer(string id,string name)
        {
            if(String.IsNullOrEmpty(id))return "未任";
            var p=All.FirstOrDefault(x=>x.Exit==Commission.Granted && x.HeroId==id);
            if(p==null)return CorpsShort(name,7);
            return CorpsShort(p.Name,4)+(CorpsEligible(p)?"":"（故）");
        }

        private void CorpsOverview(CorpsUnit u,CorpsHistory scores,List<string> pages,int present=-1,string leaders=null)
        {
            var members=CorpsMembers(u);
            int veterans=u.Terms.Take(u.Founders).Count(t=>CorpsOf(All[t.No-1])==u);
            int fallen=u.Last.Values.Count(t=>t.Until<0 &&
                (All[t.No-1].State=="阵亡" || All[t.No-1].CompanionStatus=="阵亡"));
            int transferred=u.Last.Values.Count(t=>t.Until>=0);
            int outOfService=u.Last.Count-members.Count-fallen-transferred;
            var lines=new List<string>{
                "建营  "+u.Date,
                leaders??("主将  "+CorpsOfficer(u.ChiefId,u.ChiefName)+"  副将  "+CorpsOfficer(u.DeputyId,u.DeputyName)),
                "开营 "+u.Founders+" 人  元老留营 "+veterans+" 人",
                present<0?"历代 "+u.Last.Count+" 人  现役 "+members.Count+" 人":"现役将士 "+present+" 人  历代军籍 "+u.Last.Count+" 人",
                "主队 "+members.Count(p=>p.Active)+"  驻军 "+members.Count(p=>p.Stationed)+"  分队 "+members.Count(p=>p.Detached)+"  册封 "+members.Count(p=>p.Exit==Commission.Granted),
                "阵亡 "+fallen+"  调离 "+transferred+"  其他离营 "+outOfService,
                "",
                "实战 "+scores.Battles+" 场  仅随军 "+(scores.Actions.Count-scores.Battles)+" 场",
                "累计斩敌 "+scores.TotalKills+" 人",
                "其中高阶 "+scores.TotalElite+" 人",
                "军报负伤 "+scores.Wounded+" 人次  伤亡推定 "+scores.Inferred
            };
            if(scores.Unknown!=0)lines.Add("有 "+scores.Unknown+" 场缺少高阶记录。");
            lines.Add("仅统计在营期间的军籍战绩。");
            CorpsPage(pages,lines);
        }

        private void CorpsActions(CorpsHistory scores,string query,List<string> pages)
        {
            for(int i=scores.Actions.Count-1;i>=0;i--)
            {
                var battle=scores.Actions[i];
                var r=battle.Battle;
                var lines=new List<string>{
                    r.Date+"  "+(battle.Fought>0?"实战":"仅随军"),
                    r.Title??"",
                    "",
                    "参战 "+battle.Fought+"  随军 "+(battle.Rows-battle.Fought),
                    "阵亡 "+battle.Deaths+"  负伤 "+battle.Wounded+"  推定 "+battle.Inferred,
                    "本场斩敌 "+battle.TotalKills+" 人",
                    r.EliteKnown?"其中高阶 "+battle.TotalElite+" 人":"高阶战绩未记录"
                };
                if(battle.Best!=null)
                {
                    var best=All[battle.Best.No-1];
                    lines.Add("本营首功  "+best.Name+" "+best.Number+"  "+battle.Best.TotalKills+" 杀");
                }
                foreach(var group in battle.Victims.GroupBy(v=>v.Name))
                    lines.Add(group.Key+"  "+group.Sum(v=>(long)v.TotalKills)+" 杀");
                if(lines.Any(line=>CorpsMatch(line,query)))CorpsPage(pages,lines);
            }
            if(pages.Count==0)pages.Add(query.Length>0?"未找到相符的军报。":"建营后还没有本营军报。");
        }

        private void CorpsRoll(CorpsUnit u,CorpsHistory scores,string query,List<string> pages)
        {
            var founders=new HashSet<int>(u.Terms.Take(u.Founders).Select(t=>t.No));
            var lines=new List<string>();
            foreach(var member in CorpsMembers(u,true).OrderByDescending(p=>CorpsOf(p)==u))
            {
                bool moved=u.Last[member.No].Until>=0;
                string state=moved?"已调离":CorpsLabel(member);
                string label=member.Number+" "+member.Name+" "+(founders.Contains(member.No)?"元老 ":"")+CorpsShort(state,8);
                if(!CorpsMatch(label,query) && !CorpsMatch(member.Unit,query) && !CorpsMatch(member.Source,query) &&
                   !CorpsMatch(member.DisplayTitle,query) && !CorpsMatch(state,query))continue;
                CorpsScore record;
                if(!scores.Scores.TryGetValue(member.No,out record))record=new CorpsScore();
                string line="  参战 "+record.Fought+" 场  斩敌 "+record.TotalKills+" 人";
                if(lines.Count+((line.Length+22)/23)+1>13){CorpsPage(pages,lines);lines.Clear();}
                lines.Add(CorpsShort(label,23));
                lines.Add(line);
            }
            if(lines.Count>0)CorpsPage(pages,lines);
            if(pages.Count==0)pages.Add("未找到相符的军籍。");
        }

        internal List<string> CorpsPages(CorpsUnit unit,int tab=0,string query="")
        {
            var pages=new List<string>();
            if(unit==null || !Corps.Contains(unit))return new List<string>{"请先选择部曲。"};
            query=(query??"").Trim();
            var stats=CorpsStats(unit,tab==1);
            if(tab==1)CorpsActions(stats,query,pages);
            else if(tab==2)CorpsRoll(unit,stats,query,pages);
            else CorpsOverview(unit,stats,pages);
            return pages;
        }
    }
}
