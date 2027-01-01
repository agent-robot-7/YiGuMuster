using System;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterChoiceVM
    {
        [DataSourceProperty] public bool Major43 {get{return DispatchRow && BattleLabel.Report43.Rank43==1;}}
        [DataSourceProperty] public bool Key43 {get{return DispatchRow && BattleLabel.Report43.Rank43==2;}}
        [DataSourceProperty] public string DispatchSite43 {get{
            if(!DispatchRow)return "";
            var r=BattleLabel.Report43;
            return r.BattleName43.Length==0?Subtitle:FontText.Visible(r.BattleName43);
        }}
    }
    public sealed partial class RosterVM
    {
        private WarReport editing43;
        private string battleDraft43="";
        private int gradeDraft43;
        [DataSourceProperty] public bool BattleEdit43 {get{return editing43!=null;}}
        [DataSourceProperty] public bool StandardHead43 {get{return RegularPanel && !Brief;}}
        [DataSourceProperty] public string BriefName43 {get{return currentReport==null?"":currentReport.BattleName43.Length==0?(DetailTitle??""):currentReport.BattleName43;}}
        [DataSourceProperty] public int BriefSize43 {get{return BriefName43.Length<=9?31:25;}}
        [DataSourceProperty] public string GradeAction43 {get{return currentReport==null?"":currentReport.Pending43?"重大 · 请题名":currentReport.Grade43+" · 改定";}}
        [DataSourceProperty] public bool Copper43 {get{return currentReport!=null && currentReport.Rank43==1;}}
        [DataSourceProperty] public bool Cinnabar43 {get{return currentReport!=null && currentReport.Rank43==2;}}
        [DataSourceProperty] public bool Ordinary43 {get{return currentReport!=null && currentReport.Rank43==0;}}
        [DataSourceProperty] public bool DraftOrdinary43 {get{return gradeDraft43==0;}}
        [DataSourceProperty] public bool DraftMajor43 {get{return gradeDraft43==1;}}
        [DataSourceProperty] public bool DraftKey43 {get{return gradeDraft43==2;}}
        [DataSourceProperty] public string EditHeading43 {get{return editing43!=null && editing43.Pending43?"为重大战役题名":"改定战役";}}
        [DataSourceProperty] public string GradeNote43 {get{return editing43==null?"":(editing43.Strength43<0?"兵力未详":
            "两军合计 "+editing43.Strength43+" 人")+"   ·   "+Clip(new ReportHeading(editing43).Fight,16);}}
        [DataSourceProperty] public string DefaultName43 {get{return editing43==null?"":editing43.Proposed43;}}
        [DataSourceProperty] public string NameDraft43
        {
            get{return battleDraft43;}
            set
            {
                if(!BattleEdit43 || value==battleDraft43)return;
                battleDraft43=value??"";
                OnPropertyChangedWithValue(battleDraft43,"NameDraft43");
                Notify("EditionError43","ValidEdition43");
            }
        }
        [DataSourceProperty] public bool ValidEdition43 {get{return EditionError43.Length==0;}}
        [DataSourceProperty] public string EditionError43 {get{
            if(!BattleEdit43)return "";
            string s=battleDraft43.Trim().Replace('　',' ');
            return !WarReport.GoodName43(s)?"限十二字，请勿使用换行或特殊符号。":
                s.Length==0 && gradeDraft43>0?"请为战役题名。":"";
        }}
        private void EditionChanged43()
        {
            Notify("BattleEdit43","SortClosed","EditHeading43","GradeNote43","DefaultName43","NameDraft43",
                "DraftOrdinary43","DraftMajor43","DraftKey43","EditionError43","ValidEdition43");
        }
        public void ExecuteBattleEdit43()
        {
            if(!Brief || !MainShown41 || !SortClosed)return;
            editing43=currentReport;gradeDraft43=editing43.Rank43;
            battleDraft43=editing43.BattleName43;
            EditionChanged43();
        }
        private void GradeDraft43(int grade)
        {
            if(!BattleEdit43)return;
            gradeDraft43=grade;
            if(grade>0 && String.IsNullOrWhiteSpace(NameDraft43))NameDraft43=DefaultName43;
            EditionChanged43();
        }
        public void ExecuteOrdinary43(){GradeDraft43(0);}
        public void ExecuteMajor43(){GradeDraft43(1);}
        public void ExecuteKey43(){GradeDraft43(2);}
        public void ExecuteSuggest43(){NameDraft43=DefaultName43;}
        public void ExecuteCancelName43(){editing43=null;EditionChanged43();}
        public void ExecuteSaveName43()
        {
            if(!BattleEdit43 || !ValidEdition43)return;
            var r=editing43;
            ExecuteCancelName43();
            if(!Brief || r!=currentReport || !book.Reports.Contains(r))return;
            r.Name43=battleDraft43.Trim().Replace('　',' ');
            r.Decision43=gradeDraft43;
            if(grade55!=0 && grade55!=r.Rank43)grade55=r.Rank43;
            // A renamed report can fall out of a name/grade search. Keep the
            // chosen report on screen without clearing a soldier's # filter.
            var term=search.Trim();
            if(term.Length>0 && !MatchTitle(r,term) && !r.Rows.Any(x=>RowMatches(r,x,term)))SearchText="";
            else FilterBattles(true);
            Tip(r.Grade43+(r.Name43.Length==0?"":"  ·  "+r.Name43));
        }
    }
}
