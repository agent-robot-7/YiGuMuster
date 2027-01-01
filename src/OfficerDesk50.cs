using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterChoiceVM
    {
        internal int Dye50=-1;
        [DataSourceProperty] public bool Cloth50 {get{return Dye50>0;}}
        [DataSourceProperty] public bool Pennant50 {get;internal set;}
        [DataSourceProperty] public bool Hanging50 {get;internal set;}
        [DataSourceProperty] public bool SkillMark50 {get;internal set;}
        [DataSourceProperty] public bool PlainHeading50 {get{return !SkillMark50;}}
        [DataSourceProperty] public string StudyProgress50 {get;internal set;}
        [DataSourceProperty] public bool NormalStamp50 {get{return !Pennant50 && !SkillMark50 && Dye50<=0 && HasMark;}}
        [DataSourceProperty] public bool Marked50 {get{return !String.IsNullOrEmpty(Mark);}}
        [DataSourceProperty] public bool ColourOne50 {get{return Dye50==1;}}
        [DataSourceProperty] public bool ColourTwo50 {get{return Dye50==2;}}
        [DataSourceProperty] public bool ColourThree50 {get{return Dye50==3;}}
        [DataSourceProperty] public bool ColourFour50 {get{return Dye50==4;}}
        [DataSourceProperty] public bool ColourFive50 {get{return Dye50==5;}}
    }
    // One transient page per drill order, roster or standard. Back restores the
    // actual previous page, including its active tab, query and scroll position.
    public sealed partial class RosterVM
    {
        private sealed class Leaf50
        {
            internal Action Build;
            internal int Tab,Page;
            internal string Search="";
        }
        private readonly List<Leaf50> trail50=new List<Leaf50>();
        private readonly List<RosterChoiceVM> entries50=new List<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> rows50=new MBBindingList<RosterChoiceVM>(),
            tabs50=new MBBindingList<RosterChoiceVM>(),talents50=new MBBindingList<RosterChoiceVM>(),
            top50=new MBBindingList<RosterChoiceVM>(),bottom50=new MBBindingList<RosterChoiceVM>();
        private Leaf50 leaf50 {get{return trail50.LastOrDefault();}}
        private Action first50,second50,third50;
        private Action<string> confirm50;
        private bool submitting50;
        private const int Lines50=6;
        private string answer50="";
        private int pages50;
        [DataSourceProperty] public bool Under50 {get{return trail50.Count==0;}}
        [DataSourceProperty] public bool Desk50 {get{return !Under50 && !PickOpen;}}
        [DataSourceProperty] public bool DeskList50 {get{return Desk50 && !Order50 && !Ask50;}}
        [DataSourceProperty] public bool Order50 {get;private set;}
        [DataSourceProperty] public bool Ask50 {get{return confirm50!=null;}}
        [DataSourceProperty] public bool Write50 {get;private set;}
        [DataSourceProperty] public bool Seek50 {get{return DeskList50 && entries50.Count>Lines50;}}
        [DataSourceProperty] public bool OfficerPortrait50 {get{return !String.IsNullOrEmpty(Image50);}}
        [DataSourceProperty] public bool OfficerSeal50 {get{return !OfficerPortrait50;}}
        [DataSourceProperty] public bool CampFlank50 {get;private set;}
        [DataSourceProperty] public bool BattleFlank50 {get;private set;}
        [DataSourceProperty] public bool PersonalSeal50 {get{return OfficerSeal50 && !CampFlank50 && !BattleFlank50;}}
        [DataSourceProperty] public bool HasTraits50 {get{return talents50.Count>0;}}
        [DataSourceProperty] public bool NoTraits50 {get{return !HasTraits50;}}
        [DataSourceProperty] public bool First50 {get{return DeskList50 && first50!=null;}}
        [DataSourceProperty] public bool Second50 {get{return DeskList50 && second50!=null;}}
        [DataSourceProperty] public bool Third50 {get{return DeskList50 && third50!=null;}}
        [DataSourceProperty] public string MainAction50 {get;private set;}
        [DataSourceProperty] public string SideAction50 {get;private set;}
        [DataSourceProperty] public string OtherAction50 {get;private set;}
        [DataSourceProperty] public string Image50 {get;private set;}
        [DataSourceProperty] public string Stamp50 {get;private set;}
        [DataSourceProperty] public string BannerText50 {get;private set;}
        [DataSourceProperty] public string Name50 {get;private set;}
        [DataSourceProperty] public string Caption50 {get;private set;}
        [DataSourceProperty] public string Distinction50 {get;private set;}
        [DataSourceProperty] public string Explanation50 {get;private set;}
        [DataSourceProperty] public string Aside50 {get;private set;}
        [DataSourceProperty] public string Memo50 {get;private set;}
        [DataSourceProperty] public string Head50 {get;private set;}
        [DataSourceProperty] public string Subhead50 {get;private set;}
        [DataSourceProperty] public string Message50 {get;private set;}
        [DataSourceProperty] public string Suggestion50 {get;private set;}
        [DataSourceProperty] public string Prompt50 {get;private set;}
        [DataSourceProperty] public string SubmitLabel50 {get;private set;}
        [DataSourceProperty] public string Foot50 {get;private set;}
        [DataSourceProperty] public string Previous50 {get{return trail50.Count>1?"返回上页":DutyOpen?"返回任免":GeneralOpen42?"返回将录":ArchiveOpen?"返回营册":HallOpen?"返回上页":Brief?"返回军报":"返回军籍";}}
        [DataSourceProperty] public string Input50
        {
            get{return answer50;}
            set{if(Write50)answer50=value??"";}
        }
        [DataSourceProperty] public string Search50
        {
            get{return leaf50==null?"":leaf50.Search;}
            set
            {
                if(!Seek50 || leaf50.Search==(value??""))return;
                leaf50.Search=value??"";leaf50.Page=0;
                Populate50();
            }
        }
        [DataSourceProperty] public bool Empty50 {get{return DeskList50 && rows50.Count==0;}}
        [DataSourceProperty] public string EmptyHint50 {get;private set;}
        [DataSourceProperty] public bool More50 {get{return pages50>1;}}
        [DataSourceProperty] public bool Next50 {get{return leaf50!=null && leaf50.Page+1<pages50;}}
        [DataSourceProperty] public bool Prev50 {get{return leaf50!=null && leaf50.Page>0;}}
        [DataSourceProperty] public string Counter50 {get{return leaf50==null?"":(leaf50.Page+1)+" / "+pages50;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Entries50 {get{return rows50;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Sections50 {get{return tabs50;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Talents50 {get{return talents50;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> FirstFour50 {get{return top50;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> LastFour50 {get{return bottom50;}}

        private void Paint50()
        {
            Notify("Inbox53","Leaf53","StandardPage53","SealText53","MessageBody53","Instruction53","Return53","Signed53",
                "LetterHead53","LetterDate53","Garrison53","Enemy53","Supplies53","RecordLink53",
                "FirstMetric53","SecondMetric53","ThirdMetric53","ShowCommand54","CommandLabel54");
            RefreshOrder51();
            Notify("Under50","Desk50","DeskList50","Order50","Ask50","Write50","Seek50","OfficerPortrait50","OfficerSeal50",
                "CampFlank50","BattleFlank50","PersonalSeal50","HasTraits50","NoTraits50","First50","Second50","Third50","MainAction50","SideAction50","OtherAction50",
                "Image50","Stamp50","BannerText50","Name50","Caption50","Distinction50","Explanation50","Aside50","Memo50",
                "Head50","Subhead50","Message50","Suggestion50","Prompt50","SubmitLabel50","Foot50","Previous50",
                "Input50","Search50","Empty50","EmptyHint50","More50","Next50","Prev50","Counter50");
        }
        private void Populate50()
        {
            var page=leaf50;
            if(page==null)return;
            string term=page.Search.Trim().TrimStart('#');
            var all=entries50.Where(x=>term=="" || Contains(x.Key,term)).ToList();
            pages50=Math.Max(1,(all.Count+Lines50-1)/Lines50);
            page.Page=Math.Max(0,Math.Min(page.Page,pages50-1));
            rows50.Clear();
            foreach(var row in all.Skip(page.Page*Lines50).Take(Lines50))rows50.Add(row);
            if(term!="" && all.Count==0)EmptyHint50="未寻得此项，清空搜索可看全部。";
            Notify("Empty50","EmptyHint50","More50","Next50","Prev50","Counter50");
        }
        private void Build50(string tip="")
        {
            var page=leaf50;
            rank51=-1;issue51=null;Chosen51=Issue51="";
            pageLetter53=null;
            command54=null;CommandLabel54="";
            fieldChoices51.Clear();commandChoices51.Clear();
            first50=second50=third50=null;confirm50=null;answer50="";
            CampFlank50=BattleFlank50=Order50=Write50=false;rows50.Clear();entries50.Clear();tabs50.Clear();
            talents50.Clear();top50.Clear();bottom50.Clear();
            MainAction50=SideAction50=OtherAction50=Image50=Stamp50=BannerText50=Name50=Caption50=Distinction50=
                Explanation50=Aside50=Memo50=Head50=Subhead50=Suggestion50=Prompt50=SubmitLabel50=Foot50="";
            EmptyHint50="暂时没有记录。";Message50=tip??"";
            if(page!=null)
            {
                try{page.Build();if(entries50.Count<=Lines50)page.Search="";Populate50();}
                catch(Exception e){Message50="未能打开本页，请返回核对。";Debug.Print("[YiGuMuster] Officer page: "+e);}
            }
            Paint50();
        }
        private void Push50(Action render,int tab=0)
        {
            if(book.Lock40 || PickOpen){Tip("军籍封存，请读取上次完整存档。");return;}
            RosterHint42.HideActive();
            if(trail50.Count>=16)trail50.RemoveAt(1);
            trail50.Add(new Leaf50{Build=render,Tab=tab});Build50();
        }
        private void Pop50(string tip="")
        {
            if(trail50.Count==0)return;
            trail50.RemoveAt(trail50.Count-1);
            Build50(tip);
        }
        private void CloseRoll50()
        {
            trail50.Clear();Build50();
        }
        public void ExecutePrior50()
        {
            if(!Desk50 || submitting50)return;
            if(Ask50){Build50();return;}
            bool cancelled=Order50;
            Pop50();
            if(cancelled && Under50)
            {
                if(DutyOpen)RefreshDuty41(false);
                else if(HallBrowse)Rebuild40("");
            }
        }
        public void ExecuteForward50(){if(DeskList50 && Next50){leaf50.Page++;Populate50();}}
        public void ExecuteBackward50(){if(DeskList50 && Prev50){leaf50.Page--;Populate50();}}
        public void ExecuteClear50(){Search50="";Notify("Search50");}
        public void ExecuteFirst50(){if(First50)Run50(first50);}
        public void ExecuteSecond50(){if(Second50)Run50(second50);}
        public void ExecuteThird50(){if(Third50)Run50(third50);}
        private void Run50(Action action)
        {
            if(!Desk50 || book.Lock40 || action==null || submitting50)return;
            submitting50=true;
            try{action();}
            catch(Exception e){Message50="操作未完成，请核对军籍。";Notify("Message50");Debug.Print("[YiGuMuster] Order: "+e);}
            finally{submitting50=false;}
        }
        private void Question50(string label,string question,Action<string> yes,bool edit=false)
        {
            Prompt50=question;SubmitLabel50=label;answer50="";Write50=edit;confirm50=yes;Message50="";Paint50();
        }
        public void ExecuteStamp50()
        {
            if(!Desk50 || !Ask50)return;
            var go=confirm50;string text=answer50.Trim();
            if(Write50 && (text.Length==0 || text.Length>8 || !AllowedText(text)))
            {Message50="请写一至八字，去掉特殊标记和换行。";Notify("Message50");return;}
            Run50(()=>{confirm50=null;go(text);});
        }
        private void Actions50(string primary,Action run,string other="",Action second=null,string third="",Action last=null)
        {
            MainAction50=primary;first50=run;SideAction50=other;second50=second;OtherAction50=third;third50=last;
        }
        private int Tabs50(params string[] names)
        {
            var page=leaf50;
            page.Tab=Math.Min(names.Length-1,page.Tab);
            for(int j=0;j<names.Length;j++)
            {
                int index=j;
                tabs50.Add(new RosterChoiceVM(j.ToString(),names[j],j==page.Tab,x=>{
                    if(!DeskList50 || page!=leaf50 || !tabs50.Contains(x))return;
                    page.Tab=index;page.Page=0;page.Search="";Build50();
                }));
            }
            return page.Tab;
        }
        private void Entry50(string title,string sub,string status="",string action="",Action choose=null,Person p=null,
            string mark="",string image="")
        {
            var page=leaf50;
            if(p!=null && image=="")image=art.Portrait(p.Kind,p.No)??"";
            if(mark=="")mark=Initial41(title);
            var row=new RosterChoiceVM(title+" "+sub+" "+status+" "+action+(p==null?"":" "+p.Number+" "+p.Unit),
                Clip(title,12),choose!=null,x=>{
                    if(leaf50==page && DeskList50 && rows50.Contains(x))Run50(choose);
                },Clip(sub,29),image,Clip(mark,2),Clip(status,26),Clip(action,7),p);
            entries50.Add(row);
        }
        private void Flank50(string banner,string name,string line,string spec,string image,string mark)
        {
            BannerText50=banner;Name50=Clip(name,10);Caption50=Clip(line,21);Distinction50=Clip(spec,18);
            Image50=image??"";Stamp50=Clip(mark,2);
        }
        private void Measures50(CommandTraits50 t)
        {
            string[] names={"统兵","勇武","治军","练兵","威望"};
            var scores=new[]{t.Lead,t.Valor,t.Order,t.Drill,t.Fame};
            for(int j=0;j<5;j++)talents50.Add(new RosterChoiceVM(j.ToString(),names[j],false,null,count:scores[j].ToString()));
            Explanation50=t.Style;
        }
        private void OpenCard50(Person p)
        {
            if(!book.Known40(p))return;
            CloseRoll50();
            if(GeneralOpen42)ExecuteGeneralBack42();
            if(ArchiveOpen){Visit(p);return;}
            if(HallOpen)Leave40();
            if(Brief && rows.ContainsKey(p.No))
            {
                search="";OnPropertyChangedWithValue("","SearchText");scope=0;SortPeople();
                int index=visible.IndexOf(p);
                if(index>=0){soldierPage=index/PageSize;ShowPeople(index%PageSize);return;}
            }
            search="";OnPropertyChangedWithValue("","SearchText");batch=false;SwitchSection(6);FocusListedMember(p);
            Tip("已定位军籍 "+p.Number+"  ·  "+p.Name);
        }
    }
}
