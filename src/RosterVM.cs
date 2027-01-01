using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM:ViewModel
    {
        internal const int PageSize=8;
        private static readonly string[] tabs={"在队","驻军","负伤","阵亡","离队","战绩排行","全册","已册封","收藏","自选队","战后军报","待调遣"};
        private static readonly string[] sorting={"军籍","击杀","资历","入伍时间","参战","负伤","单场最高","高阶击杀","击败敌将","军功"};
        private readonly Book book;
        private readonly RosterArt art;
        private readonly string owner,date;
        private readonly int day;
        private readonly List<RosterChoiceVM> groups=new List<RosterChoiceVM>();
        private List<Person> source,visible;
        private int section,sort,groupPage,soldierPage;
        private string search="",group="";
        private CorpsUnit rosterCamp;
        [DataSourceProperty] public bool NoOwnCamp {get{return !HasOwnCamp;}}
        [DataSourceProperty] public string OwnUnit {get{return HaveCard?Clip(Card.Unit,HasOwnCamp?12:14):"";}}
        [DataSourceProperty] public int OwnUnitSize {get{return HasOwnCamp?(OwnUnit.Length>10?18:OwnUnit.Length>8?21:24):26;}}
        private readonly Action<bool> requestClose;
        internal static string StateOf(Person p)
        {
            if(p.Exit==Commission.Granted)return "同伴 · "+p.CompanionStatus;
            if(p.Detached)return ColumnLabel(p)+(p.Wounded?" · 负伤":"");
            return p.Stationed?Place(p)+(p.Wounded?" · 负伤":"驻军"):p.State;
        }
        private static string Place(Person p) {return String.IsNullOrEmpty(p.PostName)?"驻地未记":p.PostName;}
        private static long Score(Person p) {return (long)p.Kills+p.EstimatedKills;}
        private static int Last(int count) {return Math.Max(0,(count-1)/PageSize);}
        private static string Page(int current,int count) {return (current+1)+(Last(count)>=99?"/":" / ")+(Last(count)+1);}
        private static bool Matches(Person p,int tab)
        {
            switch(tab)
            {
                case 0:return p.Active;
                case 1:return p.Stationed;
                case 2:return (p.Active||p.Stationed||p.Detached||p.Career!=null)&&p.Wounded;
                case 3:return p.State=="阵亡"||p.CompanionStatus=="阵亡";
                case 4:return !p.Active&&!p.Stationed&&!p.Detached&&p.State!="阵亡"&&p.Exit!=Commission.Granted;
                case 7:return p.Exit==Commission.Granted;
                case 8:return p.Favorite;
                case 9:return p.Squad && !p.Detached;
                case 11:return p.Ordered || p.OnMarch;
                case ColumnSection:return p.Detached;
                default:return true;
            }
        }
        private static bool Contains(string value,string q)
        {return value!=null&&value.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;}
        private bool Matches(Person p,string q,bool includeCamp=false)
        {
            int number;
            if(q.StartsWith("#",StringComparison.Ordinal)&&Int32.TryParse(q.Substring(1),out number))
                return p.No==number;
            return (p.OnMarch && Contains(p.Marching.Route,q))||Contains(p.Name,q)||Contains(p.Number,q)||Contains(p.Unit,q)||Contains(p.Origin,q)||
                Contains(p.Initial,q)||Contains(p.Post,q)||Contains(p.Bio,q)||Contains(p.Source,q)||
                Contains(p.Memo,q)||Contains(p.CustomTitle,q)||Contains(p.Honors,q)||p.Elites.Any(e=>Contains(e.Name,q))||
                Contains(StateOf(p),q)||Contains(p.Joined,q)||p.History.Any(h=>Contains(KillText.Clean(h),q))||
                (includeCamp && InUnit(p,q));
        }

        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Sections {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Groups {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Soldiers {get;private set;}
        [DataSourceProperty] public SoldierCardVM Card {get;private set;}
        [DataSourceProperty] public string Owner {get;private set;}
        [DataSourceProperty] public string Date {get{return (date??"").Replace(" ","");}}
        [DataSourceProperty] public string SearchHint {get{return RecallTools?"搜驻地、姓名、兵种、#军籍号":section==11?"搜原队、去向、姓名、#军籍号":ColumnTabs?"搜主将、姓名、兵种或军籍号":InBattle?"搜战场、姓名、兵种或敌将":"搜姓名、兵种、备注、来源或称号";}}
        [DataSourceProperty] public string SearchText
        {
            get {return FontText.Visible(search);}
            set {
                value=value??"";
                if(search==value || SearchText==value)return;
                search=value;OnPropertyChangedWithValue(SearchText,"SearchText");
                RefreshGroups(true);
            }
        }
        [DataSourceProperty] public string GroupHeader {get{return InBattle?"军报  ·  "+groups.Count+" 场":GroupCaption+"  ·  "+(groups.Count-1);}}
        [DataSourceProperty] public string ListHeader
        {
            get
            {
                if(PersonalReportList && InBattle && visible!=null && visible.Count==1)
                    return Clip(visible[0].Name,6)+"  ·  个人战绩";
                string label=InBattle?(scope==3?"阵亡名单":currentReport!=null&&!currentReport.Own?"别部名册":"战时名册"):
                    RosterFiltered42?RosterLabel42():
                    group==""?(ColumnTabs?"全部分队":section==12?"现役成员":tabs[section]):groups.First(g=>g.Key==group).Title;
                if(section==12&&rosterCamp!=null)
                    label=!GroupFiltered?Clip(rosterCamp.Name,8):Clip(label,12);
                if(GroupPosting)label=PostingHeading();
                if(InBattle && scope==UnitScope)label=Clip(selectedUnit,9);
                if(label.Length>12)label=Clip(label,12);
                return label+"  ·  "+(ShowCampLeaders42?"军士 ":"")+visible.Count+" 人";
            }
        }
        [DataSourceProperty] public bool NoRosterFilters42 {get{return !RosterFiltered42;}}
        private bool reverse41;
        [DataSourceProperty] public bool MetricView41 {get{return !InBattle;}}
        [DataSourceProperty] public bool ScopeView41 {get{return InBattle;}}
        [DataSourceProperty] public string SortMetric41 {get{return sorting[sort];}}
        [DataSourceProperty] public bool Ascending41 {get{return reverse41!=(sort==3);}}
        [DataSourceProperty] public bool Descending41 {get{return !Ascending41;}}
        // Sorting rebuilds the card and clears the right-hand form. Preserve
        // an unfinished edit or order until the player commits or backs out.
        private bool KeepDraft41()
        {
            if(!Confirmable && !MarchSheet && !RecallSheet)return false;
            Tip(Editing?"请先保存修改，或取消编辑。":
                MarchSheet || RecallSheet || OrderPanel?"请先办完当前调令，或返回名册。":"请先确认或取消当前操作。");
            return true;
        }
        public void ExecuteReverse41()
        {
            if(!NormalView || InBattle || PickOpen || SortOpen || JumpOpen || KeepDraft41())return;
            reverse41=!reverse41;
            SortPeople();
            Tip(sorting[sort]+"  ·  "+(sort==0 || sort==3?(Ascending41?"从老到新":"从新到老"):(Ascending41?"从低到高":"从高到低")));
        }
        [DataSourceProperty] public string SortTitle {get{return InBattle?"筛选 · "+BattleFilterTitle:"排序 · "+sorting[sort];}}
        private readonly MBBindingList<RosterChoiceVM> sortOptions=new MBBindingList<RosterChoiceVM>();
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> SortOptions {get{return sortOptions;}}
        [DataSourceProperty] public bool SortOpen {get;private set;}
        [DataSourceProperty] public bool SortClosed {get{return !SortOpen && !JumpOpen && !BattleEdit43;}}
        [DataSourceProperty] public bool SortRoster {get{return SortOpen && !InBattle;}}
        [DataSourceProperty] public bool SortReport {get{return SortOpen && InBattle;}}
        [DataSourceProperty] public string GroupPage {get{return RoleList?"1 / 1":Page(groupPage,groups.Count);}}
        [DataSourceProperty] public string SoldierPage {get{return Page(soldierPage,visible.Count);}}
        [DataSourceProperty] public bool HavePreviousGroup {get{return groupPage>0;}}
        [DataSourceProperty] public bool HaveNextGroup {get{return !RoleList && groupPage<Last(groups.Count);}}
        [DataSourceProperty] public bool HavePrevious {get{return soldierPage>0;}}
        [DataSourceProperty] public bool HaveNext {get{return soldierPage<Last(visible.Count);}}
        [DataSourceProperty] public bool HaveCard {get{return Card!=null&&Card.Person!=null;}}
        [DataSourceProperty] public bool IsEmpty {get{return !HaveCard;}}
        internal Person Nominee {get;private set;}
        [DataSourceProperty] public string CommissionLabel {get{return Commission.Label(HaveCard?Card.Person:null);}}
        [DataSourceProperty] public bool CanCommission {get{return HaveCard && Commission.Eligible(Card.Person);}}
        public void ExecuteCommission()
        {
            if(!CanCommission || Nominee!=null)return;
            Nominee=Card.Person;
            requestClose(false);
        }
        [DataSourceProperty] public string ActionNote42 {get{return Clip(Footer??"",32);}}
        [DataSourceProperty] public string Footer {get;private set;}
        [DataSourceProperty] public string EmptyHint {get{return RosterFiltered42?"暂无符合条件的将士":
            ColumnTabs && search.Trim().Length==0?"暂无外派将士。将主队士兵交给家族分队后，可在此查看军籍。":InBattle?BattleEmptyHint:
            search.Trim().Length>0?"未寻得匹配军籍":section==12?"本营暂无普通士兵。":section==11?"暂无待执行调令":"此栏暂时没有登记的士兵。";}}

        internal RosterVM(Book b,int today,string when,string leader,Action<bool> close,Func<string,int,string> portrait)
        {
            book=b;day=today;date=when;owner=leader;requestClose=close;
            Owner=FontText.Visible(leader)+"  ·  累计登记 "+book.All.Count+" 人";
            Footer=DefaultTip;
            StartFolio();
            art=new RosterArt(book.Seed,portrait);
            Sections=new MBBindingList<RosterChoiceVM>();
            Groups=new MBBindingList<RosterChoiceVM>();
            Soldiers=new MBBindingList<RosterChoiceVM>();
            Annual=new MBBindingList<RosterChoiceVM>();
            Points=new MBBindingList<RosterChoiceVM>();
            if(!book.All.Any(p=>p.Active))section=6;
            for(int i=0;i<8;i++)
            {
                int count=book.All.Count(p=>Matches(p,i));
                string title=tabs[i]+(i<5 || i==6?" "+count:"");
                Sections.Add(new RosterChoiceVM(i.ToString(),title,i==section,ChooseSection));
            }
            BuildSectionTabs();
            Filter();
        }
        [DataSourceProperty] public bool ShowMainActions42 {get{return !ShowCampLeaders42;}}
        [DataSourceProperty] public bool MainShown41 {get{return NormalView && !PickOpen && !GeneralOpen42 && !AtlasOpen43;}}
        [DataSourceProperty] public bool HallShown41 {get{return HallVisible && !KitOpen41 && !PickOpen && !AttributesOpen43;}}
        [DataSourceProperty] public bool ArchiveShown41 {get{return ArchiveOpen && !PickOpen;}}
        [DataSourceProperty] public bool DutyShown41 {get{return DutyOpen && !PickOpen;}}
        private void Notify(params string[] names)
        {
            foreach(var name in names)
            {
                OnPropertyChanged(name);
                if(name=="Footer")OnPropertyChanged("ActionNote42");
                if(name=="NormalView" || name=="GeneralOpen42")OnPropertyChanged("MainShown41");
                if(name=="ShowCampLeaders42")OnPropertyChanged("ShowMainActions42");
                if(name=="HallVisible"){OnPropertyChanged("HallShown41");OnPropertyChanged("AttributesOpen43");}
                if(name=="ArchiveOpen")OnPropertyChanged("ArchiveShown41");
                if(name=="DutyOpen")OnPropertyChanged("DutyShown41");
            }
        }
        public void ExecuteRecord41()
        {
            if(!NormalView || !ShowCard || GeneralOpen42 || PickOpen || SortOpen || JumpOpen || Nominee!=null)return;
            var current=Card.Person;
            if(!book.Known40(current) || (CanCommission && !Commission.Selected(book,current,current.Kind)))
            {Tip("军籍已变，请重新选人。");return;}
            if(!CanOpenRecord && !CanCallGroup){Tip(CommissionLabel);return;}
            // ExecuteRecord previews the order or nominates this soldier for
            // the existing confirmation inquiry. Neither action commits here.
            ExecuteRecord();
        }
        private void ChooseSection(RosterChoiceVM tab)
        {
            SwitchSection(Int32.Parse(tab.Key));
        }
        private static string GroupInfo(int count,int wounded)
        {
            return count+" 人   ·   负伤 "+wounded;
        }
        private void Filter(){filters42.Clear();RefreshGroups(false);}
        private void RefreshGroups(bool preserve)
        {
            SetDetail(0);
            RefreshCampLeaders42();
            if(InBattle){FilterBattles(preserve);return;}
            string q=search.Trim();
            string camp=q.StartsWith("部曲 ",StringComparison.Ordinal)?q.Substring(3).Trim():"";
            var entries=section==12?CampSoldiers42(rosterCamp):book.All;
            source=entries.Where(p=>Matches(p,section)&&(camp.Length>0 ?
                InUnit(p,camp):q.Length==0||(ColumnTabs?CurrentColumnMatch(p,q):PostedSection?CurrentStationMatch(p,q):Matches(p,q,true)))).ToList();
            string prior=preserve?group:"";
            CollectGroups(prior,prior==""?null:groups.FirstOrDefault(x=>x.Key==prior));
            ShowGroups();
            SortPeople();
        }
        private bool InUnit(Person p,string q)
        {
            var unit27=book.CorpsOf(p);
            return unit27!=null && Contains(unit27.Name,q);
        }
        private void ChooseGroup(RosterChoiceVM row)
        {
            if(!Groups.Contains(row))return;
            if(InBattle){SelectReport(Int32.Parse(row.Key));return;}
            if(GroupPosting && row.Key!=group)ClearRecallSelection();
            if(TroopMode42(Division))ToggleFilter42(row);
            else group=row.Key;
            Notify("GroupFiltered","RosterFiltered42","RosterFilters42","NoRosterFilters42");
            foreach(var item in Groups)item.Active=GroupActive42(item.Key);
            SortPeople();
        }
        private void ShowGroups()
        {
            Groups.Clear();
            foreach(var item in groups.Skip(groupPage*PageSize).Take(RoleList?groups.Count:PageSize))
            {
                string image=!GroupName||InBattle||item.Key=="~unlisted~"?"":art.Portrait(item.Key,0);
                var h=item.BattleLabel;
                if(h!=null && (h.Id.Length>0 || h.CanMatchName))image=marshals.Portrait(h.Id,h.Foe);
                Groups.Add(new RosterChoiceVM(item.Key,item.Title,GroupActive42(item.Key),ChooseGroup,
                    item.Subtitle,image,item.Mark,item.Status){BattleLabel=h});
            }
            Notify("RoleList","StandardList","TroopTabs","StationTabs","ReportTabs","AnyWar55","MajorWar55","KeyWar55","WarCount55","GroupName","GroupRole","GroupRank","GroupCulture","GroupPost","GroupFiltered","RosterFiltered42","RosterFilters42","NoRosterFilters42");
            Notify("PostTab31","GroupPosting","ColumnTabs","GroupColumn","AwayReports","ShowReportSwitch","ShowBatchButton","ReportSwitchLabel");
            Notify("GroupHeader","ColumnName","ColumnCount","GroupPage","GroupPaged","HavePreviousGroup","HaveNextGroup");
        }
        private void SortPeople()
        {
            var view=source.Where(p=>InBattle || (RosterFiltered42?ThroughFilters42(p,false):group==""||GroupOf(p)==group));
            visible=InBattle?SortBattle(view).ToList():OrderByMetric(view).ToList();
            if(PersonalReportList || (InBattle && search.TrimStart().StartsWith("#",StringComparison.Ordinal)))BindServiceBattles();
            NarrowSelection();soldierPage=0;
            ShowPeople(0);
        }
        private void ShowPeople(int at)
        {
            Soldiers.Clear();
            foreach(var p in visible.Skip(soldierPage*PageSize).Take(PageSize))
            {
                Soldiers.Add(SoldierRow(p));
            }
            ChoosePerson(Soldiers.Count==0?null:Soldiers[Math.Min(at,Soldiers.Count-1)]);
            Notify("MetricView41","ScopeView41","SortMetric41","Ascending41","Descending41","ListHeader","SortTitle","PeoplePaged","SoldierPage","HavePrevious","HaveNext","EmptyHint","FallenAction");
        }
        private void ChoosePerson(RosterChoiceVM row)
        {
            SetDetail(0);
            foreach(var item in Soldiers) item.Active=item==row;
            Card=new SoldierCardVM(row==null?null:row.Person,row==null?"":row.PortraitId,day,book);
            Card.OpenOrigin=ShowOrigin;
            Card.OpenAtlas43=ExecuteAtlas43;
            Card.OpenKills=ExecuteKillDetails;
            Card.OpenReports=ExecuteServiceReports;
            OnPropertyChangedWithValue(Card,"Card");
            Notify("OwnCampLabel","HasOwnCamp","OwnUnit","OwnUnitSize","NoOwnCamp","HasOfficerRecord","NoOfficerRecord");
            Notify("HaveCard","IsEmpty","CommissionLabel","CanCommission","RecordAction","CanOpenRecord");
            UpdateTools();
            if(GroupPosting)Tip(PostingHelp());
        }
        internal void Move(int delta)
        {
            if(!HaveCard) return;
            int current=soldierPage*PageSize;
            while(current<visible.Count&&visible[current]!=Card.Person)current++;
            int next=current+delta;
            if(next<0 || next>=visible.Count)return;
            if(next/PageSize==soldierPage)ChoosePerson(Soldiers[next%PageSize]);
            else {soldierPage=next/PageSize;ShowPeople(next%PageSize);}
        }
        internal void Scroll(float x,float y,bool forward)
        {
            if(SortOpen || JumpOpen)return;
            if(ArchiveOpen)
            {
                if(x<463){if(forward)ExecuteIndexNext();else ExecuteIndexPrev();}
                else if(forward)ExecuteLeafNext();else ExecuteLeafPrev();
                return;
            }
            if(x>=1066 && x<1774 && y>=106 && y<970)
            {
                if(detail!=0){if(forward)ExecuteDetailNext();else ExecuteDetailPrev();}
                else if(HaveCard){if(forward)Card.ExecuteOlder();else Card.ExecuteNewer();}
                return;
            }
            if(y<222||y>=942)return;
            if(x>=24&&x<386)
            {
                if(forward)ExecuteGroupNext();else ExecuteGroupBack();
            }
            else if(x>=396&&x<1050)
            {
                if(PersonalReportList){if(forward)ExecuteGroupNext();else ExecuteGroupBack();}
                else if(forward)ExecuteNext();else ExecutePrevious();
            }
        }
        public void ExecuteClear() {SearchText="";}
        public void ExecuteAll()
        {
            if(InBattle){if(scope==UnitScope){scope=0;SortPeople();}ShowBrief();return;}
            if(GroupPosting)ClearRecallSelection();
            if(RosterFiltered42){Filter();return;}
            groupPage=0;group="";ShowGroups();SortPeople();
        }
        public void ExecuteSort()
        {
            if(JumpOpen)return;
            if(SortOpen){ExecuteCloseSort();return;}
            if(!NormalView || PickOpen || KeepDraft41())return;
            var labels=InBattle?scopes:sorting;
            sortOptions.Clear();
            for(int i=0;i<labels.Length;i++)
                sortOptions.Add(new RosterChoiceVM(i.ToString(),labels[i],i==(InBattle?scope:sort),ChooseSort));
            SortOpen=true;
            Notify("SortOpen","SortClosed","SortRoster","SortReport");
        }
        public void ExecuteCloseSort()
        {
            if(!SortOpen)return;
            SortOpen=false;
            Notify("SortOpen","SortClosed","SortRoster","SortReport");
        }
        private void ChooseSort(RosterChoiceVM option)
        {
            if(!SortOpen || !sortOptions.Contains(option))return;
            ExecuteCloseSort();
            if(option.Active || KeepDraft41())return;
            int value=Int32.Parse(option.Key);
            if(InBattle)scope=value;
            else {sort=value;reverse41=false;}
            SortPeople();
            if(InBattle)BattleListHint();
        }
        private void ShowGroupPage(int page){groupPage=page;ShowGroups();if(InBattle)BindServiceBattles();}
        public void ExecuteGroupBack() {if(HavePreviousGroup)ShowGroupPage(groupPage-1);}
        public void ExecuteGroupNext() {if(HaveNextGroup)ShowGroupPage(groupPage+1);}
        public void ExecutePrevious() {if(HavePrevious){soldierPage--;ShowPeople(0);}}
        public void ExecuteNext() {if(HaveNext){soldierPage++;ShowPeople(0);}}
        public void ExecuteClose() {requestClose(false);}
        public void ExecuteExport()
        {
            try { Report.Write(book,owner,date,day); Footer="导出成功 · 文档 / Mount and Blade II Bannerlord / YiGuMuster"; }
            catch(Exception e) {Footer="导出失败，请检查文档目录。"+e.Message;}
            Notify("Footer");
        }
    }
}
