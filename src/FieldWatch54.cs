using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.Core;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        private readonly Dictionary<MapEvent,March54> watched54=new Dictionary<MapEvent,March54>();
        private bool Available54 {get{return Able53 && !book.Mail53.Field.Locked &&
            (Campaign.Current.SaveHandler==null || !Campaign.Current.SaveHandler.IsSaving);}}
        private void RegisterField54()
        {
            CampaignEvents.MapEventStarted.AddNonSerializedListener(this,BeginField54);
            CampaignEvents.MapEventEnded.AddNonSerializedListener(this,EndField54);
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this,ReviewField54);
        }
        private void StartField54()
        {
            var m=book.Mail53;
            m.Date54=()=>Date;
            m.WithdrawalReady54=()=>Withdrawal54.Ready;
            m.Send54=FieldActions54.Send;m.Check54=FieldActions54.Status;
            m.Cancel54=FieldActions54.Cancel;
            m.Request54=CheckRetreat54;
            // No movement is issued while loading. Reconnect witnesses only.
            if(m.Field.Locked || m.Locked)return;
            foreach(var o in m.Field.Orders.Values.Where(x=>x.InFight))
                try
                {
                    var p=FindField54(o.Party);
                    if(p!=null && p.Party.MapEventSide!=null && SameFight54(o,p.Party.MapEventSide))
                        watched54[p.MapEvent]=o;
                }
                catch(Exception e){MailError53(e);}
        }
        private static string LeaderKey54(MobileParty p)
        {
            return p==null || p.Party==null || p.LeaderHero==null || p.IsMainParty ||
                !p.IsLordParty || !p.IsActive || p.ActualClan!=Clan.PlayerClan?null:Relief53.Identity(p,p.LeaderHero);
        }
        private static MobileParty FindField54(string id)
        {
            return String.IsNullOrEmpty(id)?null:MobileParty.AllLordParties.FirstOrDefault(p=>LeaderKey54(p)==id);
        }
        private static string FightKey54(MapEventSide side)
        {
            return side.MapEvent.BattleStartTime.ToSeconds.ToString("R",CultureInfo.InvariantCulture)+"/"+(int)side.MissionSide;
        }
        private static bool SameFight54(March54 o,MapEventSide side)
        {
            return side!=null && side.MapEvent!=null && o!=null && o.InFight && o.Destination==FightKey54(side);
        }
        private bool CheckRetreat54(March54 o)
        {
            if(!Available54 || !Withdrawal54.Ready || !book.Mail53.InForce54(o))return false;
            var p=FindField54(o.Party);
            var side=p==null?null:p.Party.MapEventSide;
            int own,enemy;
            return SameFight54(o,side) && Withdrawal54.Eligible(side)==p &&
                Withdrawal54.Assess(side,out own,out enemy) && book.Mail53.Now53<o.Until;
        }
        private void Avoid54(int now,List<Finding53> threats)
        {
            if(Available54 && book.Mail53.Now53==now)book.Mail53.Patrol54(threats);
        }
        private void ReviewField54()
        {
            if(!Available54)return;
            try
            {
                var m=book.Mail53;
                foreach(var o in m.Field.Orders.Values.Where(x=>x.InFight).ToArray())
                {
                    var p=FindField54(o.Party);
                    if(p!=null && SameFight54(o,p.Party.MapEventSide) && m.Now53<o.Until)continue;
                    m.Field.Orders.Remove(o.Party);
                    m.Notice54(o,"接战续报","已无法核实原战场，未再传令。将士去向以军报和军籍为准。",0,0);
                }
                foreach(var b in watched54.Where(x=>!m.InForce54(x.Value)).Select(x=>x.Key).ToArray())watched54.Remove(b);
                m.ReviewMarch54();
            }
            catch(Exception e){MailError53(e);}
        }
        private void BeginField54(MapEvent battle,PartyBase attacker,PartyBase defender)
        {
            if(!Available54 || battle==null || !battle.IsFieldBattle || battle.IsPlayerMapEvent || battle.IsNavalMapEvent)return;
            try
            {
                InspectField54(battle.DefenderSide);
                InspectField54(battle.AttackerSide);
            }
            catch(Exception e){MailError53(e);}
        }
        private void InspectField54(MapEventSide side)
        {
            if(side==null || side.LeaderParty==null || !side.LeaderParty.IsMobile ||
                side.LeaderParty.MobileParty.ActualClan!=Clan.PlayerClan)return;
            var p=Withdrawal54.Eligible(side);
            int own,foes;
            if(p!=null && Withdrawal54.Assess(side,out own,out foes))ObserveFight54(p,side,own,foes);
        }
        private March54 ObserveFight54(MobileParty p,MapEventSide side,int own,int foes)
        {
            var m=book.Mail53;var id=LeaderKey54(p);if(id==null)return null;
            March54 o;
            bool had=m.Field.Orders.TryGetValue(id,out o);
            if(SameFight54(o,side)){watched54[side.MapEvent]=o;return o;}
            if(!had && m.Field.Orders.Count>=512)return null;
            int initial=Math.Max(own,side.HealthyTroopCountAtMapEventStart);
            var danger=March54.Outmatched(own,foes,initial);
            if(!had && !danger && !HasLevy55(p) && !m.Orders.Values.Any(x=>x.Relief==id))return null;
            var prior=had && !o.InFight?o.Title:"";
            string area=BattleContext.Nearest(side.MapEvent.Position);
            o=new March54{Party=id,Hour=m.Now53,Until=m.Now53+72,Action=March54.Fighting,Own=initial,
                From=Intake.Text(p.LeaderHero.Name),Area=area==""?"郊野":area+"附近",
                Destination=FightKey54(side),Subject=danger?"遭遇强敌":"分队接战"};
            var other=side.OtherSide.LeaderParty;
            string foe=other!=null && other.LeaderHero!=null?Intake.Text(other.LeaderHero.Name)+"所部":"敌军";
            string body=(prior==""?"":("奉命"+prior+"，"))+"已与"+foe+"交战。"+
                (danger?"敌众我寡，请速裁决。":"待战事有定，再报伤亡。");
            var letter=m.Notice54(o,o.Subject,body,own,foes);
            o.Number=letter.Number;
            m.Field.Orders[id]=o;watched54[side.MapEvent]=o;
            return o;
        }
        // Called only at the engine's own check for a single AI-led party.
        // We never write troop stacks, battle winners or the native pursuit counter.
        internal bool Retreat54(MobileParty p,MapEventSide side,int own,int foes)
        {
            if(!Available54 || p==null || side==null || own<1 || foes<1)return false;
            var m=book.Mail53;
            var o=ObserveFight54(p,side,own,foes);
            if(o==null || !m.InForce54(o) || m.Now53>=o.Until)return false;
            if(o.Action==March54.Withdraw)return true;
            if(m.Field.Manual || !March54.Outmatched(own,foes,o.Own))return false;
            o.Action=March54.Withdraw;
            m.Notice54(o,"临阵决断","军势悬殊，已依保全军令设法撤离。敌或追击，待脱身再报。",own,foes);
            return true;
        }
        private void EndField54(MapEvent battle)
        {
            March54 o;
            if(battle==null || !watched54.TryGetValue(battle,out o))return;
            watched54.Remove(battle);
            try
            {
                var m=book.Mail53;
                if(!Available54 || !m.InForce54(o))return;
                m.Field.Orders.Remove(o.Party);
                var side=SameFight54(o,battle.AttackerSide)?battle.AttackerSide:
                    SameFight54(o,battle.DefenderSide)?battle.DefenderSide:null;
                if(side==null)return;
                bool ours=battle.EndedByRetreat && battle.RetreatingSide==side.MissionSide;
                string title=ours?"我方撤退":battle.WinningSide==side.MissionSide?"分队得胜":
                    battle.WinningSide==BattleSideEnum.None?"战事已止":"分队失利";
                var p=FindField54(o.Party);
                int healthy=p==null?0:Math.Max(0,p.Party.NumberOfHealthyMembers);
                string body=(o.Action==March54.Withdraw && !ours?"曾令撤离，未获脱身确报。":"")+
                    "开战时本部可战 "+o.Own+" 人。"+
                    (p==null?"战后未能联络原部，请查军籍。":"收兵时原部尚有 "+healthy+" 人可战。")+
                    "伤亡与被俘另计。";
                m.Notice54(o,title,body,healthy,0);
            }
            catch(Exception e){MailError53(e);}
        }
    }
}
