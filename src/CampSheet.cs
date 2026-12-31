using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        // Build from the original service intervals once per open tab. Transfers
        // and promotions never mutate the inputs or credit a previous posting.
        internal List<LedgerLeaf> CampSheets(CorpsUnit u,int tab,int present=-1,string leaders=null)
        {
            var pages=new List<LedgerLeaf>();
            if(u==null || !Corps.Contains(u))
            {
                pages.Add(new LedgerLeaf("部曲名录","请先选择一支部曲。","尚未立营"));
                return pages;
            }
            var history=CorpsStats(u,tab==1);
            if(tab==1)
            {
                for(int i=history.Actions.Count-1;i>=0;i--)
                    pages.Add(CampBattleSheet(u,history.Actions[i]));
                if(pages.Count==0)
                {
                    var blank=new LedgerLeaf(u.Name,"建营于 "+u.Date,"尚无军报","营中将士随军出征后，战事将按日期收录。");
                    blank.Stat("现役将士",present<0?CorpsMembers(u).Count:present);
                    blank.Stat("实战场次",0);
                    blank.Stat("本场斩敌",0);
                    blank.Stat("高阶斩杀",0);
                    pages.Add(blank);
                }
            }
            else if(tab==2)CampMemberSheets(u,history,pages);
            else pages.Add(CampSummarySheet(u,history,present,leaders));
            return pages;
        }

        private static float CampFraction(long count,long total)
        {
            return total<=0 || count<0 || count>total?-1f:(float)count/total;
        }

        private LedgerLeaf CampSummarySheet(CorpsUnit u,CorpsHistory h,int present,string leaders)
        {
            var servingNow=CorpsMembers(u);
            int veterans=u.Terms.Take(u.Founders).Count(t=>CorpsOf(All[t.No-1])==u);
            int lost=u.Last.Values.Count(t=>t.Until<0 && IsMartyr(All[t.No-1]));
            int moved=u.Last.Values.Count(t=>t.Until>=0);
            int other=u.Last.Count-servingNow.Count-lost-moved;
            var officers=leaders??("主将  "+CorpsOfficer(u.ChiefId,u.ChiefName)+"     副将  "+CorpsOfficer(u.DeputyId,u.DeputyName));
            var page=new LedgerLeaf(u.Name,officers,"营况    ·    "+u.Date+" 建营",
                h.Unknown==0?"战绩仅计在营期间。":"有 "+h.Unknown+" 场军报缺少高阶记录，详文可查。");
            page.Stat("现役将士",present<0?servingNow.Count:present);
            page.Stat("实战场次",h.Battles);
            page.Stat("累计斩敌",h.TotalKills);
            page.Stat("高阶斩杀",h.Actions.Count>0 && h.Unknown==h.Actions.Count?"未录":h.TotalElite.ToString());
            int main=servingNow.Count(p=>p.Active),post=servingNow.Count(p=>p.Stationed);
            int field=servingNow.Count(p=>p.Detached);
            int heroes=servingNow.Count-main-post-field;
            var posts=new List<string>();
            if(main>0)posts.Add("主队 "+main);
            if(post>0)posts.Add("驻军 "+post);
            if(field>0)posts.Add("分队 "+field);
            if(heroes>0)posts.Add("册封 "+heroes);
            var departures=new List<string>();
            if(lost>0)departures.Add("阵亡 "+lost+" 人");
            if(moved>0)departures.Add("调离 "+moved+" 人");
            if(other>0)departures.Add("其他离营 "+other+" 人");
            page.Row("历代留营",posts.Count==0?"暂无现役成员":String.Join("   ",posts),
                servingNow.Count+" / "+u.Last.Count,CampFraction(servingNow.Count,u.Last.Count),
                String.Join("    ",departures));
            page.Row("元老留营","开营 "+u.Founders+" 人",veterans+" 人",CampFraction(veterans,u.Founders));
            page.Row("实战占比",h.Actions.Count==0?"尚无军报":"仅随军 "+(h.Actions.Count-h.Battles)+" 场",
                h.Actions.Count==0?"":h.Battles+" / "+h.Actions.Count,CampFraction(h.Battles,h.Actions.Count),
                h.Wounded>0 || h.Inferred>0?"军报负伤 "+h.Wounded+" 人次    推定伤亡 "+h.Inferred+" 人次":"");
            page.Row("高阶占比",h.TotalKills==0?"尚无斩获":h.Unknown>0?"记录不全":"六阶及以上敌兵",
                h.TotalKills==0 || h.Unknown>0?"":h.TotalElite+" / "+h.TotalKills,
                h.Unknown>0?-1f:CampFraction(h.TotalElite,h.TotalKills));
            var detail=new List<string>();
            CorpsOverview(u,h,detail,present,leaders);
            page.Detail(String.Join("\n",detail));
            return page;
        }

        private LedgerLeaf CampBattleSheet(CorpsUnit u,CorpsBattle battle)
        {
            var report=battle.Battle;
            var groups=battle.Victims.GroupBy(x=>x.Name)
                .Select(g=>new{Name=g.Key,Total=g.Sum(x=>(long)x.TotalKills)})
                .OrderByDescending(g=>g.Total).ToList();
            string presence=battle.Fought>0?"实战":"仅随军";
            var page=new LedgerLeaf(report.Title??"战事未题名",u.Name+"    "+report.Date+"    "+presence,
                "本营战报",groups.Count>2?"详文收录全部 "+groups.Count+" 种高阶兵的斩获。":"按当时在营的将士统计，军报由近至远排列。");
            page.Stat("实战人数",battle.Fought);
            page.Stat("本场斩敌",battle.TotalKills);
            page.Stat("高阶斩杀",report.EliteKnown?battle.TotalElite.ToString():"未录");
            page.Stat("军报阵亡",battle.Deaths);
            page.Row("实际参战","仅随军 "+(battle.Rows-battle.Fought)+" 人",battle.Fought+" / "+battle.Rows,
                CampFraction(battle.Fought,battle.Rows),battle.Wounded>0 || battle.Inferred>0?
                "负伤 "+battle.Wounded+" 人    推定伤亡 "+battle.Inferred+" 人":"");
            if(battle.Best!=null)
            {
                var p=All[battle.Best.No-1];
                page.Row("本营首功",p.Name+"    "+p.Number,battle.Best.TotalKills+" 杀",CampFraction(battle.Best.TotalKills,battle.TotalKills),target:p);
            }
            int shown=battle.Best==null?3:2;
            foreach(var group in groups.Take(shown))
                page.Row("高阶斩获",group.Name,group.Total+" 杀",CampFraction(group.Total,battle.TotalElite));
            if(groups.Count==0)
                page.Row("高阶斩获",report.EliteKnown?"暂无斩获":"当时未记录高阶兵种");
            // Keep every defeated troop type in the unabridged report.
            var detail=new List<string>();
            var single=new CorpsHistory();
            single.Actions.Add(battle);
            CorpsActions(single,"",detail);
            page.Detail(String.Join("\n",detail));
            return page;
        }

        private void CampMemberSheets(CorpsUnit u,CorpsHistory h,List<LedgerLeaf> pages)
        {
            var founders=new HashSet<int>(u.Terms.Take(u.Founders).Select(t=>t.No));
            var people=CorpsMembers(u,true).OrderByDescending(p=>CorpsOf(p)==u).ToList();
            int current=people.Count(p=>CorpsOf(p)==u);
            int lost=people.Count(p=>u.Last[p.No].Until<0 && IsMartyr(p));
            long peak=h.Scores.Count==0?0:h.Scores.Values.Max(x=>x.TotalKills);
            for(int i=0;i<people.Count;i+=4)
            {
                var page=new LedgerLeaf(u.Name+" · 历代成员","现役在前，同名将士按军籍号区分。","在营战绩",
                    peak>0?"横条按本营个人最高斩敌数 "+peak+" 杀折算。":"本营尚无斩敌记录。");
                page.Stat("历代成员",people.Count);
                page.Stat("开营元老",founders.Count);
                page.Stat("现役",current);
                page.Stat("在营阵亡",lost);
                var details=new List<string>();
                for(int j=i;j<Math.Min(i+4,people.Count);j++)
                {
                    var p=people[j];
                    string state=u.Last[p.No].Until>=0?"已调离":CorpsLabel(p);
                    bool veteran=founders.Contains(p.No);
                    CorpsScore score;
                    if(!h.Scores.TryGetValue(p.No,out score))score=new CorpsScore();
                    string label=p.Number+(veteran?"   元老":"")+"   "+state;
                    string note=p.Unit+"    参战 "+score.Fought+" 场";
                    page.Row(p.Name,label,score.TotalKills+" 杀",CampFraction(score.TotalKills,peak),note,p);
                    details.Add(p.Name+"    "+label+"\n"+note+"    斩敌 "+score.TotalKills+" 人");
                }
                page.Detail(String.Join("\n\n",details));
                pages.Add(page);
            }
        }
    }
}
