using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace YiGuMuster
{
    // Short-lived world references, reconstructed on every scan. A fort has
    // one observation point even if several appointed generals are present.
    internal sealed partial class Eye53
    {
        internal string Name="",Office="",Id="",Camp="";
        internal MobileParty Party;
        internal Settlement Fort;
        internal Hero Leader;

        private static bool FitObserver53(Hero h,Clan clan,MobileParty main)
        {
            return h!=null && h!=Hero.MainHero && h.Clan==clan && h.IsActive && h.IsAlive &&
                !h.IsChild && !h.IsPrisoner && !h.IsWounded && h.PartyBelongedToAsPrisoner==null &&
                h.PartyBelongedTo!=main && !String.IsNullOrWhiteSpace(h.StringId);
        }

        private static Eye53 FieldOfficer53(Book book,MobileParty p,Clan clan,MobileParty main)
        {
            if(p==null || p==main || !p.IsLordParty || !p.IsActive || p.IsDisbanding ||
                p.ActualClan!=clan || p.MapFaction!=main.MapFaction || p.IsCurrentlyUsedByAQuest ||
                p.CurrentSettlement!=null || p.IsTransitionInProgress || p.IsInRaftState ||
                p.AttachedTo!=null || p.Army!=null && p.Army.LeaderParty!=p)return null;
            var h=p.LeaderHero;
            if(!FitObserver53(h,clan,main) || h.PartyBelongedTo!=p || p.MemberRoster==null ||
                h.CharacterObject==null)return null;
            int seat=p.MemberRoster.FindIndexOfTroop(h.CharacterObject);
            if(seat<0 || p.MemberRoster.GetElementNumber(seat)<=p.MemberRoster.GetElementWoundedNumber(seat))return null;
            string id=Relief53.Identity(p,h),name=Intake.Text(h.Name);
            if(id==null || String.IsNullOrWhiteSpace(name))return null;
            string key=HeroBinding.Key(h);
            var unit=book.Corps.FirstOrDefault(x=>x.ChiefId==key || x.DeputyId==key);
            string rank=unit!=null?(unit.ChiefId==key?"主将":"副将"):h.CompanionOf==clan?"同伴":"家将";
            return new Eye53{Id="p/"+id,Party=p,Leader=h,Name=name,Office=rank,Camp=unit==null?"":unit.Name??""};
        }

        // A stale roster entry cannot supply a scout after ownership changes
        // or after unresolved losses leave too few healthy soldiers of this kind.
        private static bool DeputyPresent53(Book book,Person soldier,MobileParty guards,Clan clan)
        {
            if(guards==null || soldier.Wounded || !book.AtPost(soldier) ||
                !String.IsNullOrEmpty(soldier.PostOwner) && soldier.PostOwner!=clan.StringId)return false;
            int needed=book.Posts[soldier.Post].Count(p=>p.Stationed && !p.Wounded && p.Kind==soldier.Kind);
            var roster=guards.MemberRoster;
            int found=0;
            for(int i=0;i<roster.Count;i++)
            {
                var unit=roster.GetCharacterAtIndex(i);
                if(unit!=null && !unit.IsHero && unit.StringId==soldier.Kind)
                    found+=roster.GetElementNumber(i)-roster.GetElementWoundedNumber(i);
            }
            return needed>0 && found>=needed;
        }

        internal static Eye53 PostOfficer53(Book book,Settlement site,Dictionary<string,Hero> here,
            Hero governor,bool guards,Func<Person,bool> verified)
        {
            var names=here.ToDictionary(x=>x.Key,x=>Intake.Text(x.Value.Name),StringComparer.Ordinal);
            string administrator=governor!=null && here.Values.Any(h=>ReferenceEquals(h,governor))?Intake.Text(governor.Name):"";
            var post=new Watch53{Id=site.StringId};
            book.Sign53(post,names,administrator);
            Hero leader=null;
            var unit=post.Camp==""?null:book.Corps.FirstOrDefault(x=>x.Name==post.Camp);
            if(unit!=null)
            {
                // Never resolve by display name. Same-name officers can share a fort.
                if(!here.TryGetValue(unit.ChiefId,out leader) && !here.TryGetValue(unit.DeputyId,out leader))
                {
                    var deputy=book.SoldierDeputy51(unit);
                    if(deputy==null || !guards || !verified(deputy))
                    {
                        post.Camp="";post.Office=administrator==""?"守军":"太守";
                        post.Commander=administrator==""?"守城军吏":administrator;
                    }
                }
            }
            if(post.Office=="太守")leader=governor;
            if(post.Office=="守军" && !guards || String.IsNullOrWhiteSpace(post.Commander))return null;
            return new Eye53{Id="f/"+site.StringId,Fort=site,Leader=leader,Name=post.Commander,
                Camp=post.Camp??"",Office=post.Office};
        }

        internal static List<Eye53> List(Book book)
        {
            var eyes=new List<Eye53>();
            if(book==null || Campaign.Current==null)return eyes;
            var clan=Clan.PlayerClan;var main=MobileParty.MainParty;
            if(clan==null || main==null || main.MapFaction==null || Hero.MainHero==null)return eyes;
            var ids=new HashSet<string>(StringComparer.Ordinal);
            var seen=new HashSet<Hero>();
            foreach(var p in MobileParty.AllLordParties)
            {
                try
                {
                    var eye=FieldOfficer53(book,p,clan,main);
                    if(eye!=null && ids.Add(eye.Id) && seen.Add(eye.Leader))eyes.Add(eye);
                }
                catch(Exception){ /* Party leadership can change during a campaign tick. */ }
            }
            var stationed=new Dictionary<Settlement,Dictionary<string,Hero>>();
            foreach(var h in clan.Heroes.Concat(clan.Companions))
            {
                try
                {
                    if(!FitObserver53(h,clan,main) || !seen.Add(h))continue;
                    var site=h.CurrentSettlement;
                    if(site==null || site.OwnerClan!=clan || String.IsNullOrWhiteSpace(Intake.Text(h.Name)))continue;
                    var p=h.PartyBelongedTo;
                    if(p!=null && (!p.IsActive || p.IsDisbanding || p.ActualClan!=clan || p.CurrentSettlement!=site))continue;
                    Dictionary<string,Hero> at;
                    if(!stationed.TryGetValue(site,out at))stationed.Add(site,at=new Dictionary<string,Hero>(StringComparer.Ordinal));
                    at[HeroBinding.Key(h)??h.StringId]=h;
                }
                catch(Exception){ /* Skip incomplete hero records. */ }
            }
            foreach(var town in clan.Fiefs)
            {
                try
                {
                    var site=town==null?null:town.Settlement;
                    if(site==null || site.Town!=town || !site.IsActive || !site.IsFortification ||
                        site.OwnerClan!=clan || site.MapFaction!=main.MapFaction || String.IsNullOrWhiteSpace(site.StringId))continue;
                    var post=town.GarrisonParty;
                    bool guards=post!=null && post!=main && post.IsGarrison && post.IsActive && !post.IsDisbanding &&
                        (post.ActualClan==null || post.ActualClan==clan) && post.MapFaction==site.MapFaction &&
                        post.CurrentSettlement==site && post.GarrisonPartyComponent!=null && post.GarrisonPartyComponent.Settlement==site &&
                        post.MemberRoster!=null && post.Party.NumberOfHealthyMembers>0;
                    Dictionary<string,Hero> here;
                    if(!stationed.TryGetValue(site,out here))here=new Dictionary<string,Hero>(StringComparer.Ordinal);
                    if(!guards && here.Count==0)continue;
                    var eye=PostOfficer53(book,site,here,town.Governor,guards,x=>DeputyPresent53(book,x,post,clan));
                    if(eye!=null)eye.Party=guards?post:null;
                    if(eye!=null && ids.Add(eye.Id))eyes.Add(eye);
                }
                catch(Exception){ /* A removed garrison is not evidence of an observer. */ }
            }
            return eyes;
        }
    }
}
