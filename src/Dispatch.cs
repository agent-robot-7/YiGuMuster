using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private static readonly string[] scopes={"全部","参战","初功","阵亡","负伤","推荐","随军","高阶斩杀","击败敌将"};
        // The two summary-only shortcuts do not add rows to the dropdown.
        private const int KillScope=10,LeaderScope=11;
        private string BattleFilterTitle
        {
            get{return scope==UnitScope?"兵种":scope==KillScope?"斩敌":scope==LeaderScope?"首功":scopes[scope];}
        }
        private int scope,grade55;
        [DataSourceProperty] public bool AnyWar55 {get{return grade55==0;}}
        [DataSourceProperty] public bool MajorWar55 {get{return grade55==1;}}
        [DataSourceProperty] public bool KeyWar55 {get{return grade55==2;}}
        [DataSourceProperty] public string WarCount55 {get{return groups.Count+" 场";}}
        public void ExecuteAnyWar55(){Grade55(0);}
        public void ExecuteMajorWar55(){Grade55(1);}
        public void ExecuteKeyWar55(){Grade55(2);}
        private void Grade55(int rank)
        {
            if(!InBattle || !NormalView || SortOpen || JumpOpen || Confirmable || BattleEdit43 || grade55==rank)return;
            grade55=rank;scope=0;
            FilterBattles(true);
            if(visible.Count>0)Tip((rank==0?"全部军报":rank==1?"重大战役":"关键战役")+"   "+WarCount55+"    "+DefaultTip);
        }
        private WarReport currentReport,reportBeforeMiss;
        private readonly Dictionary<int,WarRow> rows=new Dictionary<int,WarRow>();
        private bool InBattle {get{return section==10 || AwayReports;}}
        private int topScore;
        private Person ByNumber(int no){return no<1||no>book.All.Count?null:book.All[no-1];}
        private string Who(WarRow row)
        {
            var p=ByNumber(row.No);
            return p==null?"军籍 "+row.No:p.Name;
        }
        private string Outcome(WarRow r)
        {
            if(r.Dead)return r.Inferred?"推定阵亡":"阵亡";
            if(r.Wounded)return r.Inferred?"推定负伤":"负伤";
            if(r.Recommended)return "建议册封";
            if(topScore>0 && r.TotalKills==topScore)return "本场首功";
            if(r.First)return "初立战功";
            return r.Fought?"参战":r.Away?"别部随军":"随军";
        }
        internal void OpenReport(WarReport report)
        {
            currentReport=report;
            SwitchSection(10);
        }
        public void ExecuteReports(){OpenReport(null);}
        private bool RowMatches(WarReport report,WarRow r,string term)
        {
            int serial;
            if(term.StartsWith("#") && Int32.TryParse(term.Substring(1),out serial))return serial==r.No;
            var p=ByNumber(r.No);
            return Contains(r.Unit,term) || r.Elites.Any(e=>Contains(e.Name,term)) || Contains(r.OfficerLine,term) ||
                (r.Dead && Contains(LastBlow.InReport(p,report,r),term)) ||
                (p!=null && (Contains(p.Name,term)||Contains(p.Number,term)||Contains(p.DisplayTitle,term)));
        }
        private bool MatchTitle(WarReport r,string term)
        {
            int serial;
            if(term.StartsWith("#") && Int32.TryParse(term.Substring(1),out serial))return false;
            return term.Length==0 || Contains(r.Title,term) || Contains(r.Date,term) || Contains(r.Grade43,term) || Contains(r.BattleName43,term) ||
                (r.Field!=null && (Contains(r.Field.Leader,term)||Contains(r.Field.Foe,term)));
        }
        private void FilterBattles(bool preserve)
        {
            string term=search.Trim();
            // An intermediate query can match no reports. Clearing it should
            // return to the same battle, even on a later page of the index.
            var preferred=currentReport??(preserve?reportBeforeMiss:null);
            groups.Clear();groupPage=0;
            int match=-1;
            for(int i=book.Reports.Count-1;i>=0;i--)
            {
                var r=book.Reports[i];
                if((AwayReports && r.Own) || (grade55>0 && r.Rank43!=grade55))continue;
                if(!MatchTitle(r,term) && !r.Rows.Any(x=>RowMatches(r,x,term)))continue;
                if(r==preferred)match=groups.Count;
                groups.Add(BattleChoice(i,r));
            }
            if(match<0)match=0;
            groupPage=match/PageSize;
            SelectReport(groups.Count==0?-1:Int32.Parse(groups[match].Key),preserve?preferred:null);
        }
        private void SelectReport(int index,WarReport prior=null)
        {
            currentReport=index>=0?book.Reports[index]:null;
            reportBeforeMiss=currentReport==null?prior:null;
            // A deliberate battle selection starts fresh. While typing, keep
            // the roster filter, but a drilldown names a unit in one battle.
            if(prior==null || (scope==UnitScope && currentReport!=null && currentReport!=prior))scope=0;
            rows.Clear();source=new List<Person>();group=index.ToString();topScore=0;
            string term=search.Trim();
            if(currentReport!=null)
            {
                // A defeated commander can also be named in the battle title.
                // Keep the matching soldiers visible instead of the whole army.
                bool match=MatchTitle(currentReport,term) && (term.Length==0 ||
                    !currentReport.Rows.Any(r=>r.Officers.Any(n=>Contains(n,term))));
                foreach(var r in currentReport.Rows)
                {
                    Person p=ByNumber(r.No);
                    if(p==null || rows.ContainsKey(r.No))continue;
                    rows.Add(r.No,r);
                    topScore=Math.Max(topScore,r.TotalKills);
                    if(match||RowMatches(currentReport,r,term))source.Add(p);
                }
            }
            ShowGroups(); SortPeople(); ShowBrief(); BattleListHint();
        }
        private string BattleEmptyHint
        {
            get
            {
                bool searching=search.Trim().Length>0;
                if(currentReport==null)return searching?"未找到匹配的军报，请清空搜索或切换分类。":grade55==2?"暂无关键战役。打开军报，点右上定级处可改为关键战役。":grade55==1?"暂无重大战役。双方合计超过 "+WarReport.MajorTotal43+" 人且敌军超过 "+WarReport.MajorEnemy43+" 人时自动列为重大。":"尚无军报。";
                if(scope==3 && !rows.Values.Any(r=>r.Dead))
                    return currentReport.Dead==0?"本场无人阵亡。":"本场阵亡 "+currentReport.Dead+" 人，暂无可核对的个人军籍。";
                if(scope==4 && !rows.Values.Any(r=>r.Wounded))
                    return currentReport.Wounded==0?"本场无人负伤。":"本场负伤 "+currentReport.Wounded+" 人，暂无可核对的个人军籍。";
                if((scope==KillScope || scope==LeaderScope) && topScore==0)return "本场在册将士暂无斩获。";
                if(scope==7 && !currentReport.EliteKnown)return "旧军报未记高阶斩杀。";
                if(scope==0)return "本场暂无可核对的个人军籍。";
                var label=scope==UnitScope?Clip(selectedUnit,12):BattleFilterTitle;
                return searching?"本场「"+label+"」中无人符合搜索条件，请清空搜索或改选「全部」。":
                    "本场暂无「"+label+"」记录，可切换至「全部」。";
            }
        }
        private void BattleListHint()
        {
            Tip(visible.Count==0?BattleEmptyHint:scope!=0 || search.Trim().Length!=0?
                "军报摘要统计全场战果":DefaultTip);
        }
        private void ShowBattleScope(int filter)
        {
            if(!Brief)return;
            // Figures describe the full battle. Keep the summary available for
            // comparing several lists without having to reopen it each time.
            if(search.Length!=0)SearchText="";
            scope=filter;
            SortPeople();ShowBrief();BattleListHint();
        }
        private bool InScope(WarRow row)
        {
            switch(scope)
            {
                case 1:return row.Fought;
                case 2:return row.First;
                case 3:return row.Dead;
                case 4:return row.Wounded;
                case 5:return row.Recommended;
                case 6:return !row.Fought;
                case 7:return row.Elites.Count!=0;
                case 8:return row.Officers.Length!=0;
                case UnitScope:return TroopLabel(row)==selectedUnit;
                case KillScope:return row.TotalKills>0;
                case LeaderScope:return topScore>0 && row.TotalKills==topScore;
                default:return true;
            }
        }
        private IEnumerable<Person> SortBattle(IEnumerable<Person> people)
        {
            return people.Where(p=>InScope(rows[p.No]))
                .OrderByDescending(p=>scope==8?rows[p.No].Officers.Length:scope==7?rows[p.No].Elites.Sum(e=>(long)e.TotalKills):rows[p.No].TotalKills)
                .ThenBy(p=>p.No);
        }
        private string Names(IEnumerable<WarRow> items)
        {
            var list=items.OrderByDescending(r=>r.TotalKills).ThenBy(r=>r.No).ToList();
            if(list.Count==0)return "无";
            return Clip(String.Join("、",list.Take(2).Select(Who)),12)+(list.Count>2?" 等 "+list.Count+" 人":"");
        }
        private void ShowBrief()
        {
            var r=currentReport;
            if(r==null)
            {
                OpenDetail(1,AwayReports?"别部军报":"战后军报","报",new[]{search.Trim().Length>0?"未找到匹配的军报。请清空搜索重试。":
                    grade55>0?BattleEmptyHint:AwayReports?"尚无别部战报。":
                    "还没有战报。\n\n新版启用后的交战会按场次登记。\n过往战斗仍可在士兵履历里查看。\n\n在「全军统计」可关闭战后自动弹出。"});
                return;
            }
            int fought=rows.Values.Count(t=>t.Fought);
            string best=topScore==0?"暂无斩获":Names(rows.Values.Where(t=>t.TotalKills==topScore))+"  "+topScore+" 杀";
            var fallen=rows.Values.Where(t=>t.Dead).OrderByDescending(t=>Math.Max(0,r.Day-ByNumber(t.No).JoinedDay)).ThenBy(t=>t.No).FirstOrDefault();
            string loss=fallen==null?(r.Dead==0?"本场无人阵亡":"无个人记录"):Who(fallen)+"  ·  在册 "+Math.Max(0,r.Day-ByNumber(fallen.No).JoinedDay)+" 天"+(fallen.Inferred?"（推定）":"");
            if(fallen!=null)
            {
                Person veteran=ByNumber(fallen.No);
                if(fallen.Officers.Length>0)
                    loss+="\n"+Clip(fallen.OfficerLine,13)+(fallen.TotalKills>0?" · "+fallen.TotalKills+" 杀":"");
                else if(fallen.TotalKills>0)
                {
                    long elite=fallen.Elites.Sum(e=>(long)e.TotalKills);
                    loss+="\n本场斩敌 "+fallen.TotalKills+" 人"+(elite>0?"  ·  高阶 "+elite+" 人":"")+
                        (fallen.TotalKills==topScore?"  ·  本场首功":fallen.First?"  ·  初立战功":"");
                }
                else if(Book.IsMartyr(veteran))
                    loss+="\n参战 "+veteran.CombatCount+" 场  ·  累计 "+veteran.TotalKills+" 杀";
            }
            SetBattleFigures(r,fought,best,loss);
            PrepareHeadline(r);
            OpenDetail(1,r.Own?"主队战报":"别部战报","报",new[]{
                r.Date+"\n"+Clip(r.Title,48)+"\n"+
                "名册参战  "+fought+" 人    随军  "+(rows.Count-fought)+" 人\n"+
                (r.Own?"主队":"在册")+"阵亡  "+r.Dead+" 人    负伤  "+r.Wounded+" 人\n"+
                "本场斩敌  "+rows.Values.Sum(t=>(long)t.TotalKills)+" 人\n"+
                EliteLine(r)+"\n\n"+
                "本场首功    "+best+"\n"+
                "初立战功    "+Names(rows.Values.Where(t=>t.First))+"\n"+
                "阵亡将士    "+loss+"\n"+
                "建议册封    "+Names(rows.Values.Where(t=>t.Recommended))+"\n"+
                (r.Own?"主队伤亡含英雄。名册仅列已匹配人员。":"别部只统计名册中可核实的将士。")});
        }
        public void ExecuteLeader()
        {
            if(!Brief || topScore<=0){Tip("本场暂无斩获。");return;}
            var leader=rows.Values.Where(t=>t.TotalKills==topScore).OrderBy(t=>t.No).First();
            if(!source.Any(p=>p.No==leader.No))SearchText="";
            var choice=ByNumber(leader.No);
            scope=0;SortPeople();
            int index=visible.IndexOf(choice);
            if(index>=0){soldierPage=index/PageSize;ShowPeople(index%PageSize);}
            Tip("本场首功  ·  "+Who(leader)+"  ·  斩敌 "+topScore+" 人");
        }
        [DataSourceProperty] public string FallenAction {get{return scope==3?"全部将士":"阵亡名单";}}
        public void ExecuteBattleFallen()
        {
            if(!Brief || currentReport==null)return;
            bool reset=scope==3;
            // FilterBattles keeps the selected report when clearing a name or battle search.
            if(search.Length>0)SearchText="";
            scope=reset?0:3;
            SortPeople();
            if(reset){ShowBrief();Tip("已显示本场全部将士。");return;}
            if(visible.Count==0){ShowBrief();Tip(EmptyHint);return;}
            Tip("本场阵亡名册 "+visible.Count+" 人");
        }
        public void ExecuteRecommended()
        {
            if(!Brief)return;
            if(search.Length>0)SearchText="";
            scope=5;SortPeople();
            if(visible.Count==0){ShowBrief();Tip("连续三次实际参战，每场斩敌超过 10 人即可获推荐。");return;}
            Tip("推荐不设册封限制，仍需当前健康且在主队。");
        }
        public void ExecuteStats()
        {
            years.Clear();
            var own=book.Reports.Where(r=>r.Own).ToList();
            var byYear=own.GroupBy(r=>r.Year).OrderByDescending(g=>g.Key).Select(g=>new{
                Year=g.Key,Total=g.Count(),Dead=g.Sum(r=>(long)r.Dead),Hurt=g.Sum(r=>(long)r.Wounded)}).ToList();
            long scale=byYear.Count==0?1:Math.Max(1,byYear.Max(g=>Math.Max(g.Dead,g.Hurt)));
            foreach(var y in byYear)
            {
                var item=new RosterChoiceVM("",y.Year==0?"未记年":y.Year+" 年",false,t=>{},y.Total+" 战","","",y.Hurt.ToString(),y.Dead.ToString());
                item.FatalWidth=200f*y.Dead/scale;
                item.InjuryWidth=200f*y.Hurt/scale;
                years.Add(item);
            }
            int count=book.All.Count;
            string intro="主队在册  "+book.All.Count(p=>p.Active)+"    健康  "+book.All.Count(p=>p.Active&&!p.Wounded)+
                "    驻军  "+book.All.Count(p=>p.Stationed)+"\n累计登记  "+count+"    已册封  "+book.All.Count(p=>p.Exit==Commission.Granted)+
                "    获誉  "+book.All.Count(p=>p.Honors.Length>0)+"\n全册累计斩敌  "+book.All.Sum(p=>(long)p.TotalKills)+
                " 人\n主队 "+own.Count+" 战    阵亡 "+own.Sum(r=>(long)r.Dead)+
                "    负伤 "+own.Sum(r=>(long)r.Wounded)+" 人次\n"+
                (book.Reports.Any(r=>r.EliteKnown) || book.All.Any(p=>p.Elites.Count>0)?
                    "全册高阶斩杀  "+book.All.Sum(p=>p.Elites.Sum(e=>(long)e.TotalKills))+" 人":"全册高阶斩杀    暂无记录");
            SetArmyFigures(own);
            intro+="\n"+ArmyColumns;
            OpenDetail(5,"全军统计","统",Enumerable.Repeat(intro,Math.Max(1,(years.Count+3)/4)));
            AnnualRows();Tip("");
        }
        private void AnnualRows()
        {
            Annual.Clear();
            foreach(var row in years.Skip(4*detailPage).Take(4))Annual.Add(row);
        }
        private IEnumerable<string> CareerPages(Person p)
        {
            string titles=p.Honors;
            yield return (p.CustomTitle.Length==0?"":"赐号    "+p.CustomTitle+"\n")+"荣誉    "+(titles.Length==0?"尚未获得":titles)+"\n"+
                "实际参战  "+p.CombatCount+"    守城  "+p.Defenses+"\n单场最高  "+p.Peak+" 杀    累计负伤  "+p.Wounds+" 次\n"+
                "连续超过 10 杀  "+p.Streak+" 场\n累计斩敌  "+p.TotalKills+" 人\n"+
                "其中高阶  "+p.Elites.Sum(e=>(long)e.TotalKills)+" 人\n"+
                "备注    "+(String.IsNullOrEmpty(p.Memo)?"尚未填写":p.Memo)+"\n下一页可查晋升路线和授勋条件。";
            var list=new List<string>{"初录  "+p.Initial};
            foreach(var h in p.History)if(h.Contains(" · 晋升 · "))list.Add(h);
            list.Add((p.Exit==Commission.Granted?"册封前  ":"当前  ")+p.Unit);
            var hints=PromotionHint55(p);
            list.InsertRange(0,hints);
            foreach(var page in Pages(hints.Count==0?"已走过的晋升路线":"晋升路线",list))yield return page;
            var paths=UpgradePaths(p);
            foreach(var page in Pages("兵种可选路线  ·  "+p.Unit,paths))yield return page;
            yield return "授勋条件  ·  上卷\n\n初露锋芒    累计 10 杀\n百人斩         累计 100 杀\n千人斩         累计 1,000 杀\n陷阵先锋    单场 15 杀\n百战老卒    实际参战 100 场\n铁壁卫士    实际守城 10 场\n九死一生    累计负伤 10 次\n开国元勋    主角立国时仍在册\n\n老兵加成可在全军统计中开启。\n每项荣誉加 1 点生命上限，最多 5 点。";
            yield return "授勋条件  ·  下卷\n\n沙场健卒    实际参战 10 场\n浴血老兵    参战 30 场且负伤 3 次\n孤城磐石    实际守城 30 场\n万夫莫敌    单场 30 杀\n初破强敌    斩杀高阶兵 1 人\n摧锋锐士    斩杀高阶兵 10 人\n精锐克星    斩杀高阶兵 50 人\n破军骁将    斩杀 5 种不同高阶兵\n折将先锋    首次击倒或击杀敌将\n\n高阶指 6 阶及以上的普通敌兵。\n自定义称号只作展示。";
        }
        private static IEnumerable<string> Pages(string heading,List<string> lines)
        {
            string page=heading+"\n";int used=0,limit=11-heading.Count(c=>c=='\n');
            foreach(string s in lines)
            {
                int n=1+s.Length/22;
                if(used+n>limit && used>0){yield return page;page=heading+"（续）\n";used=0;}
                page+="\n"+s;used+=n;
            }
            yield return page;
        }
        private List<string> PromotionHint55(Person p)
        {
            try
            {
                return book.PromotionGuide55(p,new UpgradeTree55(),id=>TroopName(CharacterObject.Find(id)));
            }
            catch(Exception){return new List<string>();}
        }
        private static List<string> UpgradePaths(Person person)
        {
            var paths=new List<string>();
            try
            {
                var troop=CharacterObject.Find(person.Kind);
                if(troop!=null)
                {
                    paths=AllRoutes(troop,CharacterObject.All);
                }
            }
            catch{paths.Clear();}
            if(paths.Count==0)paths.Add("无法读取该兵种的晋升树。");
            paths.Add("晋升尚需满足阅历、钱粮、马匹等条件。");
            return paths;
        }
        internal static List<string> AllRoutes(CharacterObject troop,IEnumerable<CharacterObject> all)
        {
            var parents=new Dictionary<CharacterObject,List<CharacterObject>>();
            if(all!=null)
                foreach(var unit in all)
                {
                    if(unit==null || unit.IsHero || unit.UpgradeTargets==null)continue;
                    foreach(var target in unit.UpgradeTargets)
                    {
                        if(target==null || unit==target)continue;
                        List<CharacterObject> entries;
                        if(!parents.TryGetValue(target,out entries))
                            parents.Add(target,entries=new List<CharacterObject>());
                        if(!entries.Contains(unit))entries.Add(unit);
                    }
                }
            var paths=new List<string>();
            Branch(troop,new HashSet<CharacterObject>(),"",paths);
            if(paths.Count==1 && !paths[0].Contains(" → "))paths[0]+="（无后续分支）";
            if(parents.ContainsKey(troop))
            {
                paths.Add("可晋升为此兵种的前置路线");
                Predecessors(troop,parents,new HashSet<CharacterObject>(),"",paths);
            }
            return paths;
        }
        private static string TroopName(CharacterObject unit)
        {
            string label=Intake.Text(unit.Name);
            return label.Length>0?label:unit.StringId;
        }
        private static void Predecessors(CharacterObject unit,Dictionary<CharacterObject,List<CharacterObject>> parents,
            HashSet<CharacterObject> seen,string path,List<string> output)
        {
            if(!seen.Add(unit))return;
            path=TroopName(unit)+(path.Length>0?" → ":"")+path;
            List<CharacterObject> entries;
            if(parents.TryGetValue(unit,out entries))
                foreach(var earlier in entries)Predecessors(earlier,parents,seen,path,output);
            else output.Add(path);
            seen.Remove(unit);
        }
        private static void Branch(CharacterObject unit,HashSet<CharacterObject> visited,string path,List<string> output)
        {
            if(unit==null || !visited.Add(unit))return;
            path+=(path.Length>0?" → ":"")+TroopName(unit);
            int before=output.Count;
            if(unit.UpgradeTargets!=null)
                foreach(var next in unit.UpgradeTargets)Branch(next,visited,path,output);
            if(before==output.Count)output.Add(path);
            visited.Remove(unit);
        }
        public void ExecuteHonors()
        {
            if(!HaveCard)return;
            var p=Card.Person;
            OpenDetail(2,p.Name+" · 荣誉与晋升","勋",CareerPages(p));
            Tip(p.Exit==Commission.Granted?"同伴沿用原军籍，荣誉继续累计。老兵生命加成仅适用于普通兵。":
                "当前老兵加成"+(book.VeteranBonus?"已开启  ·  该兵生命上限 +"+MusterBehavior.Bonus(p):"关闭  ·  在全军统计中设置"));
        }
    }
}
