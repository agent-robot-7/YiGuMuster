using System;
using System.Collections.Generic;
using System.Linq;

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
                Rebuild40(fallenOnly?"本场没有在册将士阵亡。":"本场尚无可核对的个人军籍。");return;
            }
            var rows=records.ToDictionary(r=>r.No);
            PickBattle41((fallenOnly?"本场阵亡":"本场论功行赏")+" · "+report.Title,records.Select(r=>book.All[r.No-1]),p=>{
                if(!HallBrowse || book.Lock40)return;
                if(!book.Reports.Contains(report) || !report.Rows.Contains(rows[p.No]))
                {Rebuild40("军报有变，请重新核对。");return;}
                ShowRewards40(p);
            },"前往封赏",p=>RewardNote41(p,rows[p.No]),rows);
        }
        private static string RewardNote41(Person p,WarRow r)
        {
            long elite=r.Elites.Sum(x=>(long)x.TotalKills);
            string tag=r.Dead?"本场阵亡":r.Wounded?"本场负伤":r.First?"本场初功":"本场";
            return tag+" "+r.TotalKills+" 杀"+(r.Officers.Length>0?" · 破将 "+r.Officers.Length:"")+
                (elite>0?" · 高阶 "+elite:"")+(r.Dead && p.Compensated40?" · 已抚恤":p.Inspired40?" · 已赏":"")+
                " · "+r.Unit;
        }

        private void ShowRewards40(Person p)
        {
            if(p==null)return;
            Page40(p.Name+" · 封赏",Book.IsMartyr(p)?Herald40.Obituary(book,p):
                "赏金和设宴鼓舞一战，不叠加。你亲自参战且主队士兵上场、军籍相符才生效。",()=>{
                subject40=p;
                bool lost=Book.IsMartyr(p);
                Row40("查看军籍",p.Number+" · "+p.Name+" · "+p.Unit+" · "+Book.ComradeStatus(p),()=>Visit40(p),"军籍");
                if(lost)
                {
                    if(p.Compensated40)Row40("已发抚恤","已向家属发放 300 钱，不重复发放。");
                    else Row40("发放抚恤","抚恤家属，每名阵亡将士仅一次。",()=>AskPayment40(p,Grant40.Relief),"300 钱");
                }
                else
                {
                    if(p.Inspired40)Row40("士气正盛","下次随主队上场获益后消耗，自动战斗保留。");
                    else if(Book.Regular40(p))Row40("赏赐军资","下次参战生命上限加一点。",()=>AskPayment40(p,Grant40.Silver),"100 钱");
                    var feast=book.QuoteReward40(p,Grant40.Feast);
                    if(feast!=null)Row40("设宴犒军",feast.Camp.Name+" · 主队 "+feast.People.Count+" 人，每人 20 钱。",
                        ()=>AskPayment40(p,Grant40.Feast),feast.Cost+" 钱");
                    else if(book.CorpsOf(p)!=null)Row40("设宴犒军","本营主队暂无可犒赏的普通士兵。");
                }
                string label=lost?"追授称号":"赐予称号";
                Row40(label,p.CustomTitle==""?"最多八字，保留既有荣誉。":"现称 "+p.CustomTitle+"，留空可撤号。",
                    ()=>Input40(label,p.Name+" · 留空恢复自动称号。",p.CustomTitle,8,s=>{
                        if(s!=p.CustomTitle)
                        {
                            p.Note(date,s==""?"撤号 · "+p.CustomTitle:(lost?"追授 · ":"赐号 · ")+s);
                            p.CustomTitle=s;
                        }
                        Refresh40(s==""?"已恢复自动称号。":"已记入军籍。");
                    }),"题名");
                Row40("全部荣誉",p.Name+" · "+p.Badges.Count+" 项，含历任军职及师承所得荣誉。",()=>FullHonors40(p),"查看");
                if(Commission.Eligible(p))Row40("册封为同伴","转到兵员册封，仍须在原界面确认。",()=>{
                    if(!Commission.Selected(book,p,p.Kind)){Refresh40("此人暂不符合册封条件。");return;}
                    Visit40(p);ExecuteCommission();
                },"册封");
                if(p.Silver40+p.Feasts40>0)Row40("历次犒赏","赏金 "+p.Silver40+" 次 · 赴宴 "+p.Feasts40+" 次");
            });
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
            Confirm40(kind==Grant40.Feast?"设宴犒军":kind==Grant40.Relief?"发放抚恤":"赏赐军资",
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
            Page40("战场与加成","点击选择播报范围。战斗加成仅适用于亲自进场、能核对军籍的将士。",()=>{
                var modes=new[]{"关闭播报","重要军情","详细战况"};
                var notes=new[]{"静默记录，不显示战场消息。","击败敌将、军官倒下与重要战功。","另报高阶斩杀、师徒联手与初次斩敌。"};
                for(int i=0;i<modes.Length;i++)
                {
                    int choice=i;
                    Row40(modes[i],notes[i],()=>{book.HeraldMode40=choice;Refresh40("已选择"+modes[choice]+"。");},
                        book.HeraldMode40==i?"当前":"选择");
                }
                Row40("军官与师承加成","合计至多五点生命，不影响任职、拜师与战绩记录。",
                    ()=>{book.Training40=!book.Training40;Refresh40(book.Training40?"已开启作战加成。":"已关闭作战加成。");},
                    book.Training40?"开启":"关闭");
                Row40("老兵加成","每项荣誉加一点生命上限，最多五点。",
                    ()=>{book.VeteranBonus=!book.VeteranBonus;Notify("BonusLabel");Refresh40(book.VeteranBonus?"已开启老兵加成。":"已关闭老兵加成。");},
                    book.VeteranBonus?"开启":"关闭");
            });
        }
    }
}
