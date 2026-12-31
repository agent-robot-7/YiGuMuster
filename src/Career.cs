using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;
using Death= TaleWorlds.CampaignSystem.Actions.KillCharacterAction.KillCharacterActionDetail;

namespace YiGuMuster
{
    // The original soldier remains archived. Only the matched hero may extend it.
    internal sealed class Career
    {
        internal int Before, Auto, Level, End=-1;
        internal bool Captive, Family, Main;
        internal string Fate="";
        internal string Status(bool wounded)
        {
            if(End>=0)return Fate;
            if(Captive)return "被俘";
            if(!Family)return "已离族";
            if(wounded)return "负伤";
            return Main?"随队":"在外";
        }
        internal static void First(Person p,string date,bool migrated,int level,bool wounded,
            bool captive,bool family,bool main)
        {
            if(p.Exit!=Commission.Granted || p.Career!=null) return;
            var c=new Career {Before=p.Kills,Level=level,Captive=captive,Family=family,Main=main};
            p.Career=c;
            if(migrated)p.InitialWound(wounded);else p.Wounded=wounded;
            if(migrated)p.Note(date,"续记同伴履历 · "+c.Status(wounded)+" · "+level+" 级（此前空缺未补录）");
        }
        internal void Prisoner(Person p,string date,bool captive,string detail="")
        {
            if(End>=0||captive==Captive)return;
            Captive=captive;
            if(captive)Main=false;
            p.Note(date,(captive?"被俘":"重获自由")+detail);
        }
        internal void Refresh(Person p,string date,int level,bool wounded,bool captive,bool family,bool main)
        {
            if(End>=0)return;
            Prisoner(p,date,captive);
            if(wounded!=p.Wounded)
            {
                p.Wounded=wounded;
                p.Note(date,wounded?"同伴负伤":"伤愈");
            }
            if(level>Level){Level=level;p.Note(date,"升至 "+level+" 级");}
            if(family!=Family)
            {
                Family=family;
                p.Note(date,Family?"重返家族":"离开家族");
            }
            if(main!=Main)
            {
                Main=main;
                if(Family&&!Captive)p.Note(date,main?"回到主队":"离开主队");
            }
        }
        // The hero death event and the end-of-battle report can arrive in
        // either order. Require both before writing a companion's last blow.
        private int blowDay=-1;
        private string blow;
        internal void HeroBlow(Person p,string date,int day,string by)
        {
            if(End<0){blowDay=day;blow=by;}
            else if(End==day)LastBlow.Write(p,date,by);
        }
        internal void Died(Person p,string date,int day,string fate)
        {
            if(End>=0)return;
            End=day;Fate=fate;Main=false;Captive=false;p.Wounded=false;p.Squad=false;
            p.Note(date,fate);
            if(day==blowDay)LastBlow.Write(p,date,blow);
        }
    }

    public sealed partial class MusterBehavior
    {
        private readonly HeroBinding heroes=new HeroBinding();
        private readonly Dictionary<Hero,string> newWounds=new Dictionary<Hero,string>();
        private bool tracking;
        private void RegisterCareers()
        {
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this,RefreshCareers);
            CampaignEvents.HeroKilledEvent.AddNonSerializedListener(this,HeroDeath);
            CampaignEvents.HeroWounded.AddNonSerializedListener(this,HeroInjury);
            CampaignEvents.HeroPrisonerTaken.AddNonSerializedListener(this,Taken);
            CampaignEvents.HeroPrisonerReleased.AddNonSerializedListener(this,Released);
            CampaignEvents.HeroLevelledUp.AddNonSerializedListener(this,LevelChanged);
            CampaignEvents.OnHeroJoinedPartyEvent.AddNonSerializedListener(this,JoinedParty);
        }
        internal Person Tracked(CharacterObject unit)
        {
            return tracking && unit!=null && unit.IsHero ? heroes.Find(unit.HeroObject) : null;
        }
        private void StartCareers()
        {
            if(!book.All.Any(p=>p.Exit==Commission.Granted))return;
            try
            {
                heroes.Rebuild(book);
                tracking=heroes.Entries.Any();
                RefreshCareers();
                int absent=book.All.Count(p=>p.Exit==Commission.Granted && (p.Career==null||p.Career.End<0) &&
                    heroes.Find(p)==null);
                if(absent>0)Message(absent+" 份已册封军籍未能核对，保留原记录。",Colors.Yellow);
            }
            catch(Exception e){Warn(e);}
        }
        private void BindNewCompanion(Person p,Hero hero)
        {
            heroes.Attach(p,hero);
            if(heroes.Find(hero)!=p)return;
            tracking=true;
            Observe(hero,p,Date,false);
        }
        private static void Observe(Hero h,Person p,string date,bool migration)
        {
            if(h==null || p==null || (p.Career!=null && p.Career.End>=0))return;
            bool family=h.CompanionOf!=null && h.CompanionOf==Clan.PlayerClan;
            bool main=h.PartyBelongedTo!=null && h.PartyBelongedTo==MobileParty.MainParty;
            bool wounded=!h.IsDead && h.IsWounded;
            Career.First(p,date,migration,h.Level,wounded,h.IsPrisoner,family,main);
            if(h.IsDead) p.Career.Died(p,date,Today,"已故（核对时发现）");
            else if(h.PartyBelongedTo==null||h.PartyBelongedTo.MapEvent==null)
                p.Career.Refresh(p,date,h.Level,wounded,h.IsPrisoner,family,main);
        }
        private void RefreshCareers()
        {
            if(!live||failed||!tracking)return;
            try
            {
                FlushWounds();
                var date=Date;
                foreach(var pair in heroes.Entries)
                {
                    try {Observe(pair.Key,pair.Value,date,true);}
                    catch(Exception e){Warn(e);}
                }
            }
            catch(Exception e){Warn(e);}
        }
        // A lethal blow can fire HeroWounded first. Wait for the campaign
        // outcome, so the same wound is not also counted as a recovery.
        private void HeroInjury(Hero h)
        {
            if(!live||failed||!tracking||h==null)return;
            try
            {
                var p=heroes.Find(h);
                if(p!=null && p.Career!=null && !p.Wounded && p.Career.End<0 && !newWounds.ContainsKey(h))
                    newWounds.Add(h,Date);
            }
            catch(Exception e){Warn(e);}
        }
        private void FlushWounds()
        {
            if(newWounds.Count==0)return;
            foreach(var pair in newWounds.ToArray())
            {
                var h=pair.Key;
                if(h.PartyBelongedTo!=null && h.PartyBelongedTo.MapEvent!=null)continue;
                newWounds.Remove(h);
                var p=heroes.Find(h);
                if(p==null||p.Career==null||p.Career.End>=0||h.IsDead||p.Wounded)continue;
                p.Wounded=true;
                p.Note(pair.Value,"同伴负伤");
                Observe(h,p,Date,true);
            }
        }
        private void LevelChanged(Hero h,bool notify)
        {
            if(!live||failed||!tracking)return;
            try
            {
                var p=heroes.Find(h);
                if(p!=null && p.Career!=null && p.Career.End<0 && h.Level>p.Career.Level)
                { p.Career.Level=h.Level;p.Note(Date,"升至 "+h.Level+" 级"); }
            }
            catch(Exception e){Warn(e);}
        }
        private void JoinedParty(Hero h,MobileParty party)
        {
            if(live && !failed && !commissioning)RememberMain42(h,party);
            if(!live||failed||!tracking||commissioning||party==null)return;
            try {var p=heroes.Find(h); if(p!=null)Observe(h,p,Date,true);}
            catch(Exception e){Warn(e);}
        }
        private void Taken(PartyBase who,Hero h)
        {
            if(!live||failed||!tracking)return;
            try
            {
                var p=heroes.Find(h);
                if(p!=null&&p.Career!=null)p.Career.Prisoner(p,Date,true,who==null||who.Name==null?"":" · "+who.Name);
            }
            catch(Exception e){Warn(e);}
        }
        private void Released(Hero h,PartyBase party,IFaction faction,EndCaptivityDetail detail,bool notify)
        {
            if(!live||failed||!tracking)return;
            try
            {
                var p=heroes.Find(h);
                if(p!=null&&p.Career!=null&&!h.IsDead&&detail!=EndCaptivityDetail.Death)p.Career.Prisoner(p,Date,false);
            }
            catch(Exception e){Warn(e);}
        }
        private void HeroDeath(Hero h,Hero killer,Death cause,bool notify)
        {
            if(!live||failed||!tracking)return;
            try
            {
                var p=heroes.Find(h);
                if(p==null||p.Career==null)return;
                newWounds.Remove(h);
                string fate=cause==Death.DiedInBattle||cause==Death.WoundedInBattle?"阵亡":cause==Death.Executed||cause==Death.ExecutionAfterMapEvent?
                    "被处决":cause==Death.DiedOfOldAge?"寿终":cause==Death.Murdered?"遇害":"去世";
                p.Career.Died(p,Date,Today,fate);
            }
            catch(Exception e){Warn(e);}
        }
    }
}
