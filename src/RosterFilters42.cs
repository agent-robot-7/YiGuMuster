using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // A filter is by template/metadata ID, never a localized label or a row
        // index. Keep just enough text to uncheck it even after a search for
        // which the intersection is empty. No render objects survive a visit.
        private sealed class RosterFilter42
        {
            internal readonly RosterGrouping Mode;
            internal readonly string Key,Title,Mark;
            internal RosterFilter42(RosterGrouping mode,RosterChoiceVM row)
            {Mode=mode;Key=row.Key;Title=row.Title;Mark=row.Mark;}
        }
        private readonly Dictionary<RosterGrouping,Dictionary<string,RosterFilter42>> filters42=
            new Dictionary<RosterGrouping,Dictionary<string,RosterFilter42>>();
        private static readonly RosterGrouping[] filterOrder42={
            RosterGrouping.Role,RosterGrouping.Rank,RosterGrouping.Culture,RosterGrouping.Name};
        private static bool TroopMode42(RosterGrouping mode)
        {return mode==RosterGrouping.Role || mode==RosterGrouping.Rank || mode==RosterGrouping.Name || mode==RosterGrouping.Culture;}
        [DataSourceProperty] public bool RosterFiltered42 {get{return !InBattle && filters42.Count>0;}}
        [DataSourceProperty] public string RosterFilters42
        {
            get
            {
                if(!RosterFiltered42)return "";
                return String.Join(" · ",filterOrder42.Where(filters42.ContainsKey).Select(m=>
                    (m==RosterGrouping.Role?"类别":m==RosterGrouping.Rank?"阶数":m==RosterGrouping.Name?"名称":"文化")+" "+filters42[m].Count));
            }
        }
        private string RosterLabel42()
        {
            if(filters42.Count==1)
            {
                var selected=filters42.Values.First();
                if(selected.Count==1)return selected.Values.First().Title;
            }
            return "筛选结果";
        }
        private void AddFilter42(RosterFilter42 item)
        {
            Dictionary<string,RosterFilter42> selected;
            if(!filters42.TryGetValue(item.Mode,out selected))
                filters42[item.Mode]=selected=new Dictionary<string,RosterFilter42>(StringComparer.Ordinal);
            selected[item.Key]=item;
        }
        private void ToggleFilter42(RosterChoiceVM row)
        {
            Dictionary<string,RosterFilter42> selected;
            var mode=Division;
            if(row.Key=="")filters42.Remove(mode);
            else if(filters42.TryGetValue(mode,out selected) && selected.Remove(row.Key))
            {
                if(selected.Count==0)filters42.Remove(mode);
            }
            else AddFilter42(new RosterFilter42(mode,row));
            group=filters42.TryGetValue(mode,out selected)?
                (selected.ContainsKey(row.Key)?row.Key:selected.Keys.First()):"";
        }
        private bool GroupActive42(string key)
        {
            if(InBattle || !TroopMode42(Division))return key==group;
            Dictionary<string,RosterFilter42> selected;
            return filters42.TryGetValue(Division,out selected)?selected.ContainsKey(key):key=="";
        }
        private bool ThroughFilters42(Person person,bool skipCurrent)
        {
            foreach(var pair in filters42)
                if((!skipCurrent || pair.Key!=Division) && !pair.Value.ContainsKey(GroupOf(person,pair.Key)))return false;
            return true;
        }
        private void RestoreFilters42(string prior)
        {
            Dictionary<string,RosterFilter42> selected;
            if(!filters42.TryGetValue(Division,out selected)){group="";groupPage=0;return;}
            var shown=new HashSet<string>(groups.Select(g=>g.Key),StringComparer.Ordinal);
            int at=1;
            foreach(var choice in selected.Values)
                if(!shown.Contains(choice.Key))
                    groups.Insert(at++,new RosterChoiceVM(choice.Key,choice.Title,true,ChooseGroup,"0 人","",choice.Mark));
            group=selected.ContainsKey(prior)?prior:groups.First(g=>selected.ContainsKey(g.Key)).Key;
            groupPage=RoleList?0:groups.FindIndex(g=>g.Key==group)/PageSize;
        }
    }
}
