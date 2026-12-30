using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void VictimCombatTests()
    {
        const string patchId="yigu.muster.test.victims";
        var patches=new Harmony(patchId);
        int previous=testTier;
        EliteKill recruit,guard,general;
        try
        {
            patches.Patch(AccessTools.PropertyGetter(typeof(CharacterObject),"Tier"),
                prefix:new HarmonyMethod(typeof(Scenarios),"DetachedTier"));
            var troop=LastUnit("militia","郡兵");
            testTier=0;
            recruit=EliteKill.IdentifyVictim(troop);
            testTier=5;
            guard=EliteKill.IdentifyVictim(troop);
            Check(recruit.Tier==0 && guard.Tier==5 && guard.Name=="郡兵" && EliteKill.Identify(troop)==null,
                "victim list includes tier zero to five without changing last-blow rules");
            testTier=-1;
            Check(EliteKill.IdentifyVictim(troop)==null,"invalid regular tier never becomes a hero");
            testTier=7;
            BattleSet(troop,"_heroObject",BindingHero("enemy_officer",3,null));
            general=EliteKill.IdentifyVictim(troop);
            Check(general.Tier==-1 && general.Name=="李明" && general.Id=="enemy_officer" &&
                EliteKill.Identify(troop)==null,"hero identity takes precedence over template and tier");
        }
        finally {testTier=previous;patches.UnpatchAll(patchId);}

        var kind=new UnitKind{Id="line",Label="步卒"};
        var book=new Book(340);
        book.Reconcile(Stock(kind,1));
        var actor=new object();
        var battle=new BattleLedger(book,4);
        battle.Tally(actor,kind.Id,guard);
        battle.Tally(actor,kind.Id,Tiger);
        battle.Tally(actor,kind.Id,general,"击倒",false);
        battle.BeginMission();
        battle.Tally(new object(),kind.Id,general,general.Name,true);
        battle.Tally(null,kind.Id,recruit);
        battle.Tally(null,kind.Id,guard);
        battle.Commit(Stock(kind,1),"初三","白马");
        battle.Tally(null,kind.Id,guard);
        var result=book.Reports.Single().Rows.Single();
        var mixed=result.OtherVictims.Single(x=>x.Tier==5);
        Check(result.Kills==3 && result.Estimated==2 && result.Elites.Single().Kills==1 &&
            result.OtherVictims.Count==3 && mixed.Kills==1 && mixed.Estimated==1 &&
            result.OtherVictims.Single(x=>x.Tier==0).Estimated==1 && result.OtherVictims.Single(x=>x.Tier==-1).Kills==1 &&
            result.Officers.Length==2 && guard.TotalKills==0 && !book.All.Single().History.Last().Contains("郡兵"),
            "same event freezes mixed credits, excludes knockouts and keeps history compact");

        var auto=new Book(341);
        auto.Reconcile(Stock(kind,8));
        battle=new BattleLedger(auto,9);
        for(int i=0;i<80;i++)battle.Tally(null,kind.Id,guard);
        battle.Commit(Stock(kind,8),"初五","新野");
        var rows=auto.Reports.Single().Rows;
        Check(rows.Sum(r=>r.Estimated)==80 && rows.All(r=>r.OtherVictims.Single().Estimated==r.Estimated &&
            r.OtherVictims.Single().Kills==0 && r.Elites.Count==0),"simulation assigns victim and kill in the same draw");

        battle=new BattleLedger(book,17);
        battle.Bind(new object(),kind.Id);
        battle.Tally(new object(),kind.Id,general,"无对应士兵",true);
        battle.Tally(null,kind.Id,general,general.Name,true);
        battle.Commit(Stock(kind,1),"初五","长坂坡");
        var fallback=book.Reports.Last().Rows.Single();
        Check(fallback.Estimated==2 && fallback.Officers.Single()==general.Name &&
            fallback.OtherVictims.Single().Estimated==1,
            "simulated hero death credited, failed live binding cannot transfer a named feat");

        var away=new Book(342);
        var companion=BindingSoldier(1);
        away.Register(companion);
        Career.First(companion,"初一",false,12,false,false,true,false);
        var soldier=BattleDetachment(away,"detached");
        var entry=ColumnEntry(LastUnit(soldier.Kind,soldier.Unit),1);
        var column=new ColumnBattle(away.Columns["detached"],entry,3);
        battle=new BattleLedger(away,15);
        battle.HeroAction(companion,true,true,recruit);
        battle.HeroAction(companion,false,false,general,officer:general.Name);
        column.Act(soldier.Kind,1,true,guard);
        column.Act(soldier.Kind,1,false,general,general.Name);
        column.Finish(entry,battle,x=>{});
        battle.Commit(new Roll{Day=42},"初六","守城",null,new BattleDetails());
        rows=away.Reports.Single().Rows;
        Check(rows.Single(r=>r.No==companion.No).OtherVictims.Single().Tier==0 &&
            rows.Single(r=>r.No==soldier.No).OtherVictims.Single().Tier==5 &&
            rows.All(r=>r.Kills==1 && r.OtherVictims.Single().Kills==1 && r.Officers.Length==1),
            "commissioned and detached soldiers retain identified kills separately from officer knockouts");
    }
}
