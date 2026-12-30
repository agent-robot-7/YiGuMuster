using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using YiGuMuster;

internal static partial class Scenarios
{
    private static bool IsTestHuman(ref bool __result){__result=true;return false;}
    private static bool IsTestMount(ref bool __result){__result=false;return false;}
    private static bool TestHostility(Team __instance,Team __0,ref bool __result)
    {__result=__instance!=__0;return false;}
    private static bool TestCombat(ref Mission.MissionCombatType __result)
    {__result=Mission.MissionCombatType.Combat;return false;}

    private static PartyBase LastParty(MapEvent map,BattleSideEnum which)
    {
        var party=BattleObject<PartyBase>();
        var side=BattleObject<MapEventSide>();
        BattleSet(side,"_mapEvent",map);
        BattleSet(side,"<MissionSide>k__BackingField",which);
        BattleSet(party,"_mapEventSide",side);
        return party;
    }
    private static Agent LastAgent(PartyBase party,Team team,CharacterObject troop)
    {
        var origin=BattleObject<PartyAgentOrigin>();
        BattleSet(origin,"_troop",troop);
        BattleSet(origin,"_party",party);
        var a=BattleObject<Agent>();
        BattleSet(a,"<Team>k__BackingField",team);
        BattleSet(a,"<Origin>k__BackingField",origin);
        BattleSet(a,"_character",troop);
        return a;
    }
    private static CharacterObject LastUnit(string id,string name)
    {
        var unit=BattleObject<CharacterObject>();
        unit.StringId=id;
        BattleSet(unit,"_basicName",new TextObject(name));
        return unit;
    }
    private sealed class AnimationStub:RealProxy
    {
        internal AnimationStub(Type api):base(api){}
        public override IMessage Invoke(IMessage value)
        {
            var call=(IMethodCallMessage)value;
            if(call.MethodName!="GetActionCodeWithName")throw new NotSupportedException(call.MethodName);
            return new ReturnMessage(-1,null,0,call.LogicalCallContext,call);
        }
    }
    internal static void TestWithDetachedAgents(string folder,string sample)
    {
        var api=AccessTools.Field(typeof(MBAPI),"IMBAnimation");
        var old=api.GetValue(null);
        api.SetValue(null,new AnimationStub(api.FieldType).GetTransparentProxy());
        try {Run(folder,sample);}
        finally {api.SetValue(null,old);}
    }
    private static void CheckLastBlow(UnitKind kind)
    {
        // Use the actual OnAgentRemoved override, TaleWorlds mission agents,
        // parties and roles. Only replace reads that require the native engine.
        const string id="yigu.muster.test.lastblow";
        var harmony=new Harmony(id);
        var live=AccessTools.Property(typeof(MusterBehavior),"Live");
        var previous=live.GetValue(null,null);
        try
        {
            harmony.Patch(AccessTools.PropertyGetter(typeof(CharacterObject),"Tier"),
                prefix:new HarmonyMethod(typeof(Scenarios),"DetachedTier"));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Agent),"IsHuman"),
                prefix:new HarmonyMethod(typeof(Scenarios),"IsTestHuman"));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Agent),"IsMount"),
                prefix:new HarmonyMethod(typeof(Scenarios),"IsTestMount"));
            harmony.Patch(AccessTools.Method(typeof(Team),"IsEnemyOf"),
                prefix:new HarmonyMethod(typeof(Scenarios),"TestHostility"));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Mission),"CombatType"),
                prefix:new HarmonyMethod(typeof(Scenarios),"TestCombat"));
            var book=new Book(520);
            book.Reconcile(Stock(kind,6));
            var map=BattleObject<MapEvent>();
            var ours=LastParty(map,BattleSideEnum.Defender);
            var theirs=LastParty(map,BattleSideEnum.Attacker);
            var ally=BattleObject<Team>();
            var enemy=BattleObject<Team>();
            var soldier=LastUnit(kind.Id,kind.Label);
            var hero=BindingHero("enemy",47,null);
            hero.SetName(new TextObject("张辽"),new TextObject("张辽"));
            var officer=LastUnit("enemy","别名");
            BattleSet(officer,"_heroObject",hero);
            var general=LastAgent(theirs,enemy,officer);
            var rider=LastAgent(theirs,enemy,LastUnit("T7_cavalry","虎豹骑"));
            var owner=new MusterBehavior();
            var ledger=new BattleLedger(book,71);
            live.SetValue(null,owner,null);
            BattleSet(owner,"currentBattle",map);
            BattleSet(owner,"ledger",ledger);
            ((Dictionary<string,UnitKind>)AccessTools.Field(typeof(MusterBehavior),"units").GetValue(owner)).Add(kind.Id,kind);
            var type=typeof(CombatHooks).GetNestedType("BattleRecorder",BindingFlags.NonPublic);
            var rec=(MissionLogic)Activator.CreateInstance(type,BindingFlags.NonPublic|BindingFlags.Instance,null,
                new object[]{owner,map,ours},null);
            var mission=BattleObject<Mission>();
            BattleSet(mission,"_missionMode",MissionMode.Battle);
            BattleSet(rec,"<Mission>k__BackingField",mission);
            var tracked=(Dictionary<Agent,CharacterObject>)AccessTools.Field(type,"soldiers").GetValue(rec);
            var men=Enumerable.Range(0,6).Select(i=>LastAgent(ours,ally,soldier)).ToArray();
            var bound=men.Select(a=>ledger.Bind(a,kind.Id)).ToArray();
            foreach(var a in men)tracked.Add(a,soldier);
            var blow=default(KillingBlow);
            testTier=5;
            Check(LastBlow.Read(map,men[0],rider)==null,"fifth tier is excluded");
            Check(LastBlow.Read(map,men[0],general)=="武将 张辽","hero uses actual localized name, independent of tier");
            Check(LastBlow.Read(map,men[0],men[1])==null && LastBlow.Read(map,men[0],null)==null &&
                LastBlow.Read(BattleObject<MapEvent>(),men[0],general)==null,"same side, unknown and wrong map excluded");
            rec.OnAgentRemoved(men[0],general,AgentState.Killed,blow);
            rec.OnAgentRemoved(men[1],rider,AgentState.Killed,blow);
            testTier=6;
            rec.OnAgentRemoved(men[2],rider,AgentState.Killed,blow);
            rec.OnAgentRemoved(men[0],rider,AgentState.Killed,blow);
            rec.OnAgentRemoved(men[3],rider,AgentState.Unconscious,blow);
            rec.OnAgentRemoved(men[4],null,AgentState.Killed,blow);
            testTier=7;
            rec.OnAgentRemoved(men[5],rider,AgentState.Killed,blow);
            hero.SetName(new TextObject("事后改名"),new TextObject("改名"));
            Check(book.All.All(p=>p.History.Count==1),"no premature fatality on agent removal");
            ledger.BeginMission();
            var end=Stock(kind,1,1,72);
            end.Get(kind).Deaths=5;end.Get(kind).PlaceOfLoss="白马 · 守城战";
            var data=new BattleDetails{KnownDeaths=true,KnownWounds=true};
            data.Report.Day=end.Day;data.Report.Own=true;
            data.Losses.Expect(kind.Id,5,true);data.Losses.Expect(kind.Id,1,false);
            ledger.Commit(end,end.Date,"白马 · 守城战",null,data);
            Check(book.Reports.Single().Rows.Count(x=>x.Dead)==5,"mission callbacks produce five observed troop losses");
            book.Reconcile(end);
            Check(bound[3].Active && bound[3].Wounded,"unconscious soldier remains active");
            var saved=ViaSave(book);
            string[] expected={"武将 张辽","","虎豹骑（6 阶）","","","虎豹骑（7 阶）"};
            for(int i=0;i<men.Length;i++)
            {
                var p=saved.All[bound[i].No-1];
                Check(LastBlow.Of(p)==expected[i] && p.History.Count(h=>h.Contains("致命一击"))==(expected[i]==""?0:1),
                    "bound soldier retains the right fatal attacker across re-entry and save #"+i);
                Check(p.TotalKills==0 && p.EliteTotal==0,"victim never earns attacker kills");
                Check(!p.Badges.Contains("折将先锋"),"being struck down by an enemy hero earns no officer honor");
            }
            var fallen=saved.Fallen("张辽").Single();
            Check(fallen.No==bound[0].No && saved.Fallen("虎豹骑").Count==2,"memorial searches attacker by hero name and unit");
            var front=saved.TributeSheets(fallen).First();
            Check(front.Lines.Count==4 && front.Plain().Contains("武将 张辽") && front.LongText.Contains("白马 · 守城战") &&
                front.LongText.Contains("武将 张辽"),"memorial shows cause without hiding place or engraving");
            var vm=DemoArchiveVM(saved);
            vm.ExecuteReports();vm.SearchText="张辽";
            Check(vm.Soldiers.Single().Person==fallen && vm.Soldiers.Single().Subtitle.Contains("张辽"),"dispatch search and row");
            vm.Soldiers.Single().ExecuteChoose();
            Check(vm.Card.Entry1.Contains("武将 张辽"),"soldier history displays fatal blow");
            vm.OnFinalize();
            // Reuse the same real mission callback with a fresh ledger, now
            // testing the reverse direction (our soldier defeats their hero).
            var victory=new Book(3210);
            victory.Reconcile(Stock(kind,3));
            ledger=new BattleLedger(victory,71);BattleSet(owner,"ledger",ledger);
            var victor=ledger.Bind(men[0],kind.Id);
            var second=ledger.Bind(men[1],kind.Id);
            var other=ledger.Bind(men[2],kind.Id);
            hero.SetName(new TextObject("张辽"),new TextObject("张辽"));
            rec.OnAgentRemoved(general,men[0],AgentState.Unconscious,blow);
            rec.OnAgentRemoved(general,men[1],AgentState.Killed,blow);
            rec.OnAgentRemoved(LastAgent(theirs,enemy,officer),men[2],AgentState.Routed,blow);
            rec.OnAgentRemoved(LastAgent(theirs,ally,officer),men[2],AgentState.Unconscious,blow);
            rec.OnAgentRemoved(LastAgent(ours,enemy,officer),men[2],AgentState.Unconscious,blow);
            rec.OnAgentRemoved(LastAgent(theirs,enemy,soldier),men[2],AgentState.Unconscious,blow);
            rec.OnAgentRemoved(LastAgent(theirs,enemy,officer),null,AgentState.Unconscious,blow);
            hero.SetName(new TextObject("徐晃"),new TextObject("徐晃"));
            rec.OnAgentRemoved(LastAgent(theirs,enemy,officer),men[1],AgentState.Killed,blow);
            hero.SetName(new TextObject("事后改名"),new TextObject("改名"));
            Check(ledger.LiveKills(victor)==0 && ledger.LiveKills(second)==1 && victory.Reports.Count==0,
                "officer knockout is independent of a death and no early writes");
            Check(victory.All.All(p=>!p.Badges.Contains("折将先锋")),"no officer award before battle settlement");
            ledger.Commit(Stock(kind,3),"建安七年三月","白马 · 野战进攻 · 胜利");
            var winners=victory.Reports.Single().Rows;
            Check(winners.Single(r=>r.No==victor.No).Officers.SequenceEqual(new[]{"张辽"}) &&
                winners.Single(r=>r.No==second.No).Officers.SequenceEqual(new[]{"徐晃"}) &&
                winners.Single(r=>r.No==other.No).Officers.Length==0 && victor.Kills==0 && second.Kills==1 &&
                victor.History.Last().Contains("击败敌将 张辽") && !victor.History.Last().Contains("击杀") &&
                second.EliteTotal==0,"real mission callback snapshots the correct enemy per soldier and excludes friendly, anonymous and ordinary knockouts");
            Check(new[]{victor,second}.All(p=>p.Honors=="折将先锋" && p.History.Last().Contains("获誉 折将先锋")) &&
                !other.Badges.Contains("折将先锋"),"only verified enemy hero knockouts and kills grant the officer award");
        }
        finally
        {
            live.SetValue(null,previous,null);
            harmony.UnpatchAll(id);
        }
        CheckLastBlowCorrections(kind);
        Console.WriteLine("PASS: 2.8.1 witnessed hero and elite fatal blows, casualty reconciliation and memorials.");
    }
    private static void CheckLastBlowCorrections(UnitKind kind)
    {
        foreach(int confirmed in new[]{0,1})
        {
            var book=new Book(731);book.Reconcile(Stock(kind,2));
            var ledger=new BattleLedger(book,64);
            var a=new object();var b=new object();
            ledger.Bind(a,kind.Id);ledger.Bind(b,kind.Id);
            ledger.Lost(a,kind.Id,true,"武将 赵云");ledger.Lost(b,kind.Id,true,"武将 黄忠");
            var end=Stock(kind,2-confirmed,2-confirmed);
            end.Get(kind).Deaths=confirmed;
            var d=new BattleDetails{KnownDeaths=true,KnownWounds=true};
            d.Report.Own=true;d.Losses.Expect(kind.Id,confirmed,true);d.Losses.Expect(kind.Id,2-confirmed,false);
            ledger.Commit(end,end.Date,"改判",null,d);book.Reconcile(end);
            Check(book.Fallen("").Count==confirmed && book.All.All(p=>p.History.All(x=>!x.Contains("致命一击"))),
                "do not name a killer when the map reversed a death in the same stack");
        }
        var unbound=new Book(55);unbound.Reconcile(Stock(kind,2));
        var missing=new BattleLedger(unbound,41);
        missing.Lost(new object(),kind.Id,true,"武将 黄忠");
        var final=Stock(kind,1);final.Get(kind).Deaths=1;
        missing.Commit(final,final.Date,"身份不明");unbound.Reconcile(final);
        Check(LastBlow.Of(unbound.Fallen("").Single())=="","late binding cannot invent attacker");
        for(int i=0;i<5;i++)
        {
            var book=new Book(86);var p=BindingSoldier(1);book.Register(p);
            Career.First(p,"初一",true,10,false,false,true,true);
            var ledger=new BattleLedger(book,88);
            ledger.HeroAction(p,false,false);
            ledger.HeroBlow(p,"武将 关羽");
            if(i==3)ledger.HeroAction(p,false,false,spawned:true);
            if(i==4)ledger.HeroAction(p,false,true);
            ledger.HeroLoss(p,i!=2);
            if(i==0)p.Career.Died(p,"初三",46,"阵亡");
            ledger.Commit(new Roll{Day=46},"初三","官渡");
            if(i!=0&&i!=2)p.Career.Died(p,"初三",46,"阵亡");
            Check(LastBlow.Of(p)==(i>=2?"":"武将 关羽"),"companion requires fatal outcome, arbitrary callback order");
        }
    }
}
