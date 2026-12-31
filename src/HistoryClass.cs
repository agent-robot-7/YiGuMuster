using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class SoldierCardVM
    {
        // Keep each continuation tied to the same note, even across a page turn.
        // These are references to the presentation strings, not new save fields.
        private readonly List<string> historyRoots=new List<string>();
        private string HistoryRoot(int i,string fallback)
        {
            int index=PageStart+i;
            return index<historyRoots.Count?historyRoots[index]:fallback;
        }
    }

    public sealed partial class RosterChoiceVM
    {
        private enum HistoryKind { Other, Battle, Origin, Camp, Fate }
        private HistoryKind historyKind;
        private string historyTag;
        [DataSourceProperty] public string HistoryTag {get{return historyTag??"纪事";}}
        [DataSourceProperty] public bool HistoryBattle {get{return historyKind==HistoryKind.Battle;}}
        [DataSourceProperty] public bool HistoryOrigin {get{return historyKind==HistoryKind.Origin;}}
        [DataSourceProperty] public bool HistoryCamp {get{return historyKind==HistoryKind.Camp;}}
        [DataSourceProperty] public bool HistoryFate {get{return historyKind==HistoryKind.Fate;}}
        [DataSourceProperty] public bool HistoryOther {get{return historyKind==HistoryKind.Other;}}

        private static bool DateHeading(string text)
        {
            if(text.Length==0 || text=="今日" || text=="昨日" || text=="当日" || text=="日期未记")return true;
            if(text.IndexOf('年')>=0 || text.EndsWith("日",StringComparison.Ordinal))return true;
            return text.All(c=>Char.IsDigit(c) || "初〇零一二三四五六七八九十廿卅月 /-.".IndexOf(c)>=0);
        }
        private static string EventHead(string text,int separator)
        {
            return (separator<0?text:text.Substring(0,separator)).Trim();
        }
        private static bool Opens(string head,params string[] starts)
        {
            foreach(string start in starts)if(head.StartsWith(start,StringComparison.Ordinal))return true;
            return false;
        }
        private void Tag(HistoryKind kind,string tag)
        {
            historyKind=kind;
            historyTag=tag;
        }

        // Called before the row is exposed to Gauntlet. Match the event heading,
        // never a word buried in a custom title, battle name or incident story.
        internal void TagHistory(string raw)
        {
            const string divider=" · ";
            string text=(raw??"").Replace("\r\n","\n").Replace("\n",divider).Trim();
            int split=text.IndexOf(divider,StringComparison.Ordinal);
            if(split>=0 && DateHeading(EventHead(text,split)))
                text=text.Substring(split+divider.Length).Trim();
            split=text.IndexOf(divider,StringComparison.Ordinal);
            string head=EventHead(text,split);
            if(Opens(head,"参战"))Tag(HistoryKind.Battle,"参战");
            else if(Opens(head,"随驻军","随军"))Tag(HistoryKind.Battle,"随军");
            else if(Opens(head,"战功","军功","击杀","高阶斩杀","获誉"))Tag(HistoryKind.Battle,"战功");
            else if(IncidentStory.IsEnlistment(head) || Opens(head,"入伍","招募","应募","村庄招募","城镇招募","城堡招募","当地招募","交谈雇佣","酒馆招募",
                         "随机事件","当时的选择","本次入伍","投奔","战后解救","收编降俘","俘虏收编","军需官",
                         "领取属兵","汉廷属兵","军职赏兵","军司马分配","将军调拨","新军大营调入","部队调入",
                         "初次造册","造册时已在队","编入主队","来源未记","来源不明") ||
                    (Opens(head,"第") && head.EndsWith("阶军职赏兵",StringComparison.Ordinal)) ||
                    (Opens(head,"从") && head.EndsWith("驻军调入",StringComparison.Ordinal)))
                Tag(HistoryKind.Origin,"入伍");
            else if(Opens(head,"参与组建","组建","开营","建营"))Tag(HistoryKind.Camp,"建营");
            else if(Opens(head,"调防","编入","调离","调入","调遣抵达") ||
                    (Opens(head,"从") && head.Contains("调入")))Tag(HistoryKind.Camp,"调防");
            else if(Opens(head,"调回主队","奉调","撤销调令","调令") ||
                    (Opens(head,"从") && head.EndsWith("调回主队",StringComparison.Ordinal)))Tag(HistoryKind.Camp,"调令");
            else if(Opens(head,"晋升","升至"))Tag(HistoryKind.Camp,"晋升");
            else if(Opens(head,"册封"))Tag(HistoryKind.Camp,"册封");
            else if(Opens(head,"任职","就任","卸任","任命","出任","职务","代理","交还军职","编伍"))Tag(HistoryKind.Camp,"职务");
            else if(Opens(head,"领兵"))Tag(HistoryKind.Camp,"统兵");
            else if(Opens(head,"演训"))Tag(HistoryKind.Camp,"传习");
            else if(Opens(head,"殉职","雪恨"))Tag(HistoryKind.Camp,"忠烈");
            else if(Opens(head,"拜师","师承","收徒","传艺","出师","解约","承志","授业","传授"))Tag(HistoryKind.Camp,"师承");
            else if(Opens(head,"赐装","缴还","收回兵甲","承继","移交兵甲","赐名","传器"))Tag(HistoryKind.Camp,"兵甲");
            else if(Opens(head,"授勋","抚恤","设宴","赏金","追授","犒赏","犒军"))Tag(HistoryKind.Other,"封赏");
            else if(Opens(head,"重返家族","离开家族","回到主队","离开主队"))Tag(HistoryKind.Camp,"调动");
            else if(Opens(head,"赐号","撤号","更名"))Tag(HistoryKind.Other,head.Substring(0,2));
            else if(Opens(head,"备注","续记同伴履历","开国元勋"))Tag(HistoryKind.Other,"纪事");
            else if(Opens(head,"阵亡","致命一击","战死"))Tag(HistoryKind.Fate,"阵亡");
            else if(Opens(head,"被处决","寿终","遇害","去世"))Tag(HistoryKind.Fate,"亡故");
            else if(Opens(head,"负伤","登记负伤","同伴负伤","驻防负伤","分队负伤") ||
                    text.EndsWith(" · 驻防负伤",StringComparison.Ordinal))Tag(HistoryKind.Fate,"负伤");
            else if(Opens(head,"伤愈","驻防伤愈","分队伤愈") ||
                    text.EndsWith(" · 驻防伤愈",StringComparison.Ordinal))Tag(HistoryKind.Fate,"伤愈");
            else if(Opens(head,"被俘"))Tag(HistoryKind.Fate,"被俘");
            else if(Opens(head,"重获自由","脱俘"))Tag(HistoryKind.Fate,"获释");
            else if(Opens(head,"逃亡","离队"))Tag(HistoryKind.Fate,head.Substring(0,2));
            else Tag(HistoryKind.Other,"纪事");
        }
    }
}
