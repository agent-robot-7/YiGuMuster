using System;
using YiGuTroops;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace YiGuMuster
{
    // Read the current troop template. The roster stores a troop ID, not the
    // equipment roll of any particular soldier in the last mission.
    internal sealed class UnitFacet
    {
        internal string Category="单手步兵", CultureId="", CultureName="其他";
        internal int Tier=-1;

        // Offline scenario and preview fixtures run without an active campaign.
        internal static Func<string,UnitFacet> Provider {get;set;}
        internal static UnitFacet Lookup(string kind)
        {
            var f=Read(kind);
            int trained=Branches.Training(kind);
            if(trained>=0)f.Category=Branches.Names[trained];
            if(Branches.Unknown(f.CultureId,f.CultureName)){f.CultureName="其他";f.CultureId="";}
            return f;
        }
        private static UnitFacet Read(string kind)
        {
            if(String.IsNullOrWhiteSpace(kind))return new UnitFacet();
            var provider=Provider;
            if(provider!=null)return provider(kind)??new UnitFacet();
            var facet=new UnitFacet();
            if(Campaign.Current==null)return facet;
            CharacterObject unit;
            try{unit=CharacterObject.Find(kind);}
            catch(Exception){return facet;}
            if(unit==null || unit.IsHero)return facet;
            facet.Category=Branches.Names[Branches.Of(unit,kind)];
            try
            {
                // Use the campaign's stats model, including YiGu's tier rules.
                if(Campaign.Current.Models!=null && Campaign.Current.Models.CharacterStatsModel!=null)
                    facet.Tier=Math.Max(-1,unit.Tier);
            }
            catch(Exception){ /* Other filters still work without a tier. */ }
            try
            {
                var culture=unit.Culture;
                if(culture!=null && !String.IsNullOrWhiteSpace(culture.StringId))
                {
                    facet.CultureId=culture.StringId;
                    var label=culture.Name==null?"":culture.Name.ToString();
                    if(!String.IsNullOrWhiteSpace(label))facet.CultureName=label.Trim();
                }
            }
            catch(Exception){ /* A missing localized name must not hide a troop. */ }
            return facet;
        }
    }
}
