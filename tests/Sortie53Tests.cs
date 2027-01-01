using System;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Settlements;
using YiGuMuster;

internal static partial class Scenarios
{
    private static int answerSortie53,calledSortie53,readSortie53;
    private static bool ReadSortie53(ref int __result)
    {
        readSortie53++;
        __result=answerSortie53;
        return false;
    }
    // Substitute the native calculation only in this offline process. Reaching
    // this last prefix proves that a permitted order still goes to the engine.
    private static bool NativeSortie53(ref bool __2)
    {
        calledSortie53++;
        __2=true;
        return false;
    }
    private static void CheckSortie53()
    {
        const string id="yigu.muster.sortie53.test";
        var h=new Harmony(id);
        var site=BattleObject<Settlement>();
        var battle=BattleObject<MapEvent>();
        BattleSet(battle,"<MapEventSettlement>k__BackingField",site);
        BattleSet(battle,"_mapEventType",MapEvent.BattleTypes.SallyOut);
        Check(Sortie53.Confirmed(site,battle,battle),"native sortie on both sides");
        Check(!Sortie53.Confirmed(site,battle,null) && !Sortie53.Confirmed(site,null,null) &&
            !Sortie53.Confirmed(BattleObject<Settlement>(),battle,battle) &&
            !Sortie53.Confirmed(site,battle,BattleObject<MapEvent>()),"do not infer a battle from a permit");
        foreach(var kind in new[]{MapEvent.BattleTypes.Siege,MapEvent.BattleTypes.SiegeOutside,
            MapEvent.BattleTypes.BlockadeSallyOutBattle,MapEvent.BattleTypes.FieldBattle})
        {
            BattleSet(battle,"_mapEventType",kind);
            Check(!Sortie53.Confirmed(site,battle,battle),"not an automatic land sortie: "+kind);
        }
        for(int i=0;i<2;i++)
        {
            try
            {
                Check(Sortie53.Install(h) && Sortie53.Install(h) && Sortie53.Ready,"sortie hook ready after reinstall");
                var target=h.GetPatchedMethods().Single();
                Check(target.DeclaringType==typeof(SallyOutsCampaignBehavior) && target.Name=="CheckSallyOut" &&
                    Harmony.GetPatchInfo(target).Prefixes.Count(x=>x.owner==id)==1 &&
                    Harmony.GetPatchInfo(target).Postfixes.Count(x=>x.owner==id)==1,"one AI decision; no battle action or player menu");
                var simulated=new HarmonyMethod(typeof(Scenarios),"NativeSortie53"){priority=Priority.Last};
                h.Patch(target,prefix:simulated);
                var ai=new SallyOutsCampaignBehavior();
                object[] args={site,false,false};
                calledSortie53=readSortie53=0;
                target.Invoke(ai,args);
                Check(calledSortie53==1 && (bool)args[2],"detached campaign leaves native result alone");
                h.Patch(AccessTools.Method(typeof(Sortie53),"Decision"),prefix:new HarmonyMethod(typeof(Scenarios),"ReadSortie53"));
                foreach(int answer in new[]{0,1,2,99})
                {
                    answerSortie53=answer;calledSortie53=readSortie53=0;
                    args[1]=false;args[2]=true;
                    target.Invoke(ai,args);
                    Check(calledSortie53==(answer==1?0:1) && readSortie53==1 && (bool)args[2]==(answer!=1),
                        "only an explicit hold blocks the native AI: "+answer);
                }
                answerSortie53=1;calledSortie53=readSortie53=0;
                args[1]=true;args[2]=false;
                target.Invoke(ai,args);
                Check(calledSortie53==1 && readSortie53==0 && (bool)args[2],"naval decisions never consult orders");
            }
            finally{h.UnpatchAll(id);}
            Check(!Sortie53.Ready && !Harmony.HasAnyPatches(id),"detect teardown, never reapply a removed hook");
        }
    }
}
