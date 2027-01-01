using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        internal Func<Purse40> RewardPurse40=Purse40.Player;

        private void ShowDebrief40(WarReport report,bool fallenOnly=false)
        {
            if(report==null || !book.Reports.Contains(report))return;
            // Rank on this report's snapshot. A veteran may have changed units
            // or died in a later battle. Only a casualty here counts as fallen.
            var records=report.Rows.Where(r=>r.No>0 && r.No<=book.All.Count && book.All[r.No-1].No==r.No &&
                (fallenOnly?r.Dead:r.Fought || r.Wounded || r.Dead || r.TotalKills>0 || r.Officers.Length>0))
                .OrderByDescending(r=>r.Officers.Length).ThenByDescending(r=>r.TotalKills)
                .ThenByDescending(r=>r.Elites.Sum(e=>(long)e.TotalKills)).ThenBy(r=>r.No)
                .GroupBy(r=>r.No).Select(g=>g.First()).ToList();
            if(records.Count==0)
            {
                Tip(fallenOnly?"本场没有在册将士阵亡。":"本场尚无可核对的个人军籍。");return;
            }
            var rows=records.ToDictionary(r=>r.No);
            PickBattle41((fallenOnly?"本场阵亡":"本场论功行赏")+" · "+report.Title,records.Select(r=>book.All[r.No-1]),p=>{
                if((!HallBrowse && !CanStart42) || book.Lock40)return;
                if(!book.Reports.Contains(report) || !report.Rows.Contains(rows[p.No]))
                {Tip("军报有变，请重新核对。");return;}
                Personal42(p,Action42.Reward);
            },"前往封赏",p=>RewardNote41(p,rows[p.No]),rows);
        }
        private string RewardNote41(Person p,WarRow r)
        {
            long elite=r.Elites.Sum(x=>(long)x.TotalKills);
            string tag=r.Dead?"本场阵亡":r.Wounded?"本场负伤":r.First?"本场初功":"本场";
            return tag+" "+r.TotalKills+" 杀"+(r.Officers.Length>0?" · 破将 "+r.Officers.Length:"")+
                (elite>0?" · 高阶 "+elite:"")+(r.Dead && p.Compensated40?" · 已抚恤":p.Inspired40 || p.MoraleDays43(day)>0?" · 已赏":"")+
                " · "+r.Unit;
        }

        private void ShowRewards40(Person p)
        {
            if(p==null)return;
            Page40(p.Name+" · 封赏",Book.IsMartyr(p)?Herald40.Obituary(book,p):
                p.Number+"  ·  "+p.Unit+"  ·  "+Book.ComradeStatus(p),()=>{
                subject40=p;
                bool lost=Book.IsMartyr(p);
                if(lost)
                {
                    if(p.Compensated40)Row40("已发抚恤","已向家属发放 300 钱，不重复发放。");
                    else Row40("发放抚恤","抚恤家属，每名阵亡将士仅一次。",()=>AskPayment40(p,Grant40.Relief),"300 钱");
                }
                else
                {
                    if(Book.Regular40(p) || p.Exit==Commission.Granted)
                        Row40("授予军职",PersonalDutyBrief42(p),()=>PersonalDuty42(p),"任免");
                    if(p.Active)Row40("赐予装备",GearBrief40(p),()=>ShowArmory40(p),"兵甲");
                    else if(book.Gear40.Any(g=>g.Owner==p.No))Row40("名下兵甲",GearBrief40(p),()=>ShowArmory40(p),"查看");
                    if(p.MoraleDays43(day)>0)
                        Row40("士气正盛","入阵士气 +"+p.MoraleBonus43(day)+(p.Inspired40?"  ·  下次随主队出战生命上限 +1":""),null,
                            "余 "+p.MoraleDays43(day)+" 日");
                    else if(p.Inspired40)Row40("已领军赏","下次随主队出战  ·  生命上限 +1");
                    else if(Book.Regular40(p))Row40("赏赐军资","入阵士气 +3 至 +7  ·  3 至 12 日",()=>AskSilver43(p),"100 钱起");
                    var feast=book.QuoteReward40(p,Grant40.Feast);
                    if(feast!=null)Row40("设宴犒军",feast.Camp.Name+" · 主队 "+feast.People.Count+" 人，每人 20 钱。",
                        ()=>AskPayment40(p,Grant40.Feast),feast.Cost+" 钱");
                    else if(book.CorpsOf(p)!=null)Row40("设宴犒军","本营主队暂无可犒赏的普通士兵。");
                }
                string label=lost?"追授称号":"赐予称号";
                Row40(label,p.CustomTitle==""?"尚未赐号":"现称 "+p.CustomTitle+"，留空可撤号。",
                    ()=>Input40(label,p.Name+" · 留空恢复自动称号。",p.CustomTitle,8,s=>{
                        if(s!="" && book.StandardTitle50(s)){Rebuild40("此号用于部曲，请另取个人称号。");return;}
                        if(s!=p.CustomTitle)
                        {
                            p.Note(date,s==""?"撤号 · "+p.CustomTitle:(lost?"追授 · ":"赐号 · ")+s);
                            p.CustomTitle=s;
                        }
                        Refresh40(s==""?"已恢复自动称号。":"已记入军籍。");
                    }),"题名");
                Row40("全部荣誉",p.Name+" · "+p.Badges.Count+" 项",()=>FullHonors40(p),"查看");
                if(Commission.Eligible(p))Row40("册封为同伴",p.Unit+"  ·  "+p.TotalKills+" 杀",()=>{
                    if(!Commission.Selected(book,p,p.Kind)){Refresh40("此人暂不符合册封条件。");return;}
                    Visit40(p);ExecuteCommission();
                },"册封");
                if(!lost && p.Silver40+p.Feasts40>0)
                    CurrentHall.Info=p.Number+"  ·  "+p.Unit+"  ·  赏金 "+p.Silver40+" 次  ·  赴宴 "+p.Feasts40+" 次";
            });
        }
        // The selected tier is local to this confirmation. No charge on
        // changing tier or leaving the screen. The original bill is still
        // checked against the account and the roster before payment.
        private Invoice40 silver43;
        private int balance43;
        [DataSourceProperty] public bool HallSilver43 {get{return HallAsk && silver43!=null;}}
        [DataSourceProperty] public bool SilverReady43 {get{return !HallSilver43 || silver43.Cost<=balance43;}}
        [DataSourceProperty] public bool SilverSmall43 {get{return HallSilver43 && silver43.Silver==SilverGrant43.Small;}}
        [DataSourceProperty] public bool SilverMedium43 {get{return HallSilver43 && silver43.Silver==SilverGrant43.Medium;}}
        [DataSourceProperty] public bool SilverLarge43 {get{return HallSilver43 && silver43.Silver==SilverGrant43.Large;}}
        [DataSourceProperty] public string SilverSmallEffect43 {get{return SilverGrant43.Small.Effect;}}
        [DataSourceProperty] public string SilverMediumEffect43 {get{return SilverGrant43.Medium.Effect;}}
        [DataSourceProperty] public string SilverLargeEffect43 {get{return SilverGrant43.Large.Effect;}}
        public void ExecuteSilverSmall43(){ChooseSilver43(SilverGrant43.Small);}
        public void ExecuteSilverMedium43(){ChooseSilver43(SilverGrant43.Medium);}
        public void ExecuteSilverLarge43(){ChooseSilver43(SilverGrant43.Large);}
        private void ChooseSilver43(SilverGrant43 tier)
        {
            if(!HallSilver43 || hallBusy || book.Lock40 || silver43.Spent)return;
            silver43.Silver=tier;silver43.Cost=tier.Cost;
            hallTip=SilverReady43?"赏 "+tier.Cost+" 钱   ·   余 "+(balance43-tier.Cost)+" 钱   ·   下次随主队出战生命上限 +1":
                "现有 "+balance43+" 钱，尚缺 "+(tier.Cost-balance43)+" 钱。";
            Notify("SilverSmall43","SilverMedium43","SilverLarge43","SilverReady43","HallHint");
        }
        private void AskSilver43(Person p)
        {
            var bill=book.QuoteReward40(p,Grant40.Silver,SilverGrant43.Small.Cost,day);
            if(bill==null){Refresh40("名册有变，请重新核对。");return;}
            var purse=RewardPurse40();
            int balance=purse==null?-1:purse.Balance();
            if(balance<0){Refresh40("暂时无法核对军资。");return;}
            silver43=bill;balance43=balance;
            string term=p.Stationed?"    驻防中，士气自今日起计":p.Detached?"    分队随战，士气自今日起计":"";
            Confirm40("赏赐军资",p.Name+"  ·  军籍 "+p.Number+"      现有 "+balance+" 钱"+term,()=>{
                if(purse.Balance()!=balance){Refresh40("军资有变，请重新核对。");return;}
                Refresh40(book.PayReward40(bill,purse,date));
            });
            ChooseSilver43(SilverGrant43.Small);
        }
        private void AskPayment40(Person p,Grant40 kind)
        {
            var bill=book.QuoteReward40(p,kind);
            if(bill==null){Refresh40("名册有变，请重新核对。");return;}
            var purse=RewardPurse40();
            int balance=purse==null?-1:purse.Balance();
            if(balance<0){Refresh40("暂时无法核对军资。");return;}
            if(balance<bill.Cost){Refresh40("现有 "+balance+" 钱，尚缺 "+(bill.Cost-balance)+" 钱。");return;}
            string target=kind==Grant40.Feast?bill.Camp.Name+" · 主队未受鼓舞的 "+bill.People.Count+" 名普通兵":
                p.Name+" · 军籍 "+p.Number;
            Confirm40(kind==Grant40.Feast?"设宴犒军":"发放抚恤",
                target+"。共支出 "+bill.Cost+" 钱，余 "+(balance-bill.Cost)+" 钱。",()=>{
                    if(purse.Balance()!=balance){Refresh40("军资有变，请重新核对。");return;}
                    Refresh40(book.PayReward40(bill,purse,date));
                });
        }
        private void FullHonors40(Person p)
        {
            Page40(p.Name+" · 荣誉","按获得的荣誉列出，军中赐号另记，不占荣誉名额。",()=>{
                if(p.CustomTitle!="")Row40(p.CustomTitle,Book.IsMartyr(p)?"追念旧功":"军中赐号",null,"赐号");
                var honors=p.Badges;
                if(honors.Count==0)Row40("尚无荣誉","有功将随军报记入军籍。");
                foreach(var badge in honors.AsEnumerable().Reverse())
                {
                    string line=p.History.FirstOrDefault(h=>h.Contains(badge) && (h.Contains("获誉") || h.Contains("授勋")));
                    string info="载于军籍";
                    if(line!=null && line.IndexOf(" · ",StringComparison.Ordinal)>0)
                        info=line.Substring(0,line.IndexOf(" · ",StringComparison.Ordinal))+" · 军中记功";
                    Row40(badge,info,null,p.DisplayTitle==badge && p.CustomTitle==""?"现用":"已获");
                }
            });
        }
        private void Settings40()
        {
            Page40("战场与加成","",()=>{
                var modes=new[]{"关闭播报","重要军情","详细战况"};
                var notes=new[]{"静默记功，战场按 M 仍可悬赏。","战场按 M 悬赏。播报破将、军官倒下与要功。","另报高阶斩杀、将士联手与初次斩敌。"};
                for(int i=0;i<modes.Length;i++)
                {
                    int choice=i;
                    Row40(modes[i],notes[i],()=>{book.HeraldMode40=choice;Refresh40("已选择"+modes[choice]+"。");},
                        book.HeraldMode40==i?"当前":"选择");
                }
                Row40("军官护持","同队军官出阵时，所部生命上限至多加三点。",
                    ()=>{book.Training40=!book.Training40;Refresh40(book.Training40?"已开启作战加成。":"已关闭作战加成。");},
                    book.Training40?"开启":"关闭");
                Row40("所学技艺","训练永久记入军籍。此项控制实战中的个人训练增益。",
                    ()=>{book.Skills50=!book.Skills50;Refresh40("所学技艺已"+(book.Skills50?"开启":"关闭")+"。");},book.Skills50?"开启":"关闭");
                Row40("临阵指点","长官在场时，所部可获兵器、骑术、跑动或防护增益。",
                    ()=>{book.Presence50=!book.Presence50;Refresh40("临阵指点已"+(book.Presence50?"开启":"关闭")+"。");},book.Presence50?"开启":"关闭");
                Row40("将校士气","同阵军官鼓舞部属，直属长官倒下会动摇军心。",
                    ()=>{book.Morale50=!book.Morale50;Refresh40("将校士气已"+(book.Morale50?"开启":"关闭")+"。");},book.Morale50?"开启":"关闭");
                Row40("制式衣色","按各营指定的军服配色出阵，保留个人装备。",
                    ()=>{book.Uniform50=!book.Uniform50;Refresh40("制式衣色已"+(book.Uniform50?"开启":"关闭")+"。");},book.Uniform50?"开启":"关闭");
                Row40("老兵加成","每项荣誉加一点生命上限，最多五点。",
                    ()=>{book.VeteranBonus=!book.VeteranBonus;Notify("BonusLabel");Refresh40(book.VeteranBonus?"已开启老兵加成。":"已关闭老兵加成。");},
                    book.VeteranBonus?"开启":"关闭");
            });
        }
    }
}
