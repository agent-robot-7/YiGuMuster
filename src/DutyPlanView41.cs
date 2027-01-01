using System;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        [DataSourceProperty] public string DutyPlanTitle {get{return DutyCamp+"  ·  "+"拟任名册";}}
        [DataSourceProperty] public string DutyRecruits {get{return "新编军士   "+(DutyPlan?proposal41.Pending:0);}}
        [DataSourceProperty] public string DutyRecommend {get{return "拟任军士   "+(DutyPlan?proposal41.Nominations.Count:0);}}
        [DataSourceProperty] public bool DutyProposed {get{return !showRecruits41;}}
        [DataSourceProperty] public bool DutySoldiers {get{return showRecruits41;}}
        [DataSourceProperty] public bool DutyPlanEmpty {get{return amount41==0;}}
        [DataSourceProperty] public bool DutyPlanReady {get{return DutyPlan && proposal41.Available;}}
        [DataSourceProperty] public string DutyPlanInfo {get{
            if(!DutyPlan)return "";
            if(!proposal41.Available)return "暂无合适军士";
            return "军士 "+proposal41.Members+" 人    补任 "+proposal41.Nominations.Count+" 职    留缺 "+proposal41.Remaining+" 职";
        }}
        [DataSourceProperty] public bool DutyOnly {get{return DutyPlan && proposal41.Pending>0 && proposal41.Nominations.Count>0;}}
        [DataSourceProperty] public string DutyConfirm {get{return DutyPlan && proposal41.Nominations.Count==0?"确认编入":"确认补任";}}
        private void FillPreview41()
        {
            var plan=proposal41;
            amount41=showRecruits41?plan.Pending:plan.Nominations.Count;
            right41=Math.Min(right41,Pages41(amount41,PlanRows41)-1);
            for(int i=right41*PlanRows41;i<Math.Min(amount41,(right41+1)*PlanRows41);i++)
            {
                var p=showRecruits41?plan.Recruits[i]:plan.Nominations[i].Value;
                string post=showRecruits41?"待编":OfficeName40(plan.Nominations[i].Key);
                dutyPeople.Add(new RosterChoiceVM(p.Number,Clip(p.Name,8),false,null,
                    p.Number+"   "+Clip(p.Unit,10),art.Portrait(p.Kind,p.No),Initial41(p.Name),
                    Clip(March.Origin(p),10),post,p){DutyLocation=p.Wounded?"养伤":Clip(p.DisplayTitle,9),
                    DutyBattles=p.CombatCount+" 战",DutyKills=p.TotalKills+" 杀"});
            }
        }
        public void ExecuteDutyAuto()
        {
            if(!DutyDesk || book.Lock40 || !DutyCanAuto)return;
            proposal41=book.Plan41(camp41);
            if(proposal41==null)return;
            showRecruits41=proposal41.Nominations.Count==0;right41=0;RefreshDuty41(false);
        }
        public void ExecuteDutyProposed(){if(DutyPlan){showRecruits41=false;right41=0;RefreshDuty41(false);}}
        public void ExecuteDutySoldiers(){if(DutyPlan){showRecruits41=true;right41=0;RefreshDuty41(false);}}
        public void ExecuteDutyOnly(){if(DutyOnly)Approve41(true);}
        public void ExecuteDutyConfirm(){DecidePlan50();}
        private void Approve41(bool only,int spec=-1)
        {
            if(!DutyPlanReady || doing41 || book.Lock40)return;
            doing41=true;
            try
            {
                var plan=proposal41;
                string text=!only?book.ApplyPlan41(plan,date):plan.Accept(book.Plan41(camp41))?
                    book.Arrange40(camp41,plan.Recruits,date):"名册已变，未更动编制。";
                if(!only && spec>=0 && text.StartsWith("编入",StringComparison.Ordinal))
                    foreach(var pair in plan.Nominations)book.Install50(plan.Camp,pair.Key,book.Officer50(pair.Value,true),spec,date,null,true);
                proposal41=null;undo41=null;level41=-1;empty41=false;key41=None41;hallDirty=true;
                AfterAction41(text);
            }
            finally{doing41=false;}
        }
        private void ChooseBy41(Action grouping)
        {
            if(!DutyMilitary || PickOpen || Post41==null)return;
            int seat=key41,was=Chief41;
            var camp=camp41;
            PickOne41("选任 "+DutyPostName,Book.Recommend40(CampTroops42().Where(p=>p.No!=was && book.CanAppoint42(roster41,seat,p)==null)),p=>{
                if(DutyMilitary && seat==key41 && camp==camp41)SelectSoldier50(p,was);
            },DutyHasChief?"改任":"任命",p=>InFile42(p)+"    "+Clip(March.Origin(p),8)+"    "+book.Duty40(p));
            grouping();
        }
        public void ExecuteDutyRole(){ChooseBy41(ExecutePickRole);}
        public void ExecuteDutyRank(){ChooseBy41(ExecutePickRank);}
        public void ExecuteDutyName(){ChooseBy41(ExecutePickName);}
        public void ExecuteDutyCulture(){ChooseBy41(ExecutePickCulture);}
    }
}
