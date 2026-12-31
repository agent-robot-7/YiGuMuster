using System;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckCompanion261(UnitKind unit)
    {
        var roster=TroopRoster.CreateDummyTroopRoster();
        var troop=BattleObject<CharacterObject>();
        roster.AddToCounts(troop,1,false,0,75,true);
        var b=new Book(917);
        b.Reconcile(Stock(unit,1));
        var p=b.All.Single();
        p.CustomTitle="白马先锋";p.Memo="先锋队长";
        var prior=new BattleLedger(b,43);
        var actor=new object();
        for(int i=0;i<16;i++)prior.Tally(actor,unit.Id,i<3?Tiger:null);
        prior.Tally(null,unit.Id,Guard);
        prior.Commit(Stock(unit,1),"三月初一","长坂坡 · 野战");
        Check(p.Kills==16 && p.Honors.Contains("陷阵先锋") && p.EstimatedKills==1,"decorated regular");
        string oldHonors=p.Honors;
        var oldBio=Commission.Biography(p);
        bool uncertain;
        Check(Commission.Run(b,p,p.Kind,12,"三月初二",new SoldierStack(roster,troop),
            new SimulatedRecruit(),out uncertain)==null && !uncertain && roster.Count==0,"commission decorated veteran");
        Check(p.History.Last().Contains(oldHonors)&&p.History.Last().Contains("白马先锋")&&p.History.Last().Contains("高阶斩杀 4"),
            "immutable awards at promotion");
        var vm=new RosterVM(b,12,"三月初二","主公",x=>{},(k,n)=>"");
        vm.Sections[7].ExecuteChoose();vm.ExecuteRecord();
        Check(vm.Dossier && vm.Card.DossierMeta.Contains("待核对") && AwardList(vm.Card).Contains("陷阵先锋") &&
            vm.Card.Headline=="白马先锋" && !vm.CanCommission,"unlinked archive remains readable");
        vm.OnFinalize();
        var hero=BindingHero("hero_261",85,oldBio);
        var binding=new HeroBinding();
        binding.Attach(p,hero);
        Career.First(p,"三月初二",false,13,false,false,true,true);
        b=ViaSave(b);p=b.All.Single();
        binding.Rebuild(b,new[]{hero});
        Check(binding.Find(hero)==p&&p.Honors==oldHonors&&p.CustomTitle=="白马先锋"&&p.Memo=="先锋队长"&&
            p.Elites.Single(e=>e.Id==Tiger.Id).Kills==3,"reload promotion with all honors");
        var after=new BattleLedger(b,44);
        for(int i=0;i<7;i++)after.HeroAction(p,true,i==0,Tiger);
        after.Commit(new Roll{Day=13},"三月初三","虎牢关 · 守城战");
        b.Reports.Add(new WarReport{Title="无关军报 #0001",Own=true,Day=14});
        b=ViaSave(b);p=b.All.Single();
        Check(p.Kills==23 && p.Career.Before==16 && p.Career.Auto==1 && p.Honors.Contains("摧锋锐士") &&
            p.Honors.Contains("陷阵先锋") && p.History.Last().Contains("虎豹骑×7") &&
            p.History.Any(s=>s.Contains("虎豹骑×3")) && MusterBehavior.Bonus(p)==0,"new companion earns more honors, no health bonus");
        vm=new RosterVM(b,15,"今日","主公",x=>{},(k,n)=>"");
        vm.Sections[7].ExecuteChoose();
        Check(vm.RecordAction=="同伴战历" && !vm.CanCommission && vm.CanOpenRecord &&
            vm.Soldiers[0].BannerTitle=="白马先锋" && vm.Card.Badge=="白马先锋","companion action and title");
        vm.ExecuteRecord();
        Check(vm.Dossier && vm.Card.PreKills=="17" && vm.Card.PostKills=="7" && vm.Card.AfterShare.Contains("29%") &&
            vm.Card.EliteCount=="11" && p.Badges.All(t=>AwardList(vm.Card).Contains(t)),"personal dossier totals");
        vm.ExecutePersonalElite();Check(vm.Body.Contains("虎豹骑") && vm.Body.Contains("× 10"),"single career grouped by type");
        vm.ExecuteDetailNext();Check(vm.Body.Contains("虎牢关") && vm.Body.Contains("× 7"),"post commission record");
        vm.ExecuteDetailNext();Check(vm.Body.Contains("长坂坡") && vm.Body.Contains("× 3"),"pre commission record");
        vm.ExecuteBack();vm.ExecuteRecord();vm.ExecuteServiceReports();
        Check(vm.SearchText=="#0001" && vm.Groups.Count==2 && vm.Soldiers.Count==1 && vm.Soldiers[0].Person==p,
            "war links match service number, not battle name");
        vm.ExecuteReturnFromReport();
        Check(vm.Dossier && vm.Card.Person==p && vm.SearchText=="","return to commission dossier");
        vm.Sections[7].ExecuteChoose();vm.ExecuteTitle();vm.EditText="护军";vm.ExecuteCommit();
        Check(vm.Card.Badge=="护军"&&p.History.Any(line=>line.Contains("册封时荣誉")&&line.Contains("白马先锋")),"rename does not alter old honors");
        p.Career.Died(p,"初九",21,"阵亡");
        vm.OnFinalize();b=ViaSave(b);p=b.All.Single();
        vm=new RosterVM(b,30,"今日","主公",x=>{},(k,n)=>"");
        vm.Sections[7].ExecuteChoose();vm.ExecuteRecord();
        Check(vm.Card.DossierMeta.Contains("阵亡") && vm.Card.Headline=="护军" && AwardList(vm.Card).Contains("摧锋锐士"),"deceased archive retains honors");
        vm.OnFinalize();
        string page=Report.Render(b,"主公","今日",30,false);
        Check(page.Contains("护军") && page.Contains("白马先锋") && page.Contains("摧锋锐士") &&
            page.Contains("虎豹骑×7") && page.Contains("虎豹骑×3"),"HTML includes both phases");
        CheckHeroPage261(p,hero,oldBio);
    }
    private static void CheckHeroPage261(Person p,Hero hero,string original)
    {
        const string id="yigu.muster.test.encyclopedia";
        var h=new Harmony(id);
        var owner=new MusterBehavior();
        var live=AccessTools.Property(typeof(MusterBehavior),"Live");
        var old=live.GetValue(null,null);
        try
        {
            var index=(HeroBinding)AccessTools.Field(typeof(MusterBehavior),"heroes").GetValue(owner);
            index.Attach(p,hero);
            AccessTools.Field(typeof(MusterBehavior),"live").SetValue(owner,true);
            AccessTools.Field(typeof(MusterBehavior),"tracking").SetValue(owner,true);
            live.SetValue(null,owner,null);
            var type=typeof(EncyclopediaHeroPageVM);
            var page=(EncyclopediaHeroPageVM)FormatterServices.GetUninitializedObject(type);
            var method=AccessTools.Method(type,"UpdateInformationText");
            var field=AccessTools.Field(type,"_hero");
            field.SetValue(page,hero);
            Check(CompanionEncyclopedia.Install(h),"optional encyclopedia display installed");
            method.Invoke(page,null);
            string first=page.InformationText;
            Check(first.StartsWith(FontText.Visible(original)) && !first.Contains("\u3000") &&
                first.Contains("护军") && first.Contains("摧锋锐士") &&
                first.Contains("高阶斩杀 11") && first.Contains("累计击杀 24"),"native encyclopedia VM has current record");
            method.Invoke(page,null);
            Check(first==page.InformationText && hero.EncyclopediaText.Value==original,"refresh does not duplicate or mutate original");
            page.IsInformationHidden=true;
            method.Invoke(page,null);Check(page.InformationText==original,"hidden page not extended");
            page.IsInformationHidden=false;
            field.SetValue(page,BindingHero("hero_262",86,original));
            method.Invoke(page,null);Check(page.InformationText==original,"unrelated hero not extended");
            field.SetValue(page,hero);
            live.SetValue(null,null,null);
            method.Invoke(page,null);Check(page.InformationText==original,"closed campaign not extended");
        }
        finally
        {
            live.SetValue(null,old,null);
            h.UnpatchAll(id);
        }
        Check(!Harmony.HasAnyPatches(id),"encyclopedia hook removed");
    }
}
