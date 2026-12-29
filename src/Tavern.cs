using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using Debug = TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    // The town_backstreet menu writes to the roster without a recruitment
    // event. The conversation path raises OnUnitRecruited for the same hires.
    // Observe the completed purchase in both cases, never create a second hire.
    internal static class Tavern
    {
        internal const string Menu="<AddGameMenus>b__28_0", Talk="BuyMercenaries";

        internal static bool Install(Harmony h)
        {
            // Observe the native menu delegate around both the vanilla purchase
            // and YiGu's zero-cost case. Leave the patched inner action alone.
            bool menu=Observe(h,Menu,new[]{typeof(MenuCallbackArgs)});
            bool talk=Observe(h,Talk,Type.EmptyTypes);
            return menu && talk;
        }

        private static bool Observe(Harmony h,string name,Type[] args)
        {
            try
            {
                var method=AccessTools.Method(typeof(RecruitmentCampaignBehavior),name,args);
                if(method==null || method.IsStatic || method.ReturnType!=typeof(void))
                    throw new MissingMethodException(name);
                h.Patch(method,prefix:new HarmonyMethod(typeof(Tavern),"Begin"),
                               postfix:new HarmonyMethod(typeof(Tavern),"Finish"));
                return true;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Tavern "+name+": "+e);return false;}
        }

        internal sealed class Receipt
        {
            internal MusterBehavior Owner;
            internal Roll Pending;
            internal TroopRoster Roster;
            internal CharacterObject Unit;
            internal RecruitmentCampaignBehavior.TownMercenaryData Offer;
            internal int Available,Before;
            internal string Town;
            internal bool Conversation;

            internal int Received(TroopRoster current)
            {
                if(current==null || !ReferenceEquals(current,Roster) || Offer==null ||
                   Available<=0 || Offer.Number<0 || Offer.Number>=Available || !MusterBehavior.Regular(Unit))
                    return 0;
                int gained=current.GetTroopCount(Unit)-Before;
                return Math.Min(Math.Max(0,gained),Available-Offer.Number);
            }

            internal void Describe(Group group,int count)
            {
                if(count<=0)return;
                string label=Intake.At("酒馆招募",Town);
                if(count>1)label+=" · "+(Conversation?"当面雇佣":"同批应募")+" "+count+" 人";
                else if(Conversation)label+=" · 当面雇佣";
                for(int i=0;i<count;i++)group.Received.Add(label);
            }
        }

        private static void Begin(RecruitmentCampaignBehavior __instance,MethodBase __originalMethod,out Receipt __state)
        {
            __state=null;
            try
            {
                var owner=MusterBehavior.Live;
                if(owner==null || owner.Incoming==null)return;
                var party=MobileParty.MainParty;
                if(party==null || party.MemberRoster==null)return;
                bool talk=__originalMethod.Name==Talk;
                var location=talk?PlayerEncounter.EncounterSettlement:party.CurrentSettlement;
                if(location==null || !location.IsTown)return;
                var data=__instance.GetMercenaryData(location.Town);
                if(data==null || data.Number<=0)return;
                // Dialogue hires the character speaking, which can differ from
                // the town's default offer in a custom tavern scene.
                var troop=talk?CharacterObject.OneToOneConversationCharacter:data.TroopType;
                if(!MusterBehavior.Regular(troop))return;
                __state=new Receipt {Owner=owner,Pending=owner.Incoming,Roster=party.MemberRoster,Unit=troop,
                    Offer=data,Available=data.Number,Before=party.MemberRoster.GetTroopCount(troop),
                    Town=Intake.Text(location.Name),Conversation=talk};
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Reading tavern offer: "+e);}
        }

        private static void Finish(Receipt __state)
        {
            try
            {
                if(__state!=null && ReferenceEquals(__state.Owner,MusterBehavior.Live))
                    __state.Owner.AcceptTavern(__state);
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Recording tavern hires: "+e);}
        }
    }

    public sealed partial class MusterBehavior
    {
        internal void AcceptTavern(Tavern.Receipt receipt)
        {
            if(!live || failed || MobileParty.MainParty==null || !ReferenceEquals(receipt.Pending,roll))return;
            int count=receipt.Received(MobileParty.MainParty.MemberRoster);
            if(count<=0)return;
            receipt.Describe(roll.Get(Kind(receipt.Unit)),count);
            dirty=true;
        }
    }
}
