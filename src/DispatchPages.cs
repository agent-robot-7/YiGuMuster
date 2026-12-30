using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterChoiceVM
    {
        [DataSourceProperty] public string UnitEngaged {get;internal set;}
        [DataSourceProperty] public string UnitDead {get;internal set;}
        [DataSourceProperty] public string UnitWounded {get;internal set;}
        [DataSourceProperty] public string UnitOfficers {get;internal set;}
    }

    public sealed partial class RosterVM
    {
        private const int UnitScope=9, FieldPageSize=7;
        private string selectedUnit="";
        private readonly List<RosterChoiceVM> fieldList=new List<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> fieldRows=new MBBindingList<RosterChoiceVM>();
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> FieldRows {get{return fieldRows;}}
        [DataSourceProperty] public bool FieldPage {get{return detail>=38 && detail<=40;}}
        [DataSourceProperty] public bool Situation {get{return detail==38;}}
        [DataSourceProperty] public bool UnitSheet {get{return detail==39;}}
        [DataSourceProperty] public bool EncounterSheet {get{return detail==40;}}
        [DataSourceProperty] public bool HasComparison {get{return Situation && currentReport!=null && currentReport.Field!=null;}}
        [DataSourceProperty] public bool HasRollOnly {get{return Situation && !HasComparison;}}
        [DataSourceProperty] public string BriefHead {get;private set;}
        [DataSourceProperty] public string BriefSite {get;private set;}
        [DataSourceProperty] public string BriefStrength {get;private set;}
        [DataSourceProperty] public string FieldHead {get;private set;}
        [DataSourceProperty] public string FieldMeta {get;private set;}
        [DataSourceProperty] public string FieldNote {get;private set;}
        [DataSourceProperty] public string FieldVerdict {get;private set;}
        [DataSourceProperty] public string OurMarshal {get;private set;}
        [DataSourceProperty] public string EnemyMarshal {get;private set;}
        [DataSourceProperty] public string OurStrength {get;private set;}
        [DataSourceProperty] public string EnemyStrength {get;private set;}
        [DataSourceProperty] public string OurCompanies {get;private set;}
        [DataSourceProperty] public string EnemyCompanies {get;private set;}
        [DataSourceProperty] public string OurCost {get;private set;}
        [DataSourceProperty] public string EnemyCost {get;private set;}
        [DataSourceProperty] public float ForceWidth {get;private set;}
        [DataSourceProperty] public bool CompareStrength {get;private set;}
        [DataSourceProperty] public string ContestLabel {get;private set;}
        [DataSourceProperty] public string FieldRecordLine {get;private set;}
        [DataSourceProperty] public string FieldMerit {get;private set;}
        [DataSourceProperty] public string FieldSurvivors {get;private set;}
        [DataSourceProperty] public string FieldDistinction {get;private set;}
        [DataSourceProperty] public bool FieldEmpty {get{return (UnitSheet||EncounterSheet) && fieldList.Count==0;}}
        private static string DisplayCount(int number){return number<0?"未记":number.ToString();}
        private static string DisplayLoss(int total,int dead)
        {
            if(total<dead || dead<0)return DisplayCount(total);
            return "亡 "+dead+"  伤 "+(total-dead);
        }
        private static string TroopLabel(WarRow row){return String.IsNullOrEmpty(row.Unit)?"兵种未详":row.Unit;}
        private void PrepareHeadline(WarReport report)
        {
            var h=new ReportHeading(report);
            var f=report.Field;
            BriefHead=h.Foe.Length==0?"敌军未详":"对阵 "+Clip(h.Foe,14);
            string type=h.Mode.Length==0?"":" · "+h.Mode;
            BriefSite=Clip((report.Own?"":h.Force.Length>0?h.Force+" · ":"别部 · ")+h.Fight+type,28);
            BriefStrength=f!=null && f.Ours>=0 && f.Enemy>=0?"我 "+f.Ours+"  敌 "+f.Enemy:
                rows.Values.Select(TroopLabel).Distinct().Count()+" 个兵种";
            Notify("BriefHead","BriefSite","BriefStrength");
        }
        private void BindField()
        {
            fieldRows.Clear();
            if(UnitSheet || EncounterSheet)
                foreach(var item in fieldList.Skip(detailPage*FieldPageSize).Take(FieldPageSize))fieldRows.Add(item);
            Notify("FieldPage","Situation","UnitSheet","EncounterSheet","HasComparison","HasRollOnly","FieldHead","FieldMeta",
                "FieldNote","FieldVerdict","OurMarshal","EnemyMarshal","OurStrength","EnemyStrength","OurCompanies",
                "EnemyCompanies","OurCost","EnemyCost","ForceWidth","CompareStrength","ContestLabel","FieldRecordLine",
                "FieldMerit","FieldSurvivors","FieldDistinction","FieldEmpty");
        }
        private void OpenField(int page,string heading,string stamp,string hint)
        {
            var text=new List<string>();
            for(int i=0;i<fieldList.Count;i+=FieldPageSize)
                text.Add(String.Join("\n",fieldList.Skip(i).Take(FieldPageSize).Select(t=>t.Title+" · "+t.Subtitle+" · "+t.Count)));
            if(text.Count==0)text.Add(FieldHead+"\n"+FieldMeta+"\n"+FieldNote);
            OpenDetail(page,heading,stamp,text);
            Tip(hint);
        }
        public void ExecuteSituation()
        {
            if(!Brief)return;
            fieldList.Clear();
            var r=currentReport;
            var h=new ReportHeading(r);
            var f=r.Field;
            FieldHead=Clip(h.Fight,20);FieldVerdict=SummaryResult;
            FieldMeta=Clip(r.Date+(h.Mode.Length>0?" · "+h.Mode:""),27);
            int active=rows.Values.Count(x=>x.Fought);
            int credited=rows.Values.Count(x=>x.TotalKills>0);
            int losses=rows.Values.Count(x=>x.Dead);
            int injuries=rows.Values.Count(x=>x.Wounded);
            int left,right;
            if(f!=null)
            {
                OurMarshal=Clip(String.IsNullOrEmpty(f.Leader)?"主将未详":f.Leader,10);
                EnemyMarshal=Clip(h.Foe.Length>0?h.Foe:"主将未详",10);
                left=f.Ours;right=f.Enemy;
                OurCompanies=DisplayCount(f.OurParties);EnemyCompanies=DisplayCount(f.EnemyParties);
                OurCost=DisplayLoss(f.OurLoss,f.OurDead);EnemyCost=DisplayLoss(f.EnemyLoss,f.EnemyDead);
                ContestLabel="兵力";
                FieldNote="兵力合计各队入战时的健兵，含援军。伤亡不含溃逃。";
            }
            else
            {
                left=active;right=rows.Count-active;
                OurMarshal="实际参战";EnemyMarshal="随军";
                OurCompanies=EnemyCompanies=OurCost=EnemyCost="";
                ContestLabel="在册人数";
                FieldNote="这份军报未载两军兵力，图中只列当场在册将士。";
            }
            OurStrength=DisplayCount(left);EnemyStrength=DisplayCount(right);
            long sum=(long)left+right;
            CompareStrength=left>=0 && right>=0 && sum>0;
            ForceWidth=CompareStrength?(float)(600.0*left/sum):0;
            FieldRecordLine="参战 "+active+" 人    随军 "+(rows.Count-active)+" 人    兵种 "+rows.Values.Select(TroopLabel).Distinct().Count()+" 种";
            FieldMerit=credited+" 人有斩获    共斩敌 "+rows.Values.Sum(x=>(long)x.TotalKills)+" 人";
            FieldSurvivors="阵亡 "+losses+" 人    负伤 "+injuries+" 人";
            FieldDistinction="击败敌将 "+rows.Values.Sum(x=>(long)x.Officers.Length)+" 次    初立战功 "+rows.Values.Count(x=>x.First)+" 人";
            // Legacy battles cannot distinguish no officer feats from a missing index.
            if(f==null && !rows.Values.Any(x=>x.Officers.Length!=0))
                FieldDistinction="初立战功 "+rows.Values.Count(x=>x.First)+" 人    推荐册封 "+rows.Values.Count(x=>x.Recommended)+" 人";
            OpenField(38,"战况详表","势","全军伤亡与个人军籍统计范围不同。点「返回军报」查看首功与阵亡名单。");
        }
        public void ExecuteUnitSheet()
        {
            if(!Brief)return;
            fieldList.Clear();
            FieldHead=Clip(new ReportHeading(currentReport).Fight,20);
            FieldNote="按战时兵种统计。点兵种查看当场名册，人数含随军。";
            foreach(var set in rows.Values.GroupBy(TroopLabel).OrderByDescending(g=>g.Sum(r=>(long)r.TotalKills))
                .ThenByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal))
            {
                string unit=set.Key;
                var item=new RosterChoiceVM(unit,Clip(unit,10),false,choice=>ShowUnit(unit),
                    "在册 "+set.Count()+" 人","","",currentReport.EliteKnown?set.Sum(r=>r.Elites.Sum(e=>(long)e.TotalKills)).ToString():"未记",
                    set.Sum(r=>(long)r.TotalKills).ToString());
                item.UnitEngaged=set.Count(r=>r.Fought).ToString();item.UnitDead=set.Count(r=>r.Dead).ToString();
                item.UnitWounded=set.Count(r=>r.Wounded).ToString();
                item.UnitOfficers=set.Sum(r=>(long)r.Officers.Length).ToString();
                if(item.UnitOfficers=="0" && currentReport.Field==null && !rows.Values.Any(r=>r.Officers.Length>0))item.UnitOfficers="未记";
                fieldList.Add(item);
            }
            FieldMeta=fieldList.Count+" 个兵种";
            OpenField(39,"兵种战绩","兵","高阶计斩杀六阶及以上敌兵。破将计击败敌将次数。");
        }
        private void ShowUnit(string unit)
        {
            if(!UnitSheet)return;
            if(search.Length!=0)SearchText="";
            selectedUnit=unit;scope=UnitScope;SortPeople();
            Tip(Clip(unit,15)+"  ·  "+visible.Count+" 人    点「军报摘要」恢复全场名册。");
        }
        public void ExecuteEncounters()
        {
            if(!Brief)return;
            fieldList.Clear();
            var focus=currentReport;
            var h=new ReportHeading(focus);
            int wins=0,defeats=0,other=0;
            bool byName=false;
            for(int i=book.Reports.Count-1;i>=0;i--)
            {
                var r=book.Reports[i];
                if(AwayReports && r.Own)continue;
                var j=new ReportHeading(r);
                if(h.Foe.Length==0)
                {
                    if(h.Site.Length==0?r!=focus:h.Site!=j.Site)continue;
                }
                else if(h.Id.Length>0 && j.Id.Length>0)
                {if(h.Id!=j.Id)continue;}
                else
                {
                    if(j.Foe!=h.Foe)continue;
                    byName=true;
                }
                if(j.Result=="胜利")wins++;
                else if(j.Result=="战败")defeats++;
                else other++;
                string tally="斩敌 "+r.Rows.Sum(x=>(long)x.TotalKills);
                fieldList.Add(new RosterChoiceVM(i.ToString(),Clip(j.Fight,15),r==focus,choice=>JumpToReport(r),
                    Clip((r.Own?"":"别部 · ")+r.Date,19),"","",j.Result.Length==0?"未记":j.Result,tally));
            }
            FieldHead=Clip(h.Foe.Length>0?"对阵 "+h.Foe:h.Site.Length>0?h.Site:"本场交战",14);
            FieldMeta=fieldList.Count+" 战    "+wins+" 胜    "+defeats+" 败"+(other==0?"":"    其他 "+other);
            FieldNote=h.Foe.Length==0?"对手未详，仅列同地交战。":byName?"缺少主将身份的军报按对手同名合列。":"按主将身份合列，撤退与胜负未明另计。";
            OpenField(40,"交锋记录","战","点任意一场查看完整军报。斩敌数只计当场在册将士。");
        }
        private void JumpToReport(WarReport report)
        {
            if(!EncounterSheet)return;
            currentReport=report;
            SwitchSection(section);
        }
    }
}
