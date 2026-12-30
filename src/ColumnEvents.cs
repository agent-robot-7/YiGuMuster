using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Only the AI upgrade path needs a patch. Custody is observed through
    // battle events so it can coexist with custom prisoner rules.
    internal static class ColumnEvents
    {
        internal static bool Install(Harmony h)
        {
            try
            {
                var type=typeof(Campaign).Assembly.GetType(
                    "TaleWorlds.CampaignSystem.CampaignBehaviors.PartyUpgraderCampaignBehavior",true);
                var target=AccessTools.DeclaredMethod(type,"UpgradeTroop");
                if(target==null)throw new MissingMethodException("UpgradeTroop");
                var args=target.GetParameters()[2].ParameterType;
                targetTroop=AccessTools.Field(args,"Target");
                upgradeTarget=AccessTools.Field(args,"UpgradeTarget");
                if(targetTroop==null || upgradeTarget==null)throw new MissingFieldException("UpgradeTroop");
                h.Patch(target,new HarmonyMethod(typeof(ColumnEvents),"BeforeUpgrade"),
                    new HarmonyMethod(typeof(ColumnEvents),"AfterUpgrade"));
                return true;
            }
            catch(Exception e){Log(e);return false;}
        }
        private static void Log(Exception e){Debug.Print("[YiGuMuster] Column events: "+e);}
        private static FieldInfo targetTroop,upgradeTarget;
        private sealed class Upgrade
        {
            internal CharacterObject From,To;
            internal int Old,New,Healthy;
        }
        private static void BeforeUpgrade(PartyBase __0,object __2,out Upgrade __state)
        {
            __state=null;
            try
            {
                var owner=MusterBehavior.Live;
                if(owner==null || owner.ColumnMembers(__0)==null)return;
                var a=targetTroop.GetValue(__2) as CharacterObject;
                var b=upgradeTarget.GetValue(__2) as CharacterObject;
                if(!MusterBehavior.Regular(a)||!MusterBehavior.Regular(b))return;
                var list=__0.MemberRoster;
                int index=list.FindIndexOfTroop(a);
                if(index<0)return;
                int old=list.GetElementNumber(index);
                __state=new Upgrade{From=a,To=b,Old=old,New=list.GetTroopCount(b),
                    Healthy=old-list.GetElementWoundedNumber(index)};
            }
            catch(Exception e){Log(e);}
        }
        private static void AfterUpgrade(PartyBase __0,Upgrade __state)
        {
            if(__state==null)return;
            try
            {
                var owner=MusterBehavior.Live;
                var list=__0.MemberRoster;
                int moved=Math.Min(__state.Old-list.GetTroopCount(__state.From),list.GetTroopCount(__state.To)-__state.New);
                if(owner!=null && moved>0)owner.ColumnPromoted(__0,__state.From,__state.To,__state.Old,__state.Healthy,moved);
            }
            catch(Exception e){Log(e);}
        }
    }

    public sealed partial class MusterBehavior
    {
        internal void ColumnPromoted(PartyBase party,CharacterObject from,CharacterObject to,int oldCount,int healthy,int count)
        {
            var list=ColumnMembers(party);
            if(list==null || ColumnBusy(party.MobileParty))return;
            book.ColumnUpgrade(party.Id,list[0].ColumnLeader,from.StringId,Kind(to),oldCount,healthy,count,Date);
        }
    }
}
