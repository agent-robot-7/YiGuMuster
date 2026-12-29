using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using YiGuMuster;

internal static partial class Scenarios
{
    // The 2.4.1 serializer wrote these synthetic records with an existing
    // wound, one siege and a commissioned companion. No player save is used.
    const string Fixture241="H4sIAAAAAAAEAOOOdNf1LS0uSS3SNdZiYGBgZAYRQMz2bG7fsxl9bE93bn7aN5//2ex9z2asfzm58WnPgscNTTxPd+96uq7zyY7Opzu3QJR3z37aPZ/tyc6FT7vbWQoys1M5X07d/2zeqqetWxk4n27f9LSt5+mGRjmgWiYg/g8EYsiGKBzarvC0demTPb0gKWuI1NPZs2FSYN1Pdux6OqHnyR6wENx4iPzs5xt7FQwMDAxBroHaAgFM1PYO2PWMMNNzKtmebZn9csZmtuScxLx4Q2TLmalsNSPYapjpILbh0465T3Y0gMOgv+lZxwwQ69lGoIFrwWLrOp7O74MKv2ie87RjJVL4gOxjd81LCcrPyQEAX8l7jwoCAAA=";

    static BattleDetails ChronicleDetails(int day,bool defend)
    {
        var meta=new BattleDetails();
        meta.Report.Day=day;
        meta.Report.Year=day<84?196:197;
        meta.Report.Own=true;
        meta.Defending=p=>defend;
        return meta;
    }

    static void CheckChronicle()
    {
        var migrated=Storage.Unpack(new[]{Fixture241});
        var old=migrated.All[2];
        Check(old.Wounded && old.Wounds==0 && old.Battles==1 && old.History.Last().Contains("汉中") &&
            old.CombatCount==0 && old.Defenses==0 && migrated.Reports.Count==0,"2.4.1 migration preserves history without replay");
        Check(!migrated.MuteReports && !migrated.VeteranBonus && !old.Favorite && !old.Squad && old.Memo=="",
            "old options safe by default");
        migrated=ViaSave(migrated);
        old=migrated.All[2];
        old.Wounded=true;
        Check(old.Wounds==0,"loading a wounded veteran is not another wound");
        old.Wounded=false;
        old.Wounded=true;
        old.Wounded=true;
        Check(old.Wounds==1,"count false-to-true injury once");
        var kind=new UnitKind{Id="pike",Label="长枪兵"};
        var fresh=new Book(810);
        fresh.Reconcile(Stock(kind,2,1));
        Check(fresh.All.Count(p=>p.Wounded)==1 && fresh.All.All(p=>p.Wounds==0),"first roll never invents an injury");
        fresh.Reconcile(Stock(kind,2,0));
        fresh.Reconcile(Stock(kind,2,2));
        fresh.Reconcile(Stock(kind,2,2));
        Check(fresh.All.All(p=>p.Wounds==1),"new wounds only on change");

        var book=new Book(544);
        book.Reconcile(Stock(kind,5,1));
        book.MuteReports=book.VeteranBonus=true;
        var chosen=book.All[1];var second=book.All[3];
        chosen.Squad=chosen.Favorite=second.Squad=book.All[0].Squad=true;
        chosen.Memo="试兵：守城 <&> 先锋";
        for(int w=0;w<3;w++)
        {
            var battle=new BattleLedger(book,w+21);
            var a=new object();var b=new object();
            Check(battle.Bind(a,kind.Id)==chosen && battle.Bind(a,kind.Id)==chosen &&
                 battle.Bind(b,kind.Id)==second,"priority follows service number and skips wounded "+w);
            battle.Accompany(book.All[4]);
            for(int i=0;i<11;i++)battle.Tally(a,kind.Id);
            if(w==2)
            {
                battle.BeginMission();
                a=new object();
                Check(battle.Bind(a,kind.Id)==chosen,"priority persists on reentry");
                for(int i=0;i<4;i++)battle.Tally(a,kind.Id);
            }
            var context=ChronicleDetails(82+w,true);
            battle.Commit(new Roll(),"初三","守城战",null,context);
            battle.Commit(new Roll(),"重复","重复");
            Check(book.Reports.Count==w+1 && book.Reports.Last().Rows.Count==3,"map event deduplicated "+w);
            var row=book.Reports.Last().Rows.Single(r=>r.No==chosen.No);
            Check(row.First==(w==0) && row.Recommended==(w==2) && row.Kills==(w==2?15:11) &&
                row.Fought && row.Estimated==0 && row.Unit==kind.Label,"confirmed battle feat flags "+w);
        }
        Check(chosen.Peak==15 && chosen.CombatCount==3 && chosen.Streak==3 && chosen.Defenses==3 &&
             chosen.Kills==37 && chosen.Honors.Contains("陷阵先锋")&&chosen.Honors.Contains("初露锋芒"),"confirmed honors");
        var reserve=book.All[4];
        Check(reserve.Battles==3 && reserve.CombatCount==0 && reserve.Defenses==0 && reserve.Honors=="",
            "escort is not proven deployment");
        var autoBattle=new BattleLedger(book,15);
        for(int i=0;i<400;i++)autoBattle.Tally(null,kind.Id);
        autoBattle.Commit(new Roll(),"初四","自动战斗");
        Check(book.Reports.Last().Rows.Sum(r=>r.Estimated)==400 && book.Reports.Last().Rows.All(
            r=>!r.Fought && r.First==(r.No!=chosen.No && r.TotalKills>0) && !r.Recommended && r.Kills==0) && reserve.Honors.Contains("初露锋芒") &&
            chosen.Streak==3 && chosen.Peak==chosen.EstimatedKills && chosen.Peak>15,"assigned kills count for honors, peak and first kill");
        int newPeak=chosen.Peak;
        var saved=ViaSave(book);
        chosen=saved.All[1];
        Check(saved.VeteranBonus && saved.MuteReports && chosen.Squad && chosen.Favorite &&
            chosen.Memo=="试兵：守城 <&> 先锋" && chosen.Peak==newPeak && chosen.Streak==3 &&
            chosen.Defenses==3 && chosen.CombatCount==3,"profile and settings round trip");
        Check(saved.Reports.Count==4 && saved.Reports[0].Year==196 && saved.Reports[2].Year==197 &&
            saved.Reports[2].Day==84 && saved.Reports[2].Date=="初三" && saved.Reports[2].Own &&
            saved.Reports[2].Rows.Any(r=>r.No==chosen.No && r.Recommended && r.Kills==15),"dated report snapshots");
        var breaking=new BattleLedger(saved,716);
        var who=new object();
        breaking.Bind(who,kind.Id);
        for(int i=0;i<10;i++)breaking.Tally(who,kind.Id);
        breaking.Commit(new Roll(),"初五","野战");
        Check(chosen.Streak==0 && chosen.Peak==newPeak && !saved.Reports.Last().Rows.Single().Recommended,
            "ten is not over ten");
        chosen.Unit="新兵种";
        Check(saved.Reports[2].Rows.Single(r=>r.No==chosen.No).Unit==kind.Label,"past troop kept on promotion");
        chosen.Kills=1000;chosen.CombatCount=100;chosen.Defenses=10;chosen.Wounds=10;chosen.Founder=true;
        var warrior=ViaSave(saved).All[1];
        Check(new[]{"初露锋芒","百战老卒","百人斩","陷阵先锋","铁壁卫士","九死一生","开国元勋","千人斩"}
            .All(x=>warrior.Honors.Contains(x)),"eight earned titles persist");

        CheckChronicleCasualties(kind);
        CheckChronicleRemote();
        CheckCalendarYear();
        Console.WriteLine("PASS: 2.4.1 fixture, service records, honorable feats, casualty evidence, remote battles and reports.");
    }

    static void CheckCalendarYear()
    {
        // Synthetic ticks, including YiGu January. Restore every test field.
        string data=Environment.GetCommandLineArgs()[2];
        System.Reflection.Assembly.LoadFrom(Path.GetFullPath(Path.Combine(data,"..","bin","Win64_Shipping_Client","Yigu.ThreeKingdoms.dll")));
        string[] names={"TimeTicksPerWeek","TimeTicksPerSeason","TimeTicksPerYear","WeeksInSeason","SeasonsInYear"};
        var fields=names.Select(n=>AccessTools.Field(typeof(CampaignTime),n)).ToArray();
        object[] previous=fields.Select(f=>f.GetValue(null)).ToArray();
        object[] temporary={1L,3L,12L,3,4};
        try
        {
            for(int i=0;i<fields.Length;i++)fields[i].SetValue(null,temporary[i]);
            var construct=AccessTools.Constructor(typeof(CampaignTime),new[]{typeof(long)});
            var december=(CampaignTime)construct.Invoke(new object[]{201L*12+10});
            var january=(CampaignTime)construct.Invoke(new object[]{201L*12+11});
            Check(MusterBehavior.CalendarYear(december)==201 && MusterBehavior.CalendarYear(january)==202,
                "YiGu calendar annual boundary matches displayed year");
        }
        finally {for(int i=0;i<fields.Length;i++)fields[i].SetValue(null,previous[i]);}
    }

    static void CheckChronicleCasualties(UnitKind kind)
    {
        var book=new Book(211);
        book.Reconcile(Stock(kind,4));
        foreach(var p in book.All)p.Squad=true;
        var battle=new BattleLedger(book,22);
        var a=new object();var b=new object();
        var killed=battle.Bind(a,kind.Id);var hurt=battle.Bind(b,kind.Id);
        battle.Lost(a,kind.Id,true);battle.Lost(b,kind.Id,false);
        battle.Lost(b,kind.Id,false);
        var result=Stock(kind,3,1);
        result.Get(kind).Deaths=1;
        battle.Commit(result,"十五","野战");
        book.Reconcile(result);
        var report=book.Reports.Single();
        Check(report.Dead==1 && report.Wounded==1 && report.Rows.Single(r=>r.Dead).No==killed.No &&
            report.Rows.Single(r=>r.Wounded).No==hurt.No && report.Rows.All(r=>!r.Inferred),"known battlefield identity");
        Check(killed.Exit=="阵亡" && !killed.Squad && hurt.Wounds==1 && hurt.Squad,"casualty removes selection, injury counted once");

        var rescued=new Book(115);
        rescued.Reconcile(Stock(kind,1));
        var revised=new BattleLedger(rescued,712);
        revised.Lost(new object(),kind.Id,true);
        var revision=ChronicleDetails(50,false);
        revision.KnownDeaths=revision.KnownWounds=true;
        revision.Report.Wounded=1;
        revision.Losses.Expect(kind.Id,1,false);
        var survivor=Stock(kind,1,1);
        revised.Commit(survivor,"初二","野战",null,revision);
        rescued.Reconcile(survivor);
        var corrected=rescued.Reports.Single().Rows.Single();
        Check(!corrected.Dead && corrected.Wounded && corrected.Inferred &&
            rescued.All.Single().Wounds==1 && rescued.All.Single().Active,
            "authoritative campaign wounds override apparent death");

        var sim=new Book(215);
        sim.Reconcile(Stock(kind,4));
        var estimated=new BattleLedger(sim,77);
        foreach(var p in sim.All)estimated.Accompany(p);
        var data=ChronicleDetails(100,false);
        data.Report.Dead=2;data.Report.Wounded=1;
        data.KnownDeaths=true;data.KnownWounds=true;
        data.Losses.Expect(kind.Id,1,true);data.Losses.Expect(kind.Id,1,false);
        var final=Stock(kind,3,1);
        final.Get(kind).Deaths=1;
        estimated.Commit(final,"初三","迎击敌袭",null,data);
        sim.Reconcile(final);
        Check(final.Casualties==null && sim.All.Count(p=>p.Exit=="阵亡")==1,"pending list consumed once");
        var auto=ViaSave(sim).Reports.Single();
        Check(auto.Dead==2 && auto.Wounded==1 && auto.Rows.Count(r=>r.Inferred)==2 &&
            auto.Rows.Count(r=>r.Dead)==1 && auto.Rows.Count(r=>r.Wounded)==1 &&
            auto.Rows.All(r=>!r.Fought),"party totals include hero and inferred individuals stay distinct");
        auto.Rows.Add(auto.Rows[0]);
        bool rejected=false;
        var broken=new Book(613);broken.Reconcile(Stock(kind,5));broken.Reports.Add(auto);
        try{Storage.Unpack(Storage.Pack(broken));}catch(InvalidDataException){rejected=true;}
        Check(rejected,"corrupt duplicate row rejected");
    }

    static void CheckChronicleRemote()
    {
        var book=new Book(859);
        var p=BindingSoldier(1);p.Kills=0;book.Register(p);
        Career.First(p,"初一",true,10,true,false,true,false);
        Check(p.Wounds==0,"migrated injury does not generate honor credit");
        p.Career.Refresh(p,"初二",10,false,false,true,false);
        var battle=new BattleLedger(book,90);
        battle.HeroAction(p,true,true);
        battle.HeroLoss(p,false);
        var details=ChronicleDetails(26,true);
        details.Report.Own=false;details.Away=x=>true;
        battle.Commit(new Roll(),"初三","",x=>"下邳 · 守城战",details);
        p.Career.Refresh(p,"初三",10,true,false,true,false);
        p.Career.Refresh(p,"初三",10,true,false,true,false);
        var persisted=ViaSave(book);
        var report=persisted.Reports.Single();
        var row=report.Rows.Single();
        Check(report.Title.Contains("下邳") && !report.Own && report.Wounded==1 && row.Away && !row.First && p.TotalKills==3 &&
            row.Kills==1 && row.Estimated==0 && row.Fought && row.Wounded && !row.Inferred &&
            p.Wounds==1 && p.Defenses==1 && p.Career.Auto==1,"named companion with observed automatic kill");
        var siege=BattleObject<MapEvent>();
        var a=BattleObject<MapEventSide>();var d=BattleObject<MapEventSide>();
        var attacker=BattleObject<PartyBase>();var defender=BattleObject<PartyBase>();
        BattleSet(siege,"_sides",new[]{d,a});
        BattleSet(siege,"_mapEventType",MapEvent.BattleTypes.Siege);
        BattleSet(a,"<LeaderParty>k__BackingField",attacker);
        BattleSet(d,"<LeaderParty>k__BackingField",defender);
        Check(BattleContext.Capture(siege,defender).DefendingFort &&
              !BattleContext.Capture(siege,attacker).DefendingFort,"siege side taken from game not labels");
    }
}
