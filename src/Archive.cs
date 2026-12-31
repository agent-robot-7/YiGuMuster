using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // A separate sheet keeps the original section, current soldier and search
    // intact. Only explicit "查看军籍" changes the underlying roster selection.
    public sealed partial class RosterVM
    {
        private int shelf,indexPage,leaf;
        private Person subject27;
        private List<ComradeEntry> friends27;
        private string archiveQuery="",draft="",archiveKey="";
        private List<string> leaves=new List<string>();
        private readonly List<RosterChoiceVM> index27=new List<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> indexView=new MBBindingList<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> commands27=new MBBindingList<RosterChoiceVM>();
        private bool refreshRoster;
        private Action pending27;
        private CorpsUnit camp27;
        private int campTab;
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> ArchiveRows {get{return indexView;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> ArchiveActions {get{return commands27;}}
        [DataSourceProperty] public bool ArchiveOpen {get{return shelf!=0;}}
        [DataSourceProperty] public bool AtFriends {get{return shelf==1;}}
        [DataSourceProperty] public bool AtShrine {get{return shelf==2;}}
        [DataSourceProperty] public bool AtCamp {get{return shelf==3;}}
        [DataSourceProperty] public bool AtAnnals {get{return shelf==4;}}
        [DataSourceProperty] public bool Drafting {get;private set;}
        [DataSourceProperty] public bool CanBrowseArchive {get{return pending27==null;}}
        [DataSourceProperty] public string ArchiveBack {get{return reading!=null?"返回概览":pending27!=null?"取消操作":"返回名册";}}
        [DataSourceProperty] public string ArchiveTitle {get;private set;}
        [DataSourceProperty] public string ArchiveStamp {get;private set;}
        [DataSourceProperty] public string ArchiveLabel {get;private set;}
        [DataSourceProperty] public string ArchiveHint {get;private set;}
        [DataSourceProperty] public string ArchiveNote {get;private set;}
        [DataSourceProperty] public string ArchiveEmpty {get;private set;}
        [DataSourceProperty] public bool NoIndex {get{return index27.Count==0;}}
        [DataSourceProperty] public string ArchiveText {get{return leaf<leaves.Count?FontText.Visible(leaves[leaf]):"";}}
        [DataSourceProperty] public string IndexCount {get{return "共 "+index27.Count+(AtAnnals?" 页":AtCamp?" 营":" 人");}}
        [DataSourceProperty] public string IndexPage {get{return Page(indexPage,index27.Count);}}
        [DataSourceProperty] public string LeafPage {get{return reading==null?PageText(leaf,leaves.Count):PageText(readPage,reading.Count);}}
        [DataSourceProperty] public bool IndexPaged {get{return index27.Count>PageSize;}}
        [DataSourceProperty] public bool PriorIndex {get{return indexPage>0 && CanBrowseArchive;}}
        [DataSourceProperty] public bool MoreIndex {get{return indexPage<Last(index27.Count) && CanBrowseArchive;}}
        [DataSourceProperty] public bool PriorLeaf {get{return reading==null?leaf>0:readPage>0;}}
        [DataSourceProperty] public bool MoreLeaf {get{return reading==null?leaf+1<leaves.Count:readPage+1<reading.Count;}}
        [DataSourceProperty] public string ArchiveQuery
        {
            get{return FontText.Visible(archiveQuery);}
            set
            {
                if(!ArchiveOpen || !CanBrowseArchive || archiveQuery==(value??"") || ArchiveQuery==value)return;
                SetArchiveQuery(value);
                camp27=null;campTab=0;
                FillArchive();
            }
        }
        [DataSourceProperty] public string ArchiveDraft
        {
            get{return FontText.Visible(draft);}
            set{if(draft!=(value??"") && ArchiveDraft!=value){draft=value??"";OnPropertyChangedWithValue(ArchiveDraft,"ArchiveDraft");}}
        }
        private void SetArchiveQuery(string s)
        {
            archiveQuery=s??"";
            OnPropertyChangedWithValue(ArchiveQuery,"ArchiveQuery");
        }
        private void Info27(string s){ArchiveNote=FontText.Visible(s);Notify("ArchiveNote");}
        private void Paint27()
        {
            Notify("ArchiveOpen","NormalView","CanFriendBack","FriendBackLabel","AtFriends","AtShrine","AtCamp","AtAnnals","Drafting","CanBrowseArchive",
                "ArchiveBack","ArchiveLabel","ArchiveTitle","ArchiveStamp","ArchiveHint","ArchiveEmpty","NoIndex",
                "ArchiveText","IndexCount","IndexPage","LeafPage","PriorIndex","MoreIndex","PriorLeaf","MoreLeaf","IndexPaged");
            PaperNotify();
        }
        private void Action27(string title,Action click)
        {
            var cmd=new RosterChoiceVM(title,Clip(title,11),false,r=>click());
            cmd.Highlight=title.StartsWith("确认") || title=="设为战斗自选队" || title=="新建部曲" && camp27==null;
            cmd.Somber=title.StartsWith("卸任") || title.StartsWith("调离");
            commands27.Add(cmd);
        }
        private void Row27(string key,string label,string info,string mark,string right,Action click,Person person=null)
        {
            bool shortcut=(AtFriends || AtShrine) && person!=null;
            var entry=new RosterChoiceVM(key,Clip(label,shortcut?6:9),false,r=>{
                if(!CanBrowseArchive)return;
                archiveKey=key;
                foreach(var row in indexView)row.Active=row.Key==key;
                click();
            },Clip(info,shortcut?12:15),"",Clip(mark,2),"",Clip(right,shortcut?5:6),person);
            if(shortcut)
                entry.LinkIndex(()=>{if(ArchiveOpen && CanBrowseArchive && indexView.Contains(entry))Visit(person);});
            index27.Add(entry);
        }
        private void ShowIndex27()
        {
            indexPage=Math.Min(indexPage,Last(index27.Count));
            indexView.Clear();
            foreach(var item in index27.Skip(indexPage*PageSize).Take(PageSize))
            {
                if(item.Person!=null)item.PreparePortrait(art.Portrait(item.Person.Kind,item.Person.No));
                item.Active=item.Key==archiveKey;
                indexView.Add(item);
            }
            Paint27();
        }
        private void Display27(string stamp,string caption,List<string> content)
        {
            ResetPaper();
            ArchiveStamp=stamp;ArchiveTitle=Clip(caption,18);
            leaves=content;leaf=0;
            if(leaves.Count==0)leaves.Add("尚无记录。");
            commands27.Clear();
            Paint27();
        }
        private void Leaf27(int value)
        {
            reading=null;readPage=0;
            if(value<0 || value>=leaves.Count)return;
            leaf=value;
            ArrangePage();
            if(AtAnnals){archiveKey=leaf.ToString();indexPage=leaf/PageSize;ShowIndex27();}
            else Paint27();
        }
        public void ExecuteIndexNext(){if(MoreIndex){indexPage++;ShowIndex27();}}
        public void ExecuteIndexPrev(){if(PriorIndex){indexPage--;ShowIndex27();}}
        public void ExecuteLeafNext(){if(!MoreLeaf)return;if(reading!=null){readPage++;Paint27();}else Leaf27(leaf+1);}
        public void ExecuteLeafPrev(){if(!PriorLeaf)return;if(reading!=null){readPage--;Paint27();}else Leaf27(leaf-1);}
        public void ExecuteArchiveClear(){ArchiveQuery="";}
        public void ExecuteArchiveBack()
        {
            if(reading!=null){ExecuteReadSheet();return;}
            if(pending27!=null){RestoreCamp27();return;}
            CloseArchive27();
        }
        private void CloseArchive27()
        {
            shelf=0;pending27=null;Drafting=false;
            ResetPaper();
            commands27.Clear();index27.Clear();indexView.Clear();leaves.Clear();
            Paint27();
            if(refreshRoster)
            {
                refreshRoster=false;
                var p=HaveCard?Card.Person:null;
                if(section==9 || section==12 || (!InBattle && !String.IsNullOrWhiteSpace(search)))
                {
                    RefreshGroups(true);
                    FocusListedMember(p);
                }
                else if(p!=null && !InBattle)ShowPeople(Math.Max(0,visible.IndexOf(p))%PageSize);
                Notify("TeamLabel","BatchLabel","SquadLabel","TeamTools","BatchPicking");
            }
            Notify("OwnCampLabel","HasOwnCamp","OwnUnit","OwnUnitSize","NoOwnCamp","Caption","BookTitle","ListHeader");
        }
        private void BeginArchive(int what,Person focus)
        {
            if(pending27!=null)return;
            shelf=what;subject27=focus;friends27=null;campTab=0;
            camp27=AtCamp && focus!=null?book.CorpsOf(focus):null;
            SetArchiveQuery("");FillArchive();
        }
        public void ExecuteComrades()
        {
            if(PickOpen || !CanBrowseArchive)return;
            BeginArchive(1,HaveCard?Card.Person:null);
            if(subject27==null)PickComrade41();
        }
        private void PickComrade41()
        {
            if(!AtFriends || !CanBrowseArchive || PickOpen || book.All.Count==0)return;
            PickOne41("查阅同袍录",book.All,p=>{
                if(AtFriends && CanBrowseArchive)BeginArchive(1,p);
            },"查看同袍",p=>Book.ComradeStatus(p)+" · 参战 "+p.CombatCount+" 场");
        }
        public void ExecuteShrine(){BeginArchive(2,HaveCard?Card.Person:null);}
        public void ExecuteCorps(){BeginArchive(3,HaveCard?Card.Person:null);}
        public void ExecuteAnnals(){BeginArchive(4,null);}
        private void FillArchive()
        {
            index27.Clear();archiveKey="";indexPage=0;
            ArchiveEmpty=archiveQuery.Trim().Length>0?"没有匹配结果":"尚无记录";
            if(AtFriends)FillFriends();
            else if(AtShrine)FillShrine();
            else if(AtAnnals)FillAnnals();
            else FillCamps();
            int pos=index27.FindIndex(x=>x.Key==archiveKey);
            if(pos>0)indexPage=pos/PageSize;
            ShowIndex27();
        }
        private void Visit(Person p)
        {
            if(p==null || !ArchiveOpen || !CanBrowseArchive || ByNumber(p.No)!=p)return;
            RememberFriendPage();
            CloseArchive27();
            SetArchiveQuery("");
            search="";OnPropertyChangedWithValue("","SearchText");
            batch=false;SwitchSection(6);
            FocusListedMember(p);
            Tip("已定位军籍 "+p.Number+"  ·  "+p.Name);
        }
        private void FillFriends()
        {
            var p=subject27;
            ArchiveLabel=p==null?"同袍":"与"+Clip(p.Name,6)+"共战";
            ArchiveHint="搜同袍姓名、军籍或去向";
            if(p==null)
            {
                bool any=book.All.Count>0;
                Display27("袍","同袍",new List<string>{any?"点「换人查看」，选择要查阅同袍录的将士。":"尚无将士入册。"});
                if(any)Action27("换人查看",PickComrade41);
                Info27(any?"可按兵种、姓名或军籍查找。":"");return;
            }
            if(friends27==null)friends27=book.Comrades(p);
            foreach(var mate in friends27)
            {
                var other=mate.Person;
                string q=archiveQuery.Trim();
                if(q.Length>0 && !Matches(other,q) && !Contains(mate.Status,q))continue;
                Row27(other.Number,other.Name,other.Number+"  "+mate.Status,other.Name.Substring(0,1),mate.Count+" 场",
                    ()=>FriendDetail(other),other);
            }
            FriendDetail(null);
        }
        private void FriendDetail(Person other)
        {
            var p=subject27;
            if(other==null)
            {
                Sheets("袍",book.FellowSheets(p,friends27),p);
                Action27("同袍去向",()=>Leaf27(0));
                if(friends27.Count!=0)Action27("共战名次",()=>Leaf27(1));
                int cohortStart=1+(friends27.Count+3)/4;
                if(cohortStart<leaves.Count)Action27("同日入伍",()=>Leaf27(cohortStart));
                Action27("查看本人军籍",()=>Visit(p));
            }
            else
            {
                Sheets("战",book.PairSheets(p,other),other);
                Action27("返回同袍总览",()=>{archiveKey="";FriendDetail(null);ShowIndex27();});
                Action27("查看战友军籍",()=>Visit(other));
                Action27("查看战友的同袍",()=>BeginArchive(1,other));
            }
            var target=other??p;
            Action27("换人查看",PickComrade41);
            if(Book.IsMartyr(target))Action27("前往英烈祠",()=>BeginArchive(2,target));
            if(book.CorpsOf(target)!=null)Action27("查看所属部曲",()=>BeginArchive(3,target));
            Info27("点左侧姓名对照两人战绩。\n点「军籍」或卷中姓名查看本人。");
        }
        private void FillShrine()
        {
            ArchiveLabel="英烈名录";ArchiveHint="搜英名、战役、击杀者";
            var fallen=book.Fallen(archiveQuery.Trim());
            foreach(var p in fallen)
                Row27(p.Number,p.Name,p.Number+"  "+p.Unit,p.Name.Substring(0,1),p.DisplayTitle.Length>0?p.DisplayTitle:p.CombatCount+" 战",
                    ()=>Memorial(p),p);
            if(archiveQuery.Length==0 && subject27!=null && fallen.Contains(subject27))
            {archiveKey=subject27.Number;Memorial(subject27);}
            else ShrineOverview();
        }
        private void ShrineOverview()
        {
            archiveKey="";
            Sheets("祠",book.ShrineSheets(index27.Select(x=>x.Person).ToList()));
            Info27("仅收录阵亡将士。离队、失联与非战死者不列入。");
            if(index27.Count!=0)Action27("瞻仰首位英烈",()=>index27[0].ExecuteChoose());
            ShowIndex27();
        }
        private void Memorial(Person p)
        {
            Sheets("祭",book.TributeSheets(p),p);
            Action27("英烈祠总览",ShrineOverview);
            Action27("查看军籍",()=>Visit(p));
            Action27("追寻同袍",()=>BeginArchive(1,p));
            Info27("在军籍中追赠称号，\n用「备注」留下碑文。");
        }
        private void FillAnnals()
        {
            ArchiveLabel="编年目录";ArchiveHint="搜年份、地名或军职";
            int[] totals;
            var filters=new[]{"全部","军职","入仕","城池","结义","婚姻","同伴","册封","亲历","初胜"};
            Sheets("史",book.ChronicleSheets(Clip(owner,6),archiveQuery.Trim(),filters,out totals));
            for(int i=0;i<leaves.Count;i++)
            {
                int pageNo=i;
                var lines=ledger[i].Lines;
                if(lines.Count==0)continue;
                Row27(i.ToString(),lines[0].Label,lines.Count==1?lines[0].Body:"至 "+lines[lines.Count-1].Label,"卷",(i+1).ToString(),()=>Leaf27(pageNo));
            }
            archiveKey="0";
            for(int i=0;i<filters.Length;i++)
            {
                string term=filters[i],q=i==0?"":term;
                commands27.Add(new RosterChoiceVM(term,term,archiveQuery.Trim()==q,r=>{SetArchiveQuery(q);FillArchive();},
                    count:totals[i].ToString()));
            }
            Info27("可用空格组合搜索。\n例如「初胜 袁绍」。");
        }
    }
}
