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
        internal readonly string Source,Opening,Account;
        internal IncidentStory(string id,string title,string body,string choice,string where,string unit,int count)
        {
            Source=Intake.At(title.Length==0?"随机事件":"随机事件《"+title+"》",where);
            Account=Marker+(body.Length>0?body+"\n\n":"")+
                (choice.Length>0?"当时的选择　"+choice+"\n":"")+
                "本次入伍　"+unit+" × "+count;
            switch(id)
            {
                case "lz201_road_event_bai_zu":Opening="本是袁军旧卒。官渡败后与同袍失散，在桑树下遇见主公，自此同食同行。";break;
                case "lz201_road_event_mai_shen":Opening="少年时家贫，曾在路边插草标卖身葬父。主公出钱安葬了父亲，他便随军而行。";break;
                case "lz201_road_event_wang_ming":Opening="替友人复仇后遭县吏追捕，夜里仗剑来投。主公收留了他，未再追问旧事。";break;
                case "lz201_road_event_tun_tian":Opening="原在官田耕作，交过牛租便难以糊口。逃出田庄时遇见主公，遂投身行伍。";break;
                case "lz201_road_event_tao_ding":Opening="河北征发不休，曾藏身麦垛躲避县吏。主公领众人出了县界，自此留在军中。";break;
                case "lz201_road_event_feng_sui":Opening="曾随公孙瓒征战。易京失守后，仍与老友守着荒废的烽燧，后应邀入营传授骑射。";break;
                case "lz201_road_event_qiang_hao":Opening="主公见证羌人部落和解，与羌豪歃血为盟。盟誓过后，随军同行。";break;
                default:Opening="行军途中与主公相遇，从此随军。";break;
            }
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
