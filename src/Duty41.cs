using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterChoiceVM
    {
        internal Action<RosterChoiceVM> Inspect41;
        [DataSourceProperty] public bool DutyCanRead {get{return Inspect41!=null;}}
        public void ExecuteDutyRead(){if(Inspect41!=null)Inspect41(this);}
        [DataSourceProperty] public string DutyBattles {get;internal set;}
        [DataSourceProperty] public string DutyKills {get;internal set;}
        [DataSourceProperty] public string DutyBadge {get;internal set;}
        [DataSourceProperty] public bool DutyMarked {get{return !String.IsNullOrEmpty(DutyBadge);}}
        [DataSourceProperty] public bool DutyVacant {get;internal set;}
        [DataSourceProperty] public bool DutyOccupied {get{return !DutyVacant;}}
        [DataSourceProperty] public string DutyLocation {get;internal set;}
    }

    public sealed partial class RosterVM
    {
        // This page has its own focus and pagination. Returning to the army book
        // never rebuilds the army's actual formations or submits draft orders.
        private const int Main41=-1, Deputy41=-2, Start41=-3, None41=-4;
        private const int Left41=7, Right41=6, PlanRows41=7;
        private readonly MBBindingList<RosterChoiceVM> dutyPosts=new MBBindingList<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> dutyPeople=new MBBindingList<RosterChoiceVM>();
        private readonly List<int> offices41=new List<int>();
        private readonly List<KeyValuePair<string,string>> heroes41=new List<KeyValuePair<string,string>>();
        private CorpsUnit camp41;
        private Command40 roster41;
        private CommandPlan41 proposal41;
        private bool fromCamp41,empty41,doing41,showRecruits41;
        private int heroFilter41;
        private int key41=None41,level41=-1,left41,right41,amount41;
        private string message41="",query41="",savedCampQuery41="";
        private Func<bool> undo41;
        private Person focus41;
        private List<Person> pending41=new List<Person>();
        private List<Person> members41=new List<Person>();
        [DataSourceProperty] public bool DutyOpen {get{return CurrentHall!=null && CurrentHall.Duty;}}
        [DataSourceProperty] public bool DutyPlan {get{return DutyOpen && proposal41!=null;}}
        [DataSourceProperty] public bool DutyDesk {get{return DutyOpen && !DutyPlan;}}
        [DataSourceProperty] public bool DutyIntro {get{return DutyDesk && key41==Start41;}}
        [DataSourceProperty] public bool DutyMissing {get{return DutyDesk && key41==None41;}}
        [DataSourceProperty] public bool DutyManage {get{return DutyDesk && key41>=Deputy41;}}
        [DataSourceProperty] public bool DutyCampSet {get{return camp41!=null;}}
        [DataSourceProperty] public bool DutyNoCamp {get{return camp41==null;}}
        [DataSourceProperty] public bool DutyCanSwitch {get{return book.Corps.Count>1;}}
        [DataSourceProperty] public bool DutySingle {get{return !DutyCanSwitch;}}
        [DataSourceProperty] public bool DutyMilitary {get{return DutyManage && key41>=0;}}
        [DataSourceProperty] public bool DutyGeneral {get{return DutyManage && key41<0;}}
        [DataSourceProperty] public bool DutyEvery {get{return heroFilter41==0;}}
        [DataSourceProperty] public bool DutyFamily {get{return heroFilter41==1;}}
        [DataSourceProperty] public bool DutyRaised {get{return heroFilter41==2;}}
        [DataSourceProperty] public bool DutyAll {get{return level41==-1;}}
        [DataSourceProperty] public bool DutyFiles {get{return level41==0;}}
        [DataSourceProperty] public bool DutyTens {get{return level41==1;}}
        [DataSourceProperty] public bool DutyFifties {get{return level41==2;}}
        [DataSourceProperty] public bool DutyHundreds {get{return level41==3;}}
        [DataSourceProperty] public bool DutyGenerals {get{return level41==4;}}
        [DataSourceProperty] public bool DutyVacancies {get{return empty41;}}
        [DataSourceProperty] public bool DutyUndo {get{return undo41!=null;}}
        [DataSourceProperty] public bool DutyNoApplicants {get{return DutyManage && amount41==0;}}
        [DataSourceProperty] public bool DutyNoPosts {get{return offices41.Count==0;}}
        [DataSourceProperty] public bool DutyLeftPrevious {get{return left41>0;}}
        [DataSourceProperty] public bool DutyLeftNext {get{return (left41+1)*Left41<offices41.Count;}}
        [DataSourceProperty] public bool DutyRightPrevious {get{return right41>0;}}
        [DataSourceProperty] public bool DutyRightNext {get{return (right41+1)*PerPage41<amount41;}}
        [DataSourceProperty] public bool DutyMorePosts {get{return offices41.Count>Left41;}}
        [DataSourceProperty] public bool DutyMorePeople {get{return amount41>PerPage41;}}
        [DataSourceProperty] public string DutyLeftPage {get{return PageText(left41,Pages41(offices41.Count,Left41));}}
        [DataSourceProperty] public string DutyRightPage {get{return PageText(right41,Pages41(amount41,PerPage41));}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> DutyPosts {get{return dutyPosts;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> DutyPeople {get{return dutyPeople;}}
        [DataSourceProperty] public string DutyCamp {get{return camp41==null?"尚未立营":Clip(camp41.Name,8);}}
        [DataSourceProperty] public string DutyBack {get{return fromCamp41?"返回部曲":"返回军府";}}
        [DataSourceProperty] public string DutyStatus {get{return Clip(message41,51);}}
        [DataSourceProperty] public string DutySummary
        {
            get
            {
                if(camp41==null)return "先建营，再选择成员";
                int n=roster41==null?0:roster41.Seats.Count;
                int open=roster41==null?0:roster41.Posts.Values.Count(o=>o.Chief==0);
                return "已编 "+n+" 人     待编 "+pending41.Count+" 人     军士空缺 "+open+" 职";
            }
        }
        [DataSourceProperty] public string DutyAutoLabel {get{return pending41.Count>0?"一键编伍":"一键补任";}}
        [DataSourceProperty] public bool DutyCanAuto {get{return pending41.Count>0 ||
            (roster41!=null && roster41.Posts.Values.Any(x=>x.Chief==0));}}
        [DataSourceProperty] public string DutyPostName {get{return key41==Main41?"主将":key41==Deputy41?"副将":key41<0?"":OfficeName40(key41);}}
        private Command40.Office Post41 {get{Command40.Office o;return key41>=0 && roster41!=null &&
            roster41.Posts.TryGetValue(key41,out o)?o:null;}}
        private int Chief41 {get{return Post41==null?0:Post41.Chief;}}
        private string GeneralId41 {get{return camp41==null?"":key41==Main41?camp41.ChiefId:camp41.DeputyId;}}
        private string GeneralName41 {get{return camp41==null?"":key41==Main41?camp41.ChiefName:camp41.DeputyName;}}
        [DataSourceProperty] public bool DutyHasChief {get{return DutyManage && (DutyGeneral?GeneralId41!="":Chief41!=0);}}
        [DataSourceProperty] public bool DutyNeedsChief {get{return DutyManage && !DutyHasChief;}}
        [DataSourceProperty] public string DutyIncumbent {get{return !DutyHasChief?"待任":Clip(DutyGeneral?GeneralName41:book.All[Chief41-1].Name,9);}}
        [DataSourceProperty] public string DutySeal {get{return DutyMilitary?Command40.Kind[key41%4]:"将";}}
        [DataSourceProperty] public string DutyDescription
        {
            get
            {
                if(!DutyManage)return "";
                if(DutyGeneral)return "主角与家族同伴可任职，不改变所在部队";
                return "所部 "+members41.Count+" 人    同队部属生命上限 +"+Math.Min(3,key41%4+1);
            }
        }
        [DataSourceProperty] public string DutyCurrentInfo
        {
            get
            {
                if(!DutyManage)return "";
                if(DutyGeneral)return DutyHasChief?"一人只任一个营中将职":"请从下方人选中任命";
                if(Chief41==0)return Post41!=null && Post41.Former>0?"前任  "+Clip(book.All[Post41.Former-1].Name,8):"可直接任命下方人选";
                var p=book.All[Chief41-1];
                if(p.Wounded)return Post41.Acting==0?"养伤中，暂无代理":"养伤中    "+Clip(book.All[Post41.Acting-1].Name,8)+" 代理";
                CommandScore40 score;
                return p.Number+"   "+Clip(p.Unit,9)+(book.CommandScores40.TryGetValue(p.No,out score)?"    领兵 "+score.Battles+" 战":"");
            }
        }
        [DataSourceProperty] public string DutyCount {get{return "候选   "+amount41+" 人";}}
        [DataSourceProperty] public string DutyEmptyText {get{return query41.Length!=0?"已定位此职。点「清空」查看其他人选。":
            DutyGeneral?"暂无可任命的主角或家族同伴。":"所部暂无其他人选。";}}
        [DataSourceProperty] public string DutyMissingText {get{return camp41==null?"先建一营，再选将任职":
            query41.Length>0?"没有匹配的军职或将士":empty41?"当前没有空缺":level41>=0 && level41<4?
            "满 "+Command40.Width[level41]+" 人可设"+Command40.Rank[level41]:"尚无可任命的军职";}}
        [DataSourceProperty] public string DutySearch
        {
            get{return query41;}
            set
            {
                if(!DutyDesk || query41==(value??""))return;
                query41=value??"";right41=left41=0;
                RefreshDuty41(true);
            }
        }
        private int PerPage41 {get{return DutyPlan?PlanRows41:Right41;}}
        private static int Pages41(int n,int size){return Math.Max(1,(n+size-1)/size);}
        private void ShowCommand40(Person person){OpenDuty41(book.CorpsOf(person)??book.Corps.FirstOrDefault(),person,false);}
        private void OpenCampDuty()
        {
            if(camp27==null || !AtCamp || !CanBrowseArchive)return;
            var camp=camp27;var person=subject27;
            savedCampQuery41=archiveQuery;
            CloseArchive27();StartHall41(person);
            if(!book.Lock40)OpenDuty41(camp,person,true);
        }
        private void OpenDuty41(CorpsUnit camp,Person person,bool fromCamp)
        {
            if(book.Lock40 || !HallBrowse)return;
            focus41=person;fromCamp41=fromCamp;
            SetCamp41(camp);
            hallStack.Add(new HallPage{Title="军职任免",Info="",Duty=true,Build=()=>RefreshDuty41(false)});
            Rebuild40("");
        }
        private void SetCamp41(CorpsUnit camp)
        {
            heroFilter41=0;camp41=camp;proposal41=null;undo41=null;level41=-1;empty41=false;
            key41=None41;left41=right41=0;query41="";
            message41="点军士姓名可看军籍。点任命或改任即生效，可撤销。";
            ReadCamp41();
            if(camp==null)return;
            if(roster41==null || roster41.Seats.Count==0 || (focus41!=null && pending41.Contains(focus41)))
                key41=pending41.Count>0?Start41:Main41;
            else if(focus41!=null && book.Assigned40(roster41,focus41))
            {
                int seat=roster41.Seats[focus41.No].Slot;
                var keys=Enumerable.Range(0,4).Select(i=>Command40.Key(seat,i)).Where(roster41.Posts.ContainsKey).ToList();
                key41=keys.OrderByDescending(x=>roster41.Posts[x].Chief==focus41.No).ThenBy(x=>x%4).DefaultIfEmpty(None41).First();
            }
            else if(focus41!=null && focus41.HeroId!="")
            {
                if(camp.ChiefId==focus41.HeroId)key41=Main41;
                else if(camp.DeputyId==focus41.HeroId)key41=Deputy41;
            }
        }
        private void ReadCamp41()
        {
            roster41=null;
            if(camp41!=null)book.Commands40.TryGetValue(camp41,out roster41);
            pending41=camp41==null?new List<Person>():book.Pending40(camp41);
            heroes41.Clear();
            try
            {
                if(camp41!=null)heroes41.AddRange(OfficerSource().Where(x=>!String.IsNullOrEmpty(x.Key)&&!String.IsNullOrEmpty(x.Value))
                   .GroupBy(x=>x.Key).Select(x=>x.First()));
            }
            catch(Exception e){Debug.Print("[YiGuMuster] General list: "+e.Message);}
        }
        private void RefreshDuty41(bool locate)
        {
            if(!DutyOpen)return;
            if(!DutyPlan)
            {
                offices41.Clear();
                if(camp41!=null)
                {
                    if(level41<0 && !empty41 && pending41.Count>0 && query41.Length==0)offices41.Add(Start41);
                    if(roster41!=null && level41!=4)
                    {
                        foreach(int value in roster41.Posts.Keys.OrderBy(x=>x%4).ThenBy(x=>x))
                        {
                            var o=roster41.Posts[value];
                            if((level41>=0 && level41!=value%4) || (empty41 && o.Chief!=0))continue;
                            if(query41.Length!=0 && !Contains(OfficeName40(value),query41) &&
                                !book.Group40(roster41,value).Any(PersonMatch41))continue;
                            offices41.Add(value);
                        }
                    }
                    if(level41==-1 || level41==4)
                    {
                        foreach(int value in new[]{Main41,Deputy41})
                        {
                            string name=value==Main41?camp41.ChiefName:camp41.DeputyName;
                            if(empty41 && name!="")continue;
                            if(query41.Length==0 || Contains((value==Main41?"主将":"副将")+name,query41) ||
                                heroes41.Any(x=>Contains(x.Value,query41)))offices41.Add(value);
                        }
                    }
                }
                if(!offices41.Contains(key41))key41=offices41.Count==0?None41:offices41.First();
                if(locate || !offices41.Skip(left41*Left41).Take(Left41).Contains(key41))
                    left41=Math.Max(0,offices41.IndexOf(key41))/Left41;
                FillLeft41();
            }
            FillRight41();
            PaintDuty41();
        }
        private bool PersonMatch41(Person p)
        {
            var q=query41.Trim();
            int id;
            if(q.StartsWith("#"))return Int32.TryParse(q.Substring(1),out id) && p.No==id;
            return q=="" || Contains(p.Name,q) || Contains(p.Number,q) || Contains(p.Unit,q) || Contains(p.DisplayTitle,q);
        }
        private void FillLeft41()
        {
            dutyPosts.Clear();
            foreach(int value in offices41.Skip(left41*Left41).Take(Left41))
            {
                int k=value;
                string title,rank,mark,name,info;
                if(k==Start41)
                {
                    title="待编伍";rank="新兵";mark="编";name=pending41.Count+" 人";info="待编";
                }
                else if(k<0)
                {
                    title=k==Main41?"主将":"副将";rank="将领";mark="将";name=k==Main41?camp41.ChiefName:camp41.DeputyName;
                    info=name==""?"空缺":"在任";
                }
                else
                {
                    var office=roster41.Posts[k];
                    title=Command40.Label(k);rank=Command40.Rank[k%4];mark=Command40.Kind[k%4];
                    name=office.Chief==0?"":book.All[office.Chief-1].Name;
                    info=office.Chief==0?"空缺":office.Acting>0?"代理":book.All[office.Chief-1].Wounded?"养伤":"在任";
                }
                dutyPosts.Add(new RosterChoiceVM(k.ToString(),title,key41==k,row=>{
                    if(!DutyDesk || !dutyPosts.Contains(row))return;
                    key41=k;right41=0;RefreshDuty41(false);
                },name==""?"待任":Clip(name,8),"",mark,info,rank){DutyVacant=name==""});
            }
        }
        private void PaintDuty41()
        {
            Notify("DutyEvery","DutyFamily","DutyRaised","DutyOpen","DutyDesk","DutyManage","DutyMissing","DutyIntro","DutyMilitary","DutyGeneral","DutyPlan",
                "DutyAll","DutyFiles","DutyTens","DutyFifties","DutyHundreds","DutyGenerals","DutyVacancies","DutyHasChief",
                "DutyNeedsChief","DutyCamp","DutyBack","DutyStatus","DutySummary","DutyPostName","DutyIncumbent",
                "DutySeal","DutyDescription","DutyCurrentInfo","DutyCount","DutyAutoLabel","DutyCanAuto","DutyEmptyText",
                "DutyMissingText","DutyNoPosts","DutyLeftPrevious","DutyLeftNext","DutyLeftPage","DutyRightPrevious",
                "DutyRightNext","DutyRightPage","DutyMorePosts","DutyMorePeople","DutyNoApplicants","DutyUndo","DutySearch",
                "DutyCampSet","DutyNoCamp","DutyCanSwitch","DutySingle","DutyPlanTitle","DutyRecruits","DutyRecommend",
                "DutyPlanInfo","DutyOnly","DutyConfirm","DutyShowList","DutyProposed","DutySoldiers","DutyPlanEmpty",
                "DutyStartInfo","DutyPlanReady");
        }
    }
}
