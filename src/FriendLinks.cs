using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterChoiceVM
    {
        private Action<int> openFriend;
        private string[] friendNames;
        [DataSourceProperty] public bool CanVisitPerson {get;internal set;}
        [DataSourceProperty] public bool FriendShortcut {get;private set;}
        [DataSourceProperty] public bool PlainIndex {get{return !FriendShortcut;}}
        [DataSourceProperty] public bool MultiFriends {get{return friendNames!=null;}}
        [DataSourceProperty] public bool HasFriend1 {get{return MultiFriends && friendNames.Length>0;}}
        [DataSourceProperty] public bool HasFriend2 {get{return MultiFriends && friendNames.Length>1;}}
        [DataSourceProperty] public bool HasFriend3 {get{return MultiFriends && friendNames.Length>2;}}
        [DataSourceProperty] public bool HasFriend4 {get{return MultiFriends && friendNames.Length>3;}}
        [DataSourceProperty] public string Friend1 {get{return HasFriend1?friendNames[0]:"";}}
        [DataSourceProperty] public string Friend2 {get{return HasFriend2?friendNames[1]:"";}}
        [DataSourceProperty] public string Friend3 {get{return HasFriend3?friendNames[2]:"";}}
        [DataSourceProperty] public string Friend4 {get{return HasFriend4?friendNames[3]:"";}}
        internal void LinkIndex(Action visit)
        {
            FriendShortcut=true;
            openFriend=i=>{if(i==0)visit();};
        }
        internal void LinkNames(string[] names,Action<int> visit)
        {
            friendNames=names;
            openFriend=i=>{if(i>=0 && i<names.Length)visit(i);};
        }
        public void ExecuteFriend1(){if(openFriend!=null)openFriend(0);}
        public void ExecuteFriend2(){if(openFriend!=null)openFriend(1);}
        public void ExecuteFriend3(){if(openFriend!=null)openFriend(2);}
        public void ExecuteFriend4(){if(openFriend!=null)openFriend(3);}
    }

    public sealed partial class RosterVM
    {
        private CorpsUnit OwnCamp {get{return HaveCard?book.CorpsOf(Card.Person):null;}}
        [DataSourceProperty] public bool HasOwnCamp {get{return OwnCamp!=null;}}
        [DataSourceProperty] public string OwnCampLabel
        {
            get
            {
                var unit=OwnCamp;
                return unit==null?"":unit.Name+" 〉";
            }
        }
        public void ExecuteOwnCamp()
        {
            if(!ArchiveOpen && HasOwnCamp)BeginArchive(3,Card.Person);
        }
        private void FocusListedMember(Person person)
        {
            int at=person==null?-1:visible.IndexOf(person);
            if(at<0 || (HaveCard && Card.Person==person))return;
            soldierPage=at/PageSize;
            ShowPeople(at%PageSize);
        }
        private void OpenCampMembers(CorpsUnit unit)
        {
            if(!AtCamp || !CanBrowseArchive || unit==null ||
               unit!=camp27 || !book.Corps.Contains(unit))return;
            var focus=subject27;
            RememberFriendPage();
            CloseArchive27();SetArchiveQuery("");
            batch=false;grouping=RosterGrouping.Name;
            rosterCamp=unit;
            SwitchSection(12);
            FocusListedMember(focus);
        }

        private RosterChoiceVM PaperRow(LedgerLeaf.Entry entry)
        {
            bool linked=entry.Target!=null || entry.CohortLeaf>0;
            Action<RosterChoiceVM> click=null;
            if(linked)click=r=>{
                if(!Illustrated || !CanBrowseArchive || !stripes.Contains(r))return;
                if(entry.Target!=null)Visit(entry.Target);
                else Leaf27(entry.CohortLeaf);
            };
            var row=new RosterChoiceVM("",Clip(entry.Label,AtAnnals?11:linked?7:9),false,click,
                entry.Friends==null?Clip(entry.Body,AtAnnals?22:18):"","","",Clip(entry.Note,AtAnnals?23:34),
                Clip(entry.Value,AtAnnals?5:8),entry.Target);
            row.CanVisitPerson=linked;
            if(entry.Friends!=null)
                row.LinkNames(entry.Friends.Select(p=>Clip(p.Name,4)).ToArray(),i=>{
                    if(Illustrated && CanBrowseArchive && stripes.Contains(row))Visit(entry.Friends[i]);
                });
            return row;
        }

        // Navigation is transient. Remember identities and filters instead of
        // holding on to pages, rendered portraits or stale command handlers.
        private sealed class FriendPage
        {
            internal int WarGrade55;
            internal int Shelf,Index,Leaf,Reading,CampTab;
            internal Person Subject,Card;
            internal CorpsUnit Camp,RosterCamp;
            internal string Selected,Query,Group,GroupTitle,GroupMark,Search,Unit;
            internal int Section,GroupPage,Sort,Scope;
            internal bool Reverse;
            internal bool Batch;
            internal WarReport Report;
            internal RosterGrouping Grouping,PostGrouping,ColumnGrouping;
            internal RosterFilter42[] Filters;
        }
        private readonly List<FriendPage> previousFriends=new List<FriendPage>();
        [DataSourceProperty] public bool CanFriendBack
        {
            get{return previousFriends.Count!=0 && !ArchiveOpen && !Panel && !CanReturnFromReport;}
        }
        [DataSourceProperty] public string FriendBackLabel
        {
            get
            {
                if(previousFriends.Count==0)return "";
                int from=previousFriends[previousFriends.Count-1].Shelf;
                return from==2?"返回英烈祠":from==3?"返回部曲":"返回同袍录";
            }
        }
        private void RememberFriendPage()
        {
            if(previousFriends.Count>=24)previousFriends.RemoveAt(0);
            previousFriends.Add(CaptureRoster());
        }
        private FriendPage CaptureRoster()
        {
            var activeGroup=groups.FirstOrDefault(x=>x.Key==group);
            return new FriendPage{
                Shelf=shelf,Index=indexPage,Leaf=leaf,Reading=reading==null?-1:readPage,
                CampTab=campTab,Subject=subject27,Camp=camp27,RosterCamp=rosterCamp,
                Selected=archiveKey,Query=archiveQuery,
                Card=HaveCard?Card.Person:null,Section=section,WarGrade55=grade55,Group=group,GroupPage=groupPage,
                GroupTitle=activeGroup==null?"":activeGroup.Title,GroupMark=activeGroup==null?"":activeGroup.Mark,
                Search=search,Sort=sort,Reverse=reverse41,Scope=scope,Unit=selectedUnit,Batch=batch,Report=currentReport,
                Filters=filters42.Values.SelectMany(items=>items.Values).ToArray(),
                Grouping=grouping,PostGrouping=postGrouping,ColumnGrouping=columnGrouping
            };
        }
        private void RestoreUnderlyingRoster(FriendPage prior,bool linkedReport=false)
        {
            grouping=prior.Grouping;postGrouping=prior.PostGrouping;columnGrouping=prior.ColumnGrouping;
            currentReport=prior.Report;batch=prior.Batch;
            rosterCamp=prior.RosterCamp;
            SwitchSection(prior.Section,linkedReport);grade55=prior.WarGrade55;
            sort=prior.Sort;reverse41=prior.Reverse;
            search=prior.Search;OnPropertyChangedWithValue(SearchText,"SearchText");
            currentReport=prior.Report;
            foreach(var filter in prior.Filters)AddFilter42(filter);
            RefreshGroups(false);
            if(InBattle){scope=prior.Scope;selectedUnit=prior.Unit;}
            else if(prior.Group!="" && !RosterFiltered42)
            {
                // Renaming someone on the destination card can empty the old
                // group. Keep it empty rather than silently widening selection.
                group=prior.Group;
                if(!groups.Any(x=>x.Key==group))
                    groups.Insert(1,new RosterChoiceVM(group,prior.GroupTitle,true,ChooseGroup,"0 人","",prior.GroupMark));
            }
            groupPage=Math.Min(prior.GroupPage,Last(groups.Count));
            ShowGroups();SortPeople();
            FocusListedMember(prior.Card);
        }
        public void ExecuteFriendBack()
        {
            if(!CanFriendBack)return;
            var prior=previousFriends[previousFriends.Count-1];
            previousFriends.RemoveAt(previousFriends.Count-1);
            RestoreUnderlyingRoster(prior);
            shelf=prior.Shelf;subject27=prior.Subject;friends27=null;
            camp27=prior.Camp;campTab=prior.CampTab;
            SetArchiveQuery(prior.Query);
            FillArchive();
            if(AtCamp && prior.Camp!=null && prior.Camp!=camp27 && book.Corps.Contains(prior.Camp))
            {
                // The camp might have changed its name or officers since the
                // search. Follow the actual camp, even if its old label no longer matches.
                SetArchiveQuery("");camp27=prior.Camp;campTab=prior.CampTab;
                FillArchive();
            }
            // Re-resolve by the stable key. A rename may have removed a row
            // from a search, in which case the fresh result list is retained.
            if(AtShrine && prior.Selected=="")ShrineOverview();
            else if((AtFriends || AtShrine) && prior.Selected!="")
            {
                var active=index27.FirstOrDefault(r=>r.Key==prior.Selected);
                if(active!=null)active.ExecuteChoose();
            }
            indexPage=AtCamp && prior.Camp!=null && prior.Camp.Name!=prior.Selected?
                Math.Max(0,index27.FindIndex(r=>r.Key==archiveKey))/PageSize:prior.Index;
            ShowIndex27();
            Leaf27(Math.Min(prior.Leaf,leaves.Count-1));
            if(prior.Reading>=0 && CanRead)
            {
                ExecuteReadSheet();
                if(reading!=null){readPage=Math.Min(prior.Reading,reading.Count-1);Paint27();}
            }
        }
    }
}
