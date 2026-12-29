using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    internal enum RosterGrouping { Name, Role, Rank, Culture, Post }

    public sealed partial class RosterVM
    {
        // One cache per open roster. No derived data is added to a campaign save.
        private readonly Dictionary<string,UnitFacet> facets=new Dictionary<string,UnitFacet>(StringComparer.Ordinal);
        private RosterGrouping grouping=RosterGrouping.Name,postGrouping=RosterGrouping.Post;
        private bool PostedSection {get{return section==1||section==11;}}
        private RosterGrouping Division {get{return PostedSection?postGrouping:grouping;}}
        private bool ByPost {get{return Division==RosterGrouping.Post;}}
        [DataSourceProperty] public bool TroopTabs {get{return !InBattle&&!PostedSection;}}
        [DataSourceProperty] public bool StationTabs {get{return !InBattle&&PostedSection;}}
        [DataSourceProperty] public bool ReportTabs {get{return InBattle;}}
        [DataSourceProperty] public bool GroupName {get{return Division==RosterGrouping.Name;}}
        [DataSourceProperty] public bool GroupRole {get{return Division==RosterGrouping.Role;}}
        [DataSourceProperty] public bool GroupRank {get{return Division==RosterGrouping.Rank;}}
        [DataSourceProperty] public bool GroupCulture {get{return Division==RosterGrouping.Culture;}}
        [DataSourceProperty] public bool GroupPost {get{return ByPost;}}
        [DataSourceProperty] public bool GroupFiltered {get{return !InBattle&&group!="";}}
        private string GroupCaption
        {
            get {return ByPost?"驻地":GroupRole?"类别":GroupRank?"阶数":GroupCulture?"文化":"兵种";}
        }

        private UnitFacet Facet(Person p)
        {
            string id=p.Kind??"";
            UnitFacet f;
            if(!facets.TryGetValue(id,out f))facets[id]=f=UnitFacet.Lookup(id);
            return f;
        }
        private static string KeyOrUnknown(string key){return String.IsNullOrEmpty(key)?"~unlisted~":key;}
        private string GroupOf(Person p)
        {
            if(GroupName)return KeyOrUnknown(p.Kind);
            if(ByPost)return KeyOrUnknown(p.Post);
            var f=Facet(p);
            if(GroupRole)return f.Category;
            if(GroupRank)return f.Tier.ToString(CultureInfo.InvariantCulture);
            return KeyOrUnknown(f.CultureId);
        }
        private string LabelOf(Person p)
        {
            if(GroupName)return String.IsNullOrEmpty(p.Unit)?"兵种未详":p.Unit;
            if(ByPost)return Place(p);
            var f=Facet(p);
            return GroupRole?f.Category:GroupRank?(f.Tier<0?"阶数未详":f.Tier+" 阶"):f.CultureName;
        }
        private static int CategoryOrder(string key)
        {
            switch(key){case "步兵":return 0;case "弓弩手":return 1;case "骑兵":return 2;
                case "骑射兵":return 3;case "散兵":return 4;default:return 5;}
        }
        private string GroupMark(Person p,string title)
        {
            if(GroupRank&&Facet(p).Tier>=0)return Facet(p).Tier.ToString();
            if(GroupRole)return title=="骑射兵"?"骑射":title=="弓弩手"?"弓弩":title.Substring(0,1);
            return title.Substring(0,Math.Min(2,title.Length));
        }
        private void CollectGroups(string prior,RosterChoiceVM priorRow)
        {
            groups.Clear();
            groups.Add(new RosterChoiceVM("","全部"+GroupCaption,prior=="",ChooseGroup,
                GroupInfo(source.Count,source.Count(p=>p.Wounded&&(p.Active||p.Stationed||p.Career!=null))),"","全"));
            var sets=source.GroupBy(GroupOf).ToList();
            var labels=sets.ToDictionary(g=>g.Key,g=>LabelOf(g.First()),StringComparer.Ordinal);
            var comparer=StringComparer.Create(CultureInfo.GetCultureInfo("zh-CN"),false);
            var sorted=sets.OrderBy(g=>GroupRank?-Facet(g.First()).Tier:GroupRole?CategoryOrder(g.Key):
                ByPost?-g.Count():g.Key=="~unlisted~"?1:0)
                .ThenBy(g=>labels[g.Key],comparer).ThenBy(g=>g.Key,StringComparer.Ordinal);
            var duplicates=new HashSet<string>(labels.Values.GroupBy(label=>label).Where(g=>g.Count()>1).Select(g=>g.Key));
            var indexes=new Dictionary<string,int>();
            foreach(var set in sorted)
            {
                var p=set.First();string title=labels[set.Key];
                var info=GroupInfo(set.Count(),set.Count(x=>x.Wounded&&(x.Active||x.Stationed||x.Career!=null)));
                var mark=GroupMark(p,title);
                if(duplicates.Contains(title))
                {
                    int n;indexes.TryGetValue(title,out n);indexes[title]=n+1;
                    title+=" · "+(n+1);
                    if(GroupName&&Facet(p).CultureId!="")info=Facet(p).CultureName+" · "+set.Count()+" 人";
                }
                groups.Add(new RosterChoiceVM(set.Key,title,set.Key==prior,ChooseGroup,info,"",mark));
            }
            // A failed search within the chosen group must never widen Select All.
            if(prior!=""&&priorRow!=null&&!groups.Any(g=>g.Key==prior))
                groups.Insert(1,new RosterChoiceVM(prior,priorRow.Title,true,ChooseGroup,"0 人","",priorRow.Mark));
            int index=groups.FindIndex(g=>g.Key==prior);
            group=index<0?"":prior;groupPage=Math.Max(0,index)/PageSize;
        }
        private void DivideBy(RosterGrouping mode)
        {
            if(InBattle||(mode==RosterGrouping.Post&&!PostedSection))return;
            if(PostedSection)postGrouping=mode;else grouping=mode;
            Filter();
        }
        public void ExecuteGroupName(){DivideBy(RosterGrouping.Name);}
        public void ExecuteGroupRole(){DivideBy(RosterGrouping.Role);}
        public void ExecuteGroupRank(){DivideBy(RosterGrouping.Rank);}
        public void ExecuteGroupCulture(){DivideBy(RosterGrouping.Culture);}
        public void ExecuteGroupPost(){DivideBy(RosterGrouping.Post);}
    }
}
