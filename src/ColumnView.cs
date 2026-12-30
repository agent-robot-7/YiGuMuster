using System;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private const int ColumnSection=13, AwaySection=14;
        private RosterGrouping columnGrouping=RosterGrouping.Column;
        [DataSourceProperty] public bool ColumnTabs {get{return section==ColumnSection;}}
        [DataSourceProperty] public bool GroupColumn {get{return Division==RosterGrouping.Column;}}
        [DataSourceProperty] public bool AwayReports {get{return section==AwaySection;}}
        [DataSourceProperty] public bool ShowReportSwitch {get{return ColumnTabs || AwayReports;}}
        [DataSourceProperty] public bool ShowBatchButton {get{return !ShowReportSwitch && !picking31;}}
        [DataSourceProperty] public string ReportSwitchLabel {get{return AwayReports?"全部军报":"别部军报";}}
        [DataSourceProperty] public bool ShowTeamButton {get{return !picking31 && SquadButton && !Card.Person.Detached && !AwayReports;}}
        [DataSourceProperty] public string ArmyColumns {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> SectionTabs {get;private set;}

        // Keep the existing positional shortcuts and insert the detachment beside
        // the main party and garrison in the visible navigation strip.
        private void BuildSectionTabs()
        {
            SectionTabs=new MBBindingList<RosterChoiceVM>();
            foreach(var item in Sections)
            {
                SectionTabs.Add(item);
                if(item.Key=="1")
                    SectionTabs.Add(new RosterChoiceVM(ColumnSection.ToString(),
                        "分队 "+book.All.Count(p=>p.Detached),ColumnTabs,ChooseSection));
            }
        }
        private static string ColumnLabel(Person p)
        {
            return String.IsNullOrWhiteSpace(p.ColumnName)?"分队未详":p.ColumnName;
        }
        private static bool CurrentColumnMatch(Person p,string q)
        {
            // A transfer history can mention several former commanders. Searching
            // this page must find only the current posting.
            int number;
            if(q.StartsWith("#",StringComparison.Ordinal) && Int32.TryParse(q.Substring(1),out number))
                return p.No==number;
            return Contains(ColumnLabel(p),q) || Contains(p.Name,q) || Contains(p.Number,q) ||
                Contains(p.Unit,q) || Contains(p.DisplayTitle,q);
        }
        public void ExecuteGroupColumn(){DivideBy(RosterGrouping.Column);}
        public void ExecuteReportSwitch()
        {
            if(AwayReports){ExecuteReports();return;}
            if(!ColumnTabs)return;
            currentReport=null;
            SwitchSection(AwaySection);
        }
    }
}
