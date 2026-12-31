using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Display data lives only for the lifetime of the Gauntlet movie.
    public sealed partial class RosterVM
    {
        internal const int WindowWidth=1800,WindowHeight=996;
        [DataSourceProperty] public bool PlainArt {get;internal set;}
        [DataSourceProperty] public string BookTitle {get{return Caption.Replace(" ","");}}
        [DataSourceProperty] public string Commander {get{return Clip(owner,7)+"所部";}}
        [DataSourceProperty] public bool ReadingReports {get{return InBattle && !Stats;}}
        [DataSourceProperty] public bool FavoriteList {get{return section==8;}}
        [DataSourceProperty] public bool OrdersList {get{return section==11;}}
        [DataSourceProperty] public bool TeamList {get{return section==9;}}
        [DataSourceProperty] public bool BatchPicking {get{return RecallTools?recallPicking:batch;}}
        [DataSourceProperty] public bool TeamTools {get{return !RecallTools && (batch || section==9);}}
        [DataSourceProperty] public bool HasSearch {get{return !String.IsNullOrEmpty(search);}}
        [DataSourceProperty] public bool GroupPaged {get{return !RoleList && groups.Count>PageSize;}}
        [DataSourceProperty] public string ColumnName {get{return InBattle?"军报":GroupCaption;}}
        [DataSourceProperty] public string ColumnCount {get{return InBattle?groups.Count+" 场":(groups.Count-1)+(GroupColumn?" 支":GroupPosting?" 组":ByPost?" 处":GroupName?" 种":" 类");}}
        [DataSourceProperty] public bool PeoplePaged {get{return HaveNext || HavePrevious;}}
        [DataSourceProperty] public bool IsMarked {get{return ShowCard && Card.Person.Favorite;}}
        [DataSourceProperty] public bool IsChosen {get{return ShowCard && !Card.Person.Detached && Card.Person.Squad;}}
        [DataSourceProperty] public bool NoRecordAction {get{return ShowCard && !CanOpenRecord;}}
        [DataSourceProperty] public bool ChartOne {get{return chartMode==0;}}
        [DataSourceProperty] public bool ChartTwo {get{return chartMode==1;}}
        [DataSourceProperty] public bool ChartThree {get{return chartMode==2;}}
        [DataSourceProperty] public bool ChartFour {get{return chartMode==3;}}
        [DataSourceProperty] public bool HonorsFront {get{return detail==2 && detailPage==0 && HaveCard;}}
        [DataSourceProperty] public bool BookText {get{return TextPanel && !KillPage && !FieldPage && !OfficerPage && !MarchSheet && !RecallSheet && !Brief && !Stats && !HonorsFront && !EnemyTable;}}
        [DataSourceProperty] public bool HasAnnual {get{return years.Count!=0;}}
        [DataSourceProperty] public bool EmptyAnnual {get{return years.Count==0;}}
        [DataSourceProperty] public string SummaryDate {get;private set;}
        [DataSourceProperty] public string SummaryPlace {get;private set;}
        [DataSourceProperty] public string SummaryResult {get;private set;}
        [DataSourceProperty] public string SummaryTroops {get;private set;}
        [DataSourceProperty] public string SummaryScope {get;private set;}
        [DataSourceProperty] public bool Victory {get{return SummaryResult=="胜利" || SummaryResult=="敌军撤退";}}
        [DataSourceProperty] public bool OtherResult {get{return !Victory;}}
        [DataSourceProperty] public string ArmyKills {get;private set;}
        [DataSourceProperty] public string ArmyElite {get;private set;}
        [DataSourceProperty] public string ArmyLosses {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> BattleFigures {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> BattleCitations {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> ArmyFigures {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> EnemyRows {get;private set;}
        [DataSourceProperty] public bool EnemyTable {get;private set;}
        [DataSourceProperty] public string EnemyHeading {get;private set;}
        [DataSourceProperty] public string EnemyTotal {get;private set;}
        [DataSourceProperty] public string EnemyKind {get;private set;}
        private void StartFolio()
        {
            BattleFigures=new MBBindingList<RosterChoiceVM>();
            BattleCitations=new MBBindingList<RosterChoiceVM>();
            ArmyFigures=new MBBindingList<RosterChoiceVM>();
            EnemyRows=new MBBindingList<RosterChoiceVM>();
            SummaryDate=SummaryPlace=SummaryResult=SummaryTroops=SummaryScope=ArmyKills=ArmyElite=ArmyLosses=ArmyColumns="";
            EnemyHeading=EnemyTotal=EnemyKind="";
        }
        private void UpdateFolio()
        {
            BindEnemyPage();
            UpdateOfficers();
            BindKills();
            BindField();
            Notify("CanFriendBack","FriendBackLabel","BookTitle","ReadingReports","FavoriteList","OrdersList","TeamList","BatchPicking","TeamTools","ShowTeamButton",
                "IsMarked","IsChosen","NoRecordAction","HonorsFront","BookText","HasSearch");
        }
        private static RosterChoiceVM Figure(string title,object value,string minor="",string extra="")
        {return new RosterChoiceVM("",title,false,null,minor,"","",extra,value.ToString());}
        private RosterChoiceVM BattleFigure(int filter,string title,object value,string minor="")
        {
            return new RosterChoiceVM("",title,false,row=>{
                if(BattleFigures.Contains(row) || BattleCitations.Contains(row))ShowBattleScope(filter);
            },minor,"","","",value.ToString());
        }
        private void SetBattleFigures(WarReport r,int fought,string leader,string loss)
        {
            string[] parts=r.Title.Split(new[]{" · "},StringSplitOptions.RemoveEmptyEntries);
            int resultIndex=parts.Length-1;
            if(resultIndex>=0 && (parts[resultIndex]=="自动战斗" || parts[resultIndex]=="实战兼自动"))resultIndex--;
            string last=resultIndex<0?"":parts[resultIndex];
            bool hasResult=new[]{"胜利","战败","我方撤退","敌军撤退","守军后撤","胜负未明"}.Contains(last);
            SummaryDate=r.Date;
            SummaryPlace=Clip(hasResult && parts.Length>1?String.Join(" · ",parts.Where((value,index)=>index!=resultIndex)):r.Title,46);
            SummaryResult=hasResult?last:"未记";
            SummaryScope=r.Own?"主队伤亡含英雄，参战人数只计在册将士。":"别部军报只计能与军籍核对的将士。";
            int wins=r.Rows.Sum(x=>x.Officers.Length);
            OfficerButton=wins==0?"":"击败敌将 "+wins;
            var kills=Totals(r.Rows.SelectMany(row=>row.Elites));
            SummaryTroops=!r.EliteKnown?"旧军报未记敌军兵种。":kills.Count==0?"本场未斩杀六阶及以上敌兵。":
                Clip(String.Join("、",kills.Select(e=>e.Name+"×"+e.TotalKills)),30);
            BattleFigures.Clear();
            BattleFigures.Add(BattleFigure(1,"参战",fought));
            BattleFigures.Add(BattleFigure(6,"随军",rows.Count-fought));
            BattleFigures.Add(BattleFigure(3,"阵亡",r.Dead));
            BattleFigures.Add(BattleFigure(4,"负伤",r.Wounded));
            BattleFigures.Add(BattleFigure(KillScope,"斩敌",rows.Values.Sum(x=>(long)x.TotalKills)));
            BattleFigures.Add(BattleFigure(7,"高阶",r.EliteKnown?kills.Sum(x=>(long)x.TotalKills).ToString():"未记"));
            BattleCitations.Clear();
            var lines=loss.Split('\n');
            BattleCitations.Add(BattleFigure(LeaderScope,"本场首功",leader));
            BattleCitations.Add(BattleFigure(2,"初立战功",Names(rows.Values.Where(t=>t.First))));
            BattleCitations.Add(BattleFigure(3,"阵亡将士",lines[0],lines.Length>1?lines[1].Trim():""));
            BattleCitations.Add(BattleFigure(5,"建议册封",Names(rows.Values.Where(t=>t.Recommended))));
            Notify("SummaryDate","SummaryPlace","SummaryResult","SummaryScope","SummaryTroops","Victory","OtherResult");
        }
        private void SetArmyFigures(IList<WarReport> own)
        {
            var people=book.All;
            ArmyFigures.Clear();
            ArmyFigures.Add(Figure("主队在册",people.Count(p=>p.Active)));
            ArmyFigures.Add(Figure("健康",people.Count(p=>p.Active&&!p.Wounded)));
            ArmyFigures.Add(Figure("驻军",people.Count(p=>p.Stationed)));
            ArmyFigures.Add(Figure("累计登记",people.Count));
            ArmyFigures.Add(Figure("已册封",people.Count(p=>p.Exit==Commission.Granted)));
            ArmyFigures.Add(Figure("获誉",people.Count(p=>p.Honors.Length>0)));
            ArmyKills=people.Sum(p=>(long)p.TotalKills).ToString();
            ArmyElite=book.Reports.Any(r=>r.EliteKnown) || people.Any(p=>p.Elites.Count>0)?
                people.Sum(p=>(long)p.EliteTotal).ToString():"未记";
            ArmyLosses=String.Format("主队 {0} 战    阵亡 {1} 人    负伤 {2} 人次",own.Count,
                own.Sum(r=>(long)r.Dead),own.Sum(r=>(long)r.Wounded));
            var detached=people.Where(p=>p.Detached).ToList();
            ArmyColumns=String.Format("分队 {0} 支    在册 {1} 人    负伤 {2} 人    别部军报 {3} 场",
                detached.Select(p=>p.ColumnId).Distinct().Count(),detached.Count,detached.Count(p=>p.Wounded),book.Reports.Count-own.Count);
            Notify("ArmyKills","ArmyElite","ArmyLosses","ArmyColumns","HasAnnual","EmptyAnnual");
        }
    }

    public sealed partial class RosterChoiceVM
    {
        [DataSourceProperty] public bool Dated {get{return Title.Length>0;}}
        [DataSourceProperty] public bool Undated {get{return Title.Length==0;}}
        [DataSourceProperty] public string HistoryLine {get;internal set;}
        [DataSourceProperty] public int HistorySize {get;internal set;}
        [DataSourceProperty] public bool HasSubline {get{return !String.IsNullOrWhiteSpace(Subtitle);}}
        [DataSourceProperty] public bool OneLine {get{return !HasSubline;}}
        [DataSourceProperty] public string CompactMark {get{return Mark.Length>4?"卷":Mark;}}
        [DataSourceProperty] public int MarkSize {get{return CompactMark.Length<=1?32:CompactMark.Length==2?26:19;}}
        [DataSourceProperty] public int RowSize {get{return Title.Length<=10?23:Title.Length<=12?20:18;}}
        [DataSourceProperty] public int ValueSize {get{return Count.Length<6?32:Count.Length<9?23:18;}}
        [DataSourceProperty] public int ListValueSize {get{return Count.Length<=6?24:Count.Length<=8?21:18;}}
        [DataSourceProperty] public int CommanderSize {get{return NameLine.Length<6?25:22;}}
        [DataSourceProperty] public string GroupLine {get{return Subtitle.EndsWith("   ·   负伤 0",StringComparison.Ordinal)?
            Subtitle.Substring(0,Subtitle.IndexOf("   ·   负伤 0",StringComparison.Ordinal)):Subtitle;}}
        [DataSourceProperty] public string GroupTitle {get{return Title.Length>13?Title.Substring(0,12)+"…":Title;}}
    }

    public sealed partial class SoldierCardVM
    {
        [DataSourceProperty] public string FullName {get{return Person==null?"":FontText.Visible(Person.Name);}}
        [DataSourceProperty] public int NameSize {get{return FullName.Length<5?41:FullName.Length==5?36:31;}}
        [DataSourceProperty] public string Enlisted {get{return Person==null?"":Fit(Person.Joined+"  ·  初录为"+Person.Initial,21);}}
        [DataSourceProperty] public string NumberLine {get{return Person==null?"":Fit("军籍 "+Person.Number+"   "+RosterVM.StateOf(Person),17);}}
        [DataSourceProperty] public string Locality {get{return Person==null?"":Fit("籍贯  "+Person.Origin,13);}}
        [DataSourceProperty] public string Honoree {get{return Person==null?"":(Person.DisplayTitle.Length==0?"尚无称号":FontText.Visible(Person.DisplayTitle));}}
        [DataSourceProperty] public string MemoText {get{return Person==null || String.IsNullOrWhiteSpace(Person.Memo)?"尚未填写":FontText.Visible(Person.Memo);}}
        [DataSourceProperty] public string StreakText {get{return Person==null?"":Person.Streak+" 场";}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> HistoryRows {get;private set;}
        [DataSourceProperty] public int BioSize {get{return Bio.Length<=78?22:Bio.Length<=88?20:18;}}
        [DataSourceProperty] public int DaySize {get{return StatSize(Days);}}
        [DataSourceProperty] public int KillSize {get{return StatSize(Kills);}}
        [DataSourceProperty] public int EliteSize {get{return StatSize(EliteKills);}}
        private static int StatSize(string value){return value.Length<=5?28:value.Length<=7?22:18;}
        // A battle description usually fits in one or two lines. Break between
        // complete phrases, keeping the outcome and kill count together.
        private static int Span(string value){return value.Sum(c=>c<128?1:2);}
        private static string HistoryCaption(string value,int max)
        {
            if(Span(value)<=max)return value;
            string[] parts=value.Split(new[]{" · "},StringSplitOptions.None);
            int best=Int32.MaxValue;
            string result=value;
            for(int i=1;i<parts.Length;i++)
            {
                string first=String.Join(" · ",parts.Take(i));
                string next=String.Join(" · ",parts.Skip(i));
                int a=Span(first),b=Span(next);
                if(a>max || b>max)continue;
                int cost=Math.Abs(a-b)+(a<b?4:0);
                if(cost<best){best=cost;result=first+"\n"+next;}
            }
            return result;
        }
        private void FillHistory()
        {
            HistoryRows.Clear();
            for(int i=0;i<PageLines;i++)
            {
                if(PageStart+i==lastStandIndex)
                {
                    var final=new RosterChoiceVM("","",false,null,Entry(i));
                    final.TagHistory("阵亡");
                    final.HistoryLine=Entry(i);
                    final.HistorySize=18;
                    HistoryRows.Add(final);
                    continue;
                }
                string raw=Entry(i).Replace("\n"," · ");
                if(raw.Length==0)continue;
                int split=raw.IndexOf(" · ",StringComparison.Ordinal);
                string date="",label=raw;
                if(split>0 && split<=20 && Span(raw.Substring(0,split).Replace(" ",""))<=20 &&
                    (raw.Substring(0,split).Contains("年") || raw[split-1]=='日'))
                {
                    date=raw.Substring(0,split).Replace(" ","");
                    label=raw.Substring(split+3);
                }
                if(date.Length>0 && Span(label)>75){date="";label=raw;}
                  var row=new RosterChoiceVM("",date,false,null,label);
                  row.TagHistory(HistoryRoot(i,raw));
                  string prefix=row.HistoryTag+" · ";
                  if(label.Length>prefix.Length && label.StartsWith(prefix,StringComparison.Ordinal))
                      label=label.Substring(prefix.Length);
                int max=date.Length>0?35:53;
                bool small=Span(label)>max*2-4;
                if(small)max+=date.Length>0?4:6;
                  row.HistoryLine=HistoryCaption(label,max);
                  row.HistorySize=small?18:date.Length==0 && Span(label)>48?19:20;
                HistoryRows.Add(row);
            }
        }
        private void MakeAwards(Person p)
        {
            if(p==null)return;
            PeakValue=p.Peak+" 杀";CombatValue=p.CombatCount+" 场";
            SiegeValue=p.Defenses+" 场";WoundValue=p.Wounds+" 次";BattleValue=p.Battles+" 场";
            var badges=p.Badges;
            HonorTotal=badges.Count+" 项";
            NoHonors=badges.Count==0;
            var lanes=new[]{AwardsA,AwardsB,AwardsC,AwardsD};
            int i=0;
            foreach(var badge in badges.AsEnumerable().Reverse().Take(20))
                lanes[i++%4].Add(new RosterChoiceVM(badge,badge,false,x=>{}));
        }
    }
}
