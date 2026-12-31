using System;
using System.Linq;
using System.IO;
using System.Xml;
using System.Runtime.Serialization;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;
using HarmonyLib;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.Core;

internal static partial class Scenarios
{
    // Real TroopRoster with a fake hero boundary. These tests never register
    // a new live campaign hero or load the player's saves.
    private sealed class SimulatedRecruit:ICompanionRecruit
    {
        internal int Prepared,Cancelled;
        internal string Failure="";
        public bool Joined {get;private set;}
        public void Prepare()
        {
            Prepared++;
            if(Failure=="prepare")throw new Exception("mock template failure");
        }
        public void Join()
        {
            if(Failure=="join")throw new Exception("mock join failure");
            if(Failure=="incomplete" || Failure=="cleanup")return;
            Joined=true;
            if(Failure=="after")throw new Exception("mock late event");
        }
        public bool Cancel(){Cancelled++;Joined=false;return Failure!="cleanup";}
    }

    private static void CheckTransfer(Person person,CharacterObject unit)
    {
        var current=AccessTools.Field(typeof(Campaign),"<Current>k__BackingField");
        var old=current.GetValue(null);
        try
        {
            var world=(Campaign)FormatterServices.GetUninitializedObject(typeof(Campaign));
            var models=(GameModels)FormatterServices.GetUninitializedObject(typeof(GameModels));
            current.SetValue(null,world);
            var options=AccessTools.Field(typeof(Campaign),"Options");
            options.SetValue(world,FormatterServices.GetUninitializedObject(options.FieldType));
            var progression=new DefaultCharacterDevelopmentModel();
            AccessTools.Field(typeof(GameModels),"<CharacterDevelopmentModel>k__BackingField").SetValue(models,progression);
            AccessTools.Field(typeof(Campaign),"_gameModels").SetValue(world,models);
            var hero=(Hero)FormatterServices.GetUninitializedObject(typeof(Hero));
            var developer=(HeroDeveloper)AccessTools.Constructor(typeof(HeroDeveloper),new[]{typeof(Hero)}).Invoke(new object[]{hero});
            AccessTools.Field(typeof(Hero),"_heroDeveloper").SetValue(hero,developer);
            AccessTools.Field(typeof(Hero),"_heroSkills").SetValue(hero,new PropertyOwner<SkillObject>());
            AccessTools.Field(typeof(Hero),"<_battleEquipment>k__BackingField").SetValue(hero,new Equipment());
            var source=new Equipment();
            var item=(ItemObject)FormatterServices.GetUninitializedObject(typeof(ItemObject));
            source[EquipmentIndex.Weapon0]=new EquipmentElement(item);
            CompanionRecruit.ApplyRecord(hero,person,unit,source);
            Check(hero.Name.ToString()==person.Name && hero.FirstName.ToString()==person.Name &&
                hero.EncyclopediaText.ToString().Contains(person.Bio),"native hero identity and biography");
            Check(!ReferenceEquals(hero.BattleEquipment,source) && hero.BattleEquipment[EquipmentIndex.Weapon0].Item==item,
                "equipment transfer to independent hero inventory");
            hero.BattleEquipment[EquipmentIndex.Weapon0]=default(EquipmentElement);
            Check(source[EquipmentIndex.Weapon0].Item==item,"editing companion doesn't strip troop equipment");
            var stats=new MBCharacterSkills();
            AccessTools.Field(typeof(BasicCharacterObject),"DefaultCharacterSkills").SetValue(unit,stats);
            var skill=(SkillObject)FormatterServices.GetUninitializedObject(typeof(SkillObject));
            foreach(int skillLevel in new[]{25,125,275,0})
            {
                stats.Skills.SetPropertyValue(skill,skillLevel);
                CompanionRecruit.ApplySkills(hero,unit,new[]{skill});
                Check(hero.GetSkillValue(skill)==skillLevel && developer.GetSkillXp(skill)==progression.GetXpRequiredForSkillLevel(skillLevel),
                    "native skill and progression XP "+skillLevel);
            }
            var trained=new Person();trained.Training50.Gain[6]=17;
            stats.Skills.SetPropertyValue(skill,165);
            CompanionRecruit.ApplyInitial50(hero,unit,skill,trained,6);
            CompanionRecruit.ApplyInitial50(hero,unit,skill,trained,6);
            Check(hero.GetSkillValue(skill)==182 && unit.GetSkillValue(skill)==165 &&
                developer.GetSkillXp(skill)==progression.GetXpRequiredForSkillLevel(182),"personal skill and XP transferred only once");
            trained.Exit=Commission.Granted;
            Check(trained.Permanent50(6)==0 && trained.Training50.Gain[6]==17,"no double field boost for a commissioned companion");
        }
        finally{current.SetValue(null,old);}
    }

    private static void CheckCommission(UnitKind unit,string folder,List<UnitKind> kinds)
    {
        var troop=(CharacterObject)FormatterServices.GetUninitializedObject(typeof(CharacterObject));
        var roster=TroopRoster.CreateDummyTroopRoster();
        roster.AddToCounts(troop,4,false,2,413,true);
        var book=new Book(149);
        book.Reconcile(Stock(unit,4,2));
        var eligible=book.All.Where(p=>!p.Wounded).ToArray();
        var selected=eligible[0];
        CheckTransfer(selected,troop);
        var hurt=book.All.First(p=>p.Wounded);
        string kind=unit.Id;
        var stack=new SoldierStack(roster,troop);
        Check(stack.Agrees(book.Active[kind]) && !Commission.Selected(book,hurt,kind),"wounded blocked");
        Check(Commission.Eligible(selected) && selected.Kills==0 && selected.EstimatedKills==0,"zero kills allowed");
        Check(!Commission.Selected(book,selected,"other") && !Commission.Selected(book,new Person{No=selected.No,Kind=kind},kind),"stale identity blocked");
        Check(Commission.Space(8,9)&&!Commission.Space(9,9)&&!Commission.Space(10,9),"respect effective companion slots");
        Check(Commission.Biography(selected).Contains(selected.Bio) && Commission.Biography(selected).Contains(selected.Number),"bio to hero");
        bool uncertain;
        var refused=new SimulatedRecruit();
        Check(Commission.Run(book,hurt,kind,43,"今日",stack,refused,out uncertain)!=null&&
            refused.Prepared==0&&stack.At(0),"unfit record never spawns a hero");
        var modalCount=0;
        var vm=new RosterVM(book,42,"今日","陈昭",b=>modalCount++,(k,n)=>"");
        vm.SearchText=hurt.Number;
        vm.ExecuteRecord41();
        Check(!vm.PickOpen && vm.Nominee==null && modalCount==0 && !vm.CanCommission &&
            vm.CommissionLabel=="待伤愈","a wounded card cannot nominate another soldier");
        vm.SearchText=selected.Number;
        vm.ExecuteRecord41();vm.ExecuteRecord41();
        Check(!vm.PickOpen && vm.Nominee==selected && modalCount==1 && selected.Active && stack.At(0),
            "current card nominates only once, no mutation before confirmation");
        var prompt=new CommissionPrompt();
        prompt.Show(book,vm.Nominee);
        Check(item.TitleText.Contains(selected.Name)&&item.Text.Contains(selected.Number)&&
            item.Text.Contains(selected.Unit),"inquiry states selected person and cost");
        item.NegativeAction();Check(!prompt.Pending && selected.Active && stack.At(0),"cancel does not deduct");

        foreach(string failure in new[]{"prepare","join","incomplete","cleanup"})
        {
            var attempt=new SimulatedRecruit{Failure=failure};
            string error=Commission.Run(book,selected,kind,43,"今日",stack,attempt,out uncertain);
            Check(error!=null && attempt.Cancelled==1 && stack.At(0) && selected.Active && Sound(book) &&
                uncertain==(failure=="cleanup"),"failure recovery "+failure);
        }
        roster.AddToCountsAtIndex(0,1);
        Check(Commission.Run(book,selected,kind,43,"今日",stack,refused,out uncertain)!=null &&
            refused.Prepared==0,"party changed since selection");
        roster.AddToCountsAtIndex(0,-1);

        var live=new SimulatedRecruit();
        Check(Commission.Run(book,selected,kind,43,"今日",stack,live,out uncertain)==null&&live.Joined&&
            !uncertain&&selected.State=="已册封"&&stack.At(-1),"successful named conversion");
        Check(roster.GetElementNumber(0)==3&&roster.GetElementWoundedNumber(0)==2&&roster.GetElementXp(0)==413,
            "keep all wounded and shared xp");
        book.Reconcile(Stock(unit,3,2));
        Check(Sound(book)&&book.All.Count==4&&eligible[1].Active&&book.Active[kind].Contains(eligible[1])&&
            !book.Active[kind].Contains(selected)&&selected.History.Last().Contains("册封为同伴"),"chosen soldier retired, neighbour untouched");
        var saved=ViaSave(book);
        var veteran=saved.All[selected.No-1];
        Check(veteran.Exit=="已册封"&&veteran.Name==selected.Name&&veteran.Bio==selected.Bio&&veteran.Days(60)==2,
            "persistent former soldier record");
        vm=new RosterVM(saved,60,"今日","陈昭",b=>modalCount++,(k,n)=>"");
        vm.Sections[4].ExecuteChoose();Check(vm.IsEmpty,"commission is not an unexplained departure");
        vm.Sections[7].ExecuteChoose();
        Check(vm.Card.Person==veteran&&!vm.CanCommission&&vm.CommissionLabel=="已册封","archive filter");
        Check(Commission.Run(saved,veteran,kind,60,"今日",new SoldierStack(roster,troop),refused,out uncertain)!=null&&
            refused.Prepared==0 && roster.GetTroopCount(troop)==3,"no duplicate after reload");
        Check(new ParadeRoll(saved).Next(kind).No==eligible[1].No,"promoted soldier absent from parade");
        Check(Report.Render(saved,"某","今日",60,true).Contains("\"state\":\"已册封\""),"archive in html");
        var posted=new Book(224);
        posted.Reconcile(Stock(unit,1));
        posted.Reconcile(Stock(unit,0),Move("洛阳",Stock(unit,0),Stock(unit,1)));
        Check(!Commission.Eligible(posted.All.Single())&&Commission.Label(posted.All.Single())=="需调回主队","posted not duplicated");
        var one=TroopRoster.CreateDummyTroopRoster();
        one.AddToCounts(troop,1,false,0,17,true);
        var last=new Book(226);last.Reconcile(Stock(unit,1));
        var only=last.All.Single();only.Kills=34; only.EstimatedKills=17;
        var lastStack=new SoldierStack(one,troop);
        Check(Commission.Run(last,only,kind,42,"今日",lastStack,new SimulatedRecruit{Failure="join"},out uncertain)!=null &&
            !uncertain && lastStack.At(0) && one.GetElementXp(0)==17 && only.Active,"restore depleted stack with XP");
        var late=new SimulatedRecruit{Failure="after"};
        Check(Commission.Run(last,only,kind,42,"今日",lastStack,late,out uncertain)==null &&
            !uncertain && lastStack.At(-1)&&one.Count==0&&late.Cancelled==0&&last.Active.Count==0,
            "callback after successful joining cannot duplicate");
        last=ViaSave(last);
        Check(last.All.Single().Kills==34&&last.All.Single().EstimatedKills==17,"career tally preserved");
        var templates=new List<XmlElement>();
        foreach(var f in Directory.GetFiles(Path.Combine(folder,"sg_spnpccharacters"),"*.xml"))
        {
            if(File.ReadAllText(f).IndexOf("id=\"spc_wanderer_",StringComparison.Ordinal)<0)continue;
            var doc=new XmlDocument();doc.Load(f);
            templates.AddRange(doc.SelectNodes("//NPCCharacter[starts-with(@id,'spc_wanderer_') and @is_template='true']").Cast<XmlElement>());
        }
        Check(templates.Count>=2,"Yigu wanderer source");
        int local=0;
        foreach(var k in kinds)
        {
            var pool=templates.Where(t=>(t.GetAttribute("is_female")=="true")==k.Female);
            Check(pool.Any(),"same-gender template "+k.Id);
            if(pool.Any(t=>t.GetAttribute("culture")=="Culture."+k.Culture))local++;
        }
        Console.WriteLine("PASS: commission selection / old format / real dummy TroopRoster rollback; "+templates.Count+" wanderers, "+local+" matching troop cultures and gender. Hero creation mocked.");
    }
}
