using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        private sealed class AnnalWitness
        {
            public AnnalWitness(){}
            internal bool PlayerBuilt;
            internal BattleSideEnum Side=BattleSideEnum.None;
            internal string FoeId,Foe;
        }
        private readonly ConditionalWeakTable<MapEvent,AnnalWitness> annalWitnesses=
            new ConditionalWeakTable<MapEvent,AnnalWitness>();
        private readonly AnnalYiGu annalYiGu=new AnnalYiGu();
        private readonly HashSet<string> annalErrors=new HashSet<string>();
        private bool annalReady;

        private void AnnalSafe(string group,Action work)
        {
            if(!live || failed || !annalReady)return;
            try {work();}
            catch(Exception e)
            {
                if(annalErrors.Add(group))Debug.Print("[YiGuMuster] Annals "+group+": "+e.Message);
            }
        }

        internal void RegisterAnnals()
        {
            CampaignEvents.KingdomCreatedEvent.AddNonSerializedListener(this,AnnalKingdom);
            CampaignEvents.HeroPrisonerTaken.AddNonSerializedListener(this,AnnalCaptured);
            CampaignEvents.HeroPrisonerReleased.AddNonSerializedListener(this,AnnalReleased);
            CampaignEvents.OnClanChangedKingdomEvent.AddNonSerializedListener(this,AnnalAllegiance);
            CampaignEvents.OnSettlementOwnerChangedEvent.AddNonSerializedListener(this,AnnalFiefChange);
        }
        internal void StartAnnals()
        {
            if(!live||failed)return;
            annalReady=true;
            ObserveAnnals();
        }

        private void AnnalKingdom(Kingdom kingdom)
        {
            AnnalSafe("kingdom",delegate {
                if(kingdom!=null && kingdom.RulingClan!=null && kingdom.RulingClan==Clan.PlayerClan &&
                    kingdom.Leader!=null && kingdom.Leader==Hero.MainHero)
                    book.NoteAnnalOnce("found/"+Annal.Clean(kingdom.StringId),Today,Date,
                        "开国 · 建立"+Intake.Text(kingdom.Name)+"，亲领其众");
            });
        }
        private void AnnalCaptured(PartyBase party,Hero h)
        {
            AnnalSafe("taken",delegate {
                if(h!=null && h==Hero.MainHero)
                    book.NoteAnnal(Today,Date,Intake.At("主角被俘",party==null?"":Intake.Text(party.Name)));
            });
        }
        private void AnnalReleased(Hero hero,PartyBase party,IFaction faction,EndCaptivityDetail detail,bool notify)
        {
            AnnalSafe("free",delegate {
                if(hero!=null && hero==Hero.MainHero && !hero.IsDead && detail!=EndCaptivityDetail.Death)
                    book.NoteAnnal(Today,Date,"主角重获自由");
            });
        }
        private void AnnalAllegiance(Clan clan,Kingdom oldKingdom,Kingdom newKingdom,
            ChangeKingdomAction.ChangeKingdomActionDetail detail,bool notify)
        {
            AnnalSafe("allegiance",delegate {
                if(clan!=null && clan==Clan.PlayerClan && Hero.MainHero!=null)
                    AnnalPosition(Hero.MainHero,clan,Today,Date);
            });
        }
        private void AnnalFiefChange(TaleWorlds.CampaignSystem.Settlements.Settlement site,bool open,
            Hero recipient,Hero former,Hero captor,ChangeOwnerOfSettlementAction.ChangeOwnerOfSettlementDetail detail)
        {
            if(!annalReady || failed || !live || site==null)return;
            AnnalSafe("owner",delegate {
                var clan=Clan.PlayerClan;
                if(clan!=null && ((recipient!=null && recipient.Clan==clan)||(former!=null && former.Clan==clan)))
                    AnnalFiefs(clan,Today,Date);
            });
        }

        private void AnnalPosition(Hero hero,Clan clan,int day,string date)
        {
            Kingdom state=clan.Kingdom;
            string role=state==null?"未属势力":Intake.Text(state.Name)+
                (state.Leader==hero?"（君主）":clan.IsUnderMercenaryService?"（雇佣）":"");
            book.AnnalValue("state","势力",role,day,date);
            book.AnnalValue("tier","家族等级",clan.Tier+" 阶",day,date);
        }

        private void AnnalFiefs(Clan clan,int day,string date)
        {
            if(clan.Fiefs==null)return;
            var fiefs=new Dictionary<string,string>();
            foreach(var town in clan.Fiefs)
            {
                if(town==null || town.Settlement==null || String.IsNullOrEmpty(town.Settlement.StringId))continue;
                fiefs[Annal.Clean(town.Settlement.StringId)]=Annal.Clean(Intake.Text(town.Settlement.Name));
            }
            book.AnnalGroup("fief/","城池",fiefs,day,date);
        }
        private void AnnalCompanions(Clan clan,int day,string date)
        {
            if(clan.Companions==null)return;
            var family=new Dictionary<string,string>();
            var granted=new HashSet<string>();
            foreach(var h in clan.Companions)
            {
                if(h==null || String.IsNullOrEmpty(h.StringId))continue;
                string id=Annal.Clean(h.StringId);
                family[id]=Annal.Clean(Intake.Text(h.Name));
                if(tracking && heroes.Find(h)!=null)granted.Add(id);
            }
            // The commissioning date and original identity already live in the roll.
            book.AnnalGroup("companion/","同伴",family,day,date,granted.Contains);
        }

        internal void ObserveAnnals()
        {
            AnnalSafe("snapshot",delegate {
                if(Campaign.Current==null || Hero.MainHero==null || Clan.PlayerClan==null)return;
                var hero=Hero.MainHero;
                var clan=Clan.PlayerClan;
                int day=Today;
                string date=Date;
                book.AnnalValue("hero","主角",Intake.Text(hero.Name)+" · "+Intake.Text(clan.Name),day,date);
                AnnalSafe("office",()=>annalYiGu.Offices(book,hero,day,date));
                AnnalSafe("service",()=>annalYiGu.Service(book,hero,day,date));
                AnnalSafe("oath",()=>annalYiGu.Oath(book,hero,day,date));
                AnnalSafe("family",delegate {
                    book.AnnalValue("spouse","婚姻",hero.Spouse==null?"":Intake.Text(hero.Spouse.Name),day,date);
                });
                AnnalSafe("position",()=>AnnalPosition(hero,clan,day,date));
                AnnalSafe("fiefs",()=>AnnalFiefs(clan,day,date));
                AnnalSafe("companions",()=>AnnalCompanions(clan,day,date));
            });
        }

        // Save the leading army at encounter time. It may have disappeared by the
        // end signal. A victory belongs to the side, never to a fabricated duel.
        internal void RememberAnnalFoe(MapEvent battle,PartyBase main)
        {
            if(!annalReady || !live || failed || battle==null || main==null)return;
            AnnalSafe("foe",delegate {
                var evidence=annalWitnesses.GetOrCreateValue(battle);
                if(evidence.FoeId!=null)return;
                var side=main.Side;
                if(side!=BattleSideEnum.Attacker && side!=BattleSideEnum.Defender)return;
                evidence.Side=side;
                var enemy=side==BattleSideEnum.Attacker?battle.DefenderSide:battle.AttackerSide;
                if(enemy==null || enemy.LeaderParty==null)return;
                var foe=enemy.LeaderParty.LeaderHero;
                if(foe==null || !foe.IsLord || foe==Hero.MainHero || String.IsNullOrEmpty(foe.StringId))return;
                evidence.Foe=Intake.Text(foe.Name);
                evidence.FoeId=Annal.Clean(foe.StringId);
            });
        }
        internal void AnnalDeployed(MapEvent battle)
        {
            if(battle==null)return;
            AnnalSafe("deploy",delegate {annalWitnesses.GetOrCreateValue(battle).PlayerBuilt=true;});
        }
        internal void RecordAnnalBattle(MapEvent battle,WarReport report,bool foughtLive)
        {
            if(battle==null || report==null || !report.Own)return;
            AnnalSafe("battle",delegate {
                int index=book.Reports.Count-1;
                if(index<0 || !ReferenceEquals(report,book.Reports[index]))return;
                AnnalWitness witness;
                annalWitnesses.TryGetValue(battle,out witness);
                bool won=witness!=null && witness.Side!=BattleSideEnum.None && battle.HasWinner && battle.WinningSide==witness.Side;
                book.AnnalBattle(index,foughtLive && witness!=null && witness.PlayerBuilt,won?witness.FoeId:null,won?witness.Foe:null);
                annalWitnesses.Remove(battle);
            });
        }
    }
}
