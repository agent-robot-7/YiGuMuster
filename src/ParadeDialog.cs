using System;
using System.Text;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace YiGuMuster
{
    internal static class ParadeDialog
    {
        private const int PageSize=2;
        private const string Missing="这份军籍暂时找不到了。";

        internal static string Summary(Person p,int day)
        {
            if(p==null) return Missing;
            return "军籍 "+p.Number+"  "+p.Name+"  "+p.Unit+
                "\n籍贯 "+p.Origin+"  已登记 "+p.Days(day)+" 天"+
                "\n入伍来源  "+(String.IsNullOrWhiteSpace(p.Source)?"未记录":p.Source)+
                "\n累计击杀 "+p.TotalKills+"  高阶斩杀 "+p.EliteTotal;
        }
        internal static int PageCount(Person p)
        {
            return p==null ? 0 : (p.History.Count+PageSize-1)/PageSize;
        }
        internal static string History(Person p,int page)
        {
            if(p==null) return Missing;
            int count=PageCount(p);
            if(count==0) return p.Name+" 的军籍中尚无履历。";
            page=Math.Max(0,Math.Min(count-1,page));
            var text=new StringBuilder(p.Name+" · 行伍履历  "+(page+1)+"/"+count);
            int newest=p.History.Count-1-page*PageSize;
            for(int i=newest;i>=0 && i>newest-PageSize;i--)
                text.Append('\n').Append(KillText.Clean(p.History[i]));
            return FontText.Visible(text.ToString());
        }
        private static Person Current()
        {
            try
            {
                var campaign=Campaign.Current;
                if(campaign==null || campaign.ConversationManager==null) return null;
                var agent=campaign.ConversationManager.OneToOneConversationAgent as Agent;
                return agent==null ? null : RollCall.Lookup(agent);
            }
            catch(Exception e) { TaleWorlds.Library.Debug.Print("[YiGuMuster] Parade: "+e);return null; }
        }
        private static string Plain(string value)
        {
            return FontText.Visible(value).Replace('{','｛').Replace('}','｝').Replace('<','＜').Replace('>','＞');
        }
        private static bool CanOpen()
        {
            var p=Current();
            if(p==null) return false;
            MBTextManager.SetTextVariable("YGM_PARADE_NAME",Plain(p.Name));
            return true;
        }
        private static bool Show(string text)
        {
            // The original salute and greeting use LORD and ENCAMP_GREETING.
            // Keep these separate and always supply a reply, even on a lost binding.
            MBTextManager.SetTextVariable("YGM_PARADE_TEXT",Plain(text));
            return true;
        }
        internal static void Register(CampaignGameStarter starter)
        {
            // Both original player prompts remain available. A short NPC reply
            // returns to the exact prompt from which the dossier was opened.
            AddBranch(starter,"ygm21_ask_","lz201_encamp_soldier_ask");
            AddBranch(starter,"ygm21_bye_","lz201_encamp_player_bye");
        }
        private static void AddBranch(CampaignGameStarter s,string id,string origin)
        {
            int page=0;
            bool biography=false;
            string info=id+"summary",menu=id+"menu",bio=id+"bio";
            string history=id+"history",paging=id+"paging",back=id+"back";
            const string reply="{YGM_PARADE_TEXT}";
            s.AddPlayerLine(id+"open",origin,info,"查阅军籍（{YGM_PARADE_NAME}）",
                CanOpen,()=>{page=0;biography=false;},900);
            s.AddDialogLine(id+"show",info,menu,reply,()=>{
                var p=Current();
                return Show(p==null?Missing:Summary(p,MusterBehavior.Today));
            },null,900);
            s.AddPlayerLine(id+"read",menu,bio,"翻看生平小传。",()=>!biography,()=>biography=true,930);
            s.AddDialogLine(id+"life",bio,menu,reply,()=>{
                var p=Current();
                return Show(p==null?Missing:p.Name+" · 生平小传\n"+p.Bio);
            },null,900);
            s.AddPlayerLine(id+"summary_again",menu,info,"再看军籍。",()=>biography,()=>biography=false,930);
            s.AddPlayerLine(id+"service",menu,history,"查阅行伍履历。",null,()=>page=0,920);
            s.AddDialogLine(id+"entries",history,paging,reply,()=>Show(History(Current(),page)),null,900);
            s.AddPlayerLine(id+"older",paging,history,"翻看更早的记录。",
                ()=>page+1<PageCount(Current()),()=>page++,940);
            s.AddPlayerLine(id+"newer",paging,history,"翻看较近的记录。",()=>page>0,()=>page--,930);
            s.AddPlayerLine(id+"summary_back",paging,info,"回到军籍。",null,()=>biography=false,920);
            s.AddPlayerLine(id+"return",menu,back,"收起军籍，继续交谈。",null,null,910);
            s.AddPlayerLine(id+"return_pages",paging,back,"收起军籍，继续交谈。",null,null,910);
            s.AddDialogLine(id+"resume",back,origin,"遵命！",null,null,900);
        }
    }
}
