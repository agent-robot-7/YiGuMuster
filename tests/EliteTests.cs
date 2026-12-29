using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    // Produced with the unmodified 2.5 serializer, one synthetic soldier and
    // one real (unclassified) kill. No player data or game save is included.
    private const string Fixture250="H4sIAAAAAAAEAJWRS0/CQBDHiwc9aDx7MeHqgYPGL+DBGA9ejBdPROMzQUhQDnAq4KPVVvBA5FW1EBNfxYrUlgKa+FXsTLcnPoJuwXfiwU12Z3ZnfjP/3e2fn/LNRDa3lsO+8QmGYTwed6Gzl2gaqPlBqLdAP3nW8eHJScp3HqtxCGrKbuS6B3Z+2ynsgpFw2DgReTCUdlMgyRbyBVtiMVNDkUYVUNJEU6EigBh39gSQ5Bc2YdVlyzTtgkFZl6IJnIqGDKky8iIm74mmY1XGIg9H+8BdU8QuPEIpB2kOD0p4/EApLLJ2JgdPSWJe43Ec0gIpiVSVfWk6+RxFhqBhQoWHHQXqNcukAEdFWAY/Qm/pA07CG9lhz2BXoAVBr0LxwsmetpscSudoprF4RSoqtDLtJj/QfQw4OIUdbTgQ80dDkdhaKOKfDq4sBLfCUf/cqH8jsrgeXP2RyjCvdPQwXTv/lyDvs+79l54O8K2PW30MlTKt2AmlEshlXc+5EshtnG6gVe9EKifuZq+BEusdff9x5pf98L+GezLwvVZvt9nIL/oTdwX9eAn+I6VvMrg0GwoE3gBG7MNPgAIAAA==";

    private static int testTier;
    private static bool DetachedTier(ref int __result)
    {
        __result=testTier;return false;
    }
    private static void CheckElite()
    {
        // Detached characters have no campaign model. Supply the model's
        // return value in the scenario process only, never in the game.
        const string patchId="yigu.muster.test.tier";
        var h=new Harmony(patchId);
        EliteKill tiger;
        try
        {
            h.Patch(AccessTools.PropertyGetter(typeof(CharacterObject),"Tier"),
                prefix:new HarmonyMethod(typeof(Scenarios),"DetachedTier"));
            var enemy=BattleObject<CharacterObject>();
            enemy.StringId="lz_yanzhou_Cavalry_T7_zhongyuanhubaoqi";
            BattleSet(enemy,"_basicName",new TextObject("虎豹骑"));
            testTier=5;
            Check(EliteKill.Identify(enemy)==null,"tier five rejected even with T7 in XML id");
            testTier=6;
            Check(EliteKill.Identify(enemy).Tier==6,"tier six included");
            testTier=7;
            tiger=EliteKill.Identify(enemy);
            Check(tiger.Name=="虎豹骑" && tiger.Tier==7 && tiger.Id==enemy.StringId,"live localized elite label");
            BattleSet(enemy,"_heroObject",BindingHero("enemy",11,null));
            Check(EliteKill.Identify(enemy)==null && EliteKill.Identify(null)==null,"heroes and unknowns excluded");
        }
        finally {h.UnpatchAll(patchId);}

        var book=ViaSave(Storage.Unpack(new[]{Fixture250}));
        var p=book.All.Single();
        Check(p.Kills==1 && p.Elites.Count==0 && p.CustomTitle=="" && !book.Reports.Single().EliteKnown &&
            book.Reports[0].Rows.Single().Kills==1 && p.History.Last().Contains("验证战役"),
            "2.5 migration keeps original report, no invented elite victims");
        var kind=new UnitKind {Id=p.Kind,Label=p.Unit};
        var pike=new EliteKill {Id="spear",Name="精锐枪兵",Tier=6};
        var actor=new object();
        var battle=new BattleLedger(book,89);
        battle.Tally(actor,p.Kind,tiger);
        battle.BeginMission();
        battle.Tally(new object(),p.Kind,tiger);
        battle.Tally(null,p.Kind,pike);
        battle.Tally(null,"unknown-stack",pike);
        battle.Tally(null,p.Kind,new EliteKill {Id="low",Name="五阶",Tier=5});
        Check(p.Elites.Count==0 && p.Kills==1 && tiger.Kills==0,"no preview credit or shared mutable victim");
        battle.Commit(Stock(kind,1),"初三","长坂坡");
        battle.Commit(Stock(kind,1),"初四","重复回调");
        var first=book.Reports[1].Rows.Single();
        Check(book.Reports.Count==2 && first.Kills==2 && first.Estimated==2 && first.Elites.Count==2 &&
            first.Elites.Single(x=>x.Id==tiger.Id).Kills==2 && first.Elites.Single(x=>x.Id==pike.Id).Estimated==1,
            "same event across two missions, no double count or tier five");
        Check(p.History.Last().Contains("高阶斩杀 虎豹骑×2") && p.History.Last().Contains("、精锐枪兵×1") && !p.History.Last().Contains("估算") &&
            p.History.Last().Contains("初破强敌"),"victim detail and new honor on the correct service entry");

        p.CustomTitle="白马将军";
        var again=new BattleLedger(book,28);
        again.Tally(actor,p.Kind,tiger);
        again.Tally(null,p.Kind,tiger);
        again.Commit(Stock(kind,1),"初九","新野");
        Check(p.History.Last().Contains("高阶斩杀 虎豹骑×2") && !p.History.Last().Contains("估算")
            && !p.History.Last().Contains("初破强敌") && first.Elites.First().Kills==2,"per-battle totals frozen");
        book=ViaSave(book);p=book.All.Single();
        var total=p.Elites.Single(x=>x.Id==tiger.Id);
        Check(total.Kills==3 && total.Estimated==1 && p.Elites.Single(x=>x.Id=="spear").Estimated==1 &&
            p.CustomTitle=="白马将军" && !book.Reports.First().EliteKnown && book.Reports.Skip(1).All(x=>x.EliteKnown)
            && book.Reports[1].Rows.Single().Elites.First().Kills==2,"mixed versions, custom title and lifetime totals");
        foreach(var bad in new[]{"一二三四五六七八九","{A}","<b>","新\n兵","X\uD800"})
        {
            p.CustomTitle=bad;
            Check(EliteRejected(book),"invalid title blocked");
        }
        p.CustomTitle="";
        var row=book.Reports[2].Rows.Single();
        var target=row.Elites.Single();
        target.Kills++;
        Check(EliteRejected(book),"confirmed detail cannot exceed confirmed row kills");
        target.Kills--;target.Estimated++;
        Check(EliteRejected(book),"estimated detail cannot exceed estimated row kills");
        target.Estimated--;target.Tier=5;
        Check(EliteRejected(book),"reject stored low-tier detail");
        target.Tier=7;
        book.Reports[2].EliteKnown=false;
        Check(EliteRejected(book),"legacy report cannot carry details");
        book.Reports[2].EliteKnown=true;
        p.Kills=2;
        Check(EliteRejected(book),"reject impossible lifetime total");

        book=new Book(819);
        book.Reconcile(Stock(kind,9));
        var sim=new BattleLedger(book,12);
        for(int i=0;i<72;i++)sim.Tally(null,kind.Id,tiger);
        sim.Commit(Stock(kind,9),"十一","自动战斗");
        book=ViaSave(book);
        Check(book.All.Sum(x=>x.EstimatedKills)==72 &&
            book.All.All(x=>x.EstimatedKills==x.Elites.Sum(e=>e.Estimated) && x.Kills==0 &&
                x.Elites.All(e=>e.Kills==0) && x.Honors.Contains("初破强敌")== (x.EstimatedKills>0)),
            "same soldier gets assigned kill, victim and honor");

        book=new Book(820);
        var officer=BindingSoldier(1);book.Register(officer);
        Career.First(officer,"初一",false,12,false,false,true,false);
        var remote=new BattleLedger(book,333);
        remote.HeroAction(officer,false,true,tiger);
        remote.HeroAction(officer,true,true,tiger);
        remote.HeroAction(officer,true,false,pike);
        var details=ChronicleDetails(4,true);
        details.Report.Own=false;details.Away=x=>true;
        remote.Commit(new Roll(),"初四","下邳守城",null,details);
        book=ViaSave(book);
        var hero=book.All.Single();
        Check(hero.Career.Auto==1 && hero.Elites.Sum(e=>e.Kills)==2 && hero.Elites.All(e=>e.Estimated==0)
            && hero.History.Last().Contains("虎豹骑×1") && hero.History.Last().Contains("精锐枪兵×1")
            && book.Reports.Single().Rows.Single().Elites.Count==2,"identified companion live and auto, no wound credit");
    }

    private static bool EliteRejected(Book book)
    {
        try{Storage.Unpack(Storage.Pack(book));}
        catch(InvalidDataException){return true;}
        return false;
    }
}
