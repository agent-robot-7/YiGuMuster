using System;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // HintWidget forwards its parent's hover events, but detaching a row does
    // not emit HoverEnd. Only the hint that opened the tooltip may close it.
    public sealed class RosterHint42 : ViewModel
    {
        private static object active;
        private readonly object token=new object();
        private readonly Func<string> describe;

        internal RosterHint42(Func<string> text){describe=text;}
        internal string Text {get{return FontText.Visible(describe());}}

        public void ExecuteBeginHint()
        {
            if(active==token)return;
            HideActive();
            try
            {
                string text=Text;
                if(text.Length==0)return;
                active=token;
                MBInformationManager.ShowHint(text);
            }
            catch(Exception e){active=null;Debug.Print("[YiGuMuster] Hint: "+e.Message);}
        }
        public void ExecuteEndHint(){if(active==token)HideActive();}
        internal static void HideActive()
        {
            if(active==null)return;
            active=null;
            try{MBInformationManager.HideInformations();}
            catch(Exception e){Debug.Print("[YiGuMuster] Hide hint: "+e.Message);}
        }
        public override void OnFinalize(){ExecuteEndHint();base.OnFinalize();}

        internal static string Rank(int level)
        {
            string focus=new[]{"随什长受训，协助本伍操练","选武艺，传授所属军士","兼习军务，加强防护","兼习统军，振奋士气"}[level];
            return Command40.Rank[level]+"   ·   满 "+Command40.Width[level]+" 人设一职\n"+
                focus+"。同队同阵时\n部属生命上限 +"+Math.Min(3,level+1)+"。\n"+
                "各级只取最高加成，军官本人不受本职加成。";
        }
        internal static string General(string post)
        {
            return post+"   ·   每营 1 名\n"+GeneralRules;
        }
        internal const string GeneralRules="主公、家人、同伴及随队将领可任。\n未成年或被俘者暂不能任职，一人限任一职。\n主将振奋士气，副将加快传习。须同队出阵。\n本营健康在任队率可擢升副将，原职留空。";
        internal static string Teams
        {
            get{return "每伍 "+Command40.Width[0]+" 人。缺员时可从别伍调入，\n满伍时可与别伍互换一人。";}
        }
    }

    public sealed partial class RosterVM
    {
        private RosterHint42 allHint42,filesHint42,tensHint42,fiftiesHint42,hundredsHint42,
            generalsHint42,mainHint42,deputyHint42,vacanciesHint42,teamsHint42,autoHint42,
            onlyHint42,confirmHint42,undoHint42,removeHint42,sectionHint42,guideHint42;

        public override void OnFinalize(){RosterHint42.HideActive();base.OnFinalize();}

        private RosterHint42 RankHint42(int level)
        {
            return new RosterHint42(()=>RosterHint42.Rank(level)+
                (book!=null && !book.Training40?"\n当前已关闭作战加成。":""));
        }
        [DataSourceProperty] public RosterHint42 DutyFilesHint42 {get{return filesHint42??(filesHint42=RankHint42(0));}}
        [DataSourceProperty] public RosterHint42 DutyTensHint42 {get{return tensHint42??(tensHint42=RankHint42(1));}}
        [DataSourceProperty] public RosterHint42 DutyFiftiesHint42 {get{return fiftiesHint42??(fiftiesHint42=RankHint42(2));}}
        [DataSourceProperty] public RosterHint42 DutyHundredsHint42 {get{return hundredsHint42??(hundredsHint42=RankHint42(3));}}
        [DataSourceProperty] public RosterHint42 DutyMainHint42 {get{return mainHint42??(mainHint42=new RosterHint42(()=>RosterHint42.General("主将")));}}
        [DataSourceProperty] public RosterHint42 DutyDeputyHint42 {get{return deputyHint42??(deputyHint42=new RosterHint42(()=>RosterHint42.General("副将")));}}
        [DataSourceProperty] public RosterHint42 DutyGeneralsHint42 {get{return generalsHint42??(generalsHint42=new RosterHint42(()=>
            "每营主将、副将各 1 名。\n"+RosterHint42.GeneralRules));}}
        [DataSourceProperty] public RosterHint42 DutyAllHint42 {get{return allHint42??(allHint42=new RosterHint42(()=>
            "本营全部军职，含主将、副将。\n一伍 5 人，一什 10 人，一屯 50 人，一队 100 人。"));}}
        [DataSourceProperty] public RosterHint42 DutyVacanciesHint42 {get{return vacanciesHint42??(vacanciesHint42=new RosterHint42(()=>
            DutyVacancies?"恢复显示在任和空缺的军职。":"只列尚未任命的军职。\n正职养伤时由同队健卒代理，不算空缺。"));}}
        [DataSourceProperty] public RosterHint42 DutyTeamsHint42 {get{return teamsHint42??(teamsHint42=new RosterHint42(()=>
            (SquadMode42?"返回军职任免。\n":"查看本营各伍成员。\n")+RosterHint42.Teams));}}
        [DataSourceProperty] public RosterHint42 DutyAutoHint42 {get{return autoHint42??(autoHint42=new RosterHint42(()=>
            (pending41.Count>0?"待编 "+pending41.Count+" 人，先补足原有各伍。\n":"")+
            "只补空职，优先从未任职的健卒中择人，\n依次看参战、斩敌、资历。核准后生效。"));}}
        [DataSourceProperty] public RosterHint42 DutyOnlyHint42 {get{return onlyHint42??(onlyHint42=new RosterHint42(()=>
            "编入 "+(DutyPlan?proposal41.Pending:pending41.Count)+" 人，原有军官留任。\n空缺留待另行任命。"));}}
        [DataSourceProperty] public RosterHint42 DutyConfirmHint42 {get{return confirmHint42??(confirmHint42=new RosterHint42(()=>
            DutyPlan?"编入 "+proposal41.Pending+" 人，补任 "+proposal41.Nominations.Count+" 职。\n原有军官留任，余 "+proposal41.Remaining+" 职待任。":""));}}
        [DataSourceProperty] public RosterHint42 DutyUndoHint42 {get{return undoHint42??(undoHint42=new RosterHint42(()=>
            "可撤销本营最近 1 次单人任免或调伍。\n整批编伍或补任不能撤销。"));}}
        [DataSourceProperty] public RosterHint42 DutyRemoveHint42 {get{return removeHint42??(removeHint42=new RosterHint42(()=>
            DutyHasChief?"卸去"+DutyIncumbent+"的"+DutyPostName+"一职。\n保留本人军籍及所在部队。":""));}}
        [DataSourceProperty] public RosterHint42 DutySectionHint42 {get{return sectionHint42??(sectionHint42=new RosterHint42(()=>
            DutyMilitary || DutyTeams42?(DutyTeams42?TeamTitle42:DutyPostName)+"   ·   所部 "+members41.Count+" 人\n查阅军籍、加入自选队或整部调遣。":""));}}
        [DataSourceProperty] public RosterHint42 DutyGuideHint42 {get{return guideHint42??(guideHint42=new RosterHint42(()=>
            "军官与所部同战，兼任只计最大一部。\n将才初显  首次领兵\n以身作则  与所部皆有斩获 3 战\n爱兵如子  全员生还 10 战\n一军之胆  领兵 30 战"));}}
    }

    public sealed partial class RosterChoiceVM
    {
        private RosterHint42 actionHint42;
        [DataSourceProperty] public RosterHint42 ActionHint42 {get{return actionHint42??(actionHint42=new RosterHint42(()=>{
            string text=Title??"";
            if(text=="主将" || text=="副将")return RosterHint42.General(text);
            for(int i=0;i<Command40.Rank.Length;i++)
                if(text.EndsWith(" · "+Command40.Rank[i],StringComparison.Ordinal))return RosterHint42.Rank(i);
            if(text=="授予军职")return "为本人择职。改任时先核对原任和调伍名单。";
            if(text=="赏赐军资")return "受赏当日起，每次亲临战场入阵时士气提高，上限 100。\n士气不叠加，下次随主队出战另加 1 点生命上限。";
            if(text=="设宴犒军")return "下次随主队出战生命上限 +1，重复犒赏不叠加。";
            if(text=="赐予装备")return "从背包拨付兵甲，换下的旧赐物原品质归还。";
            return "";
        }));}}
        private RosterHint42 postHint42,personHint42,seatHint42;
        private string dutyTransfer42;
        internal void TellDutyTransfer42(Command40 formation,int key,int strength)
        {
            if(Person==null || formation==null || key<0 || formation.Holds(key,Person.No))return;
            string unit=Command40.Label(key);
            dutyTransfer42=strength<Command40.Width[key%4]?"将调入"+unit+"的空位。":
                unit+"已满，将与其中一人对调。";
        }
        [DataSourceProperty] public RosterHint42 DutyPostHint42 {get{return postHint42??(postHint42=new RosterHint42(()=>
        {
            int level=Array.IndexOf(Command40.Rank,Count);
            if(level>=0)return Title+"   ·   "+Subtitle+"\n"+RosterHint42.Rank(level);
            if(Title=="主将" || Title=="副将")return RosterHint42.General(Title);
            return Title+"   ·   "+Subtitle+"\n"+RosterHint42.Teams;
        }));}}
        [DataSourceProperty] public RosterHint42 DutyPersonHint42 {get{return personHint42??(personHint42=new RosterHint42(()=>
        {
            string who=Person==null?Title:Person.Name+"   ·   军籍 "+Person.Number;
            if(Count=="擢升")return who+"\n确认后擢升为军士副将，原职留空。\n不占同伴名额，可撤销最近一次任免。";
            if(!String.IsNullOrEmpty(dutyTransfer42))who+="\n"+dutyTransfer42;
            if(Person!=null && Person.Wounded && Person.Exit!=Commission.Granted)
                who+="\n养伤期间由同队健卒代理。";
            return who+"\n"+(Count=="改任"?"现任卸职，新任即刻接替。":"任命即刻生效。")+
                "可撤销最近 1 次任免。";
        }));}}
        [DataSourceProperty] public RosterHint42 DutySeatHint42 {get{return seatHint42??(seatHint42=new RosterHint42(()=>
            (Person==null?Title:Person.Name+"   ·   军籍 "+Person.Number)+"\n"+RosterHint42.Teams+
            (Count=="留任"?"\n暂无可对调人选，任职者须保留在所部。":"")));}}
    }
}
