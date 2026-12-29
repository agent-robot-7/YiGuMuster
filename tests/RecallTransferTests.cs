using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;

internal static partial class Scenarios
{
    // Simulate a native listener throwing after mutation inside the isolated
    // test process. No campaign, player data or live rosters are involved.
    private static TroopRoster recallFailAfter;
    private static bool recallAlter;
    private static void RecallAfterAdd(TroopRoster __instance,CharacterObject __0)
    {
        if(!ReferenceEquals(__instance,recallFailAfter))return;
        recallFailAfter=null;
        if(recallAlter)__instance.AddToCounts(__0,1);
        throw new InvalidOperationException("Test callback after roster mutation");
    }
    private static void CheckRecallTransfer263()
    {
        const string id="yigu.muster.test.recall.transfer";
        var hook=new Harmony(id);
        var unit=BattleObject<CharacterObject>();
        var other=BattleObject<CharacterObject>();
        var from=TroopRoster.CreateDummyTroopRoster();
        var to=TroopRoster.CreateDummyTroopRoster();
        from.AddToCounts(unit,3,false,1,175);
        from.AddToCounts(other,1,false,0,77);
        to.AddToCounts(unit,2,false,1,30);
        Func<TroopRoster,CharacterObject,int?> cost=(r,t)=>r==from?100:80;
        bool lost;
        Check(RecallTransfer.MoveLimited(from,to,unit,false,cost,out lost)==null && !lost &&
            from.GetTroopCount(unit)==2 && to.GetTroopCount(unit)==3 &&
            from.TotalWounded==1 && to.TotalWounded==1 &&
            from.GetElementXp(unit)==95 && to.GetElementXp(unit)==110,
            "native left withdrawal takes up to one upgrade, including shared XP");
        Check(RecallTransfer.MoveLimited(from,to,unit,true,cost,out lost)==null && !lost &&
            from.TotalWounded==0 && to.TotalWounded==2 &&
            from.GetElementXp(unit)==15 && to.GetElementXp(unit)==190,"injured and XP transfer");
        Check(RecallTransfer.Move(from,to,unit,true,out lost)!=null && !lost &&
            RecallTransfer.Move(from,from,unit,false,out lost)!=null && !lost &&
            RecallTransfer.Move(to,from,other,false,out lost)!=null && !lost &&
            from.GetTroopCount(unit)==1 && to.GetTroopCount(unit)==4,"alias, missing kind and wrong health rejected");
        Check(RecallTransfer.MoveLimited(from,to,unit,false,(r,t)=>r==from?100:0,out lost)!=null && !lost &&
            from.GetTroopCount(unit)==1 && from.GetElementXp(unit)==15 && to.GetElementXp(unit)==190,
            "last member blocks instead of losing XP to destination cap");
        Check(RecallTransfer.MoveLimited(from,to,unit,false,cost,out lost)==null && !lost &&
            from.Count==1 && from.FindIndexOfTroop(unit)==-1 && to.GetElementXp(unit)==205 &&
            from.GetElementXp(other)==77 && to.TotalManCount==5,"last man leaves no zero stack or orphan XP");
        from.AddToCounts(unit,2,false,0,200);
        Check(RecallTransfer.MoveLimited(from,to,unit,false,(r,t)=>r==from?100:0,out lost)!=null &&
            !lost && from.GetElementXp(unit)==200 && from.GetTroopCount(unit)==2,"zero receiving cap still protects source XP");
        Check(RecallTransfer.MoveLimited(from,to,unit,false,cost,out lost)!=null && !lost &&
            from.GetElementXp(unit)==200 && from.GetTroopCount(unit)==2 && to.GetElementXp(unit)==205,
            "different owner caps would lose XP on the remaining source stack");
        from=TroopRoster.CreateDummyTroopRoster();
        to=TroopRoster.CreateDummyTroopRoster();
        from.AddToCounts(unit,1,false,1,70);from.AddToCounts(other,1,false,0,73);
        Check(RecallTransfer.MoveLimited(from,to,unit,true,(r,t)=>{throw new Exception("missing model");},out lost)!=null &&
            !lost && from.GetElementXp(unit)==70 && to.Count==0,"unsafe XP evaluation makes no edits");
        try
        {
            hook.Patch(AccessTools.Method(typeof(TroopRoster),"AddToCounts"),
                postfix:new HarmonyMethod(typeof(Scenarios),"RecallAfterAdd"));
            recallFailAfter=to;
            Check(RecallTransfer.Move(from,to,unit,true,out lost)!=null && !lost && recallFailAfter==null &&
                from.TotalManCount==2 && from.TotalWounded==1 && from.FindIndexOfTroop(unit)==0 &&
                from.FindIndexOfTroop(other)==1 && from.GetElementXp(unit)==70 && to.Count==0,
                "native callback rollback restores row order, injuries, XP and absent destination");
            to.AddToCounts(unit,2,false,1,24);
            recallFailAfter=to;
            Check(RecallTransfer.Move(from,to,unit,true,out lost)!=null && !lost && recallFailAfter==null &&
                from.GetElementXp(unit)==70 && to.GetElementXp(unit)==24 && to.TotalWounded==1 &&
                to.TotalManCount==2,"restore merged destination stack");
            Check(RecallTransfer.Move(from,to,unit,true,out lost)==null && !lost &&
                to.GetElementXp(unit)==94 && from.TotalManCount==1 && to.TotalWounded==2,
                "unlimited dummy carries a final member's historical XP in full");
            recallAlter=true;recallFailAfter=to;
            Check(RecallTransfer.Move(from,to,other,false,out lost)!=null && lost &&
                to.GetTroopCount(other)==2,"do not overwrite an unexpected third-party roster change");
        }
        finally
        {
            recallFailAfter=null;recallAlter=false;hook.UnpatchAll(id);
        }
        Check(!Harmony.HasAnyPatches(id),"temporary transfer test callback removed");
    }
}
