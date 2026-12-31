using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Snapshot only the fortifications in this campaign. In YiGu, city_* is a
    // town and town_* a castle. The 35 pass_* castles include ferries, forts
    // and strategic cities such as 西城, so looking for 关 in the name is lossy.
    internal sealed class Locality43
    {
        internal string Id,Name,Short;
        internal int Kind; // 1 town, 2 castle, 3 pass
        internal Location43 Position;
        internal float X {get{return Position.X;}}
        internal float Y {get{return Position.Y;}}
        private string search;

        internal static Locality43 Create(string id,string name,bool isTown,bool isCastle,float east,float north)
        {
            if((!isTown && !isCastle) || String.IsNullOrWhiteSpace(id) || String.IsNullOrWhiteSpace(name))return null;
            var at=Location43.Project(east,north,false);
            if(at==null)return null;
            string label=FontText.Visible(name).Trim();
            int split=label.LastIndexOfAny(new[]{'-','－','–','—'});
            string shortLabel=split>=0?label.Substring(split+1).Trim():label;
            return new Locality43{
                Id=id,Name=label,Short=shortLabel.Length>0?shortLabel:label,Position=at,
                Kind=id.StartsWith("pass_",StringComparison.OrdinalIgnoreCase)?3:isTown?1:2,
                search=Key(label)
            };
        }
        private static string Key(string text)
        {
            return text.Replace(" ","").Replace("\u3000","").Replace("-","").Replace("－","")
                .Replace("–","").Replace("—","").Replace("·","").Replace("菑","淄");
        }
        internal bool Matches(string term)
        {
            if(String.IsNullOrWhiteSpace(term))return true;
            if(Id.IndexOf(term.Trim(),StringComparison.OrdinalIgnoreCase)>=0)return true;
            string key=Key(term.Trim());
            return key.Length!=0 && (search??Key(Name)).IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0;
        }
        internal static int Compare(Locality43 a,Locality43 b)
        {
            int diff=a.Kind.CompareTo(b.Kind);
            if(diff==0)diff=String.CompareOrdinal(a.Name,b.Name);
            return diff!=0?diff:String.CompareOrdinal(a.Id,b.Id);
        }
        internal static List<Locality43> Read()
        {
            var result=new List<Locality43>();
            try
            {
                if(Campaign.Current==null || Settlement.All==null)return result;
                foreach(var place in Settlement.All)
                {
                    try
                    {
                        if(place==null || (!place.IsTown && !place.IsCastle) || place.Name==null)continue;
                        var pos=place.Position.ToVec2();
                        var item=Create(place.StringId,place.Name.ToString(),place.IsTown,place.IsCastle,pos.X,pos.Y);
                        if(item!=null)result.Add(item);
                    }
                    catch(Exception e){Debug.Print("[YiGuMuster] Atlas settlement skipped: "+e.Message);}
                }
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Atlas index: "+e.Message);}
            result.Sort(Compare);
            return result;
        }
    }
}
