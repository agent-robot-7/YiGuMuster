using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TaleWorlds.Library;
using YiGuTroops;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // The underlying archive, hall and roster stay exactly where they were.
        // A pick is an ephemeral basket, independent of Squad and recall orders.
        private sealed class Picker41
        {
            internal string Title,Verb,Query="";
            internal bool Multi;
            internal int Page,GroupPage,Sort;
            internal bool Reverse,OrderOpen;
            internal Person Shortcut;
            internal RosterGrouping Mode=RosterGrouping.Name;
            internal List<Person> Source,Visible;
            internal Dictionary<int,WarRow> Battle;
            internal List<PickGroup41> Groups;
            internal int Hits;
            // Nonempty sets only. A cleared dimension places no restriction on the others.
            internal readonly Dictionary<RosterGrouping,HashSet<string>> Filters=new Dictionary<RosterGrouping,HashSet<string>>();
            internal readonly Dictionary<RosterGrouping,int> Pages=new Dictionary<RosterGrouping,int>();
            internal readonly HashSet<Person> Chosen=new HashSet<Person>();
            internal Func<Person,string> Note;
            internal readonly Dictionary<Person,string> Details=new Dictionary<Person,string>();
            internal Action<List<Person>> Done;
        }
        private sealed class PickGroup41
        {
            internal string Id,Label;
            internal int Rank,Count;
        }
        private Picker41 pick41;
        // Six group rows plus a persistent "all" row on every page.
        private const int PickGroupSize41=6;
        private readonly MBBindingList<RosterChoiceVM> pickRows41=new MBBindingList<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> pickGroups41=new MBBindingList<RosterChoiceVM>();
        private SoldierCardVM pickCard41=new SoldierCardVM(null,"",0);

        [DataSourceProperty] public bool PickOpen {get{return pick41!=null;}}
        [DataSourceProperty] public string PickTitle {get{return PickOpen?pick41.Title:"";}}
        [DataSourceProperty] public bool PickMulti {get{return PickOpen && pick41.Multi;}}
        [DataSourceProperty] public bool PickCanAccept {get{return PickOpen && pick41.Chosen.Count>0 &&
            (PickMulti || (pick41.Chosen.Count==1 && pick41.Chosen.Contains(PickCard.Person)));}}
        [DataSourceProperty] public string PickAcceptLabel {get{return PickOpen?pick41.Verb:"";}}
        [DataSourceProperty] public string PickSearch
        {
            get{return PickOpen?pick41.Query:"";}
            set
            {
                if(!PickOpen || (value??"")==pick41.Query)return;
                pick41.Query=value??"";
                FilterPick41(true);
            }
        }
        [DataSourceProperty] public string PickSummary
        {
            get
            {
                if(!PickOpen)return "";
                string chosen=PickMulti?pick41.Chosen.Count+" 人":
                    PickCanAccept?PickCard.Person.Number+" "+Clip(PickCard.Person.Name,5):"0 人";
                return "筛中 "+pick41.Visible.Count+" 人   ·   已选 "+chosen;
            }
        }
        [DataSourceProperty] public SoldierCardVM PickCard {get{return pickCard41;}}
        [DataSourceProperty] public bool PickHasCard {get{return PickOpen && PickCard.Person!=null;}}
        [DataSourceProperty] public bool PickEmpty {get{return PickOpen && !PickHasCard;}}
        [DataSourceProperty] public string PickEmptyText42 {get{return PickOpen && (PickFiltered42 || pick41.Query.Trim()!="")?
            "没有符合筛选条件的将士":"暂无合适人选";}}
        [DataSourceProperty] public bool PickFiltered42 {get{return PickOpen && pick41.Filters.Count!=0;}}
        [DataSourceProperty] public string PickFilters42
        {
            get
            {
                if(!PickFiltered42)return "";
                var labels=new List<string>();
                foreach(var mode in filterOrder42)
                {
                    HashSet<string> selected;
                    if(!pick41.Filters.TryGetValue(mode,out selected))continue;
                    string name=mode==RosterGrouping.Role?"类别":mode==RosterGrouping.Rank?"阶数":mode==RosterGrouping.Culture?"文化":"名称";
                    labels.Add(name+" "+selected.Count);
                }
                return String.Join(" · ",labels);
            }
        }
        [DataSourceProperty] public string PickInfo {get{return PickHasCard?Clip(PickNote41(PickCard.Person),27):"";}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> PickRows {get{return pickRows41;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> PickGroups {get{return pickGroups41;}}
        [DataSourceProperty] public bool PickName {get{return PickOpen && pick41.Mode==RosterGrouping.Name;}}
        [DataSourceProperty] public bool PickRole {get{return PickOpen && pick41.Mode==RosterGrouping.Role;}}
        [DataSourceProperty] public bool PickRank {get{return PickOpen && pick41.Mode==RosterGrouping.Rank;}}
        [DataSourceProperty] public bool PickCulture {get{return PickOpen && pick41.Mode==RosterGrouping.Culture;}}
        [DataSourceProperty] public string PickSortLabel {get{return !PickOpen?"":pick41.Sort==1?"战历":pick41.Sort==2?"击杀":pick41.Sort==3?"军籍":"原序";}}
        [DataSourceProperty] public string PickPage {get{return PickOpen?Page(pick41.Page,pick41.Visible.Count):"";}}
        [DataSourceProperty] public bool PickPrev {get{return PickOpen && pick41.Page>0;}}
        [DataSourceProperty] public bool PickNext {get{return PickOpen && pick41.Page<Last(pick41.Visible.Count);}}
        [DataSourceProperty] public bool PickGroupPrev {get{return PickOpen && pick41.GroupPage>0;}}
        [DataSourceProperty] public bool PickGroupNext {get{return PickOpen && (pick41.GroupPage+1)*PickGroupSize41<pick41.Groups.Count;}}
        [DataSourceProperty] public string PickGroupPage
        {
            get{return PickOpen?PageText(pick41.GroupPage,(pick41.Groups.Count+PickGroupSize41-1)/PickGroupSize41):"";}
        }

        private void PickOne41(string title,IEnumerable<Person> source,Action<Person> done,string verb,Func<Person,string> note=null)
        {
            if(done!=null)StartPick41(title,source,people=>done(people[0]),verb,note,false);
        }
        private void PickMany41(string title,IEnumerable<Person> source,Action<List<Person>> done,string verb,Func<Person,string> note=null)
        {
            if(done!=null)StartPick41(title,source,done,verb,note,true);
        }
        private void PickBattle41(string title,IEnumerable<Person> source,Action<Person> done,string verb,
            Func<Person,string> note,Dictionary<int,WarRow> rows)
        {
            if(done!=null && rows!=null)
                StartPick41(title,source,people=>done(people[0]),verb,note,false,rows);
        }
        private void StartPick41(string title,IEnumerable<Person> candidates,Action<List<Person>> done,string verb,
            Func<Person,string> note,bool many,Dictionary<int,WarRow> battleRows=null)
        {
            if(PickOpen || candidates==null)return;
            RosterHint42.HideActive();
            var people=candidates.Where(book.Known40).Where(p=>battleRows==null || battleRows.ContainsKey(p.No)).Distinct().ToList();
            pick41=new Picker41{Source=people,Title=Clip(title,18),Verb=Clip(verb,10),Multi=many,Done=done,Note=note,Battle=battleRows};
            var focus=HallOpen?subject40:HaveCard?Card.Person:null;
            if(!many && !ArchiveOpen && !DutyOpen && battleRows==null && people.Contains(focus))pick41.Shortcut=focus;
            DividePick41(RosterGrouping.Name);
        }
        private void ClosePick41()
        {
            pick41=null;
            pickGroups41.Clear();pickRows41.Clear();
            pickCard41=new SoldierCardVM(null,"",day);
            PaintPick41();
        }
        public void ExecutePickCancel(){if(PickOpen)ClosePick41();}
        public void ExecutePickAccept()
        {
            if(!PickCanAccept)return;
            var d=pick41;
            var picked=d.Source.Where(d.Chosen.Contains).ToList();
            ClosePick41(); // The callback may open another picker or a confirmation.
            if(picked.Count>0 && picked.All(book.Known40))d.Done(picked);
        }
        public void ExecutePickClear(){ResetPick42(true);}
        public void ExecutePickReset42(){ResetPick42(false);}
        private void ResetPick42(bool clearSearch)
        {
            if(!PickOpen)return;
            pick41.Filters.Clear();pick41.Pages.Clear();pick41.GroupPage=0;
            if(clearSearch)pick41.Query="";
            FilterPick41(true);
        }
        public void ExecutePickNone()
        {
            if(!PickCanAccept)return;
            pick41.Chosen.Clear();FilterPick41(false);
        }
        public void ExecutePickAll()
        {
            if(!PickMulti || pick41.Visible.Count==0)return;
            pick41.Chosen.UnionWith(pick41.Visible);FilterPick41(false);
        }
        [DataSourceProperty] public bool PickUp {get{return PickOpen && pick41.Reverse;}}
        [DataSourceProperty] public bool PickDown {get{return !PickUp;}}
        public void ExecutePickReverse()
        {
            if(!PickOpen)return;
            pick41.Reverse=!pick41.Reverse;FilterPick41(true);
        }
        [DataSourceProperty] public bool PickShortcut {get{return PickOpen && pick41.Shortcut!=null;}}
        [DataSourceProperty] public string PickShortcutLabel {get{return PickShortcut?"选 "+Clip(pick41.Shortcut.Name,6)+"  "+pick41.Shortcut.Number:"";}}
        public void ExecutePickShortcut(){if(PickShortcut)FocusCandidate41(pick41.Shortcut);}
        private void FocusCandidate41(Person p)
        {
            if(!PickOpen || p==null || PickMulti || !pick41.Source.Contains(p))return;
            ResetPick42(true);
            int index=pick41.Visible.IndexOf(p);
            if(index<0)return;
            pick41.Page=index/PageSize;
            pick41.Chosen.Clear();pick41.Chosen.Add(p);ShowPickRows41(p);
        }
        [DataSourceProperty] public bool PickOrderOpen {get{return PickOpen && pick41.OrderOpen;}}
        [DataSourceProperty] public bool PickOrderClosed {get{return !PickOrderOpen;}}
        public void ExecutePickSort()
        {
            if(!PickOpen)return;
            pick41.OrderOpen=!pick41.OrderOpen;
            Notify("PickOrderOpen","PickOrderClosed");
        }
        private void SetPickOrder41(int index)
        {
            if(!PickOrderOpen)return;
            ExecutePickSort();
            if(pick41.Sort==index)return;
            pick41.Reverse=false;pick41.Sort=index;
            FilterPick41(true);
        }
        public void ExecutePickOriginal(){SetPickOrder41(0);}
        public void ExecutePickCombat(){SetPickOrder41(1);}
        public void ExecutePickKills(){SetPickOrder41(2);}
        public void ExecutePickNumber(){SetPickOrder41(3);}
        public void ExecutePickPrev(){if(PickPrev){pick41.Page--;ShowPickRows41(null);}}
        public void ExecutePickNext(){if(PickNext){pick41.Page++;ShowPickRows41(null);}}
        public void ExecutePickGroupPrev(){if(PickGroupPrev){pick41.GroupPage--;ShowPickGroups41();PaintPick41();}}
        public void ExecutePickGroupNext(){if(PickGroupNext){pick41.GroupPage++;ShowPickGroups41();PaintPick41();}}
        public void ExecutePickName(){DividePick41(RosterGrouping.Name);}
        public void ExecutePickRole(){DividePick41(RosterGrouping.Role);}
        public void ExecutePickRank(){DividePick41(RosterGrouping.Rank);}
        public void ExecutePickCulture(){DividePick41(RosterGrouping.Culture);}

        private string PickNote41(Person p)
        {
            string text;
            if(!pick41.Details.TryGetValue(p,out text))
            {
                text=pick41.Note==null?null:pick41.Note(p);
                if(String.IsNullOrWhiteSpace(text))text=StateOf(p);
                pick41.Details.Add(p,(text??"").Replace('\n',' ').Replace('\r',' '));
            }
            return pick41.Details[p];
        }
        private bool MatchPick41(Person p,string q)
        {
            if(q=="")return true;
            if(q=="收藏")return p.Favorite;
            if(q=="自选队")return p.Squad;
            if(q=="已选")return pick41.Chosen.Contains(p);
            if(pick41.Battle!=null)
            {
                var battleRow=pick41.Battle[p.No];
                if(q=="阵亡")return battleRow.Dead;
                if(q=="负伤")return battleRow.Wounded;
                if(q=="破将")return battleRow.Officers.Length>0;
                if(q=="高阶")return battleRow.Elites.Any(e=>e.TotalKills>0);
                if(q[0]!='#' && Contains(battleRow.Unit,q))return true;
            }
            if(q=="驻军")return p.Stationed;
            if(q=="在队")return p.Active;
            if(q=="负伤")return p.Wounded;
            if(q=="分队")return p.Detached;
            if(q[0]=='#')
            {
                int n;
                return Int32.TryParse(q.Substring(1),out n) && p.No==n;
            }
            return Contains(p.Name,q) || Contains(p.Number,q) || Contains(p.Unit,q) ||
                Contains(StateOf(p),q) || Contains(p.DisplayTitle,q) || Contains(p.Memo,q) ||
                InUnit(p,q) || Contains(PickNote41(p),q);
        }
        private string PickKey41(Person p){return GroupOf(p,pick41.Mode);}
        private void DividePick41(RosterGrouping mode)
        {
            if(!PickOpen)return;
            var d=pick41;
            d.Pages[d.Mode]=d.GroupPage;d.Mode=mode;d.Pages.TryGetValue(mode,out d.GroupPage);
            if(PickRole)
                d.Groups=Branches.Names.Select(n=>new PickGroup41{Id=n,Label=n}).ToList();
            else
            {
                var rows=new List<PickGroup41>();
                foreach(var set in d.Source.GroupBy(PickKey41))
                {
                    var p=set.First();
                    int rank=PickRank?Facet(p).Tier:0;
                    string name=PickName?(String.IsNullOrEmpty(p.Unit)?"兵种未详":p.Unit):
                        PickRank?(rank<0?"阶数未详":rank+" 阶"):Facet(p).CultureName;
                    rows.Add(new PickGroup41{Id=set.Key,Label=name,Rank=rank});
                }
                d.Groups=rows.OrderByDescending(x=>x.Rank).ThenBy(x=>x.Id=="~unlisted~")
                    .ThenBy(x=>x.Label,StringComparer.Create(CultureInfo.GetCultureInfo("zh-CN"),false))
                    .ThenBy(x=>x.Id,StringComparer.Ordinal).ToList();
                foreach(var same in d.Groups.GroupBy(x=>x.Label).Where(g=>g.Count()>1))
                {
                    int index=0;
                    foreach(var row in same)row.Label+=" · "+(++index);
                }
            }
            d.GroupPage=Math.Min(d.GroupPage,Math.Max(0,d.Groups.Count-1)/PickGroupSize41);
            FilterPick41(true);
        }
        private void FilterPick41(bool reset)
        {
            var d=pick41;
            string q=d.Query.Trim();
            // Counts ignore only the current dimension so another choice in
            // the same list always shows the people it can add to the union.
            var counts=new Dictionary<string,int>(StringComparer.Ordinal);
            var matches=new List<Person>();
            HashSet<string> current;
            d.Filters.TryGetValue(d.Mode,out current);
            d.Hits=0;
            foreach(var p in d.Source)
            {
                bool eligible=true;
                foreach(var selected in d.Filters)
                    if(selected.Key!=d.Mode && !selected.Value.Contains(GroupOf(p,selected.Key)))
                    {eligible=false;break;}
                if(!eligible || !MatchPick41(p,q))continue;
                d.Hits++;
                string key=PickKey41(p);
                int count;counts.TryGetValue(key,out count);counts[key]=count+1;
                if(current==null || current.Contains(key))matches.Add(p);
            }
            foreach(var groupRow in d.Groups)counts.TryGetValue(groupRow.Id,out groupRow.Count);
            IEnumerable<Person> rows=matches;
            if(d.Sort==1)rows=rows.OrderByDescending(p=>p.Battles);
            if(d.Sort==2)rows=rows.OrderByDescending(p=>d.Battle==null?p.TotalKills:d.Battle[p.No].TotalKills);
            if(d.Sort==3)rows=rows.OrderByDescending(p=>p.No);
            if(d.Reverse)rows=rows.Reverse();
            d.Visible=rows.ToList();
            d.Page=reset?0:Math.Min(d.Page,Last(d.Visible.Count));
            ShowPickGroups41();
            ShowPickRows41(reset?null:pickCard41.Person);
        }
        private void ShowPickGroups41()
        {
            var d=pick41;
            pickGroups41.Clear();
            var all=PickName?"全部兵种":PickRank?"全部阶数":PickCulture?"全部文化":"全部类别";
            // Reports contain a historical label, never a stable troop ID.
            // Do not infer a culture, tier or category from that old label.
            if(d.Battle!=null)all+=" · 按现军籍";
            HashSet<string> current;
            d.Filters.TryGetValue(d.Mode,out current);
            pickGroups41.Add(new RosterChoiceVM("",all,current==null,ChoosePickGroup41,"","","全","",d.Hits+" 人"));
            foreach(var g in d.Groups.Skip(d.GroupPage*PickGroupSize41).Take(PickGroupSize41))
            {
                string portrait=PickName && g.Id!="~unlisted~"?art.Portrait(g.Id,0):"";
                pickGroups41.Add(new RosterChoiceVM(g.Id,g.Label,current!=null && current.Contains(g.Id),ChoosePickGroup41,
                    "",portrait,StringInfo.GetNextTextElement(g.Label),"",g.Count+" 人"));
            }
        }
        private void ChoosePickGroup41(RosterChoiceVM row)
        {
            if(!PickOpen || !pickGroups41.Contains(row))return;
            var d=pick41;
            if(row.Key=="")d.Filters.Remove(d.Mode);
            else
            {
                HashSet<string> selected;
                if(!d.Filters.TryGetValue(d.Mode,out selected))
                    d.Filters[d.Mode]=selected=new HashSet<string>(StringComparer.Ordinal);
                if(!selected.Add(row.Key))selected.Remove(row.Key);
                if(selected.Count==0)d.Filters.Remove(d.Mode);
            }
            FilterPick41(true);
        }
        private void ChoosePickRow41(RosterChoiceVM row)
        {
            if(!PickOpen || !pickRows41.Contains(row))return;
            var p=row.Person;
            if(!PickMulti)pick41.Chosen.Clear();
            if(!pick41.Chosen.Add(p))pick41.Chosen.Remove(p);
            if(pick41.Query.Trim()=="已选")FilterPick41(false);
            else ShowPickRows41(p);
        }
        private void ShowPickRows41(Person focus)
        {
            var d=pick41;
            pickRows41.Clear();
            var page=d.Visible.Skip(d.Page*PageSize).Take(PageSize).ToList();
            // A single-person order must name the person shown on the right.
            // Only multi-select can carry a choice onto a different page.
            if(!d.Multi && d.Chosen.Count!=0)
            {
                var chosen=d.Chosen.First();
                if(page.Contains(chosen))focus=chosen;
                else d.Chosen.Clear();
            }
            if(focus==null || !page.Contains(focus))
                focus=page.FirstOrDefault(d.Chosen.Contains)??page.FirstOrDefault();
            foreach(var p in page)
            {
                string status=StateOf(p),kills=p.TotalKills+" 杀",unit=p.Unit;
                if(d.Battle!=null)
                {
                    var r=d.Battle[p.No];
                    kills="本场 "+r.TotalKills+" 杀";
                    status=r.Dead?"阵亡":r.Wounded?"负伤":r.Officers.Length>0?"破将 "+r.Officers.Length:r.First?"初功":"参战";
                    unit=String.IsNullOrWhiteSpace(r.Unit)?"现为 "+p.Unit:"战时 "+r.Unit;
                }
                pickRows41.Add(new RosterChoiceVM(p.Number,p.Name,p==focus,ChoosePickRow41,unit,
                    art.Portrait(p.Kind,p.No),StringInfo.GetNextTextElement(p.Name),Clip(status,9),kills,p)
                    {MarkedForRecall=d.Chosen.Contains(p)});
            }
            if(pickCard41.Person!=focus)
                pickCard41=new SoldierCardVM(focus,focus==null?"":art.Portrait(focus.Kind,focus.No),day,book);
            PaintPick41();
        }
        private void PaintPick41()
        {
            Notify("Desk50","DeskList50","Seek50","First50","Second50","Third50","Empty50");
            OnPropertyChangedWithValue(pickCard41,"PickCard");
            Notify("MainShown41","HallShown41","ArchiveShown41","DutyShown41","KitOpen41");
            Notify("PickShortcut","PickShortcutLabel","PickOpen","PickOrderOpen","PickOrderClosed","PickTitle","PickSearch","PickAcceptLabel","PickMulti","PickCanAccept","PickInfo",
                "PickSummary","PickHasCard","PickEmpty","PickEmptyText42","PickFiltered42","PickFilters42","PickRole","PickRank","PickName","PickCulture",
                "PickUp","PickDown","PickSortLabel","PickGroupPage","PickPage","PickPrev","PickNext","PickGroupPrev","PickGroupNext");
        }
    }
}
