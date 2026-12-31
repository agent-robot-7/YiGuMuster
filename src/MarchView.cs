using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        internal Func<List<Person>,List<MarchPlan>> PlanMarch=MusterBehavior.MarchChoices;
        private readonly HashSet<Person> picks31=new HashSet<Person>();
        private readonly List<RosterChoiceVM> choices31=new List<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> list31=new MBBindingList<RosterChoiceVM>();
        private List<Person> sending31;
        private MarchPlan preview31;
        private March order31;
        private Person subject31;
        private bool picking31;
        private const int Per31=6;
        [DataSourceProperty] public bool MarchTools {get{return !picking31 && !batch && !InBattle &&
            (section==0 || ColumnTabs || section==12 || section==8 || section==6 || section==2);}}
        [DataSourceProperty] public bool Picking31 {get{return picking31;}}
        [DataSourceProperty] public bool MarchSheet {get{return detail>=31 && detail<=34;}}
        [DataSourceProperty] public bool MarchPages {get{return MarchSheet && pages.Count>1;}}
        [DataSourceProperty] public bool MarchBatchCancel {get{return detail==33 && order31!=null && Batch31().Count>1;}}
        [DataSourceProperty] public bool MarchTargets {get{return detail==31;}}
        [DataSourceProperty] public bool MarchReview {get{return MarchSheet && detail!=31;}}
        [DataSourceProperty] public bool MarchSendable {get{return picking31 && picks31.Count!=0;}}
        [DataSourceProperty] public string MarchSendLabel {get{return "调遣 "+picks31.Count+" 人";}}
        [DataSourceProperty] public string MarchShortcut {get{return section==12?"整营调遣":HaveCard && Card.Person.OnMarch?"调令列表":"单人调遣";}}
        [DataSourceProperty] public string MarchHead {get;private set;}
        [DataSourceProperty] public string MarchSub {get;private set;}
        [DataSourceProperty] public string MarchFoot {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> MarchRows {get{return list31;}}
        private void NotifyMarch()
        {
            Notify("MarchTools","Picking31","MarchSheet","MarchPages","MarchBatchCancel","MarchTargets","MarchReview",
                "MarchSendable","MarchSendLabel","MarchShortcut","MarchHead","MarchSub","MarchFoot","TeamTools",
                "ShowTeamButton","ShowBatchButton","OrderLabel","CanOpenRecord","RecordAction","NoRecordAction");
        }
        private void ResetMarchChoice()
        {
            picking31=false;picks31.Clear();sending31=null;preview31=null;subject31=null;order31=null;
            choices31.Clear();list31.Clear();
        }
        private static bool Available31(Person p)
        {
            return p!=null && (p.Active || p.Detached || p.Stationed) && !p.Ordered && !p.OnMarch;
        }
        public void ExecuteMarchPick()
        {
            if((!MarchTools && !picking31) || PickOpen || KeepDraft41())return;
            bool next=!picking31;
            ResetMarchChoice();picking31=next;Redraw(false);
            Tip(next?"调遣选兵":"已退出调遣选兵，战斗自选队保持原样。");
        }
        private void Pick31(Person p)
        {
            if(!Available31(p)){Tip("此人已有调令或不在役，请另选。");return;}
            if(!picks31.Remove(p))picks31.Add(p);
            Redraw(false);Tip("调遣已选 "+picks31.Count+" 人");
        }
        public void ExecuteMarchAll()
        {
            if(!picking31 || KeepDraft41())return;
            int before=picks31.Count;
            foreach(var p in visible.Where(Available31))picks31.Add(p);
            Redraw(false);Tip("按当前筛选跨页新增 "+(picks31.Count-before)+" 人，保留其他兵种的选择。");
        }
        public void ExecuteMarchClear()
        {
            if(!picking31 || KeepDraft41())return;
            picks31.Clear();Redraw(false);Tip("已清空调遣选择，未修改已有调令。");
        }
        public void ExecuteMarchShortcut()
        {
            if(!MarchTools || !NormalView || GeneralOpen42 || PickOpen || SortOpen || JumpOpen ||
                Nominee!=null || KeepDraft41())return;
            if(section==12 && rosterCamp!=null)
            {
                var all=book.CorpsMembers(rosterCamp);
                var regular=all.Where(p=>p.Active || p.Stationed || p.Detached).ToList();
                if(regular.Any(p=>!Available31(p))){Tip("营中有人已有调令，请先处理调令，或改用点名调遣。");return;}
                StartMarch(regular,false);
                if(regular.Count>0)Tip(rosterCamp.Name+" · 整营按全营现役普通士兵核对，含其他页。已册封同伴不调动。");
                return;
            }
            if(!HaveCard || !book.Known40(Card.Person)){Tip("请先选择一名在役士兵。");return;}
            var selected=Card.Person;
            if(selected.OnMarch){ExecuteOrders();return;}
            if(selected.Ordered){Tip("此人已有归队调令，请先查看调令。");return;}
            if(!Available31(selected)){Tip("仅可调遣主队、分队或驻军中的在役普通士兵。");return;}
            StartMarch(new List<Person>{selected},false);
        }
        public void ExecuteMarchSend()
        {
            if(MarchSendable && !KeepDraft41())StartMarch(picks31.OrderBy(p=>p.No).ToList(),false);
        }
        private void StartMarch(List<Person> selected,bool home)
        {
            if(selected.Count==0 || !selected.All(Available31)){Tip("未找到可调动的士兵，或已有调令。");return;}
            sending31=selected;
            var destinations=PlanMarch(selected);
            var direct=destinations.FirstOrDefault(x=>x.To==March.Main);
            if(home && direct!=null && direct.Ready){Confirm31(direct);return;}
            ShowMarchDestinations(destinations);
            if(home)Tip(direct==null || String.IsNullOrEmpty(direct.Error)?
                "暂未找到可接收的主队。":"暂不能调回主队 · "+direct.Error);
        }
        private void ShowMarchDestinations(List<MarchPlan> options)
        {
            preview31=null;
            choices31.Clear();
            foreach(var item in options)
            {
                var plan=item;
                string stats=plan.Limit>0?plan.Size+" / "+plan.Limit+"    余 "+plan.Free+" 席"+
                    (plan.Reserved>0?"    预留 "+plan.Reserved:""):"暂不可调";
                choices31.Add(new RosterChoiceVM(plan.To,Clip(plan.Name,11),plan.Ready,
                    row=>{
                        if(!MarchTargets || !list31.Contains(row))return;
                        if(plan.Ready)Confirm31(plan);
                        else Tip(plan.Name+" · "+plan.Error+"。可返回调整选兵人数。");
                    },stats,"","",plan.Ready?plan.Timing:Clip(plan.Error,13),plan.People.Count+" 人"));
            }
            MarchHead=sending31.Count==1?Clip(sending31[0].Name,7)+"  ·  "+sending31[0].Number:"已选 "+sending31.Count+" 人";
            MarchSub="接收部队与剩余名额";
            MarchFoot="原地人员不重复调动。可用名额已扣除待接收的士兵。";
            if(options.Count==0)
            {
                MarchFoot=sending31.Any(x=>x.Detached)?"暂未找到可接收的部队，请稍后再试。":
                    "请先在家族中建立由同伴或家族成员带领的部队。";
                choices31.Add(new RosterChoiceVM("","暂无其他部队",false,null,"仅可调往本家族的领主部队"));
            }
            OpenMarch(31,"选择接收部队");
            Tip("");
        }
        private void Review31(IEnumerable<Person> people,Func<Person,string> timing)
        {
            choices31.Clear();
            foreach(var p in people)choices31.Add(new RosterChoiceVM(p.Number,Clip(p.Name,7),false,null,
                Clip(March.Origin(p),10),"","",timing(p),Clip(p.Unit,10),p));
        }
        private void Confirm31(MarchPlan plan)
        {
            preview31=plan;
            MarchHead=Clip(plan.Name,10)+"   "+plan.People.Count+" 人";
            MarchSub="可用 "+plan.Free+" 席"+(plan.InPlace>0?"   已在队 "+plan.InPlace+" 人":"");
            MarchFoot="按下令时的距离计时。交接前仍在原队服役，满员时等候。";
            Review31(plan.People,p=>March.Span(plan.Hours(p)));
            OpenMarch(32,"核对调遣名单");
            Tip("");
        }
        private List<Person> Batch31()
        {
            return book.Marching.Where(p=>p.OnMarch && p.Marching.Batch==order31.Batch).OrderBy(p=>p.No).ToList();
        }
        public void ExecuteMarchBatch()
        {
            if(MarchBatchCancel)ReadMarch(subject31,true);
        }
        private void ReadMarch(Person p,bool group)
        {
            if(!p.OnMarch)return;
            subject31=p;order31=p.Marching;
            var list=group?Batch31():new List<Person>{p};
            MarchHead="调往 "+Clip(order31.Name,10);
            MarchSub=group?"待交接 "+list.Count+" 人":"本令尚余 "+Batch31().Count+" 人";
            MarchFoot=group?"只撤回本次调令中尚未交接的人员，已抵达的将士留在新队。":
                order31.Wait.Length>0?"暂缓 · "+Clip(order31.Wait,22):"撤令后留在原队，不影响已抵达的将士。";
            Review31(list,x=>March.Span(x.Marching.Due-ReadHour()));
            OpenMarch(group?34:33,group?"整批撤令确认":"调令详情");
            Tip("右侧时间为剩余时间。撤令不会改变实际人数。");
        }
        private void OpenMarch(int kind,string title)
        {
            OpenDetail(kind,title,"令",Enumerable.Repeat("",Math.Max(1,(choices31.Count+Per31-1)/Per31)));
            ShowMarchPage();
        }
        private void ShowMarchPage()
        {
            list31.Clear();
            foreach(var row in choices31.Skip(detailPage*Per31).Take(Per31))list31.Add(row);
        }
        private void CommitMarch()
        {
            if(detail==31)return;
            string feedback;
            if(detail==32)
            {
                if(sending31==null || preview31==null)return;
                var next=PlanMarch(sending31);
                var plan=next.FirstOrDefault(x=>x.To==preview31.To);
                if(!preview31.Same(plan) || !sending31.All(Available31) || !book.GiveOrders(plan,date))
                {
                    ShowMarchDestinations(next);Tip("兵力、主将或路程已经变化，请重新核对。");return;
                }
                feedback="已下令调往"+plan.Name+" "+plan.People.Count+" 人，预计 "+plan.Timing+" 后交接。";
            }
            else
            {
                if(subject31==null || order31==null || subject31.Marching!=order31 || !subject31.OnMarch)
                {ExecuteBack();Tip("调令已经失效。");return;}
                var list=detail==34?Batch31():new List<Person>{subject31};
                foreach(var p in list)book.CancelMarch(p,date,"奉命留守原队");
                feedback="已撤销 "+list.Count+" 份调令。";
            }
            ResetMarchChoice();Redraw(section==11);NotifyMarch();Tip(feedback);
        }
    }
}
