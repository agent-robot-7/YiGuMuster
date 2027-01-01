using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.Core;
using Debug=TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        // The fort holds the standing instruction. The signature follows the officer on site.
        internal void Sign53(Watch53 s, IDictionary<string,string> officers,string governor)
        {
            var group=Corps.FirstOrDefault(x=>officers.ContainsKey(x.ChiefId)) ??
                Corps.FirstOrDefault(x=>officers.ContainsKey(x.DeputyId) || DeputyInFort53(x,s.Id));
            if(group!=null)
            {
                s.Camp=group.Name;
                string chief,second;
                if(officers.TryGetValue(group.ChiefId,out chief))s.Chief=chief;
                if(officers.TryGetValue(group.DeputyId,out second))s.Deputy=second;
                else if(DeputyInFort53(group,s.Id))s.Deputy=DeputyName51(group);
            }
            s.Office=s.Chief!=""?"主将":s.Deputy!=""?"副将代领":governor!=""?"太守":"守军";
            s.Commander=s.Chief!=""?s.Chief:s.Deputy!=""?s.Deputy:governor!=""?governor:"守城军吏";
        }
        private bool DeputyInFort53(CorpsUnit u,string site)
        {
            var p=SoldierDeputy51(u);
            return p!=null && AtPost(p) && p.Post==site && !p.Wounded;
        }
    }

    public sealed partial class MusterBehavior
    {
        private void RegisterCourier53()
        {
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this,CheckCouriers53);
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this,ScoutTick53);
            CampaignEvents.OnSiegeEventStartedEvent.AddNonSerializedListener(this,SiegeBegins53);
            CampaignEvents.OnSiegeEventEndedEvent.AddNonSerializedListener(this,SiegeEnded53);
            CampaignEvents.OnSettlementOwnerChangedEvent.AddNonSerializedListener(this,HandOver53);
            CampaignEvents.MapEventStarted.AddNonSerializedListener(this,ReliefEngaged53);
            CampaignEvents.MapEventEnded.AddNonSerializedListener(this,FortBattle53);
        }
        private bool Able53 {get{return live && !failed && book!=null && !book.Lock40 && !book.Mail53.Locked &&
            Campaign.Current!=null && Hero.MainHero!=null && Clan.PlayerClan!=null;}}
        private static bool Ours53(Settlement s)
        {
            return s!=null && s.IsFortification && s.IsActive && s.Town!=null && s.OwnerClan==Clan.PlayerClan &&
                s.MapFaction==Hero.MainHero.MapFaction && !String.IsNullOrWhiteSpace(s.StringId);
        }
        private static int Count53(IEnumerable<PartyBase> parties)
        {
            return parties==null?0:parties.Where(x=>x!=null && x.MemberRoster!=null).Distinct().Sum(x=>Math.Max(0,x.NumberOfHealthyMembers));
        }
        private Watch53 Read53(Settlement site)
        {
            if(!Able53 || !Ours53(site))return null;
            var watch=new Watch53{Site=site,Id=site.StringId,Name=Intake.Text(site.Name),Hour=(int)RecallHour(),Date=Date};
            var town=site.Town;
            var siege=site.SiegeEvent;
            var guards=town.GarrisonParty;
            watch.CanSeal=Sortie53.Ready && !Hero.MainHero.IsPrisoner;
            var governor=town.Governor;
            var officers=new Dictionary<string,string>(StringComparer.Ordinal);
            string administrator="";
            foreach(var h in Clan.PlayerClan.Heroes.Concat(Clan.PlayerClan.Companions))
            {
                if(h==null || h==Hero.MainHero || h.IsPrisoner || h.IsWounded || !h.IsAlive || h.IsDisabled || h.IsChild ||
                    h.PartyBelongedTo==MobileParty.MainParty || (h.CurrentSettlement!=site && h!=governor))continue;
                if(h.PartyBelongedTo!=null && h.PartyBelongedTo.CurrentSettlement!=site)continue;
                var key=HeroBinding.Key(h)??h.StringId;
                if(String.IsNullOrEmpty(key))continue;
                officers[key]=Intake.Text(h.Name);
                if(governor==h)administrator=officers[key];
            }
            book.Sign53(watch,officers,administrator);
            watch.Own=guards==null || guards.MemberRoster==null?0:guards.Party.NumberOfHealthyMembers;
            // An incomplete start callback is not proof that the siege ended.
            if(siege!=null && (site.Party==null || siege.BesiegedSettlement!=site || siege.BesiegerCamp==null ||
                siege.BesiegerCamp.LeaderParty==null || siege.ReadyToBeRemoved || MobileParty.MainParty==null))return null;
            watch.Siege=siege!=null;
            if(!watch.Siege)return watch;
            watch.Started=Math.Max(0,(int)siege.SiegeStartTime.ToHours);
            watch.Player=Hero.MainHero.CurrentSettlement==site || PlayerSiege.PlayerSiegeEvent==siege ||
                (MobileParty.MainParty!=null && MobileParty.MainParty.CurrentSettlement==site);
            watch.CanSeal=watch.CanSeal && !siege.IsBlockadeActive && guards!=null && guards.IsActive;
            var camp=siege.BesiegerCamp;
            var lead=camp==null?null:camp.LeaderParty;
            watch.Fighting=site.Party.MapEvent!=null || guards!=null && guards.MapEvent!=null || lead!=null && lead.MapEvent!=null;
            if(lead!=null && lead.LeaderHero!=null)watch.Enemy=Intake.Text(lead.LeaderHero.Name);
            if(camp!=null)watch.Foes=Count53(camp.GetInvolvedPartiesForEventType(MapEvent.BattleTypes.Siege));
            var defenders=Count53(site.GetInvolvedPartiesForEventType(MapEvent.BattleTypes.Siege));
            if(defenders>0)watch.Own=defenders;
            var change=town.FoodChange;
            if(change<-.001f)watch.Grain=(int)Math.Min(9999,Math.Floor(Math.Max(0,town.FoodStocks)/(-change)));
            else if(town.FoodStocks<=0)watch.Grain=0;
            return watch;
        }
        private static Watch53 LastPost53(FortOrder53 o)
        {
            return new Watch53{Id=o.Id,Name=o.Name,Hour=(int)RecallHour(),Date=Date,Commander="军中驿使"};
        }
        private void Scan53(Settlement site)
        {
            var s=Read53(site);
            if(s==null)return;
            var o=book.Mail53.Observe(s);
            if(o==null || o.Relief=="" || !s.Siege)return;
            string note;
            int status=Relief53.Status(site,o.Relief,out note);
            book.Mail53.ReliefReport(o,s,status,note);
        }
        private static void MailError53(Exception e){Debug.Print("[YiGuMuster] Dispatch: "+e);}
        private void CheckCouriers53()
        {
            if(!Able53)return;
            foreach(var town in Clan.PlayerClan.Fiefs)
                try
                {
                    if(town==null || town.Settlement==null)continue;
                    var o=book.Mail53.Order(town.Settlement.StringId);
                    if(town.Settlement.SiegeEvent!=null || o!=null && o.Serial!=0)Scan53(town.Settlement);
                }
                catch(Exception e){MailError53(e);}
            foreach(var o in book.Mail53.Orders.Values.ToArray())
                try
                {
                    var site=Settlement.Find(o.Id);
                    if(site!=null && site.OwnerClan!=Clan.PlayerClan)book.Mail53.End(o,LastPost53(o),true);
                }
                catch(Exception e){MailError53(e);}
        }
        private List<Watch53> WatchPosts53()
        {
            var list=new List<Watch53>();
            if(Able53)foreach(var t in Clan.PlayerClan.Fiefs)
                try
                {
                    var s=t==null?null:Read53(t.Settlement);
                    if(s==null)continue;
                    book.Mail53.Observe(s);list.Add(s);
                }
                catch(Exception e){MailError53(e);}
            return list;
        }
        private void ReliefEngaged53(MapEvent battle,PartyBase attacker,PartyBase defender)
        {
            if(!Able53 || battle==null)return;
            foreach(var o in book.Mail53.Orders.Values.Where(x=>x.Relief!="").ToArray())
                try
                {
                    var site=Settlement.Find(o.Id);
                    if(site==null || !Ours53(site) || site.SiegeEvent==null)continue;
                    string note;
                    int status=Relief53.Status(site,o.Relief,out note);
                    if(status!=1)continue;
                    var s=Read53(site);
                    if(s!=null && s.Started==o.Started)book.Mail53.ReliefReport(o,s,status,note);
                }
                catch(Exception e){MailError53(e);}
        }
        private void SiegeBegins53(SiegeEvent siege)
        {
            try{if(Able53 && siege!=null && Ours53(siege.BesiegedSettlement))Scan53(siege.BesiegedSettlement);}
            catch(Exception e){MailError53(e);}
        }
        private void SiegeEnded53(SiegeEvent siege)
        {
            try
            {
                if(!Able53 || siege==null || siege.BesiegedSettlement==null)return;
                var site=siege.BesiegedSettlement;
                var order=book.Mail53.Order(site.StringId);
                if(order==null || order.Serial==0 || order.Started!=(int)siege.SiegeStartTime.ToHours ||
                    site.SiegeEvent!=null && site.SiegeEvent!=siege)return;
                book.Mail53.End(order,LastPost53(order),site.OwnerClan!=Clan.PlayerClan);
            }
            catch(Exception e){MailError53(e);}
        }
        private void HandOver53(Settlement site,bool open,Hero recipient,Hero former,Hero captor,
            ChangeOwnerOfSettlementAction.ChangeOwnerOfSettlementDetail reason)
        {
            try
            {
                if(!Able53 || site==null || site.OwnerClan==Clan.PlayerClan)return;
                var o=book.Mail53.Order(site.StringId);
                if(o!=null)book.Mail53.End(o,LastPost53(o),true);
            }
            catch(Exception e){MailError53(e);}
        }
        internal int SortieDecision53(Settlement site)
        {
            if(!Able53 || site==null)return 0;
            var last=book.Mail53.Order(site.StringId);
            if(last==null || last.Policy==0 && last.Mode==0)return 0;
            var s=Read53(site);
            if(s==null || s.Player || !s.CanSeal || !s.Siege || s.Fighting)return 0;
            var o=book.Mail53.Observe(s);
            return o==null?0:o.Decide(s.Foes);
        }
        internal void SortieStarted53(Settlement site)
        {
            var s=Read53(site);
            if(s!=null && s.Siege)book.Mail53.Sortie(book.Mail53.Order(s.Id),s);
        }
        private readonly Dictionary<MapEvent,int> ledgerLinks53=new Dictionary<MapEvent,int>();
        private void LinkCourier53(MapEvent battle,WarReport report)
        {
            if(!Able53 || battle==null || !battle.IsSallyOut && !battle.IsSiegeAssault && !battle.IsSiegeOutside)return;
            if(book.Reports.LastOrDefault()==report)ledgerLinks53[battle]=book.Reports.Count;
        }
        private void FortBattle53(MapEvent battle)
        {
            try
            {
                if(!Able53 || battle==null || !battle.IsSallyOut && !battle.IsSiegeAssault && !battle.IsSiegeOutside)return;
                var site=battle.MapEventSettlement;
                if(site==null)return;
                var mail=book.Mail53;
                var o=mail.Order(site.StringId);
                if(o==null || o.Serial==0)return;
                var s=Read53(site)??LastPost53(o);
                var title=battle.IsSallyOut?"出城战报":battle.IsSiegeAssault?"守城战报":"解围战报";
                var winner=battle.WinningSide;
                var side=battle.IsSallyOut?BattleSideEnum.Attacker:battle.IsSiegeAssault?BattleSideEnum.Defender:BattleSideEnum.None;
                if(side==BattleSideEnum.None)
                {
                    var g=battle.InvolvedParties.FirstOrDefault(p=>p!=null && p.IsMobile && p.MobileParty.IsGarrison &&
                        (p.MobileParty.CurrentSettlement==site || p.MobileParty.HomeSettlement==site));
                    if(g!=null)side=g.Side;
                }
                var outcome=winner==BattleSideEnum.None || side==BattleSideEnum.None?"交锋已毕，胜负待核。":
                    winner==side?"我方得胜。":"我方失利。";
                int report;ledgerLinks53.TryGetValue(battle,out report);
                var letter=mail.Write(o,s,Letter53.Battle,title,outcome+(report>0?"详见随信军报。":""));
                letter.Report=report;
                o.InBattle=false;
            }
            catch(Exception e){MailError53(e);}
            finally{if(battle!=null)ledgerLinks53.Remove(battle);}
        }
    }
}
