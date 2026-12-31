using System;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Older saves keep the event in a Chinese title. Read its delimited
    // clauses without rewriting the history used by annals and memorials.
    internal sealed class ReportHeading
    {
        internal readonly string Foe,Id,Site,Action,Result,Mode,Force;
        internal readonly bool CanMatchName;
        internal readonly WarReport Report43;
        private static readonly string[] Outcomes={"胜利","战败","我方撤退","敌军撤退","守军后撤","胜负未明"};
        internal ReportHeading(WarReport report)
        {
            Report43=report;
            var fields=(report.Title??"").Split(new[]{" · "},StringSplitOptions.RemoveEmptyEntries)
                .Select(t=>t.Trim()).Where(t=>t.Length>0).ToList();
            Mode=fields.LastOrDefault(t=>t=="自动战斗"||t=="实战兼自动")??"";
            Result=fields.LastOrDefault(t=>Outcomes.Contains(t))??"";
            string opponent=fields.LastOrDefault(t=>t.StartsWith("对阵",StringComparison.Ordinal))??"";
            var stats=report.Field;
            Id=stats==null?"":stats.FoeId??"";
            Foe=stats!=null && !String.IsNullOrWhiteSpace(stats.Foe)?stats.Foe.Trim():
                opponent.Length>2?opponent.Substring(2).Trim():"";
            // An explicitly leaderless garrison must not inherit a hero image.
            CanMatchName=stats==null && Foe.Length>0 && Foe.Length<=16 && !Foe.EndsWith("…",StringComparison.Ordinal) &&
                !new[]{"反贼","匪众","乱军","民兵","守军","劫匪","敌军","商队","村民"}.Contains(Foe);
            fields.RemoveAll(t=>t==Mode||t==Result||t==opponent);
            Force="";
            if(!report.Own && fields.Count>1 && (fields.Count>2 || fields[0].EndsWith("所部",StringComparison.Ordinal)))
            {Force=fields[0];fields.RemoveAt(0);}
            Action=fields.LastOrDefault()??"战况未详";
            Site=fields.Count>1?fields[fields.Count-2]:"";
        }
        internal string Fight {get{return Site.Length==0?Action:Site+" · "+Action;}}
        internal string ShortFight
        {
            get
            {
                string site=Site;
                if(site.Length+Action.Length>12 && site.EndsWith("附近",StringComparison.Ordinal))
                    site=site.Substring(0,site.Length-2);
                int limit=Math.Max(3,13-Action.Length);
                if(site.Length>limit && site.LastIndexOf('-')>=0)site=site.Substring(site.LastIndexOf('-')+1);
                if(site.Length>limit)site=site.Substring(0,Char.IsHighSurrogate(site[limit-2])?limit-2:limit-1)+"…";
                return site.Length==0?Action:site+" · "+Action;
            }
        }
        internal string Mark
        {
            get
            {
                if(Foe.Length==0)return Action.Contains("城")?"城":Action.Contains("水")?"舟":"战";
                if(Foe.EndsWith("守军",StringComparison.Ordinal))return "守";
                if(Foe.EndsWith("民兵",StringComparison.Ordinal))return "民";
                if(Foe.Contains("贼")||Foe.Contains("匪")||Foe.Contains("乱军"))return "匪";
                return System.Globalization.StringInfo.GetNextTextElement(Foe);
            }
        }
        internal string Verdict {get{return Result=="胜利"?"胜":Result=="战败"?"败":
            Result=="我方撤退"?"撤":Result=="敌军撤退"?"退敌":Result=="守军后撤"?"后撤":"";}}
    }

    public sealed partial class RosterChoiceVM
    {
        internal ReportHeading BattleLabel;
        [DataSourceProperty] public bool DispatchRow {get{return BattleLabel!=null;}}
        [DataSourceProperty] public bool PlainGroup {get{return BattleLabel==null;}}
        [DataSourceProperty] public bool GoodResult {get{return DispatchRow && (Status=="胜" || Status=="退敌");}}
        [DataSourceProperty] public bool OtherOutcome {get{return DispatchRow && !GoodResult;}}
        [DataSourceProperty] public int BattleLineSize {get{return Subtitle.Length>13?18:19;}}
        [DataSourceProperty] public int FoeSize {get{return Title.Length>9?18:Title.Length>7?21:24;}}
        [DataSourceProperty] public string ReportSeal {get{return DispatchRow?FontText.Visible(BattleLabel.Mark):"";}}
    }

    public sealed partial class RosterVM
    {
        private readonly MarshalArt marshals=new MarshalArt();
        private RosterChoiceVM BattleChoice(int i,WarReport r)
        {
            var h=new ReportHeading(r);
            string label=h.Foe.Length==0?"敌军未详":"对阵 "+Clip(h.Foe,8);
            return new RosterChoiceVM(i.ToString(),label,false,ChooseGroup,h.ShortFight,"",
                r.Own?h.Mark:"别部",h.Verdict){BattleLabel=h};
        }
    }
}
