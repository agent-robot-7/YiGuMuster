using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using Skills=TaleWorlds.CampaignSystem.Extensions.Skills;

namespace YiGuMuster
{
    internal sealed class CompanionRecruit:ICompanionRecruit
    {
        private readonly Person record;
        private readonly CharacterObject unit,template;
        private readonly Clan clan;
        private readonly MobileParty main;
        private readonly Settlement town;
        private readonly int face;
        private Hero hero;
        internal Hero Created {get{return hero;}}
        private bool creating;

        // Use a stable campaign wanderer template, not a transient troop (notably
        // Yigu bodyguards). Only the newly created hero is ever customized.
        internal CompanionRecruit(Person p,int seed,CharacterObject troop,Clan family,MobileParty party)
        {
            record=p;unit=troop;clan=family;main=party;face=RosterArt.Face(seed,p.No);
            var templates=CharacterObject.All.Where(t=>t!=null && t.IsTemplate && !t.IsHero &&
                t.Occupation==Occupation.Wanderer && t.IsFemale==unit.IsFemale && t.Race==unit.Race &&
                t.Culture!=null && t.StringId!=null && t.StringId.StartsWith("spc_wanderer_",StringComparison.Ordinal))
                .OrderBy(t=>t.StringId,StringComparer.Ordinal).ToList();
            var local=templates.Where(t=>t.Culture==unit.Culture).ToList();
            if(local.Count==0)local=templates.Where(t=>t.Culture==Hero.MainHero.Culture).ToList();
            if(local.Count==0)local=templates;
            if(local.Count==0)return;
            template=local[face%local.Count];
            var towns=Town.AllTowns.Select(t=>t.Settlement).Where(t=>t!=null).ToList();
            town=towns.FirstOrDefault(t=>t.Name!=null && !String.IsNullOrEmpty(t.Name.ToString()) &&
                p.Origin.EndsWith(t.Name.ToString(),StringComparison.Ordinal)) ??
                towns.FirstOrDefault(t=>t.Culture==template.Culture) ?? towns.FirstOrDefault();
        }
        internal bool Ready {get{return template!=null && town!=null && unit.FirstBattleEquipment!=null;}}
        internal static void ApplyRecord(Hero hero,Person record,CharacterObject unit,Equipment equipment)
        {
            var name=new TextObject(record.Name);
            hero.SetName(name,new TextObject(record.Name));
            hero.EncyclopediaText=new TextObject(FontText.Visible(Commission.Biography(record)));
            hero.PreferredUpgradeFormation=unit.DefaultFormationClass;
            hero.BattleEquipment.FillFrom(equipment,true);
        }
        internal static void ApplySkills(Hero hero,CharacterObject unit,System.Collections.Generic.IEnumerable<SkillObject> skills,Person soldier=null)
        {
            foreach(var skill in skills)
                ApplyInitial50(hero,unit,skill,soldier,soldier==null?-1:Career51.Index(skill));
        }
        internal static void ApplyInitial50(Hero hero,CharacterObject unit,SkillObject skill,Person soldier,int index)
        {
            // Set an absolute level on the new hero. Retries never add to a
            // previously awarded level, and the shared template remains intact.
            hero.HeroDeveloper.SetInitialSkillLevel(skill,unit.GetSkillValue(skill)+
                (soldier==null?0:soldier.Additional51(index,unit.GetSkillValue(skill))));
        }
        public void Prepare()
        {
            var equipment=unit.FirstBattleEquipment;
            int age=Math.Max(23,Campaign.Current.Models.AgeModel.HeroComesOfAge+1);
            creating=true;
            hero=HeroCreator.CreateSpecialHero(template,town,null,null,age);
            creating=false;
            if(hero==null || hero.CharacterObject==null || hero.HeroDeveloper==null ||
               hero.CompanionOf!=null || hero.PartyBelongedTo!=null || hero.IsDead)
                throw new InvalidOperationException("Unexpected new hero.");
            // Some third-party troops have no face range. Keep the matching
            // wanderer's own face in that case, as in the portrait fallback.
            if(unit.BodyPropertyRange!=null)
                hero.StaticBodyProperties=unit.GetBodyProperties(equipment,face).StaticProperties;
            ApplyRecord(hero,record,unit,equipment);
            if(hero.Occupation!=Occupation.Wanderer)hero.SetNewOccupation(Occupation.Wanderer);
            // The template already had its own skill distribution. Replace it
            // once on this fresh hero, including XP and derived development.
            var dev=hero.HeroDeveloper;
            hero.Level=1;
            dev.ResetCharacterStats();
            ApplySkills(hero,unit,Skills.All,record);
            dev.InitializeHeroDeveloper();
            hero.HitPoints=hero.MaxHitPoints;
            if(!Commission.Space(clan.Companions.Count,clan.CompanionLimit))
                throw new InvalidOperationException("Companion limit changed.");
        }
        public void Join()
        {
            hero.SetHasMet();
            if(!hero.IsActive)hero.ChangeState(Hero.CharacterStates.Active);
            AddCompanionAction.Apply(clan,hero);
            if(hero.PartyBelongedTo==null) AddHeroToPartyAction.Apply(hero,main,false);
        }
        public bool Joined
        {
            get
            {
                return hero!=null && hero.IsActive && hero.CompanionOf==clan && clan.Companions.Contains(hero) &&
                    hero.PartyBelongedTo==main && main.MemberRoster.GetTroopCount(hero.CharacterObject)==1;
            }
        }
        public bool Cancel()
        {
            // Only undo relationships belonging to our fresh hero. Never fire
            // an existing companion or move a character taken by another party.
            if(hero==null)return !creating;
            if(hero==Hero.MainHero || hero.IsPartyLeader || hero.IsPrisoner ||
               (hero.PartyBelongedTo!=null && hero.PartyBelongedTo!=main) ||
               (hero.CompanionOf!=null && hero.CompanionOf!=clan))return false;
            if(hero.CompanionOf==clan)RemoveCompanionAction.ApplyAfterQuest(clan,hero);
            if(hero.CompanionOf!=null || clan.Companions.Contains(hero))return false;
            if(!hero.IsDisabled&&!hero.IsDead)DisableHeroAction.Apply(hero);
            return (hero.IsDisabled||hero.IsDead) && hero.PartyBelongedTo==null &&
                main.MemberRoster.GetTroopCount(hero.CharacterObject)==0;
        }
    }

    public sealed partial class MusterBehavior
    {
        private bool commissioning,unsafeCommission;
        internal string Enlist(Person p,string expectedKind)
        {
            if(unsafeCommission)return "上一次册封出现异常。请先读取册封前的存档。";
            if(commissioning || !live || failed || Live!=this || pendingTransfer!=null ||
                Game.Current==null || Campaign.Current==null || Mission.Current!=null ||
                Hero.MainHero==null || Hero.MainHero.IsPrisoner)
                return "暂时不能册封，请回到大地图再试。";
            var state=Game.Current.GameStateManager.ActiveState as MapState;
            var party=MobileParty.MainParty;var clan=Clan.PlayerClan;
            if(state==null || state.MapConversationActive || party==null || !party.IsActive ||
                party.MapEvent!=null || clan==null || party.MemberRoster==null)
                return "请在战斗和对话结束后回到大地图再试。";
            commissioning=true;
            try
            {
                Capture(true);
                if(!Commission.Selected(book,p,expectedKind))return "这名士兵已调动、负伤或不再符合条件。";
                if(!Commission.Space(clan.Companions.Count,clan.CompanionLimit))
                    return "家族同伴名额已满，请先腾出名额再试。";
                var roster=party.MemberRoster;
                CharacterObject troop=null;
                for(int i=0;i<roster.Count;i++)
                {
                    var t=roster.GetCharacterAtIndex(i);
                    if(!Regular(t) || t.StringId!=expectedKind)continue;
                    if(troop!=null)return "存在同名的兵种编号，暂时无法确认军籍。";
                    troop=t;
                }
                if(troop==null)return "主队中已找不到这个兵种。";
                var stack=new SoldierStack(roster,troop);
                var recruit=new CompanionRecruit(p,book.Seed,troop,clan,party);
                if(!recruit.Ready)return "未找到可用的衣谷游侠模板、城镇或兵种战斗装备。未扣减兵员。";
                var result=Commission.Run(book,p,expectedKind,Today,Date,stack,recruit,out unsafeCommission);
                if(result==null)
                {
                    try { BindNewCompanion(p,recruit.Created); }
                    catch(Exception e) { Debug.Print("[YiGuMuster] New companion: "+e); }
                    book.Promote40(p,recruit.Created,Date);
                }
                dirty=true;
                return result;
            }
            catch(Exception error)
            {
                Debug.Print("[YiGuMuster] Enlist: "+error);
                return "未能完成册封，请核对部队和军籍。若有异常，请读回册封前的存档。";
            }
            finally { commissioning=false; }
        }
    }
}
