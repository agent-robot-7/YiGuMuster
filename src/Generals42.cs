using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Transient rows only. A commissioned person's existing serial number is
    // linked by stable identity, never by a display name or a new Person.
    internal sealed class General42
    {
        internal const int Player=1,Family=2,Companion=3,Raised=4,Follower=5,Former=6;
        internal static readonly string[] Types={"全部","主角","家人","同伴","册封","随队","旧部"};
        internal static readonly string[] Labels={"统御","战术","单手","双手","长杆","弓术","骑术","跑动","侦察","管理","医术","工程"};
        internal string Id="",Name="",Place="",State="",House="",Culture="",Image="";
        internal int Role=Companion,Level,Age,HP,MaxHP;
        internal bool WithParty,Child,Captive,Dead;
        internal int[] Skills;
        internal Hero Native;
        internal Person Record;
        internal CorpsUnit Unit;
        internal string Seat="";
        internal bool Active {get{return Role!=Former && !Dead;}}
        internal bool Appointable {get{return Active && !Child && !Captive;}}
        internal string Kind {get{return Types[Role];}}
        internal bool Listed(int filter){return filter==0 || Role==filter || (filter==Follower && WithParty && Active);}
        internal General42 Copy(){return (General42)MemberwiseClone();}
        internal string LevelText {get{return Level>0?Level+" 级":"";}}
        internal string Skill(int i)
        {
            return Skills!=null && i>=0 && i<Skills.Length && Skills[i]>=0 ? Skills[i].ToString():"";
        }
        internal string Portrait(RosterArt art)
        {
            if(Image==null)
            {
                Image="";
                try
                {
                    if(Native!=null && Native.CharacterObject!=null)
                    {
                        var code=CharacterCode.CreateFrom(Native.CharacterObject);
                        if(code!=null)Image=code.Code??"";
                    }
                }
                catch(Exception){}
            }
            if(Image=="" && Record!=null && art!=null)Image=art.Portrait(Record.Kind,Record.No);
            return Image;
        }
        internal void ReadSkills()
        {
            if(Skills!=null || Native==null)return;
            Skills=Enumerable.Repeat(-1,Labels.Length).ToArray();
            try
            {
                var list=new[]{DefaultSkills.Leadership,DefaultSkills.Tactics,DefaultSkills.OneHanded,DefaultSkills.TwoHanded,
                    DefaultSkills.Polearm,DefaultSkills.Bow,DefaultSkills.Riding,DefaultSkills.Athletics,
                    DefaultSkills.Scouting,DefaultSkills.Steward,DefaultSkills.Medicine,DefaultSkills.Engineering};
                for(int i=0;i<list.Length;i++)
                    if(list[i]!=null)Skills[i]=Native.GetSkillValue(list[i]);
            }
            catch(Exception){}
        }
        // Read appearance and skills on demand. A vanished foreign hero must
        // not make other characters disappear from the directory.
        private static General42 Read(Hero h,int role,bool main)
        {
            if(h==null || String.IsNullOrEmpty(h.StringId) || (role!=Former && (!h.IsAlive || h.IsDisabled)))return null;
            var row=new General42{Id=HeroBinding.Key(h)??h.StringId,Name=Intake.Text(h.Name),Native=h,Image=null,
                Role=role,WithParty=main,Dead=h.IsDead,Child=h.IsChild,Captive=h.IsPrisoner};
            try
            {
                row.Level=h.Level;row.Age=(int)h.Age;
                row.House=h.Clan==null?"":Intake.Text(h.Clan.Name);
                row.Culture=h.Culture==null?"":Intake.Text(h.Culture.Name);
                row.State=row.Dead?"已故":role==Former?"已离队":row.Captive?"被俘":row.Child?"未成年":h.IsWounded?"负伤":"";
                if(role!=Former)
                {
                    var town=h.CurrentSettlement;
                    row.Place=main?"主队":town!=null?Intake.Text(town.Name):
                        h.PartyBelongedTo!=null?Intake.Text(h.PartyBelongedTo.Name):h.IsFugitive?"在逃":"";
                    row.HP=h.HitPoints;row.MaxHP=h.MaxHitPoints;
                }
            }
            catch(Exception){}
            return row;
        }
        internal static IEnumerable<General42> Current()
        {
            if(Campaign.Current==null || Clan.PlayerClan==null)yield break;
            var clan=Clan.PlayerClan;
            var main=MobileParty.MainParty;
            var seen=new HashSet<Hero>();
            var roster=main==null?null:main.MemberRoster;
            var serving=new HashSet<Hero>();
            if(roster!=null)
                for(int i=0;i<roster.Count;i++)
                {
                    var unit=roster.GetCharacterAtIndex(i);
                    if(unit!=null && unit.IsHero && unit.HeroObject!=null && roster.GetElementNumber(i)>0 &&
                        !unit.HeroObject.IsPrisoner && unit.HeroObject.PartyBelongedTo==main)serving.Add(unit.HeroObject);
                }
            var companions=new HashSet<Hero>(clan.Companions);
            foreach(var h in new[]{Hero.MainHero}.Concat(clan.Heroes).Concat(clan.Companions).Concat(serving))
            {
                if(h==null || !seen.Add(h))continue;
                General42 entry;
                try
                {
                    int role=h==Hero.MainHero?Player:companions.Contains(h)||h.CompanionOf==clan?Companion:
                        h.Clan==clan?Family:Follower;
                    if(role==Follower && !serving.Contains(h))continue;
                    entry=Read(h,role,serving.Contains(h));
                }
                catch(Exception){continue;}
                if(entry!=null)yield return entry;
            }
        }
        internal static Dictionary<string,General42> Past(HashSet<string> missing)
        {
            var found=new Dictionary<string,General42>(StringComparer.Ordinal);
            if(missing.Count==0 || Campaign.Current==null)return found;
            foreach(var h in Hero.AllAliveHeroes.Concat(Hero.DeadOrDisabledHeroes))
            {
                try
                {
                    string id=HeroBinding.Key(h);
                    if(id==null || !missing.Contains(id))continue;
                    // Never attach an ambiguous key to a different face.
                    found[id]=found.ContainsKey(id)?null:Read(h,Former,false);
                }
                catch(Exception){}
            }
            return found;
        }
    }

    public sealed partial class RosterVM
    {
        private Func<IEnumerable<KeyValuePair<string,string>>> pairSource42;
        private Func<IEnumerable<General42>> generalSource42;
        private Dictionary<string,General42> officers42;
        internal Func<IEnumerable<General42>> GeneralSource42
        {
            get{return generalSource42;}
            set{generalSource42=value;officers42=null;}
        }
        // Older previews inject pairs only. The real appointment screen and
        // the directory share exactly the same eligibility and identity map.
        internal Func<IEnumerable<KeyValuePair<string,string>>> OfficerSource
        {
            get{return Assignable42;}
            set{pairSource42=value;officers42=null;}
        }
        private IEnumerable<General42> Source42()
        {
            if(generalSource42!=null)return generalSource42();
            if(pairSource42!=null)return pairSource42().Select(x=>new General42{Id=x.Key,Name=x.Value});
            return General42.Current();
        }
        private IEnumerable<KeyValuePair<string,string>> Assignable42()
        {
            LoadPeople42(false);
            return officers42.Values.Where(x=>x.Appointable)
                .Select(x=>new KeyValuePair<string,string>(x.Id,x.Name)).ToArray();
        }
        private void LoadPeople42(bool former)
        {
            var records=book.All.Where(p=>p.Exit==Commission.Granted && !String.IsNullOrEmpty(p.HeroId))
                .GroupBy(p=>p.HeroId).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.First(),StringComparer.Ordinal);
            var all=new Dictionary<string,General42>(StringComparer.Ordinal);
            try
            {
                foreach(var row in Source42()??Enumerable.Empty<General42>())
                {
                    if(row==null || String.IsNullOrWhiteSpace(row.Id) || String.IsNullOrWhiteSpace(row.Name) ||
                       row.Role<1 || row.Role>General42.Former || Book.DeputyToken51(row.Id) || all.ContainsKey(row.Id))continue;
                    var copy=row.Copy();
                    if(copy.Dead)copy.Role=General42.Former;
                    all.Add(row.Id,copy);
                }
            }
            catch(Exception e){Debug.Print("[YiGuMuster] General directory: "+e.Message);}
            if(former && book.SeenGenerals42.Count>0)
            {
                var missing=new HashSet<string>(book.SeenGenerals42.Keys.Where(id=>!all.ContainsKey(id)),StringComparer.Ordinal);
                var past=General42.Past(missing);
                foreach(var id in missing)
                {
                    General42 row;
                    if(!past.TryGetValue(id,out row) || row==null)
                        row=new General42{Id=id,Name=book.SeenGenerals42[id],Role=General42.Former,State="已离队"};
                    all.Add(id,row);
                }
            }
            foreach(var row in all.Values)
            {
                Person p;
                if(records.TryGetValue(row.Id,out p))
                {
                    row.Record=p;
                    if(p.Career!=null && p.Career.End>=0)
                    {row.Dead=true;row.Role=General42.Former;row.State="已故";}
                    else if(row.Active && row.Role!=General42.Player)row.Role=General42.Raised;
                }
                if(row.Active && row.Record!=null)row.Unit=book.CorpsOf(row.Record);
            }
            foreach(var camp in book.Corps)
            {
                General42 leader;
                if(all.TryGetValue(camp.ChiefId,out leader) && leader.Active){leader.Unit=camp;leader.Seat="主将";}
                if(all.TryGetValue(camp.DeputyId,out leader) && leader.Active){leader.Unit=camp;leader.Seat="副将";}
            }
            officers42=all;
        }
        private General42 GeneralFor42(string id)
        {
            if(String.IsNullOrEmpty(id))return null;
            if(officers42==null)LoadPeople42(false);
            General42 g;
            return officers42.TryGetValue(id,out g)?g:null;
        }
        internal string GeneralPortrait42(string id)
        {
            var p=DeputyRecord51(id);
            if(p!=null)return art.Portrait(p.Kind,p.No);
            var g=GeneralFor42(id);
            return g==null?"":g.Portrait(art);
        }
        internal string GeneralRoleOf42(string id)
        {
            if(DeputyRecord51(id)!=null)return "军士擢升";
            var g=GeneralFor42(id);
            return g==null?"":g.Kind;
        }
        internal string GeneralDetail42(string id)
        {
            var p=DeputyRecord51(id);
            if(p!=null)return "军士擢升 · "+(p.Wounded?"养伤中":Clip(p.Unit,9));
            var g=GeneralFor42(id);
            if(g==null)return "";
            string area=g.Place!=""?g.Place:g.State;
            return g.Kind+(area==""?"":" · "+Clip(area,7));
        }
        internal string GeneralSkill42(string id,bool tactics)
        {
            var g=GeneralFor42(id);
            if(g==null)return "";
            g.ReadSkills();
            int index=tactics?1:0;
            string n=g.Skill(index);
            return n==""?"":General42.Labels[index]+" "+n;
        }
    }
}
