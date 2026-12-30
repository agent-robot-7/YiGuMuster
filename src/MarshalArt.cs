using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace YiGuMuster
{
    // One lookup per open ledger, render only the eight visible opponents.
    internal sealed class MarshalArt
    {
        private readonly Dictionary<string,Hero> ids=new Dictionary<string,Hero>(StringComparer.Ordinal);
        private readonly Dictionary<string,Hero> names=new Dictionary<string,Hero>(StringComparer.Ordinal);
        private readonly Dictionary<Hero,string> codes=new Dictionary<Hero,string>();
        private bool ready;
        private static void Add(Dictionary<string,Hero> map,string key,Hero h)
        {
            if(String.IsNullOrWhiteSpace(key))return;
            Hero old;
            if(!map.TryGetValue(key,out old))map.Add(key,h);
            else if(old!=h)map[key]=null;
        }
        internal void Index(IEnumerable<Hero> all)
        {
            foreach(var h in all)
            {
                if(h==null)continue;
                Add(ids,h.StringId,h);
                try{Add(names,Intake.Text(h.Name).Trim(),h);}catch(Exception){ }
            }
            ready=true;
        }
        internal Hero Find(string id,string name)
        {
            Hero h;
            if(!String.IsNullOrEmpty(id))return ids.TryGetValue(id,out h)?h:null;
            return !String.IsNullOrEmpty(name)&&names.TryGetValue(name,out h)?h:null;
        }
        internal string Portrait(string id,string name)
        {
            try
            {
                if(!ready)
                {
                    if(Campaign.Current==null)return "";
                    Index(Hero.AllAliveHeroes.Concat(Hero.DeadOrDisabledHeroes));
                }
                var h=Find(id,name);
                if(h==null)return "";
                string value;
                if(codes.TryGetValue(h,out value))return value;
                var unit=h.CharacterObject;
                if(unit==null || unit.HeroObject!=h)return "";
                var code=CharacterCode.CreateFrom(unit);
                return codes[h]=code==null?"":code.Code??"";
            }
            catch(Exception){return "";}
        }
    }
}
