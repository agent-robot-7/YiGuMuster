using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class SoldierCardVM
    {
        internal Action OpenReports;
        public void ExecuteServiceReports(){if(OpenReports!=null)OpenReports();}
        internal int ReadingLine {get{return firstViewed;}}
        internal void RestoreReading(bool open,int line)
        {
            if(open!=expanded)ExecuteToggleHistory();
            firstViewed=Math.Max(0,Math.Min(line,entries.Count-1));
            page=firstViewed/PageLines;
            Change(0);
        }
    }

    public sealed partial class RosterVM
    {
        private readonly MBBindingList<RosterChoiceVM> serviceBattles=new MBBindingList<RosterChoiceVM>();
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> ServiceBattles {get{return serviceBattles;}}
        [DataSourceProperty] public bool PersonalReportList {get{return serviceBattles.Count>0;}}
        private void BindServiceBattles()
        {
            serviceBattles.Clear();
            int serial;
            string term=search.Trim();
            if(InBattle && currentReport!=null && scope==0 && term.StartsWith("#",StringComparison.Ordinal)
                && Int32.TryParse(term.Substring(1),out serial) && ByNumber(serial)!=null)
            {
                // Mirror just the eight visible dispatches. Unit, injuries and
                // credits come from that battle, never from the present roster.
                foreach(var groupRow in Groups)
                {
                    int key=Int32.Parse(groupRow.Key);
                    var report=book.Reports[key];
                    var row=report.Rows.FirstOrDefault(x=>x.No==serial);
                    if(row==null)continue;
                    string dateLabel=Clip((report.Date??"").Replace(" ",""),14);
                    string rank=report.EliteKnown?row.Elites.Sum(e=>(long)e.TotalKills).ToString():"未记";
                    string state=row.Dead?(row.Inferred?"推定阵亡":"阵亡"):row.Wounded?(row.Inferred?"推定负伤":"负伤"):
                        row.Fought?"参战":"随军";
                    serviceBattles.Add(new RosterChoiceVM(groupRow.Key,dateLabel,report==currentReport,choice=>{
                        if(Confirmable || SortOpen || JumpOpen || !serviceBattles.Contains(choice))return;
                        SelectReport(key);
                    },Clip(String.IsNullOrEmpty(row.Unit)?"未记":row.Unit,8),"",rank,state,row.TotalKills.ToString())
                    {UnitOfficers=row.Officers.Length.ToString()});
                }
            }
            Notify("PersonalReportList","ListHeader");
        }

        // Recreate pages from the book instead of retaining old widgets or
        // callbacks. The trail lives only until the window or a new tab opens.
        private sealed class ReportLink
        {
            internal FriendPage Start;
            internal int Detail,Page,Origin,TypeIndex,Line;
            internal bool Expanded,March,Recall;
            internal WarReport Atlas43;
            internal int AtlasFilter43,Zoom43,AtlasStart43;
            internal float X43,Y43;
            internal Person[] Marching,Recalling;
        }
        private readonly List<ReportLink> reportTrail=new List<ReportLink>();
        [DataSourceProperty] public bool CanReturnFromReport
        {
            get{return InBattle && reportTrail.Count>0 && !ArchiveOpen && (detail==0 || detail==1);}
        }
        [DataSourceProperty] public string ReportBackLabel
        {
            get
            {
                if(reportTrail.Count==0)return "";
                if(reportTrail[reportTrail.Count-1].Atlas43!=null)return "返回征战图";
                switch(reportTrail[reportTrail.Count-1].Detail)
                {
                    case 11:return "返回同伴战历";
                    case 36:case 37:return "返回破将记录";
                    case 42:return "返回击杀明细";
                    default:return "返回个人军籍";
                }
            }
        }
        private void FollowReport(WarReport battle)
        {
            var link=new ReportLink{
                Start=CaptureRoster(),Detail=detail,Page=detailPage,Origin=killOrigin,TypeIndex=killTypeIndex,
                Expanded=!Card.ShowLife,Line=Card.ReadingLine,March=picking31,Recall=recallPicking,
                Marching=picks31.ToArray(),Recalling=recallPicked.ToArray()
            };
            if(reportTrail.Count>=12)reportTrail.RemoveAt(0);
            reportTrail.Add(link);
            currentReport=battle;
            SwitchSection(10,true);
        }
        public void ExecuteReturnFromReport()
        {
            if(!CanReturnFromReport || SortOpen || JumpOpen)return;
            var link=reportTrail[reportTrail.Count-1];
            reportTrail.RemoveAt(reportTrail.Count-1);
            RestoreUnderlyingRoster(link.Start,true);
            // Never restore a stale order. A draft stores people only and is
            // narrowed again to the current eligible roster before showing it.
            if(link.March && MarchTools)
            {
                picking31=true;picks31.UnionWith(link.Marching.Where(Available31));Redraw(false);
            }
            if(link.Recall && RecallTools)
            {
                recallPicking=true;recallPicked.UnionWith(link.Recalling);NarrowSelection();Redraw(false);
            }
            if(!HaveCard || Card.Person!=link.Start.Card)
            {
                if(InBattle)ShowBrief();
                Tip("原军籍已不在当前筛选结果中。");return;
            }
            Card.RestoreReading(link.Expanded,link.Line);
            if(link.Detail==11 || link.Detail==37 || (link.Detail==42 && link.Origin==11))ExecuteRecord();
            if(link.Detail==36 || link.Detail==37)ExecutePersonalOfficers();
            if(link.Detail==42)
            {
                if(link.Origin==2)ExecuteHonors();
                ExecuteKillDetails();
                if(!KillTypes || link.TypeIndex<0 || link.TypeIndex>=victimTypes.Count)return;
                detailPage=link.TypeIndex/VictimPageSize;
                UpdatePage();
                victimTypes[link.TypeIndex].ExecuteChoose();
            }
            if(detail==link.Detail && link.Page>0 && pages.Count>0)
            {
                detailPage=Math.Min(link.Page,pages.Count-1);UpdatePage();
            }
            if(ShowCard && link.Atlas43!=null)
            {
                bool fits=link.Atlas43.Rank43>=link.AtlasFilter43 || link.AtlasFilter43==3;
                OpenAtlas43(fits?link.AtlasFilter43:0,link.Atlas43);
                if(AtlasOpen43 && fits)
                {
                    if(focus43>=link.AtlasStart43 && focus43<link.AtlasStart43+RouteSize43)start43=link.AtlasStart43;
                    magnify43=link.Zoom43;centerX43=link.X43;centerY43=link.Y43;RenderAtlas43();
                }
                return;
            }
            if(ShowCard)Tip("已返回 "+Card.Person.Name+" 的军籍");
        }
    }
}
