using System;
using System.Collections.Generic;
using System.Linq;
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
    private static Person BattleDetachment(Book book,string id,bool hurt=false)
    {
        var p=BindingSoldier(book.All.Count+1);
        p.Name="部卒"+p.No;p.Exit="";p.LeftDay=-1;p.Kills=p.EstimatedKills=0;
        p.InitialWound(hurt);
        if(id!=""){p.ColumnId=id;p.ColumnLeader="hero_"+id;p.ColumnName="赵云所部";}
        book.Register(p);
        return p;
    }
    private static MapEventParty ColumnEntry(CharacterObject unit,int count)
    {
        var entry=BattleObject<MapEventParty>();
        var troops=new FlattenedTroopRoster(count);
        for(int i=1;i<=count;i++)SetColumnSlot(troops,unit,i,RosterTroopState.Active);
        BattleSet(entry,"_roster",troops);
        BattleSet(entry,"_diedInBattle",TroopRoster.CreateDummyTroopRoster());
        BattleSet(entry,"_woundedInBattle",TroopRoster.CreateDummyTroopRoster());
        return entry;
    }
    private static void SetColumnSlot(FlattenedTroopRoster troops,CharacterObject unit,int seed,RosterTroopState state)
    {
        var key=new UniqueTroopDescriptor(seed);
        troops[key]=new FlattenedTroopRosterElement(unit,state,0,key,0);
    }
    private static void CheckColumnBattles()
    {
        var book=new Book(311);
        var main=BattleDetachment(book,"");
        var first=BattleDetachment(book,"a");
        var next=BattleDetachment(book,"a");
        var hurt=BattleDetachment(book,"a",true);
        var other=BattleDetachment(book,"b");
        var unit=LastUnit(first.Kind,first.Unit);
        var entry=ColumnEntry(unit,5);
        SetColumnSlot(entry.Troops,unit,5,RosterTroopState.Wounded);
        var frozen=new ColumnBattle(book.Columns["a"],entry,16);
        var rolls=new Dictionary<int,Person>();
        for(int i=1;i<=4;i++)rolls.Add(i,frozen.Act(first.Kind,i));
        var known=rolls.Where(x=>x.Value!=null).ToArray();
        Check(known.Length==2 && known.Select(x=>x.Value).Distinct().Count()==2 &&
              !known.Any(x=>x.Value==main || x.Value==hurt || x.Value==other),"detachment only assigns eligible player soldiers");
        var died=known[0].Value;var wounded=known[1].Value;
        foreach(var pair in rolls)
            Check(frozen.Act(first.Kind,pair.Key,true,Tiger)==pair.Value,"fixed identities including anonymous AI recruits");
        Check(frozen.Act("unknown",42,true,Tiger)==null,"no credit from another kind");
        frozen.Act(first.Kind,known[0].Key,true);
        frozen.Act(first.Kind,known[0].Key,false,null,"文丑");
        frozen.Act(first.Kind,rolls.First(x=>x.Value==null).Key,false,null,"未登记的战果");
        frozen.LastHit(first.Kind,known[0].Key,"武将 颜良");
        SetColumnSlot(entry.Troops,unit,known[0].Key,RosterTroopState.Killed);
        SetColumnSlot(entry.Troops,unit,known[1].Key,RosterTroopState.WoundedInThisBattle);
        SetColumnSlot(entry.Troops,unit,rolls.First(x=>x.Value==null).Key,RosterTroopState.Killed);
        entry.DiedInBattle.AddToCounts(unit,2);
        entry.WoundedInBattle.AddToCounts(unit,1,false,1);
        var ledger=new BattleLedger(book,8);
        int assigned=0;
        frozen.Finish(entry,ledger,x=>assigned++);
        frozen.Finish(entry,ledger,x=>assigned++);
        var details=new BattleDetails();details.Report.Day=142;
        string title="赵云所部 · 易京 · 野战进攻 · 胜利 · 自动战斗";
        var mainRoll=new Roll();
        ledger.Commit(mainRoll,"二月初三",title,null,details);
        ledger.Commit(mainRoll,"二月初三",title,null,details);
        Check(assigned==2 && book.All.Count==5 && !main.Wounded && main.Active && mainRoll.Casualties==null &&
            main.Battles==0 && other.Battles==0 && hurt.Battles==0,"anonymous members and main-party slots never borrowed");
        var report=book.Reports.Single();
        Check(report.Rows.SelectMany(x=>x.Officers).SequenceEqual(new[]{"文丑"}) &&
            report.Rows.Single(x=>x.Officers.Length>0).No==known[0].Value.No,
            "assigned officer credit follows the same seat, never an anonymous unit");
        Check(!report.Own && report.Rows.Count==2 && report.Rows.All(x=>x.Away && x.Fought) &&
            report.Dead==1 && report.Wounded==1 && report.Rows.Sum(x=>x.TotalKills)==3,"remote report limited to matched troops");
        Check(died.Exit=="阵亡" && !died.Detached && died.LeftDay==142 && LastBlow.Of(died)=="武将 颜良" &&
            died.TotalKills==2 && died.EliteTotal==1 && wounded.TotalKills==1 && wounded.EliteTotal==1,
            "final casualty retains high-tier kill and last blow");
        Check(wounded.Detached && wounded.Wounded && wounded.Wounds==1 && book.Columns["a"].Count==2 &&
            !book.Columns["a"].Contains(died),"only confirmed losses leave a detachment");
        var reloaded=ViaSave(book);
        Check(reloaded.Reports.Single().Rows.Count==2 && reloaded.Columns["a"].Count==2 &&
            reloaded.All[died.No-1].History.Any(line=>line.Contains("赵云所部") && line.Contains("击杀 2")),
            "detachment battle, status and credits survive a save");
        // A defeated roster can be rebuilt without its earlier descriptor.
        // The loss must come from the detachment, not the main party quota.
        var joint=ColumnEntry(unit,1);
        var remote=new ColumnBattle(book.Columns["b"],joint,23);
        joint.DiedInBattle.AddToCounts(unit,1);
        var together=new BattleLedger(book,14);
        var sharedFight=new BattleDetails{KnownDeaths=true,KnownWounds=true};
        sharedFight.Report.Own=true;
        sharedFight.Report.Day=144;
        together.Accompany(main);
        remote.Finish(joint,together,x=>{});
        together.Commit(mainRoll,"二月初五","野战",null,sharedFight);
        Check(sharedFight.Report.Dead==0 && sharedFight.Report.Rows.Single(x=>x.Away).Inferred &&
            other.Exit=="阵亡" && main.Active && main.TotalKills==0,"joint battle loss does not change main total");
        CheckColumnStrike();
        Console.WriteLine("PASS remote detachment combat, mixed native stacks, confirmed casualties and reload");
    }
    private static List<Person> detachedTestParty;
    private static bool DetachedRoster(PartyBase __0,ref List<Person> __result)
    {
        __result=__0!=null && __0.MobileParty!=null && __0.MobileParty.StringId=="cohort"?detachedTestParty:null;
        return false;
    }
    private static void CheckColumnStrike()
    {
        // Actual campaign event, roster descriptors, hit callbacks and
        // settlement. Supply the clan membership and tier usually queried
        // from the running campaign in this detached process.
        const string id="yigu.muster.tests.column.strike";
        var harmony=new Harmony(id);
        var live=AccessTools.Property(typeof(MusterBehavior),"Live");
        var previous=live.GetValue(null,null);
        var strand=AccessTools.Field(typeof(CombatHooks),"current");
        object original=strand.GetValue(null);
        int oldTier=testTier;
        try
        {
            testTier=7;
            harmony.Patch(AccessTools.Method(typeof(MusterBehavior),"ColumnMembers"),
                prefix:new HarmonyMethod(typeof(Scenarios),"DetachedRoster"));
            harmony.Patch(AccessTools.PropertyGetter(typeof(CharacterObject),"Tier"),
                prefix:new HarmonyMethod(typeof(Scenarios),"DetachedTier"));
            var book=new Book(314);
            var man=BattleDetachment(book,"cohort");
            detachedTestParty=book.Columns["cohort"];
            var unit=LastUnit(man.Kind,man.Unit);
            var cavalry=LastUnit("elitehorse","虎豹骑");
            var map=BattleObject<MapEvent>();
            var ours=LastParty(map,BattleSideEnum.Defender);
            var mobile=BattleObject<MobileParty>();
            mobile.StringId="cohort";
            BattleSet(ours,"<MobileParty>k__BackingField",mobile);
            BattleSet(mobile,"<Party>k__BackingField",ours);
            var enemy=LastParty(map,BattleSideEnum.Attacker);
            var left=ColumnEntry(unit,1);
            var right=ColumnEntry(cavalry,1);
            BattleSet(left,"<Party>k__BackingField",ours);
            BattleSet(right,"<Party>k__BackingField",enemy);
            BattleSet(ours.MapEventSide,"_battleParties",new MBList<MapEventParty>{left});
            BattleSet(enemy.MapEventSide,"_battleParties",new MBList<MapEventParty>{right});
            BattleSet(map,"_sides",new[]{ours.MapEventSide,enemy.MapEventSide});
            BattleSet(map,"_mapEventType",MapEvent.BattleTypes.FieldBattle);
            BattleSet(map,"_battleState",BattleState.DefenderVictory);
            var owner=new MusterBehavior();
            BattleSet(owner,"live",true);
            BattleSet(owner,"book",book);
            live.SetValue(null,owner,null);
            AccessTools.Method(typeof(MusterBehavior),"Started").Invoke(owner,new object[]{map,enemy,ours});
            Check(owner.ColumnBusy(mobile) && owner.Simulating(map) && owner.ColumnFor(map,ours)!=null,
                "ordinary companion party watched without a commissioned hero");
            var strike=Activator.CreateInstance(strand.FieldType);
            BattleSet(strike,"Battle",map);BattleSet(strike,"Attacker",BattleSideEnum.Defender);
            strand.SetValue(null,strike);
            var key=new UniqueTroopDescriptor(1);
            SetColumnSlot(right.Troops,cavalry,1,RosterTroopState.Killed);
            AccessTools.Method(typeof(CombatHooks),"Killed").Invoke(null,new object[]{right,key});
            AccessTools.Method(typeof(CombatHooks),"Scored").Invoke(null,new object[]{left,key,cavalry,true,false,true});
            AccessTools.Method(typeof(CombatHooks),"Finish").Invoke(null,new object[]{original,null});
            var end=AccessTools.Method(typeof(MusterBehavior),"Settle");
            var args=new object[]{map,false,new Func<string>(()=>"初三")};
            end.Invoke(owner,args);end.Invoke(owner,args);
            Check(!owner.ColumnBusy(mobile) && book.Reports.Count==1 &&
                  book.Reports[0].Title.StartsWith("赵云所部 · ",StringComparison.Ordinal) &&
                  man.History.Single().Contains("虎豹骑×1") && man.TotalKills==1 && man.EliteTotal==1,
                  "one simulated fatal hit credited once to the detached soldier");
        }
        finally
        {
            detachedTestParty=null;
            strand.SetValue(null,original);
            live.SetValue(null,previous,null);testTier=oldTier;
            harmony.UnpatchAll(id);
        }
    }
}
