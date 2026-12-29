using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed class RosterVM:ViewModel
    {
        internal const int PageSize=8;
        private static readonly string[] tabs={"在队","驻军","负伤","阵亡","离队","战绩排行","全册","已册封"};
        private static readonly string[] sorting={"军籍","击杀","资历"};
        private readonly Book book;
        private readonly RosterArt art;
        private readonly string owner,date;
        private readonly int day;
        private readonly List<RosterChoiceVM> groups=new List<RosterChoiceVM>();
        private List<Person> source,visible;
        private int section,sort,groupPage,soldierPage;
        private string search="",group="";
        private readonly Action<bool> requestClose;
        internal static string StateOf(Person p)
        {
            if(p.Exit==Commission.Granted)return "同伴 · "+p.CompanionStatus;
            return p.Stationed?Place(p)+(p.Wounded?" · 负伤":"驻军"):p.State;
        }
        private static string Place(Person p) {return String.IsNullOrEmpty(p.PostName)?"驻地未记":p.PostName;}
        private static long Score(Person p) {return (long)p.Kills+p.EstimatedKills;}
        private static int Last(int count) {return Math.Max(0,(count-1)/PageSize);}
        private static string Page(int current,int count) {return (current+1)+" / "+(Last(count)+1);}
        private static bool Matches(Person p,int tab)
        {
            switch(tab)
            {
                case 0:return p.Active;
                case 1:return p.Stationed;
                case 2:return (p.Active||p.Stationed||p.Career!=null)&&p.Wounded;
                case 3:return p.State=="阵亡"||p.CompanionStatus=="阵亡";
                case 4:return !p.Active&&!p.Stationed&&p.State!="阵亡"&&p.Exit!=Commission.Granted;
                case 7:return p.Exit==Commission.Granted;
                default:return true;
            }
        }
        private static bool Contains(string value,string q)
        {return value!=null&&value.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;}
        private static bool Matches(Person p,string q)
        {
            return Contains(p.Name,q)||Contains(p.Number,q)||Contains(p.Unit,q)||Contains(p.Origin,q)||
                Contains(p.Initial,q)||Contains(p.Post,q)||Contains(p.Bio,q)||Contains(p.Source,q)||
                Contains(StateOf(p),q)||Contains(p.Joined,q)||p.History.Any(h=>Contains(h,q));
        }

        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Sections {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Groups {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Soldiers {get;private set;}
        [DataSourceProperty] public SoldierCardVM Card {get;private set;}
        [DataSourceProperty] public string Owner {get;private set;}
        [DataSourceProperty] public string Date {get{return date;}}
        [DataSourceProperty] public string SearchHint {get{return "搜姓名、兵种、军籍、来源或经历";}}
        [DataSourceProperty] public string SearchText
        {
            get {return search;}
            set {
                value=value??"";
                if(search==value)return;
                search=value;OnPropertyChangedWithValue(value,"SearchText");
                Filter();
            }
        }
        [DataSourceProperty] public string GroupHeader {get{return (section==1?"驻地":"兵种")+"  ·  "+(groups.Count-1);}}
        [DataSourceProperty] public string ListHeader
        {
            get
            {
                string label=group==""?tabs[section]:groups.First(g=>g.Key==group).Title;
                return label+"  ·  "+visible.Count+" 人";
            }
        }
        [DataSourceProperty] public string SortTitle {get{return "排序 · "+sorting[sort];}}
        [DataSourceProperty] public string GroupPage {get{return Page(groupPage,groups.Count);}}
        [DataSourceProperty] public string SoldierPage {get{return Page(soldierPage,visible.Count);}}
        [DataSourceProperty] public bool HavePreviousGroup {get{return groupPage>0;}}
        [DataSourceProperty] public bool HaveNextGroup {get{return groupPage<Last(groups.Count);}}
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
        [DataSourceProperty] public string Footer {get;private set;}
        [DataSourceProperty] public string EmptyHint {get{return search.Trim().Length>0?"没有匹配结果，试试清空搜索或切换到全册。":"此栏暂时没有登记的士兵。";}}

        internal RosterVM(Book b,int today,string when,string leader,Action<bool> close,Func<string,int,string> portrait)
        {
            book=b;day=today;date=when;owner=leader;requestClose=close;
            Owner=leader+"  ·  累计登记 "+book.All.Count+" 人";
            Footer="战历含参战和随军     击杀合计含估算     可搜索地名或战斗类型     滚轮分栏翻页     上下键选人     Esc 关闭";
            art=new RosterArt(book.Seed,portrait);
            Sections=new MBBindingList<RosterChoiceVM>();
            Groups=new MBBindingList<RosterChoiceVM>();
            Soldiers=new MBBindingList<RosterChoiceVM>();
            if(!book.All.Any(p=>p.Active))section=6;
            for(int i=0;i<tabs.Length;i++)
            {
                int count=book.All.Count(p=>Matches(p,i));
                string title=tabs[i]+(i<5?" "+count:"");
                Sections.Add(new RosterChoiceVM(i.ToString(),title,i==section,ChooseSection));
            }
            Filter();
        }
        private void Notify(params string[] names) {foreach(var name in names) OnPropertyChanged(name);}
        private void ChooseSection(RosterChoiceVM tab)
        {
            section=Int32.Parse(tab.Key);
            foreach(var row in Sections) row.Active=row==tab;
            sort=section==5?1:0;
            Filter();
        }
        private string GroupOf(Person p) {return section==1?p.Post:p.Kind;}
        private static string GroupInfo(int count,int wounded)
        {
            return count+" 人   ·   负伤 "+wounded;
        }
        private void Filter()
        {
            string q=search.Trim();
            source=book.All.Where(p=>Matches(p,section)&&(q.Length==0||Matches(p,q))).ToList();
            groupPage=0;group="";
            groups.Clear();
            groups.Add(new RosterChoiceVM("",section==1?"全部驻地":"全部兵种",true,ChooseGroup,
                GroupInfo(source.Count,source.Count(p=>p.Wounded&&(p.Active||p.Stationed||p.Career!=null))),"","全"));
            foreach(var set in source.GroupBy(GroupOf).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal))
            {
                var p=set.First();
                var title=section==1?Place(p):p.Unit;
                var info=GroupInfo(set.Count(),set.Count(x=>x.Wounded&&(x.Active||x.Stationed||x.Career!=null)));
                var mark=String.IsNullOrEmpty(title)?"兵":title.Substring(0,Math.Min(title.Length,2));
                groups.Add(new RosterChoiceVM(set.Key,title,false,ChooseGroup,info,"",mark));
            }
            ShowGroups();
            SortPeople();
        }
        private void ChooseGroup(RosterChoiceVM row)
        {
            group=row.Key;
            foreach(var item in Groups) item.Active=item.Key==group;
            SortPeople();
        }
        private void ShowGroups()
        {
            Groups.Clear();
            foreach(var item in groups.Skip(groupPage*PageSize).Take(PageSize))
            {
                string image=section==1?"":art.Portrait(item.Key,0);
                Groups.Add(new RosterChoiceVM(item.Key,item.Title,item.Key==group,ChooseGroup,
                    item.Subtitle,image,item.Mark));
            }
            Notify("GroupHeader","GroupPage","HavePreviousGroup","HaveNextGroup");
        }
        private void SortPeople()
        {
            var view=source.Where(p=>group==""||GroupOf(p)==group);
            visible=(sort==1?view.OrderByDescending(Score).ThenBy(p=>p.No):
                     sort==2?view.OrderByDescending(p=>p.Days(day)).ThenBy(p=>p.No):
                     view.OrderByDescending(p=>p.No)).ToList();
            soldierPage=0;
            ShowPeople(0);
        }
        private void ShowPeople(int at)
        {
            Soldiers.Clear();
            foreach(var p in visible.Skip(soldierPage*PageSize).Take(PageSize))
            {
                string title=p.Name+"   "+p.Number;
                Soldiers.Add(new RosterChoiceVM(p.Number,title,false,ChoosePerson,p.Unit,
                    art.Portrait(p.Kind,p.No),p.Name.Substring(0,1),StateOf(p),Score(p)+" 杀",p));
            }
            ChoosePerson(Soldiers.Count==0?null:Soldiers[Math.Min(at,Soldiers.Count-1)]);
            Notify("ListHeader","SortTitle","SoldierPage","HavePrevious","HaveNext","EmptyHint");
        }
        private void ChoosePerson(RosterChoiceVM row)
        {
            foreach(var item in Soldiers) item.Active=item==row;
            Card=new SoldierCardVM(row==null?null:row.Person,row==null?"":row.PortraitId,day);
            OnPropertyChangedWithValue(Card,"Card");
            Notify("HaveCard","IsEmpty","CommissionLabel","CanCommission");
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
            if(y<171||y>=915)return;
            if(x>=25&&x<443)
            {
                if(forward)ExecuteGroupNext();else ExecuteGroupBack();
            }
            else if(x>=456&&x<1052)
            {
                if(forward)ExecuteNext();else ExecutePrevious();
            }
            else if(x>=1066&&x<1694&&HaveCard)
            {
                if(forward)Card.ExecuteOlder();else Card.ExecuteNewer();
            }
        }
        public void ExecuteClear() {SearchText="";}
        public void ExecuteAll() {groupPage=0;group="";ShowGroups();SortPeople();}
        public void ExecuteSort() {sort=(sort+1)%3;SortPeople();}
        public void ExecuteGroupBack() {if(HavePreviousGroup){groupPage--;ShowGroups();}}
        public void ExecuteGroupNext() {if(HaveNextGroup){groupPage++;ShowGroups();}}
        public void ExecutePrevious() {if(HavePrevious){soldierPage--;ShowPeople(0);}}
        public void ExecuteNext() {if(HaveNext){soldierPage++;ShowPeople(0);}}
        public void ExecuteClose() {requestClose(false);}
        public void ExecuteClassic() {requestClose(true);}
        public void ExecuteExport()
        {
            try { Report.Write(book,owner,date,day); Footer="已导出全册至 文档 / Mount and Blade II Bannerlord / YiGuMuster"; }
            catch(Exception e) {Footer="导出失败，请检查文档目录。"+e.Message;}
            Notify("Footer");
        }
    }
}
