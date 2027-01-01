using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // A roster window is a paused snapshot. Never persist derived totals in the save.
        private Dictionary<int,long> credit51;
        private int creditReports51=-1,creditPeople51=-1;
        private long MeritValue51(Person p)
        {
            if(credit51==null || creditReports51!=book.Reports.Count || creditPeople51!=book.All.Count)
            {
                credit51=book.Merits51();creditReports51=book.Reports.Count;creditPeople51=book.All.Count;
            }
            long n;
            return credit51.TryGetValue(p.No,out n)?n:0;
        }
        public void ExecuteWarMerit51()
        {
            if(!Under50 || !CanStart42 || !ShowCard || book.Lock40 || !book.Known40(Card.Person))return;
            PersonalMerit51(Card.Person);
        }
        private void MeritSeal51(Person p)
        {
            Flank50("军功簿",p.Name,"军籍 "+p.Number+"   ·   "+p.Unit,"累计军功  "+MeritValue51(p),
                art.Portrait(p.Kind,p.No),Initial41(p.Name));
            int place=credit51.Values.Count(x=>x>MeritValue51(p))+1;
            Explanation50=MeritValue51(p)>0?"全册第 "+place+" 名":"尚无军功";
            Aside50="实战 "+p.CombatCount+" 场    斩敌 "+p.TotalKills+" 人\n高阶斩杀 "+p.EliteTotal+" 人    破将 "+OfficerDefeats(p)+" 次";
        }
        private void PersonalMerit51(Person p)
        {
            if(!book.Known40(p))return;
            var records=book.Awards51(p).ToList();
            Push50(()=>{
                MeritSeal51(p);
                int tab=Tabs50("逐战记功","全军排行","记功章程");
                if(tab==1){MeritOrder51(null,p);return;}
                if(tab==2){Rules51();return;}
                Head50=p.Name+"的军功";
                Subhead50="按战事由近及远排列。点一场查看斩敌、破将与临阵功绩。";
                Foot50="军功随军籍保留，转调、升阶、册封后仍可追溯。功数相同的将士并列。";
                EmptyHint50="尚无军功。参战获胜或斩敌后可在这里查看记功缘由。";
                foreach(var entry in records)
                {
                    var r=entry.Report;
                    var h=r==null?null:new ReportHeading(r);
                    Entry50(h==null?"早年战功":h.Foe==""?h.Action:"对阵"+h.Foe,
                        h==null?"旧籍只留斩敌总数":h.ShortFight+"   "+r.Date,
                        (h==null?"":h.Result+"    ")+"军功 +"+entry.Points,"查明细",()=>MeritDetail51(p,entry),mark:h==null?"旧":"功");
                }
                Actions50("查看军籍",()=>OpenCard50(p));
            });
        }
        private static string MeritReason51(WarRow row,string reason,out string seal)
        {
            seal="绩";
            if(row==null){seal="旧";return "早年军籍 · 阶级未详";}
            if(reason.StartsWith("奉令破将 · ",StringComparison.Ordinal))
            {
                seal="令";
                return "悬赏已计入，不再重复记功";
            }
            if(reason.StartsWith("击破敌将",StringComparison.Ordinal))
            {
                seal="将";
                var names=row.Officers.AsEnumerable();
                if(row.OtherVictims!=null)names=names.Concat(row.OtherVictims.Where(x=>x.Tier==-1).Select(x=>x.Name));
                names=names.Where(n=>!String.IsNullOrWhiteSpace(n)).Select(n=>n.Trim()).Distinct();
                if(row.Prizes52!=null)names=names.Except(row.Prizes52.Select(x=>(x.Name??"").Trim()))
                    .Union(row.Prizes52.Where(x=>x.Ordinary).Select(x=>x.Name));
                return String.Join("、",names);
            }
            if(reason.Contains("×"))
            {
                seal="兵";int tier;
                if(!Int32.TryParse(reason.Split(' ')[0],out tier))return "兵种未详 · 每人一功";
                if(tier>=6)seal="锐";
                IEnumerable<EliteKill> enemies=row.Elites;
                if(row.OtherVictims!=null)enemies=enemies.Concat(row.OtherVictims);
                return String.Join("、",enemies.Where(x=>WarMerit51.CreditTier(x.Tier)==tier && x.TotalKills>0)
                    .Select(x=>x.Name).Where(n=>!String.IsNullOrWhiteSpace(n)).Distinct());
            }
            if(reason.Contains("以少胜多")){seal="略";return "按双方兵力比取最高一档";}
            if(reason.Contains("负伤")){seal="勇";return "战中负伤，仍有斩获";}
            if(reason.Contains("得胜")){seal="胜";return "亲历此战，随军取胜";}
            if(reason.Contains("连三战")){seal="勋";return "连续三战，每战斩敌超过十人";}
            if(reason.Contains("多将")){seal="勇";return "同一战击败至少两名敌将";}
            return "亲临城战";
        }
        private void MeritDetail51(Person p,WarMerit51 entry)
        {
            Push50(()=>{
                MeritSeal51(p);
                var r=entry.Report;
                var h=r==null?null:new ReportHeading(r);
                Tabs50("记功明细");
                Head50=(h==null?"早年战功":h.ShortFight)+"    军功 +"+entry.Points;
                string odds=r==null || r.Strength43<0?"两军兵力未详":"我军 "+r.Field.Ours+" 人   敌军 "+r.Field.Enemy+" 人";
                Subhead50=r==null?"没有对应军报的旧籍击杀，每人记一功。":r.Date+"    "+h.Result+"    "+odds;
                var row=r==null?null:r.Rows.FirstOrDefault(x=>x.No==p.No);
                foreach(var line in entry.Breakdown)
                {
                    string seal;
                    string note=MeritReason51(row,line.Key,out seal);
                    Entry50("军功 +"+line.Value,line.Key,note,mark:seal);
                }
                Foot50="奉令破将照悬赏总额记功。另计战况加赏，每场至多二十功。";
                Actions50("查军报",r==null?null:(Action)(()=>ReadFights50(r)),"查看军籍",()=>OpenCard50(p));
            });
        }
        private void BattleRoll51(WarReport r)
        {
            if(r==null || !book.Reports.Contains(r))return;
            var earned=book.BattleMerits51(r);
            var h=new ReportHeading(r);
            Push50(()=>{
                BattleFlank50=true;
                Flank50("战后论功",h.Foe==""?h.Action:"对阵"+h.Foe,h.ShortFight,r.Date,"","功");
                Explanation50=h.Result;
                Aside50="立功 "+earned.Values.Count(x=>x>0)+" 人\n合计 "+earned.Values.Sum()+" 功";
                if(Tabs50("本场排行","记功章程")==1){Rules51();return;}
                MeritOrder51(earned,null,r);
            });
        }
        private void MeritOrder51(Dictionary<int,long> earned,Person p,WarReport r=null)
        {
            var roll=earned??credit51;
            Head50=r==null?"全军军功榜":"本场军功榜";
            Subhead50=r==null?"全册将士按累计军功并列排名，含已册封和阵亡者。":"按本场军功排列。点将士姓名可核对本场明细。";
            Foot50="名单可按姓名、军籍或兵种查找。名册首页也可在当前分类中按军功排序。";
            EmptyHint50="本册尚无可列的军功。";
            long previous=-1;int place=0,n=0;
            foreach(var pair in roll.Where(x=>x.Value>0 && x.Key>0 && x.Key<=book.All.Count).OrderByDescending(x=>x.Value).ThenBy(x=>x.Key))
            {
                n++;
                if(pair.Value!=previous){previous=pair.Value;place=n;}
                var person=book.All[pair.Key-1];
                Entry50(person.Name,"第 "+place+" 名    "+person.Number+"   "+person.Unit,
                    (r==null?"累计 ":"本场 ")+pair.Value+" 功    "+person.State,r==null?"军功簿":"查明细",()=>{
                        if(r==null){PersonalMerit51(person);return;}
                        var award=book.Awards51(person).FirstOrDefault(x=>x.Report==r);
                        if(award!=null)MeritDetail51(person,award);
                    },person);
            }
        }
        private void Rules51()
        {
            Head50="记功章程";Subhead50="斩敌按敌兵当时的阶级记功。另按实际战况加赏，每战至多加二十功。";
            Entry50("一至四阶","依次记 1、2、3、5 功","零阶或兵种未详，每人一功",mark:"兵");
            Entry50("五至七阶","依次记 8、11、15 功","每名军士至多十五功",mark:"锐");
            Entry50("破将","每名敌将 50 功，奉令者按悬赏总额记","一战击败多名敌将另加五功",mark:"将");
            Entry50("以少胜多","敌多于我、达一倍半、两倍、三倍","获胜另加 1、3、5、8 功，取最高",mark:"略");
            Entry50("身历战阵","胜仗、攻守城池、负伤并斩敌","每项各加二功",mark:"勇");
            Entry50("连战骁勇","连续三场实战，每场斩敌超过十人","自第三场起每场加三功",mark:"勋");
            Foot50="战斗中按 M 悬赏敌将。悬赏含基础五十功，不扣钱，不改变衣谷官阶。";
        }
    }
}
