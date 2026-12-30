using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Incidents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Temporary metadata on an observed increase. Only ordinary Source, Bio and
    // History strings enter the save. No Incident, delegate or troop is serialized.
    internal sealed class IncidentStory
    {
        internal const string Marker="入伍纪事\n";
        private const string FormerLabel="随机事件";
        private const string Unnamed="行军途中入伍";
        private const string Other="行路相逢";
        private sealed class Encounter
        {
            internal readonly string Id,Title,Source,Bio;
            internal Encounter(string key,string title,string source,string bio)
            {
                Id="lz201_road_event_"+key;Title=title;Source=source;Bio=bio;
            }
        }
        // Keep the original title searchable inside each short account. Older
        // rosters contain the title and place, but no incident identifier.
        private static readonly Encounter[] encounters={
            new Encounter("bai_zu","败卒","收留官渡败卒",
                "本是袁军旧卒。官渡败后与同袍失散，在桑树下遇见主公，自此同食同行。"),
            new Encounter("mai_shen","卖身葬父","收留卖身葬父的少年",
                "少年时家贫，曾在路边插草标卖身葬父。主公出钱安葬了父亲，他便随军而行。"),
            new Encounter("wang_ming","亡命","收留仗剑来投的亡命客",
                "替友人复仇后遭县吏追捕，夜里仗剑来投。主公收留了他，未再追问旧事。"),
            new Encounter("tun_tian","屯田客","收留逃出官田的屯田客",
                "原在官田耕作，交过牛租便难以糊口。逃出田庄时遇见主公，遂投身行伍。"),
            new Encounter("tao_ding","逃丁","带河北逃丁出县界",
                "河北征发不休，曾藏身麦垛躲避县吏。主公领众人出了县界，自此留在军中。"),
            new Encounter("feng_sui","烽燧旧卒","延请烽燧旧卒教习骑射",
                "曾随公孙瓒征战。易京失守后，仍与老友守着荒废的烽燧，后应邀入营传授骑射。"),
            new Encounter("qiang_hao","羌豪盟诅","羌豪盟诅后随军",
                "主公见证羌人部落和解，与羌豪歃血为盟。盟誓过后，随军同行。")
        };
        private static string Describe(Encounter found,string title)
        {
            if(found!=null)return found.Source;
            if(String.IsNullOrWhiteSpace(title) || title==FormerLabel)return Unnamed;
            return Intake.At(Other,title);
        }
        internal static bool IsEnlistment(string head)
        {
            if(head==Unnamed || head==Other)return true;
            foreach(var item in encounters)if(item.Source==head)return true;
            return false;
        }
        internal static void UpdateOrigin(Person p)
        {
            // Only replace the exact two system-generated copies. A player note,
            // the actual event text and any later uses of the title are untouched.
            string raw=p.Source;
            if(String.IsNullOrEmpty(raw) || !raw.StartsWith(FormerLabel,StringComparison.Ordinal) ||
               p.History.Count==0 || p.History[0]!=p.Joined+" · "+raw+" · "+p.Initial)return;
            int pos=FormerLabel.Length;
            string title="";
            if(pos<raw.Length && raw[pos]=='《')
            {
                int end=raw.LastIndexOf('》');
                if(end<pos)return;
                title=raw.Substring(pos+1,end-pos-1);
                pos=end+1;
            }
            string place=raw.Substring(pos);
            if(place.Length!=0 && !place.StartsWith(" · ",StringComparison.Ordinal))return;
            var encounter=Array.Find(encounters,e=>e.Title==title);
            p.Source=Describe(encounter,title)+place;
            p.History[0]=p.Joined+" · "+p.Source+" · "+p.Initial;
        }
        internal readonly string Source,Opening,Account;
        internal IncidentStory(string id,string title,string body,string choice,string where,string unit,int count)
        {
            var found=Array.Find(encounters,e=>e.Id==id);
            Source=Intake.At(Describe(found,title),where);
            Account=Marker+(body.Length>0?body+"\n\n":"")+
                (choice.Length>0?"当时的选择　"+choice+"\n":"")+
                "本次入伍　"+unit+" × "+count;
            Opening=found==null?"行军途中与主公相遇，从此随军。":found.Bio;
        }
    }

    internal sealed class IncidentIntake
    {
        private MusterBehavior owner;
        private Roll pending;
        private TroopRoster roster;
        private string id,title,body,choice,where;
        private readonly Dictionary<CharacterObject,int> before=new Dictionary<CharacterObject,int>();
        internal static bool Install(Harmony hooks)
        {
            try
            {
                hooks.Patch(AccessTools.Method(typeof(Incident),"InvokeOption",new[]{typeof(int)}),
                    prefix:new HarmonyMethod(typeof(IncidentIntake),"Begin"),
                    postfix:new HarmonyMethod(typeof(IncidentIntake),"End"));
                return true;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Incident intake unavailable: "+e);return false;}
        }

        // These choices execute their effects synchronously. Ignore unrelated incidents
        // (some replace or upgrade existing soldiers) and never parse inventory toasts.
        private static bool Supports(string key)
        {
            if(String.IsNullOrEmpty(key))return false;
            return key.StartsWith("lz201_road_event_",StringComparison.Ordinal) ||
                key=="incident_abundance_of_troublemakers" || key=="incident_mad_dog" ||
                key=="incident_swaggering_shield_brothers" || key=="incident_tiller_and_wanderer";
        }

        private static void Begin(Incident __instance,int __0,out IncidentIntake __state)
        {
            __state=null;
            try
            {
                var current=MusterBehavior.Live;
                if(current==null || current.Incoming==null || __instance==null || !Supports(__instance.StringId) ||
                   __0<0 || __0>=__instance.NumOfOptions || MobileParty.MainParty==null)return;
                var roster=MobileParty.MainParty.MemberRoster;
                if(roster==null)return;
                var snapshot=new IncidentIntake {owner=current,pending=current.Incoming,roster=roster,
                    id=__instance.StringId,title=Intake.Text(__instance.Title),body=Intake.Text(__instance.Description),
                    choice=Intake.Text(__instance.GetOptionText(__0)),where=Intake.Location()};
                for(int i=0;i<roster.Count;i++)
                {
                    var t=roster.GetCharacterAtIndex(i);
                    if(MusterBehavior.Regular(t))snapshot.before[t]=roster.GetElementNumber(i);
                }
                __state=snapshot;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Incident before: "+e);}
        }

        private static void End(IncidentIntake __state)
        {
            // Harmony discards this per-call state if the original option throws.
            try {if(__state!=null)__state.Record();}
            catch(Exception e){Debug.Print("[YiGuMuster] Incident after: "+e);}
        }

        private void Record()
        {
            if(!ReferenceEquals(owner,MusterBehavior.Live) || !ReferenceEquals(owner.Incoming,pending) ||
               MobileParty.MainParty==null || !ReferenceEquals(MobileParty.MainParty.MemberRoster,roster))return;
            foreach(var pair in before)
                if(roster.GetTroopCount(pair.Key)<pair.Value)return; // ambiguous conversion
            for(int i=0;i<roster.Count;i++)
            {
                var t=roster.GetCharacterAtIndex(i);
                if(!MusterBehavior.Regular(t))continue;
                int old;
                before.TryGetValue(t,out old);
                int gain=roster.GetElementNumber(i)-old;
                if(gain<=0)continue;
                var k=owner.Kind(t);
                pending.Get(k).Receive(new IncidentStory(id,title,body,choice,where,k.Label,gain),gain);
                owner.MarkIntake();
            }
        }
    }

    public sealed partial class MusterBehavior
    {
        internal Roll Incoming {get{return live && !failed ? roll : null;}}
        internal void MarkIntake(){dirty=true;}
    }
}
