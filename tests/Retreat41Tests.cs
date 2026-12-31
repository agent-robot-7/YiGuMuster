using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using YiGuMuster;
using Side=TaleWorlds.Core.BattleSideEnum;

internal static partial class Scenarios
{
    private static PartyBase mainRetreat41;
    private static bool DetachedMain41(ref PartyBase __result)
    {
        __result=mainRetreat41;return false;
    }
    private static MissionLogic RetreatRecorder41(MusterBehavior owner,MapEvent map,bool entered)
    {
        owner.BeginMission(map);
        var type=typeof(CombatHooks).GetNestedType("BattleRecorder",BindingFlags.NonPublic);
        var rec=(MissionLogic)Activator.CreateInstance(type,BindingFlags.NonPublic|BindingFlags.Instance,null,
            new object[]{owner,map,mainRetreat41},null);
        var mission=BattleObject<Mission>();
        BattleSet(mission,"_missionMode",MissionMode.Battle);
        BattleSet(rec,"<Mission>k__BackingField",mission);
        if(entered){BattleSet(rec,"entered",true);owner.Fighting(map);}
        return rec;
    }
    internal static void CheckRetreat41()
    {
        const string id="yigu.muster.test.retreat41";
        var harmony=new Harmony(id);
        var live=AccessTools.Property(typeof(MusterBehavior),"Live");
        var previous=live.GetValue(null,null);
        try
        {
            harmony.Patch(AccessTools.PropertyGetter(typeof(PartyBase),"MainParty"),
                prefix:new HarmonyMethod(typeof(Scenarios),"DetachedMain41"));
            foreach(string mode in new[]{"retreat","attack","none","surrender","deployment","victory","loss",
                "withdrawn enemy","keep","replay","simulation","terminal","late terminal"})
            {
                var book=new Book(4101);
                var kind=new UnitKind{Id="pike",Label="长枪兵"};
                book.Reconcile(Stock(kind,1));
                var owner=new MusterBehavior();
                BattleSet(owner,"live",true);
                BattleSet(owner,"book",book);
                live.SetValue(null,owner,null);
                var map=BattleObject<MapEvent>();
                var defense=LastParty(map,Side.Defender);
                var attack=LastParty(map,Side.Attacker);
                mainRetreat41=mode=="attack"?attack:defense;
                foreach(var p in new[]{defense,attack})
                {
                    BattleSet(p.MapEventSide,"_battleParties",new MBList<MapEventParty>());
                    BattleSet(p.MapEventSide,"<LeaderParty>k__BackingField",p);
                }
                BattleSet(map,"_sides",new[]{defense.MapEventSide,attack.MapEventSide});
                BattleSet(map,"_mapEventType",MapEvent.BattleTypes.FieldBattle);
                BattleSet(map,"<RetreatingSide>k__BackingField",Side.None);
                BattleSet(map,"_battleState",BattleState.None);
                var rec=RetreatRecorder41(owner,map,mode!="deployment");
                var ledger=(BattleLedger)AccessTools.Field(typeof(MusterBehavior),"ledger").GetValue(owner);
                object actor=new object();
                ledger.Bind(actor,kind.Id);ledger.Tally(actor,kind.Id);
                if(mode=="terminal")rec.OnMissionResultReady(MissionResult.CreateDefenderPushedBack());
                if(mode=="surrender")rec.OnSurrenderMission();
                else if(mode!="none")rec.OnRetreatMission();
                string expected="胜负未明";
                if(mode=="retreat" || mode=="attack"){rec.OnRetreatMission();expected="我方撤退";}
                if(mode=="late terminal")rec.OnMissionResultReady(MissionResult.CreateDefenderPushedBack());
                if(mode=="victory"){BattleSet(map,"_battleState",BattleState.DefenderVictory);expected="胜利";}
                if(mode=="loss"){BattleSet(map,"_battleState",BattleState.AttackerVictory);expected="战败";}
                if(mode=="withdrawn enemy"){BattleSet(map,"<RetreatingSide>k__BackingField",Side.Attacker);expected="敌军撤退";}
                if(mode=="keep"){BattleSet(map,"_battleState",BattleState.DefenderPullBack);expected="守军后撤";}
                if(mode=="replay"){RetreatRecorder41(owner,map,true);rec.OnRetreatMission();}
                if(mode=="simulation"){Check(owner.Simulating(map),"resumed simulation");rec.OnRetreatMission();}
                var settle=AccessTools.Method(typeof(MusterBehavior),"Settle");
                var args=new object[]{map,false,new Func<string>(()=>"三月初六")};
                settle.Invoke(owner,args);settle.Invoke(owner,args);
                var report=book.Reports.Single();
                var soldier=book.All.Single();
                Check(new ReportHeading(report).Result==expected && soldier.Battles==1 && soldier.TotalKills==1 &&
                    soldier.History.Count(x=>x.Contains(" · "+expected))==1,"report and service record "+mode+": "+report.Title);
                if(mode=="retreat")
                {
                    var restored=ViaSave(book);
                    var vm=new RosterVM(restored,55,"三月初七","吴安",_=>{},(k,n)=>"");
                    vm.OpenReport(restored.Reports.Single());
                    Check(vm.Brief && vm.SummaryResult=="我方撤退" && !vm.Victory &&
                        new ReportHeading(restored.Reports.Single()).Verdict=="撤" &&
                        restored.All[0].History.Last().Contains("我方撤退"),"saved withdrawal in report, verdict and personal history");
                    vm.OnFinalize();
                }
            }
        }
        finally
        {
            live.SetValue(null,previous,null);mainRetreat41=null;harmony.UnpatchAll(id);
        }
    }
}
