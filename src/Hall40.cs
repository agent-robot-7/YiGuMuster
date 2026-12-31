using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private sealed class HallPage
        {
            internal string Title,Info,Search="";
            internal int Index;
            internal Action Build;
            internal bool Duty;
            internal Person Armor;
        }
        private readonly List<HallPage> hallStack=new List<HallPage>();
        private readonly List<RosterChoiceVM> hallOptions=new List<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> hallRows=new MBBindingList<RosterChoiceVM>();
        private HallPage CurrentHall {get{return hallStack.LastOrDefault();}}
        private Action<string> hallConfirm;
        private string confirmation="",question="",answer="",hallTip="";
        private int answerLimit,hallHits;
        private Person subject40;
        private bool hallDirty,hallBusy;
        private const int HallSize=7;
        [DataSourceProperty] public bool HallOpen {get{return hallStack.Count!=0;}}
        [DataSourceProperty] public bool HallVisible {get{return HallOpen && !DutyOpen;}}
        [DataSourceProperty] public bool HallBrowse {get{return HallVisible && hallConfirm==null;}}
        [DataSourceProperty] public bool HallAsk {get{return hallConfirm!=null;}}
        [DataSourceProperty] public bool HallEdit {get{return HallAsk && answerLimit>0;}}
        [DataSourceProperty] public string HallEntryLabel {get{return Brief?"论功行赏":"军府";}}
        [DataSourceProperty] public bool HallEntry {get{return NormalView && !CanFriendBack && !CanReturnFromReport && !Confirmable && (HaveCard || Brief || book.Gear40.Count>0);}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> HallRows {get{return hallRows;}}
        [DataSourceProperty] public string HallTitle {get{return HallAsk?confirmation:!HallOpen?"":CurrentHall.Title;}}
        [DataSourceProperty] public string HallInfo {get{return HallAsk?question:!HallOpen?"":CurrentHall.Info;}}
        [DataSourceProperty] public string HallSubject {get{return subject40==null?"全军":Clip(subject40.Name,7);}}
        [DataSourceProperty] public string HallRole {get{return subject40==null?"军中事务":subject40.Number+"   "+Clip(subject40.Unit,10);}}
        [DataSourceProperty] public string HallDuty {get{return subject40==null?"":Clip(book.Duty40(subject40),15);}}
        [DataSourceProperty] public string HallTutor {get{return subject40==null?"":Clip(book.Tutor40(subject40),16);}}
        [DataSourceProperty] public string HallStamp {get{return subject40==null || String.IsNullOrEmpty(subject40.Name)?"军":subject40.Name.Substring(0,1);}}
        [DataSourceProperty] public bool HallPerson {get{return subject40!=null && HallBrowse && !book.Lock40;}}
        [DataSourceProperty] public string HallHint {get{return FontText.Visible(hallTip);}}
        [DataSourceProperty] public string HallBack {get{return HallAsk?"取消":direct41 && hallStack.Count==2?"返回军籍":hallStack.Count>1?"返回上页":"返回名册";}}
        [DataSourceProperty] public string HallCount {get{return !HallOpen?"":(CurrentHall.Index+1)+" / "+Math.Max(1,(hallHits+HallSize-1)/HallSize);}}
        [DataSourceProperty] public bool HallPrev {get{return HallBrowse && CurrentHall.Index>0;}}
        [DataSourceProperty] public bool HallNext {get{return HallBrowse && (CurrentHall.Index+1)*HallSize<hallHits;}}
        [DataSourceProperty] public bool HallEmpty {get{return HallBrowse && hallHits==0;}}
        [DataSourceProperty] public string HallSearch
        {
            get{return HallOpen?CurrentHall.Search:"";}
            set{
                if(!HallBrowse || HallSearch==(value??""))return;
                CurrentHall.Search=value??"";CurrentHall.Index=0;Paint40();
            }
        }
        [DataSourceProperty] public string HallAnswer
        {
            get{return answer;}
            set{if(HallEdit && answer!=value){answer=value??"";Notify("HallAnswer");}}
        }
        private void Paint40()
        {
            hallRows.Clear();hallHits=0;
            if(HallBrowse)
            {
                var page=CurrentHall;
                string q=page.Search.Trim();
                var rows=hallOptions.Where(x=>q.Length==0||Contains(x.Key,q)).ToList();
                hallHits=rows.Count;
                page.Index=Math.Max(0,Math.Min(page.Index,(hallHits-1)/HallSize));
                foreach(var r in rows.Skip(page.Index*HallSize).Take(HallSize))hallRows.Add(r);
            }
            Notify("KitOpen41","KitTitle","NormalView","HallOpen","HallVisible","DutyOpen","HallBrowse","HallAsk","HallEdit","HallPerson","HallEntry","HallEntryLabel",
                "HallTitle","HallInfo","HallStamp","HallDuty","HallTutor","HallRole","HallSubject","HallHint",
                "HallSearch","HallAnswer","HallBack","HallCount","HallPrev","HallNext","HallEmpty");
        }
        private void Rebuild40(string tip)
        {
            if(!HallOpen)return;
            hallOptions.Clear();hallTip=tip??"";
            try
            {
                CurrentHall.Build();
                if(KitPerson!=null)OpenKit41(KitPerson);
                else if(kitBase!=null || kitBody.Count!=0)ResetKit41();
            }
            catch(Exception ex){hallOptions.Clear();hallTip="此页暂时无法载入，请返回。";Debug.Print("[YiGuMuster] Hall: "+ex);}
            Paint40();
        }
        private void Refresh40(string tip){hallDirty=true;Rebuild40(tip);}
        private void Page40(string title,string info,Action build,Person armor=null)
        {
            if(hallStack.Count>=20)hallStack.RemoveAt(1);
            hallStack.Add(new HallPage{Title=Clip(title,18),Info=Clip(info,95),Build=build,Armor=armor});
            Rebuild40("点条目查看详情    ·    可搜索军籍号或姓名    ·    Esc 返回");
        }
        private void Row40(string label,string note,Action click=null,string tag="")
        {
            hallOptions.Add(new RosterChoiceVM(label+" "+note+" "+tag,Clip(label,14),click!=null,
                click==null?null:(Action<RosterChoiceVM>)(r=>{
                    if(!HallBrowse || !hallRows.Contains(r)||hallBusy)return;
                    try{click();}catch(Exception ex){hallTip="未能打开此项，请返回核对。";Notify("HallHint");Debug.Print("[YiGuMuster] Hall action: "+ex);}
                }),Clip(note,43),"","","",Clip(tag,8)));
        }
        private void Confirm40(string title,string info,Action yes)
        {Input40(title,info,"",0,s=>yes());}
        private void Input40(string title,string info,string value,int limit,Action<string> yes)
        {
            if(!HallBrowse || book.Lock40)return;
            confirmation=Clip(title,21);question=Clip(info,174);answer=value??"";answerLimit=limit;hallConfirm=yes;
            hallTip=limit>0?"最多 "+limit+" 字，按 Esc 取消。":"核对军籍与数量后再确认。";Paint40();
        }
        public void ExecuteHallYes()
        {
            if(hallBusy || !HallAsk || book.Lock40)return;
            var yes=hallConfirm;string value=answer.Trim();
            if(answerLimit>0 && (value.Length>answerLimit||!AllowedText(value)))
            {hallTip="最多 "+answerLimit+" 字，请去掉特殊标记和换行。";Notify("HallHint");return;}
            hallConfirm=null;hallBusy=true;hallDirty=true;
            try{yes(value);}
            catch(Exception ex){Debug.Print("[YiGuMuster] Hall confirmation: "+ex);Rebuild40("操作未正常结束，请先核对记录。");}
            finally{hallBusy=false;Paint40();}
        }
        public void ExecuteHallPrior(){if(HallPrev){CurrentHall.Index--;Paint40();}}
        public void ExecuteHallLater(){if(HallNext){CurrentHall.Index++;Paint40();}}
        public void ExecuteHallClear(){HallSearch="";}
        public void ExecuteHallBack()
        {
            if(!HallOpen || hallBusy)return;
            if(DutyOpen){ExecuteDutyBack();return;}
            if(HallAsk){hallConfirm=null;Rebuild40("已取消。");return;}
            if(hallStack.Count==1 || (direct41 && hallStack.Count==2)){Leave40();return;}
            hallStack.RemoveAt(hallStack.Count-1);Rebuild40("点条目查看详情    ·    Esc 返回");
        }
        public void ExecuteHallClose(){if(!hallBusy)Leave40();}
        private void Leave40()
        {
            if(!HallOpen)return;
            ResetKit41();hallConfirm=null;hallStack.Clear();hallOptions.Clear();subject40=null;
            if(hallDirty)
            {
                bool brief=Brief;
                Redraw(search.Trim().Length>0);
                if(brief && !Brief)ShowBrief();
            }
            hallDirty=false;Paint40();
        }
        private void Visit40(Person p)
        {
            if(p==null)return;
            Leave40();search="";batch=false;SwitchSection(6);SearchText="#"+p.Number;
            Tip("军籍 "+p.Number+"  ·  "+p.Name+"  ·  点「清空」查看全军。");
        }
        private void Base40()
        {
            if(hallStack.Count>1)hallStack.RemoveRange(1,hallStack.Count-1);
        }
        public void ExecuteHall40()
        {
            if(!HallEntry || SortOpen || JumpOpen || HallOpen)return;
            StartHall41(HaveCard?Card.Person:null);
        }
        private void StartHall41(Person focus)
        {
            book.Audit40(date);
            direct41=false;subject40=focus;hallDirty=false;
            Page40("军府",Brief?"按这场军报论功行赏，或在左侧管理所选将士。":"点选要办理的事务，再按兵种或军籍挑选将士。",()=>{
                if(book.Lock40){Row40("军府封存","资料校验异常，暂停新功能。请保留本档并读取上次完整存档。");return;}
                if(InBattle && currentReport!=null)Row40("本场论功行赏",currentReport.Title,()=>ShowDebrief40(currentReport),"点将");
                if(InBattle && currentReport!=null)Row40("阵亡将士","本场阵亡，可追授称号或发放抚恤",()=>ShowDebrief40(currentReport,true),"抚恤");
                if(subject40!=null)
                {
                    var p=subject40;
                    Row40("军职任免","选职点将，或一键编伍并补齐空缺",()=>ShowCommand40(p),"任免");
                    Row40("拜师与传承",book.Tutor40(p)==""?"择师授艺，查阅师门谱系":book.Tutor40(p),ExecuteDossierMentor,"师承");
                    Row40("个人兵甲",GearBrief40(p),ExecuteDossierGear,"赐装");
                    Row40("封赏与荣誉",p.Name+"   "+p.Badges.Count+" 项荣誉   "+p.TotalKills+" 杀",ExecuteDossierReward,"封赏");
                }
                Row40("全军军械簿","点验已赐兵甲、待领遗物与名器履历",ShowAllGear40,book.Gear40.Count+" 件");
                Row40("战场与加成","播报、军官和师徒的作战加成",Settings40);
            });
        }
        public void ExecuteHallDuty(){if(HallPerson){Base40();ShowCommand40(subject40);}}
        public void ExecuteHallMentor(){if(HallPerson){Base40();ShowMentor40(subject40);}}
        public void ExecuteHallReward(){if(HallPerson){Base40();ShowRewards40(subject40);}}
        public void ExecuteHallGear(){if(HallPerson){Base40();ShowArmory40(subject40);}}
        public void ExecuteHallHome(){if(HallBrowse){direct41=false;Base40();Rebuild40("");}}
    }
}
