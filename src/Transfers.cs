using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using Debug = TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    internal static partial class TransferHooks
    {
        // Harmony gives each invocation its own state, including failed attempts.
        private sealed class Pending
        {
            internal MusterBehavior Owner;
            internal Transfer Change;
            internal IntakeReceipt Receipt;
            internal MobileParty DonationTarget;
            internal MobileParty ColumnTarget;
        }

        internal static bool Install(HarmonyLib.Harmony h)
        {
            try
            {
                var done=AccessTools.Method(typeof(PartyScreenLogic),"DoneLogic",new[]{typeof(bool)});
                if(done==null || done.ReturnType!=typeof(bool) ||
                   AccessTools.Field(typeof(PartyScreenLogic),"_initialData")==null)
                    throw new MissingMemberException("PartyScreenLogic.DoneLogic / _initialData");
                h.Patch(done,new HarmonyMethod(typeof(TransferHooks),"Prefix"),
                             new HarmonyMethod(typeof(TransferHooks),"Postfix"));
                InstallColumnHooks(h);
                return true;
            }
            catch(Exception e) { Debug.Print("[YiGuMuster] Install transfer hooks: "+e); return false; }
        }

        internal static Roll Snapshot(MusterBehavior behavior,TroopRoster roster)
        {
            var result=new Roll();
            for(int i=0;i<roster.Count;i++)
            {
                var troop=roster.GetCharacterAtIndex(i);
                int n=roster.GetElementNumber(i);
                if(n<=0 || !MusterBehavior.Regular(troop)) continue;
                var group=result.Get(behavior.Kind(troop));
                group.Count+=n;
                group.Wounded+=roster.GetElementWoundedNumber(i);
            }
            return result;
        }

        // The fourth underscore belongs to the field name. DoneLogic overwrites
        // this copy on success, so read both sides of the change before it runs.
        private static void Prefix(PartyScreenLogic __instance,PartyScreenData ____initialData,
                                   out Pending __state)
        {
            __state=null;
            try
            {
                var behavior=MusterBehavior.Live;
                if(behavior==null || ____initialData==null) return;
                var data=__instance.CurrentData;
                var main=PartyBase.MainParty;
                if(main==null || data==null) return;
                // A return from an existing clan party also looks like an intake.
                // Let the exchange preserve identities before intake can label it.
                __state=ReadColumn(behavior,__instance,____initialData,main);
                if(__state!=null)return;
                // YiGu's claim screen works on a clone. Its callback changes
                // the actual party only after the player confirms the claim.
                var receipt=IntakeReceipt.Read(__instance,____initialData,main);
                if(receipt!=null)
                {
                    __state=new Pending {Owner=behavior,Receipt=receipt};
                    return;
                }
                if(__instance.RightOwnerParty!=main ||
                   !ReferenceEquals(data.RightMemberRoster,main.MemberRoster)) return;

                // Manage Troops binds the actual garrison on the left. Inspecting
                // that side avoids treating main-party upgrades as transfers.
                var left=__instance.LeftOwnerParty;
                bool donation=left==null;
                MobileParty garrison;
                if(donation)
                {
                    // Native donation has an anonymous, initially empty basket.
                    // Only its specific Done handler deposits it in the garrison.
                    var handler=__instance.PartyPresentationDoneButtonDelegate;
                    if(handler==null || handler.Method.DeclaringType!=typeof(Helpers.PartyScreenHelper) ||
                       handler.Method.Name!="DonateGarrisonDoneHandler") return;
                    var hero=Hero.MainHero;
                    var place=hero==null ? null : hero.CurrentSettlement;
                    if(place==null || place.Town==null) return;
                    garrison=place.Town.GarrisonParty;
                }
                else
                {
                    garrison=left.MobileParty;
                    if(garrison==null || ____initialData.LeftMemberRoster==null ||
                       !ReferenceEquals(data.LeftMemberRoster,garrison.MemberRoster)) return;
                }

                if(garrison==null || !garrison.IsGarrison || garrison.GarrisonPartyComponent==null) return;
                var settlement=garrison.GarrisonPartyComponent.Settlement;
                if(settlement==null || settlement.Town==null || settlement.Town.GarrisonParty!=garrison ||
                   String.IsNullOrEmpty(settlement.StringId)) return;

                var change=new Transfer {
                    Id=settlement.StringId,
                    Name=settlement.Name==null ? settlement.StringId : settlement.Name.ToString(),
                    Before=Snapshot(behavior,donation ? garrison.MemberRoster : ____initialData.LeftMemberRoster),
                    After=donation ? null : Snapshot(behavior,data.LeftMemberRoster)
                };
                __state=new Pending {Owner=behavior,Change=change,DonationTarget=donation ? garrison : null};
            }
            catch(Exception e) { Debug.Print("[YiGuMuster] Read transfer: "+e); }
        }

        private static void Postfix(bool __result,Pending __state)
        {
            if(!__result || __state==null) return;
            try
            {
                var behavior=__state.Owner;
                if(!ReferenceEquals(behavior,MusterBehavior.Live)) return;
                if(__state.ColumnTarget!=null)
                {
                    CommitColumn(__state);
                    return;
                }
                if(__state.Receipt!=null)
                {
                    behavior.AcceptReceipt(__state.Receipt);
                    return;
                }
                // The donation handler has now added the basket to the real roster.
                if(__state.DonationTarget!=null)
                    __state.Change.After=Snapshot(behavior,__state.DonationTarget.MemberRoster);
                behavior.AcceptTransfer(__state.Change);
            }
            catch(Exception e) { Debug.Print("[YiGuMuster] Commit transfer: "+e); }
        }
    }
}
