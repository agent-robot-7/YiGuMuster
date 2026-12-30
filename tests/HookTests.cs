using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using YiGuMuster;

internal static partial class Scenarios
{
    private static int commits;
    private static bool CountOnly(Transfer __0)
    {
        if(__0!=null) commits++;
        return false;
    }
    private static void CheckCommitGate(Harmony h)
    {
        // Simulate the success/failure return of a DoneLogic handler. Intercept
        // only the handoff into the campaign (there is no engine in this test).
        const BindingFlags priv=BindingFlags.NonPublic;
        var owner=new MusterBehavior();
        var live=typeof(MusterBehavior).GetProperty("Live",priv|BindingFlags.Static);
        var pending=typeof(TransferHooks).GetNestedType("Pending",priv);
        var state=Activator.CreateInstance(pending,true);
        pending.GetField("Owner",priv|BindingFlags.Instance).SetValue(state,owner);
        pending.GetField("Change",priv|BindingFlags.Instance).SetValue(state,new Transfer());
        var callback=typeof(TransferHooks).GetMethod("Postfix",priv|BindingFlags.Static);
        h.Patch(AccessTools.Method(typeof(MusterBehavior),"AcceptTransfer"),
            prefix:new HarmonyMethod(typeof(Scenarios),"CountOnly"));
        commits=0;
        live.SetValue(null,owner,null);
        try
        {
            callback.Invoke(null,new object[]{false,state});
            callback.Invoke(null,new object[]{true,null});
            Check(commits==0,"denied or missing transfer");
            callback.Invoke(null,new object[]{true,state});
            Check(commits==1,"accepted transfer");
        }
        finally {live.SetValue(null,null,null);}
        callback.Invoke(null,new object[]{true,state});
        Check(commits==1,"no stale transfer after game end");
    }
    // The only methods patched here live in the standalone scenario process.
    // No saved game, installed module or running game process is loaded.
    static void CheckHooks()
    {
        const string id="yigu.muster.test";
        var h=new Harmony(id);
        var targets=new[]{
            AccessTools.Method(typeof(PartyScreenLogic),"DoneLogic"),
            AccessTools.Method(typeof(MapEvent),"SimulateSingleTroopHit"),
            AccessTools.Method(typeof(MapEventParty),"OnTroopKilled"),
            AccessTools.Method(typeof(MapEventParty),"OnTroopScoreHit")
        };
        for(int pass=0;pass<2;pass++)
        {
            try
            {
                Check(TransferHooks.Install(h),"install garrison hooks");
                Check(CombatHooks.Install(h),"install simulated combat hooks");
                Check(ColumnEvents.Install(h),"install promotion observer");
                Check(MusterBehavior.InstallDisbandWatch(h),"install fortification merge observer");
                CheckCommitGate(h);
                var observed=h.GetPatchedMethods().ToArray();
                foreach(var blocked in new[]{"CaptureDefeatedPartyMembers","ApplyEscapeChanceToExceededPrisoners",
                    "LeaveTroopsToGarrison","TakeTroopsFromGarrison","ApplyInternal"})
                    Check(!observed.Any(x=>x.Name==blocked),"no competing listener on "+blocked);
                var merge=observed.Single(x=>x.Name=="MergeDisbandPartyToFortification");
                var info=Harmony.GetPatchInfo(merge);
                Check(info.Prefixes.Count(x=>x.owner==id)==1 && info.Postfixes.Count(x=>x.owner==id)==1,
                    "fort merge exactly once");
                for(int i=0;i<targets.Length;i++)
                {
                    var p=Harmony.GetPatchInfo(targets[i]);
                    Check(p!=null&&p.Owners.Contains(id),"missing hook "+targets[i].Name);
                    Check(p.Prefixes.Count(q=>q.owner==id)==(i==0||i==1?1:0) &&
                          p.Postfixes.Count(q=>q.owner==id)==(i==1?0:1) &&
                          p.Finalizers.Count(q=>q.owner==id)==(i==1?1:0),"unique hook "+targets[i].Name);
                }
            }
            finally {h.UnpatchAll(id);}
            Check(!Harmony.HasAnyPatches(id),"hook cleanup");
        }
        Console.WriteLine("PASS: 4 game callbacks installed, removed and reinstalled in a separate process.");
    }
}
