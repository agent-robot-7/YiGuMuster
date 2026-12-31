using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace YiGuMuster
{
    // No new face or equipment objects are attached to a campaign soldier.
    // Only the image code is cached, and only while the ledger is open.
    internal sealed class RosterArt
    {
        readonly Dictionary<string,string> cache=new Dictionary<string,string>();
        readonly int seed;
        readonly Func<string,int,string> resolve;
        internal RosterArt(int campaignSeed,Func<string,int,string> resolver)
        {
            seed=campaignSeed; resolve=resolver;
        }
        internal static int Face(int seed,int number)
        {
            return number==0?-1:unchecked((seed*397)^number)&Int32.MaxValue;
        }
        internal string Portrait(string kind,int number)
        {
            if(String.IsNullOrEmpty(kind)) return "";
            string key=kind+"#"+number;
            string result;
            if(cache.TryGetValue(key,out result)) return result;
            int face=Face(seed,number);
            try { result=resolve(kind,face)??""; }
            catch(Exception e) { result="";Debug.Print("[YiGuMuster] Portrait "+kind+": "+e.Message); }
            if(cache.Count>=384) cache.Clear();
            return cache[key]=result;
        }
        internal static string Render(string kind,int face)
        {
            CharacterObject t=CharacterObject.Find(kind);
            if(t==null || t.IsHero) return "";
            var eq=t.FirstBattleEquipment;
            if(eq==null) return "";
            var culture=t.Culture;
            var code=CharacterCode.CreateFrom(eq.CalculateEquipmentCode(),t.GetBodyProperties(eq,face),
                    t.IsFemale,false,culture==null?0xFFFFFFFFu:culture.Color,
                    culture==null?0xFFFFFFFFu:culture.Color2,t.DefaultFormationClass,t.Race);
            return code==null?"":code.Code;
        }
    }

    public sealed partial class RosterChoiceVM:ViewModel
    {
        private readonly Action<RosterChoiceVM> select;
        private bool active;
        internal readonly string Key;
        internal readonly Person Person;
        [DataSourceProperty] public float FatalWidth {get; internal set;}
        [DataSourceProperty] public float InjuryWidth {get; internal set;}
        [DataSourceProperty] public bool Pinned {get{return Person!=null && Person.Favorite;}}
        internal bool? MarkedForRecall;
        [DataSourceProperty] public bool MarchBlocked {get{return !Active;}}
        [DataSourceProperty] public bool SelectedTroop {get{return MarkedForRecall??(Person!=null && !Person.Detached && Person.Squad);}}
        [DataSourceProperty] public int SectionSize {get{return Title.Length<=7?21:Title.Length<=8?19:17;}}
        [DataSourceProperty] public string Title {get; private set;}
        [DataSourceProperty] public string NameLine {get{return Person==null?"":FontText.Visible(Person.Name);}}
        [DataSourceProperty] public string BannerTitle {get{return Person==null?"":FontText.Visible(Person.DisplayTitle);}}
        [DataSourceProperty] public string TitleSeal {get{return String.IsNullOrEmpty(BannerTitle)?"":System.Globalization.StringInfo.GetNextTextElement(BannerTitle);}}
        [DataSourceProperty] public bool HasTitleSeal {get{return TitleSeal.Length>0;}}
        [DataSourceProperty] public string RankLine {get{return Person==null?"":Person.Number+"  "+Subtitle;}}
        [DataSourceProperty] public string Subtitle {get; private set;}
        [DataSourceProperty] public string Mark {get; private set;}
        [DataSourceProperty] public string PortraitId {get; private set;}
        [DataSourceProperty] public bool HasPortrait {get{return PortraitId.Length!=0;}}
        [DataSourceProperty] public bool HasMark {get{return !HasPortrait;}}
        internal void PreparePortrait(string id){PortraitId=id??"";}
        [DataSourceProperty] public string Status {get; private set;}
        [DataSourceProperty] public string Count {get; private set;}
        [DataSourceProperty] public bool Active
        {
            get { return active; }
            set { if(active==value) return;active=value;OnPropertyChangedWithValue(value,"Active"); }
        }
        internal RosterChoiceVM(string key,string label,bool selected,Action<RosterChoiceVM> action,
            string sub="",string image="",string mark="",string state="",string count="",Person person=null)
        {
            Key=key;Title=FontText.Visible(label);active=selected;select=action;Subtitle=FontText.Visible(sub);PortraitId=image;
            Mark=FontText.Visible(mark);Status=FontText.Visible(state);Count=FontText.Visible(count);Person=person;
        }
        public void ExecuteChoose() {if(select!=null)select(this);}
    }

    public sealed partial class SoldierCardVM:ViewModel
    {
        private readonly List<string> entries=new List<string>();
        private int page;
        internal const int Lines=5;
        private const int OpenLines=8;
        private int firstViewed;
        private bool expanded;
        private int PageLines {get{return expanded?OpenLines:Lines;}}
        private int PageStart {get{return page*PageLines;}}
        [DataSourceProperty] public bool ShowLife {get{return !expanded;}}
        [DataSourceProperty] public bool MoreHistory {get{return entries.Count>Lines;}}
        [DataSourceProperty] public string HistorySwitch {get{return expanded?"收起":"展开";}}
        [DataSourceProperty] public float HistoryListHeight {get{return 60f*PageLines;}}
        [DataSourceProperty] public float HistoryHeight {get{return HistoryListHeight+48f;}}
        [DataSourceProperty] public float HistoryTop {get{return 785f-HistoryHeight;}}
        internal readonly Person Person;
        [DataSourceProperty] public string Name {get;private set;}
        [DataSourceProperty] public string Stamp {get;private set;}
        [DataSourceProperty] public string Badge {get{return Person==null || Person.DisplayTitle.Length==0?"尚无称号":FontText.Visible(Person.DisplayTitle);}}
        [DataSourceProperty] public string PortraitId {get;private set;}
        [DataSourceProperty] public bool HasPortrait {get{return PortraitId.Length!=0;}}
        [DataSourceProperty] public bool HasMark {get{return !HasPortrait;}}
        [DataSourceProperty] public string Number {get;private set;}
        [DataSourceProperty] public string Unit {get;private set;}
        [DataSourceProperty] public string Region {get;private set;}
        [DataSourceProperty] public string Admission {get;private set;}
        [DataSourceProperty] public string Joined {get;private set;}
        [DataSourceProperty] public string Days {get;private set;}
        [DataSourceProperty] public string Kills {get;private set;}
        [DataSourceProperty] public string EliteKills {get;private set;}
        [DataSourceProperty] public string Bio {get;private set;}
        [DataSourceProperty] public string Entry1 {get{return Entry(0);}}
        [DataSourceProperty] public string Entry2 {get{return Entry(1);}}
        [DataSourceProperty] public string Entry3 {get{return Entry(2);}}
        [DataSourceProperty] public bool CanOlder {get{return PageStart+PageLines<entries.Count;}}
        [DataSourceProperty] public bool CanNewer {get{return page>0;}}
        [DataSourceProperty] public string HistoryPage {get{return (page+1)+" / "+Math.Max(1,(entries.Count+PageLines-1)/PageLines);}}
        [DataSourceProperty] public string HistoryTitle {get{return Person==null?"行伍履历":"战历 "+Person.Battles+" 场";}}
        private string Entry(int i)
        {
            int index=PageStart+i;
            return index<entries.Count?FontText.Visible(entries[index]):"";
        }
        // Keep the card compact. The original date, source and troop name
        // remain unabridged in the first history entry and the export.
        private static string Fit(string text,int width)
        {
            text=FontText.Visible(text).Replace('\n',' ').Replace('\r',' ');
            int used=0,cut=0;
            for(int i=0;i<text.Length;i++)
            {
                used+=text[i]<128 ? 1 : 2;
                if(used>width*2) return text.Substring(0,cut)+"…";
                if(used<=width*2-2 && !Char.IsHighSurrogate(text[i])) cut=i+1;
            }
            return text;
        }
        internal SoldierCardVM(Person p,string portrait,int day,Book book=null)
        {
            Person=p; PortraitId=portrait??"";
            HistoryRows=new MBBindingList<RosterChoiceVM>();
            PrepareDossier(p);
            Name=Stamp=Number=Unit=Region=Admission=Joined=Days=Kills=EliteKills=Bio="";
            if(p==null) return;
            Name=Fit(p.Name,5);Stamp=p.Name.Substring(0,1);
            Number="军籍 "+p.Number+"     "+FontText.Visible(RosterVM.StateOf(p));
            Unit=Fit(p.Unit,14);Region="籍贯  "+FontText.Visible(p.Origin);
            Admission=Fit(p.Joined+" 入册 · 初录为"+p.Initial,38);
            bool granted=p.Exit==Commission.Granted;
            Joined=Fit("入伍来源  "+(String.IsNullOrWhiteSpace(p.Source)?"未记录":p.Source),granted?29:56);
            if(granted)
            {
                Unit="原 "+p.Unit;
                Joined+="\n"+Fit(p.Service,29);
            }
            Days=p.Days(day).ToString();Kills=p.TotalKills.ToString();EliteKills=p.EliteTotal.ToString();
            Bio=FontText.Visible(p.Bio);
            Summary43=ServiceEntry43.Record(p,book);
            var lastStand=LastStand.Find(p,book);
            for(int i=p.History.Count-1;i>=0;i--)
            {
                if(lastStand!=null && lastStand.Indices.Contains(i))
                {
                    if(i==lastStand.Indices.Max())AddLastStand(lastStand);
                    continue;
                }
                string record=KillText.Clean(p.History[i]);
                if(i==1 && record.StartsWith(p.Joined+" · "+IncidentStory.Marker,StringComparison.Ordinal))
                {
                    int tail=record.LastIndexOf("\n\n",StringComparison.Ordinal);
                    if(tail>=0)record=record.Substring(tail+2);
                }
                record=record.Replace('\n',' ').Replace('\r',' ');
                if(i==0 && record.Length>26 && record.Length<=48)
                {
                    int split=record.IndexOf(" · ",StringComparison.Ordinal);
                    if(split>0 && split<24 && record.Length-split-3<=26)
                        record=record.Substring(0,split)+"\n"+record.Substring(split+3);
                }
                // Each record has room for two lines. Preserve long modded place names.
                string eventRoot=record;
                while(record.Length>50)
                {
                    int cut=record.LastIndexOf(" · ",49,StringComparison.Ordinal);
                    if(cut<23)cut=Char.IsHighSurrogate(record[48])?48:49;
                    entries.Add(record.Substring(0,cut));historyRoots.Add(eventRoot);
                    record=record.Substring(cut).TrimStart(' ','·');
                }
                if(record.Length>0){entries.Add(record);historyRoots.Add(eventRoot);}
            }
            if(entries.Count==0) entries.Add("尚无履历");
            FillHistory();
        }
        private void Change(int delta)
        {
            page+=delta;
            if(delta!=0)firstViewed=PageStart;
            FillHistory();
            foreach(string name in new[]{"Entry1","Entry2","Entry3","CanOlder","CanNewer","HistoryPage"})
                OnPropertyChanged(name);
        }
        // Keep the same entry in view when toggling, even when there is a partial last page.
        public void ExecuteToggleHistory()
        {
            if(!MoreHistory)return;
            expanded=!expanded;
            page=firstViewed/PageLines;
            foreach(string key in new[]{"ShowLife","HistorySwitch","HistoryListHeight","HistoryHeight","HistoryTop"})
                OnPropertyChanged(key);
            Change(0);
        }
        public void ExecuteNewer(){ if(CanNewer) Change(-1); }
        public void ExecuteOlder(){ if(CanOlder) Change(1); }
    }
}
