using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // One index per campaign. Never keep game objects across save loads.
    internal sealed class HeroBinding
    {
        // MBObjectBase.GetHashCode uses the object's engine ID. Keep the live
        // association by reference even while the engine moves a dying hero.
        private sealed class SameHero:IEqualityComparer<Hero>
        {
            public bool Equals(Hero a,Hero b){return ReferenceEquals(a,b);}
            public int GetHashCode(Hero hero){return RuntimeHelpers.GetHashCode(hero);}
        }
        private readonly Dictionary<Hero,Person> people=new Dictionary<Hero,Person>(new SameHero());
        private readonly Dictionary<Person,Hero> heroes=new Dictionary<Person,Hero>();
        private readonly Dictionary<string,Person> owners=new Dictionary<string,Person>(StringComparer.Ordinal);

        internal IEnumerable<KeyValuePair<Hero,Person>> Entries {get{return people;}}
        internal Person Find(Hero hero)
        {
            Person p;
            return hero!=null && people.TryGetValue(hero,out p)?p:null;
        }
        internal Hero Find(Person p)
        {
            Hero h;
            return p!=null && heroes.TryGetValue(p,out h)?h:null;
        }

        // Both properties are saved by Bannerlord. A reused StringId alone
        // must not redirect an old soldier's record to another character.
        internal static string Key(Hero hero)
        {
            if(hero==null || String.IsNullOrWhiteSpace(hero.StringId) || hero.RandomValue<=0)return null;
            return hero.RandomValue.ToString(CultureInfo.InvariantCulture)+"@"+hero.StringId;
        }

        private static void Unique<T>(Dictionary<string,T> index,string key,T value) where T:class
        {
            T prior;
            if(!index.TryGetValue(key,out prior))index.Add(key,value);
            else if(!ReferenceEquals(prior,value))index[key]=null; // ambiguous, never choose by order
        }

        // Called for a newly commissioned hero only after the transaction
        // succeeded, or for a uniquely identified hero during reconstruction.
        internal void Attach(Person p,Hero hero)
        {
            if(p==null || p.Exit!=Commission.Granted || hero==null ||
                people.ContainsKey(hero) || heroes.ContainsKey(p))return;
            string id=Key(hero);
            Person owner;
            if(id==null || (!String.IsNullOrEmpty(p.HeroId) && p.HeroId!=id) ||
                (owners.TryGetValue(id,out owner) && owner!=p))return;
            p.HeroId=id;
            owners[id]=p;
            heroes.Add(p,hero);
            people.Add(hero,p);
        }

        internal void Rebuild(Book book)
        {
            Rebuild(book,Hero.AllAliveHeroes.Concat(Hero.DeadOrDisabledHeroes));
        }

        internal void Rebuild(Book book,IEnumerable<Hero> world)
        {
            people.Clear();
            heroes.Clear();
            owners.Clear();
            var old=new Dictionary<string,Person>(StringComparer.Ordinal);
            foreach(var p in book.All)
            {
                if(p.Exit!=Commission.Granted)continue;
                if(!String.IsNullOrEmpty(p.HeroId))Unique(owners,p.HeroId,p);
                else
                {
                    // Match both original signatures without rewriting them.
                    // New commissions use ordinary spaces in the hero text.
                    var bio=Commission.Biography(p);
                    Unique(old,Commission.LegacyBiography(p),p);
                    Unique(old,bio,p);
                    Unique(old,FontText.Visible(bio),p);
                }
            }
            if(owners.Count==0 && old.Count==0)return;

            var ids=new Dictionary<string,Hero>(StringComparer.Ordinal);
            var matches=new Dictionary<string,Hero>(StringComparer.Ordinal);
            foreach(var h in world)
            {
                string id=Key(h);
                if(id==null)continue;
                Unique(ids,id,h);
                // v2.3 wrote the entire original biography, serial number,
                // enlistment date and both kill totals into this literal.
                // Disabled heroes can be leftovers of a rolled-back attempt.
                if(old.Count==0 || h.IsDisabled || h.EncyclopediaText==null)continue;
                string text=h.EncyclopediaText.Value;
                Person legacy;
                if(text!=null && old.TryGetValue(text,out legacy) && legacy!=null)
                    Unique(matches,Commission.LegacyBiography(legacy),h);
            }
            foreach(var pair in ids)
            {
                Person p;
                if(pair.Value!=null && owners.TryGetValue(pair.Key,out p))Attach(p,pair.Value);
            }
            foreach(var pair in matches)
            {
                Hero h=pair.Value;
                if(h==null)continue;
                string id=Key(h);
                if(!owners.ContainsKey(id) && ReferenceEquals(ids[id],h))Attach(old[pair.Key],h);
            }
        }
    }
}
