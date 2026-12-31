using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void PreviewAttributes43(RosterVM vm)
    {
        vm.AttributeSource43=(book,p)=>new AttributeSnapshot43{
            Tier=6,Level=31,Limit=100,
            Skills=new[]{195,120,215,220,45,135,245,145,0,80,55,20,10,55,0,15,20,0}
        };
    }
    internal static void CheckAttributes43()
    {
        var book=Soldiers40(5);
        var camp=book.Corps.Single();
        var p=book.All[1];
        book.Arrange40(camp,book.Pending40(camp),"初九");
        book.Appoint40(book.Commands40[camp],0,book.All[0],0,"初九");
        book.VeteranBonus=true;
        p.CombatCount=10;
        p.Silver40=1;p.SilverCost43=300;p.SilverDay43=64;p.Inspired40=true;
        var vm=new RosterVM(book,66,"三月十六","主将",_=>{},(k,n)=>"");
        vm.SearchText="#"+p.Number;
        var card=vm.Card;
        int entries=p.History.Count;
        PreviewAttributes43(vm);
        vm.ExecuteDossierAttributes43();
        Check(vm.AttributesOpen43 && !vm.MainShown41 && !vm.HallShown41 && !vm.KitOpen41 &&
            vm.HallSubject==p.Name && vm.HallRows.Count==0 && vm.HallBack=="返回军籍","one-click read-only attributes");
        Check(vm.AttributeKind43=="兵种属性" && vm.AttributeRank43.Contains("6 阶") &&
            vm.AttributeHealth43=="100" && vm.HealthLabel43=="兵种生命上限" && vm.HealthGain43=="+3" &&
            vm.HealthSources43.Contains("老兵+1") && vm.HealthSources43.Contains("统带+1") &&
            vm.HealthSources43.Contains("军赏+1"),"base HP distinct from equipped battle bonuses");
        Check(vm.MoraleGain43=="+5" && vm.MoraleTerm43.Contains("5 日"),"remaining award duration");
        var rows=new[]{vm.VigorSkills43,vm.ControlSkills43,vm.EnduranceSkills43,vm.CunningSkills43,
            vm.SocialSkills43,vm.IntelligenceSkills43}.SelectMany(x=>x).ToArray();
        Check(rows.Length==18 && rows.Select(x=>x.Title).Distinct().Count()==18 &&
            rows.Single(x=>x.Title=="单手").Count=="195" && rows.Single(x=>x.Active).Title=="骑术" &&
            rows.Single(x=>x.Title=="骑术").Count=="245" && rows.Last().Count=="0" &&
            rows.Select(x=>x.SkillId431).SequenceEqual("OneHanded TwoHanded Polearm Bow Crossbow Throwing Riding Athletics Crafting Scouting Tactics Roguery Charm Leadership Trade Steward Medicine Engineering".Split(' ')),
            "eighteen skill values use the corresponding native icon in sheet order");
        Check(rows.All(x=>x.SkillMuted431==(x.Count=="0") && x.SkillNormal431==(!x.Active && x.Count!="0")),
            "distinct colors for untrained, trained and strongest skills");
        vm.ExecuteDossierReward();vm.ExecuteDossierAttributes43();
        Check(vm.DismissDetail() && !vm.AttributesOpen43 && vm.MainShown41 && vm.Card==card &&
            p.History.Count==entries && p.Inspired40 && p.SilverDay43==64,"escape returns to unchanged filtered card");
        p.Wounded=true;p.SilverDay43=46;
        vm.ExecuteDossierAttributes43();
        Check(vm.HealthState43=="负伤" && vm.AttributeHealth43=="100" && vm.HealthGain43=="无" &&
            vm.MoraleGain43=="无" && vm.MoraleTerm43=="","wounds never invent a current HP value or expired morale");
        vm.ExecuteHallBack();
        vm.AttributeSource43=(b,s)=>null;
        vm.ExecuteDossierAttributes43();
        Check(vm.AttributeHealth43=="未详" && vm.VigorSkills43.All(x=>x.Count=="未详" && x.SkillMuted431 && !x.Active && !x.SkillNormal431 && !String.IsNullOrEmpty(x.SkillId431)) &&
            vm.AttributeRank43=="","missing template does not show stale numbers");
        vm.ExecuteHallBack();
        vm.AttributeSource43=(b,s)=>new AttributeSnapshot43{Skills=new[]{380,0,380,24,15,1,40,0,0,10,20,10,0,90,30,20,40,0}};
        vm.ExecuteDossierAttributes43();
        Check(vm.VigorSkills43.Count(x=>x.Active)==2 && vm.VigorSkills43[1].SkillMuted431 &&
            vm.VigorSkills43[2].SkillId431=="Polearm" && vm.ControlSkills43.All(x=>x.SkillNormal431),"tied strongest skills");
        vm.ExecuteHallBack();vm.OnFinalize();

        var heroes=new Book(43);var raised=BindingSoldier(1);heroes.Register(raised);
        vm=new RosterVM(heroes,66,"三月十六","主将",_=>{},(k,n)=>"");
        vm.Sections[7].ExecuteChoose();
        vm.AttributeSource43=(b,s)=>new AttributeSnapshot43{Level=31,Limit=129,Health=53,
            Points=new[]{8,7,6,5,4,3},Skills=Enumerable.Range(0,18).Select(i=>i*25).ToArray()};
        vm.ExecuteDossierAttributes43();
        Check(vm.AttributesOpen43 && vm.AttributeKind43=="武将属性" && vm.AttributeHealth43=="53 / 129" &&
            vm.AttributeVigor43=="活力  8" && vm.AttributeIntelligence43=="智力  3" &&
            vm.IntelligenceSkills43.Last().Count=="425" && vm.IntelligenceSkills43.Last().Active && vm.IntelligenceSkills43.Last().SkillId431=="Engineering" &&
            vm.HealthGain43=="无","promoted hero HP, attributes and over-300 skills");
        vm.ExecuteHallBack();
        vm.AttributeSource43=AttributeSnapshot43.Read;
        vm.ExecuteDossierAttributes43();
        Check(vm.AttributeHealth43=="未详" && vm.AttributeVigor43=="活力" &&
            vm.EnduranceSkills43.All(x=>x.Count=="未详"),"unresolved hero does not inherit another soldier's numbers");
        vm.ExecuteHallBack();vm.OnFinalize();
    }
}
