using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private static List<EliteKill> Totals(IEnumerable<EliteKill> entries)
        {
            return entries.GroupBy(e=>new {e.Id,e.Tier}).Select(g=>new EliteKill{
                Id=g.Key.Id,Tier=g.Key.Tier,Name=g.Last().Name,Kills=g.Sum(e=>e.Kills),Estimated=g.Sum(e=>e.Estimated)
            }).OrderByDescending(e=>e.TotalKills).ThenByDescending(e=>e.Tier).ThenBy(e=>e.Id).ToList();
        }
        private static string EliteLine(WarReport battle)
        {
            if(!battle.EliteKnown)return "高阶斩杀    未记录（旧军报）";
            var troops=Totals(battle.Rows.SelectMany(r=>r.Elites));
            string result="高阶斩杀  "+troops.Sum(e=>(long)e.TotalKills);
            if(troops.Count==0)return result;
            var names=String.Join("、",troops.Select(e=>e.Name+"×"+e.TotalKills));
            return result+"\n"+Clip(names,24);
        }
        private static string Enemy(EliteKill e)
        {
            return e.Tier+" 阶   "+e.Name+"   × "+e.TotalKills;
        }
        private IEnumerable<string> ElitePages(IEnumerable<EliteKill> entries,string caption)
        {
            var items=Totals(entries);
            string total="斩杀 "+items.Sum(e=>(long)e.TotalKills)+"   共 "+items.Count+" 种";
            var lines=items.Select(e=>new LootRow{Troop=e}).ToList();
            foreach(var page in PrintMerits(caption,total,lines))yield return page;
        }
        private IEnumerable<string> BattleMerits(WarReport r)
        {
            if(!r.EliteKnown){yield return r.Date+"\n"+r.Title+"\n\n旧军报未记录被击杀者的兵种和等阶。";yield break;}
            foreach(var page in ElitePages(r.Rows.SelectMany(t=>t.Elites),r.Date+" · 6 阶及以上"))yield return page;
            var lines=new List<LootRow>();
            foreach(var row in r.Rows.Where(t=>t.Elites.Count!=0).OrderByDescending(t=>t.Elites.Sum(e=>(long)e.TotalKills)))
                foreach(var e in row.Elites)lines.Add(new LootRow{Troop=e,Soldier=Who(row)});
            if(lines.Count>0)foreach(var page in PrintMerits("本场斩获 · 按士兵",r.Date,lines))yield return page;
        }
        public void ExecuteBattleElite()
        {
            if(!Brief)return;
            OpenDetail(8,"本场高阶斩杀","锐",BattleMerits(currentReport));
            Tip("仅计 6 阶及以上普通敌兵。翻页查看个人明细，搜索兵种可查相关军报。");
        }
        public void ExecuteArmyElite()
        {
            OpenDetail(9,"全军高阶斩杀","锐",ElitePages(book.All.SelectMany(p=>p.Elites),"全体军籍 · 6 阶及以上"));
            Tip("累计含已离队和册封者在内的全册战果，旧军报不追补。");
        }
        private IEnumerable<string> PersonalMerits(Person p)
        {
            foreach(var page in ElitePages(p.Elites,p.Name+" · 6 阶及以上"))yield return page;
            if(p.Elites.Count==0)yield break;
            foreach(var battle in book.Reports.AsEnumerable().Reverse())
            {
                if(!battle.EliteKnown)continue;
                var row=battle.Rows.FirstOrDefault(t=>t.No==p.No);
                if(row==null || row.Elites.Count==0)continue;
                foreach(var page in ElitePages(row.Elites,battle.Date+"\n"+Clip(battle.Title,24)))yield return page;
            }
        }
        public void ExecutePersonalElite()
        {
            if(!ShowCard && !Dossier)return;
            OpenDetail(10,Card.Person.Name+" · 高阶斩杀","锐",PersonalMerits(Card.Person));
            Tip("首页为累计战果，翻页可查每场斩获。部分旧军报未记兵种明细。");
        }
    }
}
