using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static string[] AwardList(SoldierCardVM c)
    {
        return new[]{c.AwardsA,c.AwardsB,c.AwardsC,c.AwardsD}.SelectMany(l=>l).Select(a=>a.Title).ToArray();
    }
    private static RosterVM FullDossier262()
    {
        var b=new Book(262);
        var p=BindingSoldier(1);
        p.Name="司马南风";p.CustomTitle="虎牢关前白马先锋";p.Favorite=true;
        p.Unit="重装大戟士";p.Battles=143;p.Peak=35;p.Defenses=37;p.CombatCount=123;
        p.Wounds=11;p.Founder=true;p.Kills=857;p.OfficerVictory=true;
        Career.First(p,"初一",false,15,false,false,true,true);
        p.Kills=1205;p.Career.Auto=15;
        for(int i=0;i<5;i++)p.Elites.Add(new EliteKill{Id="t"+i,Name="高阶兵"+i,Tier=6,Kills=20});
        b.Register(p);
        var vm=new RosterVM(b,320,"建安九年九月","陈昭",x=>{},(k,n)=>"");
        vm.Sections[7].ExecuteChoose();vm.ExecuteRecord();
        return vm;
    }
    private static void CheckLayout262()
    {
        var vm=FullDossier262();
        var c=vm.Card;
        var p=c.Person;
        Check(vm.Dossier && !vm.RegularPanel && c.Headline==p.CustomTitle && c.Headline.Length==8 && c.HeadlineSize*8<=193,
            "long custom title fits");
        Check(AwardList(c).Length==17 && AwardList(c).Distinct().Count()==17 && c.HonorTotal=="17 项" &&
            p.Badges.All(badge=>AwardList(c).Contains(badge)) && c.AwardsA.Count==5 && c.AwardsD.Count==4,"all 17 honors in 4 columns");
        Check(c.PostKills=="348" && c.PreKills=="859" && c.EliteCount=="100" && c.PeakValue=="35 杀","aligned stat cells");
        var row=vm.Soldiers[0];
        Check(row.Pinned && row.HasTitleSeal && row.TitleSeal=="虎","seal and star coexist");
        vm.ExecuteBack();vm.ExecuteFavorite();
        Check(!vm.Soldiers[0].Pinned && vm.Soldiers[0].TitleSeal=="虎","favorite independent");
        vm.ExecuteTitle();vm.EditText="";vm.ExecuteCommit();
        Check(vm.Soldiers[0].TitleSeal=="千" && vm.Card.Headline=="千人斩","restore automatic seal");
        vm.ExecuteHonors();Check(vm.RegularPanel && !vm.Dossier,"ordinary panel restored");
        vm.OnFinalize();
        var blank=BindingSoldier(1);var b=new Book(7);b.Register(blank);
        vm=new RosterVM(b,120,"今日","主公",x=>{},(k,n)=>"");
        vm.Sections[7].ExecuteChoose();vm.ExecuteRecord();
        Check(vm.Dossier && !vm.Soldiers[0].HasTitleSeal && !vm.Card.Titled && vm.Card.NoHonors &&
            vm.Card.PostKills=="待核对","no fictitious badge or zero for missing companion");
        vm.OnFinalize();
    }
}
