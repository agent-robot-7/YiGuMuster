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

    public sealed class RosterChoiceVM:ViewModel
    {
        private readonly Action<RosterChoiceVM> select;
        private bool active;
        internal readonly string Key;
        internal readonly Person Person;
        [DataSourceProperty] public string Title {get; private set;}
        [DataSourceProperty] public string Subtitle {get; private set;}
        [DataSourceProperty] public string Mark {get; private set;}
        [DataSourceProperty] public string PortraitId {get; private set;}
        [DataSourceProperty] public bool HasPortrait {get{return PortraitId.Length!=0;}}
        [DataSourceProperty] public bool HasMark {get{return !HasPortrait;}}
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
            Key=key;Title=label;active=selected;select=action;Subtitle=sub;PortraitId=image;
            Mark=mark;Status=state;Count=count;Person=person;
        }
        public void ExecuteChoose() {select(this);}
    }

    public sealed class SoldierCardVM:ViewModel
    {
        private readonly List<string> entries=new List<string>();
        private int page;
        internal const int Lines=3;
        internal readonly Person Person;
        [DataSourceProperty] public string Name {get;private set;}
        [DataSourceProperty] public string Stamp {get;private set;}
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
        [DataSourceProperty] public string Estimates {get;private set;}
        [DataSourceProperty] public string Bio {get;private set;}
        [DataSourceProperty] public string Entry1 {get{return Entry(0);}}
        [DataSourceProperty] public string Entry2 {get{return Entry(1);}}
        [DataSourceProperty] public string Entry3 {get{return Entry(2);}}
        [DataSourceProperty] public bool CanOlder {get{return (page+1)*Lines<entries.Count;}}
        [DataSourceProperty] public bool CanNewer {get{return page>0;}}
        [DataSourceProperty] public string HistoryPage {get{return (page+1)+" / "+Math.Max(1,(entries.Count+Lines-1)/Lines);}}
        [DataSourceProperty] public string HistoryTitle {get{return Person==null?"行伍履历":"战历 "+Person.Battles+" 场";}}
        private string Entry(int i)
        {
            int index=page*Lines+i;
            return index<entries.Count?entries[index]:"";
        }
        // Keep the card compact. The original date, source and troop name
        // remain unabridged in the first history entry and the export.
        private static string Fit(string text,int width)
        {
            text=text.Replace('\n',' ').Replace('\r',' ');
            int used=0,cut=0;
            for(int i=0;i<text.Length;i++)
            {
                used+=text[i]<128 ? 1 : 2;
                if(used>width*2) return text.Substring(0,cut)+"…";
                if(used<=width*2-2 && !Char.IsHighSurrogate(text[i])) cut=i+1;
            }
            return text;
        }
        internal SoldierCardVM(Person p,string portrait,int day)
        {
            Person=p; PortraitId=portrait;
            Name=Stamp=Number=Unit=Region=Admission=Joined=Days=Kills=Estimates=Bio="";
            if(p==null) return;
            Name=p.Name;Stamp=p.Name.Substring(0,1);
            Number="军籍 "+p.Number+"     "+RosterVM.StateOf(p);
            Unit=p.Unit;Region="籍贯  "+p.Origin+"（虚构）";
            Admission=Fit(p.Joined+" 入册 · 初录为"+p.Initial,38);
            bool granted=p.Exit==Commission.Granted;
            Joined=Fit("入伍来源  "+(String.IsNullOrWhiteSpace(p.Source)?"未记录":p.Source),granted?29:56);
            if(granted)
            {
                Unit="原 "+p.Unit;
                Joined+="\n"+Fit(p.Service,29);
            }
            Days=p.Days(day).ToString();Kills=p.Kills.ToString();Estimates=p.EstimatedKills.ToString();
            Bio=p.Bio;
            for(int i=p.History.Count-1;i>=0;i--)
            {
                string record=p.History[i].Replace('\n',' ').Replace('\r',' ');
                // Each record has room for two lines. Preserve long modded place names.
                for(int offset=0;offset<record.Length;offset+=44)
                    entries.Add(record.Substring(offset,Math.Min(44,record.Length-offset)));
            }
            if(entries.Count==0) entries.Add("尚无履历");
        }
        private void Change(int delta)
        {
            page+=delta;
            foreach(string name in new[]{"Entry1","Entry2","Entry3","CanOlder","CanNewer","HistoryPage"})
                OnPropertyChanged(name);
        }
        public void ExecuteNewer(){ if(CanNewer) Change(-1); }
        public void ExecuteOlder(){ if(CanOlder) Change(1); }
    }
}
