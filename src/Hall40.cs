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
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> HallRows {get{return hallRows;}}
        [DataSourceProperty] public string HallTitle {get{return HallAsk?confirmation:!HallOpen?"":CurrentHall.Title;}}
        [DataSourceProperty] public string HallInfo {get{return HallAsk?question:!HallOpen?"":CurrentHall.Info;}}
        [DataSourceProperty] public string HallSubject {get{return subject40==null?"全军":Clip(subject40.Name,7);}}
        [DataSourceProperty] public string HallRole {get{return subject40==null?"军中事务":subject40.Number+"   "+Clip(subject40.Unit,10);}}
        [DataSourceProperty] public string HallDuty {get{return subject40==null?"":Clip(book.Duty40(subject40),15);}}
        [DataSourceProperty] public string HallTutor {get{return subject40==null?"":Clip(TrainingLabel50(subject40),16);}}
        [DataSourceProperty] public string HallStamp {get{return subject40==null || String.IsNullOrEmpty(subject40.Name)?"军":subject40.Name.Substring(0,1);}}
        [DataSourceProperty] public bool HallPerson {get{return subject40!=null && HallBrowse && !book.Lock40;}}
        [DataSourceProperty] public string HallHint {get{return FontText.Visible(hallTip);}}
        [DataSourceProperty] public string HallBack {get{return HallAsk?"取消":hallStack.Count>1?"返回上页":Brief?"返回军报":subject40!=null?"返回军籍":"返回名册";}}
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
            RosterHint42.HideActive();
            if(!HallAsk)silver43=null;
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
            Notify("KitOpen41","KitTitle","NormalView","HallOpen","HallVisible","DutyOpen","HallBrowse","HallAsk","HallEdit","HallPerson","CampaignTools42","ReportTools42",
                "SubjectImage42","SubjectPortrait42","SubjectSeal42","SubjectMerit42","SubjectCamp42","MaySwitch42","IsArmory42",
                "HallTitle","HallInfo","HallStamp","HallDuty","HallTutor","HallRole","HallSubject","HallHint",
                "HallSearch","HallAnswer","HallBack","HallCount","HallPrev","HallNext","HallEmpty",
                "HallSilver43","SilverSmall43","SilverMedium43","SilverLarge43","SilverReady43");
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
            Rebuild40("");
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
            hallTip=limit>0?"限 "+limit+" 字":"";Paint40();
        }
        public void ExecuteHallYes()
        {
            if(hallBusy || !HallAsk || book.Lock40 || !SilverReady43)return;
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
            if(hallStack.Count==1){Leave40();return;}
            hallStack.RemoveAt(hallStack.Count-1);Rebuild40("");
        }
        public void ExecuteHallClose(){if(!hallBusy)Leave40();}
        private void Leave40()
        {
            if(!HallOpen)return;
            ResetKit41();hallConfirm=null;hallStack.Clear();hallOptions.Clear();subject40=null;activity42=Action42.None;SubjectImage42="";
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
            Tip("军籍 "+p.Number+"  ·  "+p.Name);
        }
        private void Base40()
        {
            if(hallStack.Count>1)hallStack.RemoveRange(1,hallStack.Count-1);
        }
    }
}
