using System;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private readonly MBBindingList<RosterChoiceVM> fieldChoices51=new MBBindingList<RosterChoiceVM>(),
            commandChoices51=new MBBindingList<RosterChoiceVM>();
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Fields51 {get{return fieldChoices51;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Commands51 {get{return commandChoices51;}}
        [DataSourceProperty] public bool File51 {get{return Order50 && rank51==0;}}
        [DataSourceProperty] public bool Single51 {get{return Order50 && rank51==1;}}
        [DataSourceProperty] public bool Company51 {get{return Order50 && rank51>=2;}}
        [DataSourceProperty] public bool Senior51 {get{return Order50 && rank51>=3;}}
        [DataSourceProperty] public string Chosen51 {get;private set;}
        [DataSourceProperty] public string Issue51 {get;private set;}
        private int rank51;
        private Action issue51;
        private void RefreshOrder51()
        {
            Notify("File51","Single51","Company51","Senior51","Chosen51","Issue51");
        }
        public void ExecuteIssue51()
        {
            if(Desk50 && Order50 && !Single51 && issue51!=null)Run50(issue51);
        }
        private void Courses51(int level,int[] selected,Leader50 l,Person p,int[] skills,Action<int> accept,bool edit,bool many)
        {
            rank51=level;
            var page=leaf50;
            if(level==0)
            {
                Head50=many?"核准伍长名册":"授任伍长";
                Distinction50="领一伍  ·  五人";
                Memo50=many?"仅补任伍长，不改变原任军官。":Memo50;
                Foot50="伍长随什长受训。升任什长后，才可选授一门武艺。";
                Chosen51="即任伍长";
                Issue51=many?"确认补任":"授任伍长";
                issue51=()=>{if(page==leaf50){Pop50();accept(Career51.FileOnly);}};
                return;
            }
            if(level<2)return;
            if(selected[0]<0)selected[0]=l!=null && l.Spec>=0?l.Spec:(skills.Max()>0?Array.IndexOf(skills,skills.Max()):6);
            if(selected[1]<0)selected[1]=l!=null && l.Field51>=0?l.Field51:0;
            if(level>=3 && selected[2]<0)selected[2]=l!=null && l.Command51>=0?l.Command51:2;
            Head50=many?(edit?"补定各级专精":"全营点将"):edit?"更定专精":level==2?"授任屯长":"授任队率";
            Issue51=many?(edit?"补定专精":"确认补任"):edit?"确定专精":"确认授职";
            Foot50=many?"按军职分配，只补空项。伍长不设专精。":"武艺按两军人数增长，其余每战各得三点。";
            Chosen51=Drill50.Label(selected[0])+"   ·   "+Career51.Label(Career51.Field[selected[1]])+
                (level>=3?"   ·   "+Career51.Label(Career51.Command[selected[2]]):"");
            Distinction50=Chosen51;
            for(int group=1;group<level;group++)
            {
                int step=group;
                var target=group==1?fieldChoices51:commandChoices51;
                var ids=group==1?Career51.Field:Career51.Command;
                for(int j=0;j<3;j++)
                {
                    int index=j,k=ids[j];
                    int value=p==null?-1:book.Total50(p,k);
                    var row=new RosterChoiceVM(index.ToString(),Career51.Label(k),selected[step]==index,x=>{
                        if(page!=leaf50 || !Order50 || !target.Contains(x))return;
                        selected[step]=index;Build50();
                    },Career51.Charges[(group-1)*3+j],count:value<0?"":value.ToString());
                    row.SkillId431=skillIds431[k];target.Add(row);
                }
            }
            issue51=()=>{
                if(page!=leaf50 || selected[0]<0 || selected[1]<0 || level>=3 && selected[2]<0)return;
                int code=Career51.Pack(selected[0],selected[1],level>=3?selected[2]:-1);
                Pop50();accept(code);
            };
        }
    }
}
