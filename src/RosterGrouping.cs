using System;
using YiGuTroops;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    internal enum RosterGrouping { Name, Role, Rank, Culture, Post, Column, Posting }

    public sealed partial class RosterVM
    {
        // One cache per open roster. No derived data is added to a campaign save.
        private readonly Dictionary<string,UnitFacet> facets=new Dictionary<string,UnitFacet>(StringComparer.Ordinal);
        private RosterGrouping grouping=RosterGrouping.Name,postGrouping=RosterGrouping.Post;
        private bool PostedSection {get{return section==1||section==11;}}
        private RosterGrouping Division {get{return ColumnTabs?columnGrouping:
            section==11 && postGrouping==RosterGrouping.Posting?RosterGrouping.Post:PostedSection?postGrouping:grouping;}}
        [DataSourceProperty] public string PostTab31 {get{return section==11 && book.Marching.Count>0?"原队":"驻地";}}
        private bool ByPost {get{return Division==RosterGrouping.Post;}}
        [DataSourceProperty] public bool TroopTabs {get{return !InBattle&&!PostedSection&&!ColumnTabs;}}
        [DataSourceProperty] public bool StationTabs {get{return !InBattle&&PostedSection;}}
        [DataSourceProperty] public bool ReportTabs {get{return InBattle;}}
        [DataSourceProperty] public bool GroupName {get{return Division==RosterGrouping.Name;}}
        [DataSourceProperty] public bool GroupRole {get{return Division==RosterGrouping.Role;}}
        [DataSourceProperty] public bool GroupRank {get{return Division==RosterGrouping.Rank;}}
        [DataSourceProperty] public bool GroupCulture {get{return Division==RosterGrouping.Culture;}}
        [DataSourceProperty] public bool GroupPost {get{return ByPost;}}
        [DataSourceProperty] public bool GroupPosting {get{return Division==RosterGrouping.Posting;}}
        [DataSourceProperty] public bool GroupFiltered {get{return !InBattle&&(RosterFiltered42 || group!="");}}
        private string GroupCaption
        {
            get {return GroupPosting?"批次":GroupColumn?"分队":ByPost?PostTab31:GroupRole?"类别":GroupRank?"阶数":GroupCulture?"文化":"兵种";}
        }

        private UnitFacet Facet(Person p)
        {
            string id=p.Kind??"";
            UnitFacet f;
            if(!facets.TryGetValue(id,out f))facets[id]=f=UnitFacet.Lookup(id);
            return f;
        }
        private static string KeyOrUnknown(string key){return String.IsNullOrEmpty(key)?"~unlisted~":key;}
        private string GroupOf(Person p){return GroupOf(p,Division);}
        private string GroupOf(Person p,RosterGrouping mode)
        {
            if(mode==RosterGrouping.Name)return KeyOrUnknown(p.Kind);
            if(mode==RosterGrouping.Column)return KeyOrUnknown(p.ColumnId);
            if(mode==RosterGrouping.Posting)return PostingKey(p);
            if(mode==RosterGrouping.Post)return section==11?March.Location(p):KeyOrUnknown(p.Post);
            var f=Facet(p);
            if(mode==RosterGrouping.Role)return f.Category;
            if(mode==RosterGrouping.Rank)return f.Tier.ToString(CultureInfo.InvariantCulture);
            return KeyOrUnknown(f.CultureId);
        }
        private string LabelOf(Person p)
        {
            if(GroupName)return String.IsNullOrEmpty(p.Unit)?"兵种未详":p.Unit;
            if(GroupColumn)return ColumnLabel(p);
            if(ByPost)return section==11&&!p.Stationed?March.Origin(p):Place(p);
            var f=Facet(p);
            return GroupRole?f.Category:GroupRank?(f.Tier<0?"阶数未详":f.Tier+" 阶"):f.CultureName;
        }
        [DataSourceProperty] public bool RoleList {get{return !InBattle&&GroupRole;}}
        [DataSourceProperty] public bool StandardList {get{return !RoleList;}}
        private string GroupMark(Person p,string title)
        {
            if(GroupRank&&Facet(p).Tier>=0)return Facet(p).Tier.ToString();
            return title.Substring(0,Math.Min(2,title.Length));
        }
        private void CollectGroups(string prior,RosterChoiceVM priorRow)
        {
            groups.Clear();
            // Count the alternatives in this tab with all the other filters
            // applied. Choosing one group must not hide its siblings.
            var entries=RosterFiltered42?source.Where(p=>ThroughFilters42(p,true)).ToList():source;
            groups.Add(new RosterChoiceVM("","全部"+GroupCaption,prior=="",ChooseGroup,
                GroupInfo(entries.Count,entries.Count(p=>Matches(p,2))),"","全"));
            var sets=entries.GroupBy(GroupOf).ToList();
            if(GroupPosting)
            {
                AddPostingRows(sets,prior);
                RestoreGroup(prior,priorRow);
                return;
            }
            if(RoleList)
            {
                var present=sets.ToDictionary(g=>g.Key);
                foreach(string label in Branches.Names)
                {
                    IGrouping<string,Person> batch;
                    string info=present.TryGetValue(label,out batch)?
                        GroupInfo(batch.Count(),batch.Count(x=>Matches(x,2))):"0 人";
                    groups.Add(new RosterChoiceVM(label,label,label==prior,ChooseGroup,info,"",label.Substring(0,2)));
                }
                RestoreFilters42(prior);
                return;
            }
            var labels=sets.ToDictionary(g=>g.Key,g=>LabelOf(g.First()),StringComparer.Ordinal);
            var comparer=StringComparer.Create(CultureInfo.GetCultureInfo("zh-CN"),false);
            var sorted=sets.OrderBy(g=>GroupRank?-Facet(g.First()).Tier:
                ByPost||GroupColumn?-g.Count():g.Key=="~unlisted~"?1:0)
                .ThenBy(g=>labels[g.Key],comparer).ThenBy(g=>g.Key,StringComparer.Ordinal);
            var duplicates=new HashSet<string>(labels.Values.GroupBy(label=>label).Where(g=>g.Count()>1).Select(g=>g.Key));
            var indexes=new Dictionary<string,int>();
            foreach(var set in sorted)
            {
                var p=set.First();string title=labels[set.Key];
                var info=GroupInfo(set.Count(),set.Count(x=>Matches(x,2)));
                var mark=GroupMark(p,title);
                if(duplicates.Contains(title))
                {
                    int n;indexes.TryGetValue(title,out n);indexes[title]=n+1;
                    title+=" · "+(n+1);
                    if(GroupName&&Facet(p).CultureId!="")info=Facet(p).CultureName+" · "+set.Count()+" 人";
                }
                groups.Add(new RosterChoiceVM(set.Key,title,set.Key==prior,ChooseGroup,info,"",mark));
            }
            if(TroopMode42(Division))RestoreFilters42(prior);
            else RestoreGroup(prior,priorRow);
        }
        private void RestoreGroup(string prior,RosterChoiceVM priorRow)
        {
            // A failed search within the chosen group must never widen Select All.
            if(prior!=""&&priorRow!=null&&!groups.Any(g=>g.Key==prior))
                groups.Insert(1,new RosterChoiceVM(prior,priorRow.Title,true,ChooseGroup,"0 人","",priorRow.Mark));
            int index=groups.FindIndex(g=>g.Key==prior);
            group=index<0?"":prior;groupPage=Math.Max(0,index)/PageSize;
        }
        private void DivideBy(RosterGrouping mode)
        {
            if(InBattle||(mode==RosterGrouping.Post&&!PostedSection)||(mode==RosterGrouping.Column&&!ColumnTabs))return;
            if(mode==RosterGrouping.Posting && !RecallTools)return;
            if(RecallTools && mode!=Division && (GroupPosting || mode==RosterGrouping.Posting))
                ClearRecallSelection();
            bool keep=TroopMode42(Division) && TroopMode42(mode);
            if(ColumnTabs)columnGrouping=mode;else if(PostedSection)postGrouping=mode;else grouping=mode;
            if(keep)RefreshGroups(false);else Filter();
            if(RecallTools && !GroupPosting)Tip(PostHelp);
        }
        public void ExecuteGroupName(){DivideBy(RosterGrouping.Name);}
        public void ExecuteGroupRole(){DivideBy(RosterGrouping.Role);}
        public void ExecuteGroupRank(){DivideBy(RosterGrouping.Rank);}
        public void ExecuteGroupCulture(){DivideBy(RosterGrouping.Culture);}
        public void ExecuteGroupPost(){DivideBy(RosterGrouping.Post);}
        public void ExecuteGroupPosting(){DivideBy(RosterGrouping.Posting);}
    }
}
