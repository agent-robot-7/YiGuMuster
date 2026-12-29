using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;
using TaleWorlds.Library;

namespace YiGuMuster
{
    internal static class Intake
    {
        internal static string Clean(string name)
        {
            return (name??"").Replace('\n',' ').Replace('\r',' ').Replace('\t',' ').Trim();
        }

        internal static string Text(TextObject name)
        {
            try { return name==null?"":Clean(name.ToString()); }
            catch { return ""; }
        }

        internal static string At(string label,string place)
        {
            return String.IsNullOrWhiteSpace(place)?label:label+" · "+place;
        }

        // Proximity is useful for field recruitment, never proof of a village hire.
        internal static string Location()
        {
            try
            {
                var place=Settlement.CurrentSettlement;
                if(place!=null) return Text(place.Name);
                var party=MobileParty.MainParty;
                string near=party==null?"":BattleContext.Nearest(party.Position);
                if(near.Length>0) return near+"附近";
            }
            catch { }
            return "";
        }

        internal static string HireLabel(string channel,string place,string parent,string contact)
        {
            if(!String.IsNullOrEmpty(place) && !String.IsNullOrEmpty(parent) && place!=parent)
                place+="（"+parent+"辖）";
            return At(At(channel,place),String.IsNullOrWhiteSpace(contact)?"":"经"+Clean(contact)+"招募");
        }

        internal static string Recruit(Settlement where,string contact,CharacterObject troop)
        {
            string channel="应募入伍", place="", parent="";
            try
            {
                if(where!=null)
                {
                    place=Text(where.Name);
                    channel=where.IsVillage?"村庄招募":where.IsTown?"城镇招募":where.IsCastle?"城堡招募":"当地招募";
                    var bound=where.IsVillage && where.Village!=null ? where.Village.Bound : null;
                    if(bound!=null) parent=Text(bound.Name);
                    if(String.IsNullOrEmpty(contact) && troop!=null &&
                       ReferenceEquals(CharacterObject.OneToOneConversationCharacter,troop))
                        channel="交谈雇佣";
                }
            }
            catch { }
            return HireLabel(channel,place,parent,contact);
        }

        internal const string Claim="领取属兵";
        // TavernLegendRecruitmentBehavior posts this exact message after
        // directly adding the stack. Never infer it from troop type alone.
        internal static bool Legend(string message,out int count,out string unit,out string hero)
        {
            count=0;unit=hero="";
            const string marker="前来投奔",end="，已归入麾下。";
            if(String.IsNullOrEmpty(message) || !message.EndsWith(end,StringComparison.Ordinal))return false;
            int first=message.IndexOf('名');
            int split=message.IndexOf(marker,StringComparison.Ordinal);
            if(first<1 || split<=first+1 || !Int32.TryParse(message.Substring(0,first),out count) ||
               count<=0 || count>10000)return false;
            int start=split+marker.Length;
            if(start>=message.Length-end.Length)return false;
            hero=Clean(message.Substring(start,message.Length-end.Length-start));
            unit=Clean(message.Substring(first+1,split-first-1));
            return unit!="" && hero!="";
        }
        private static bool Supply(string name)
        {
            return name=="军需官" || name=="军需官发兵" || name=="军需官领兵" ||
                   name=="军需官分配" || name=="军需官分配士卒" || name=="向军需官领兵";
        }

        internal static string Channel(string header,string left,string title,string side,bool rescued)
        {
            if(header=="lz201_reward_claim_option" || left=="lz201_reward_claim_left")return Claim;
            if(left=="tkjsma06")return "军司马分配 · 中军大营";
            if(left=="tkjsm406")return "将军调拨";
            if(left=="tk_new_army_camp_roster")return "新军大营调入";
            if(header=="EOQcQa5l")return rescued?"战后解救入伍":"";
            if(Supply(title)||Supply(side))return "军需官领兵";
            return "";
        }

        internal static string Award(string type,string id)
        {
            if(type=="CourtReward") return "汉廷属兵";
            if(type!="MilitaryReward")return Claim;
            int rank;
            if(id!=null && id.StartsWith("stage:",StringComparison.Ordinal) &&
               Int32.TryParse(id.Substring(6),out rank) && rank>0 && rank<=30)
                return "第"+rank+"阶军职赏兵";
            return "军职赏兵";
        }
    }

    // Optional detail only. Do not invoke a reward delegate, change a pending
    // reward or bind the mod to a particular version of the YiGu assembly.
    internal sealed class AwardPart
    {
        internal int Count;
        internal string Label;
        private static object Field(object value,string name)
        {
            if(value==null)return null;
            var field=value.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
            return field==null?null:field.GetValue(value);
        }

        internal static Dictionary<CharacterObject,List<AwardPart>> Read(Delegate handler)
        {
            try
            {
                if(handler==null || handler.Target==null) return null;
                Type owner=handler.Target.GetType().DeclaringType;
                if(owner==null || owner.FullName!="YiGu.ThreeKingdoms.Modules.LZ201OfficialSystem.Military.CampaignBehaviors.CareerRewardAccess")
                    return null;
                var list=Field(handler.Target,"pending") as IEnumerable;
                if(list==null)return null;
                var result=new Dictionary<CharacterObject,List<AwardPart>>();
                // Apply consumes matching pending rows in list order, including
                // when several ranks award exactly the same troop type.
                foreach(object row in list)
                {
                    var troop=Field(row,"Troop") as CharacterObject;
                    int count=(int)Field(row,"Count");
                    if(troop==null || count<=0)continue;
                    var deduct=Field(row,"Deduct") as Delegate;
                    object reward=deduct==null?null:Field(deduct.Target,"r");
                    string label=reward==null?Intake.Claim:Intake.Award(reward.GetType().Name,Field(reward,"Id") as string);
                    List<AwardPart> parts;
                    if(!result.TryGetValue(troop,out parts))result.Add(troop,parts=new List<AwardPart>());
                    parts.Add(new AwardPart {Label=label,Count=count});
                }
                return result;
            }
            catch { return null; }
        }
    }

    internal sealed class IntakeReceipt
    {
        internal sealed class Entry
        {
            internal CharacterObject Unit;
            internal int OfferedTaken, Before;
            internal List<AwardPart> Awards;
            internal void Describe(Group group,int after,string channel,string location)
            {
                int n=Math.Min(OfferedTaken,after-Before);
                if(n<=0)return;
                if(Awards!=null)
                    foreach(var part in Awards)
                    {
                        int take=Math.Min(n,part.Count);
                        if(take<=0)continue;
                        string detail=part.Label==Intake.Claim?channel:channel+" · "+part.Label;
                        string label=Intake.At(detail,location);
                        for(int i=0;i<take;i++)group.Received.Add(label);
                        n-=take;
                        if(n==0)return;
                    }
                string generic=Intake.At(channel,location);
                for(int i=0;i<n;i++)group.Received.Add(generic);
            }
        }

        internal readonly List<Entry> Entries=new List<Entry>();
        internal string Channel,Location;

        internal static IntakeReceipt Read(PartyScreenLogic logic,PartyScreenData initial,PartyBase main)
        {
            var data=logic.CurrentData;
            var left=logic.LeftOwnerParty;
            var right=logic.RightOwnerParty;
            if((right!=null && right!=main) || initial.LeftMemberRoster==null ||
               initial.LeftMemberRoster.Count==0 || data.LeftMemberRoster==null || data.RightMemberRoster==null)
                return null;
            // Let the identity-preserving post transfer path handle garrisons.
            if(left!=null && left.IsMobile && left.MobileParty.IsGarrison) return null;
            bool direct=ReferenceEquals(data.RightMemberRoster,main.MemberRoster);
            string header=logic.Header==null?"":logic.Header.GetID();
            string side=logic.LeftPartyName==null?"":logic.LeftPartyName.GetID();
            bool rescued=header=="EOQcQa5l" && PlayerEncounter.Current!=null &&
                ReferenceEquals(data.LeftMemberRoster,PlayerEncounter.Current.RosterToReceiveLootMembers);
            string channel=Intake.Channel(header,side,left==null?Intake.Text(logic.Header):"",
                left==null?Intake.Text(logic.LeftPartyName):"",rescued);
            bool claim=channel==Intake.Claim;
            if(!direct && (!claim || right!=main))return null;
            if(channel.Length==0 && left!=null && left!=main && left.IsMobile &&
               ReferenceEquals(data.LeftMemberRoster,left.MemberRoster) && header!="EOQcQa5l")
                channel=Intake.At("部队调入",Intake.Text(left.Name));
            if(channel.Length==0)return null;
            var baseline=direct?initial.RightMemberRoster:main.MemberRoster;
            if(baseline==null)return null;
            var result=new IntakeReceipt {Channel=channel};
            var awards=claim?AwardPart.Read(logic.PartyPresentationDoneButtonDelegate):null;
            var offered=initial.LeftMemberRoster;
            for(int i=0;i<offered.Count;i++)
            {
                var unit=offered.GetCharacterAtIndex(i);
                if(!MusterBehavior.Regular(unit))continue;
                int taken=offered.GetElementNumber(i)-data.LeftMemberRoster.GetTroopCount(unit);
                if(taken<=0)continue;
                var entry=new Entry {Unit=unit,OfferedTaken=taken,Before=baseline.GetTroopCount(unit)};
                if(awards!=null)awards.TryGetValue(unit,out entry.Awards);
                result.Entries.Add(entry);
            }
            if(result.Entries.Count==0)return null;
            result.Location=Intake.Location();
            return result;
        }
    }

    public sealed partial class MusterBehavior
    {
        private void NoteArrivals(InformationMessage message)
        {
            if(!live || failed || message==null || Live!=this)return;
            try
            {
                int count;
                string name,hero;
                if(!Intake.Legend(message.Information,out count,out name,out hero) || MobileParty.MainParty==null)return;
                var roster=MobileParty.MainParty.MemberRoster;
                CharacterObject match=null;
                for(int i=0;i<roster.Count;i++)
                {
                    var t=roster.GetCharacterAtIndex(i);
                    if(!Regular(t) || Intake.Text(t.Name)!=name)continue;
                    if(match!=null)return; // ambiguous display name
                    match=t;
                }
                if(match==null || roster.GetTroopCount(match)<count)return;
                var group=roll.Get(Kind(match));
                string label=Intake.At("投奔"+hero+" · 本部兵马",Intake.Location());
                for(int i=0;i<count;i++)group.Received.Add(label);
                dirty=true;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Troop arrival: "+e);}
        }

        internal void AcceptReceipt(IntakeReceipt receipt)
        {
            if(!live || failed || MobileParty.MainParty==null)return;
            var roster=MobileParty.MainParty.MemberRoster;
            foreach(var e in receipt.Entries)
            {
                int now=roster.GetTroopCount(e.Unit);
                if(now<=e.Before)continue;
                e.Describe(roll.Get(Kind(e.Unit)),now,receipt.Channel,receipt.Location);
                dirty=true;
            }
        }
    }
}
