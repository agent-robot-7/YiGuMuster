using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private readonly MBBindingList<RosterChoiceVM> leaders42=new MBBindingList<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> generalTabs42=new MBBindingList<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> generalRows42=new MBBindingList<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> generalSkills42=new MBBindingList<RosterChoiceVM>();
        private List<General42> generalList42=new List<General42>();
        private General42 selected42;
        private int generalPage42,role42;
        private string generalSearch42="";
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> CampLeaders42 {get{return leaders42;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> GeneralTabs42 {get{return generalTabs42;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> GeneralRows42 {get{return generalRows42;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> GeneralSkills42 {get{return generalSkills42;}}
        [DataSourceProperty] public bool ShowCampLeaders42 {get{return section==12 && rosterCamp!=null;}}
        [DataSourceProperty] public bool GeneralOpen42 {get;private set;}
        [DataSourceProperty] public bool GeneralMissing42 {get{return !GeneralHasCard42;}}
        [DataSourceProperty] public bool GeneralHasCard42 {get{return GeneralOpen42 && selected42!=null;}}
        [DataSourceProperty] public bool GeneralHasImage42 {get{return GeneralHasCard42 && !String.IsNullOrEmpty(GeneralImage42);}}
        [DataSourceProperty] public bool GeneralHasRecord42 {get{return GeneralHasCard42 && selected42.Record!=null;}}
        [DataSourceProperty] public bool GeneralHasCamp42 {get{return GeneralHasCard42 && selected42.Unit!=null && selected42.Active;}}
        [DataSourceProperty] public bool GeneralCanPrev42 {get{return GeneralOpen42 && generalPage42>0;}}
        [DataSourceProperty] public bool GeneralCanNext42 {get{return GeneralOpen42 && generalPage42<Last(generalList42.Count);}}
        [DataSourceProperty] public string GeneralName42 {get{return GeneralHasCard42?Clip(selected42.Name,12):"";}}
        [DataSourceProperty] public string GeneralImage42 {get{return GeneralHasCard42?selected42.Portrait(art):"";}}
        [DataSourceProperty] public string GeneralRole42 {get{return GeneralHasCard42?selected42.Kind:"";}}
        [DataSourceProperty] public string GeneralPage42 {get{return Page(generalPage42,generalList42.Count);}}
        [DataSourceProperty] public string GeneralCount42 {get{return generalList42.Count+" 人";}}
        [DataSourceProperty] public string GeneralPlace42 {get{return GeneralHasCard42?Clip(Parts42(selected42.State,selected42.Place),21):"";}}
        [DataSourceProperty] public string GeneralCamp42 {get{return GeneralHasCamp42?Parts42(selected42.Unit.Name,selected42.Seat):GeneralHasCard42?"未在营中":"";}}
        [DataSourceProperty] public string GeneralService42
        {
            get
            {
                if(!GeneralHasCard42)return "";
                var p=selected42.Record;
                if(p!=null)return "军籍 "+p.Number+"  ·  "+p.CombatCount+" 战  ·  "+p.TotalKills+" 杀";
                string s=Parts42(selected42.House,selected42.Culture);
                return s.Length>0?Clip(s,23):selected42.Role==General42.Former?"曾在主队":"";
            }
        }
        [DataSourceProperty] public string GeneralStats42
        {
            get
            {
                var g=selected42;
                if(!GeneralHasCard42)return "";
                return Parts42(g.LevelText,g.Age>0?g.Age+" 岁":"",g.MaxHP>0?"体力 "+g.HP+"/"+g.MaxHP:"");
            }
        }
        [DataSourceProperty] public string GeneralSearch42
        {
            get{return FontText.Visible(generalSearch42);}
            set
            {
                if(!GeneralOpen42 || (value??"")==generalSearch42 || value==GeneralSearch42)return;
                generalSearch42=value??"";
                OnPropertyChangedWithValue(GeneralSearch42,"GeneralSearch42");
                FilterGenerals42(null);
            }
        }
        private static string Parts42(params string[] parts)
        {return String.Join(" · ",parts.Where(x=>!String.IsNullOrWhiteSpace(x)));}

        // Leaders are shown in their own two positions. In particular a
        // commissioned founder keeps the historical term but only one seat.
        private List<Person> CampSoldiers42(CorpsUnit u)
        {
            var members=book.CorpsMembers(u);
            if(u==null)return members;
            var deputy=book.SoldierDeputy51(u);
            if(deputy!=null)members.Remove(deputy);
            members.RemoveAll(p=>p.Exit==Commission.Granted && !String.IsNullOrEmpty(p.HeroId) &&
                (p.HeroId==u.ChiefId || p.HeroId==u.DeputyId ||
                 (p.Career!=null && !p.Career.Family && GeneralFor42(p.HeroId)==null)));
            return members;
        }
        internal int MemberCount42(CorpsUnit u)
        {
            if(u==null || !book.Corps.Contains(u))return 0;
            return CampSoldiers42(u).Count+(book.SoldierDeputy51(u)==null?0:1)+new[]{u.ChiefId,u.DeputyId}.Distinct()
                .Select(GeneralFor42).Count(x=>x!=null && x.Active);
        }
        private string CampOfficer42(CorpsUnit u,bool deputy)
        {
            string key=deputy?u.DeputyId:u.ChiefId;
            if(String.IsNullOrEmpty(key))return "待任";
            var soldier=DeputyRecord51(key);
            if(soldier!=null)return Clip(soldier.Name,8);
            var g=GeneralFor42(key);
            if(g!=null && g.Active)return Clip(g.Name,8);
            return Clip(deputy?u.DeputyName:u.ChiefName,5)+(g!=null && g.Dead?"（故）":"（离）");
        }
        private void RefreshCampLeaders42()
        {
            leaders42.Clear();
            if(ShowCampLeaders42)
            {
                var u=rosterCamp;
                foreach(bool deputy in new[]{false,true})
                {
                    string id=deputy?u.DeputyId:u.ChiefId;
                    var promoted=DeputyRecord51(id);
                    if(promoted!=null)
                    {
                        leaders42.Add(new RosterChoiceVM(id,Clip(promoted.Name,7),true,r=>{
                            if(ShowCampLeaders42 && rosterCamp==u && leaders42.Contains(r) && book.SoldierDeputy51(u)==promoted)
                                OpenCard50(promoted);
                        },"副将",art.Portrait(promoted.Kind,promoted.No),Initial41(promoted.Name),
                            promoted.Wounded?"养伤":"军士擢升",promoted.Number,promoted));
                        continue;
                    }
                    var g=GeneralFor42(id);
                    bool active=g!=null && g.Active;
                    string title=active?g.Name:deputy?u.DeputyName:u.ChiefName;
                    string office=deputy?"副将":"主将";
                    var row=new RosterChoiceVM(id,String.IsNullOrEmpty(id)?"待任":Clip(title,7),active,r=>{
                        if(!ShowCampLeaders42 || rosterCamp!=u || !leaders42.Contains(r) ||
                           !r.Active || (deputy?u.DeputyId:u.ChiefId)!=id)return;
                        OpenGenerals42(id);
                    },office,active?g.Portrait(art):"",active?Initial41(title):"",
                        active?g.Kind:id==""?"":g!=null && g.Dead?"已故":"不在册",active?g.LevelText:"");
                    leaders42.Add(row);
                }
            }
            Notify("ShowCampLeaders42","CampLeaders42");
        }

        public void ExecuteGenerals42(){OpenGenerals42(null);}
        private void OpenGenerals42(string focus)
        {
            if(GeneralOpen42 || !NormalView || PickOpen || SortOpen || JumpOpen || KeepDraft41())return;
            LoadPeople42(true);
            if(focus!=null && !officers42.ContainsKey(focus)){RefreshCampLeaders42();return;}
            GeneralOpen42=true;role42=0;generalSearch42="";
            OnPropertyChangedWithValue("","GeneralSearch42");
            FilterGenerals42(focus);
            Notify("GeneralOpen42");
        }
        public void ExecuteGeneralBack42()
        {
            if(!GeneralOpen42)return;
            GeneralOpen42=false;selected42=null;
            generalRows42.Clear();generalTabs42.Clear();generalSkills42.Clear();generalList42.Clear();
            Notify("GeneralOpen42","GeneralHasCard42","GeneralMissing42","GeneralHasRecord42","GeneralHasCamp42","GeneralHasImage42");
        }
        public void ExecuteGeneralRecord42()
        {
            if(!GeneralHasRecord42)return;
            var p=selected42.Record;
            if(ByNumber(p.No)!=p || p.Exit!=Commission.Granted || p.HeroId!=selected42.Id)return;
            ExecuteGeneralBack42();
            search="";OnPropertyChangedWithValue("","SearchText");
            batch=false;SwitchSection(7);
            FocusListedMember(p);
        }
        public void ExecuteGeneralCamp42()
        {
            if(!GeneralHasCamp42 || !book.Corps.Contains(selected42.Unit))return;
            var u=selected42.Unit;
            ExecuteGeneralBack42();
            BeginArchive(3,null);
            if(camp27!=u){camp27=u;FillArchive();}
        }
        public void ExecuteGeneralClear42(){GeneralSearch42="";}
        public void ExecuteGeneralPrev42(){if(GeneralCanPrev42){generalPage42--;PageGenerals42(null);}}
        public void ExecuteGeneralNext42(){if(GeneralCanNext42){generalPage42++;PageGenerals42(null);}}
        private static bool Matches42(General42 g,string q)
        {
            return q=="" || Contains(g.Name,q) || Contains(g.Kind,q) || Contains(g.Place,q) || Contains(g.State,q) ||
                Contains(g.House,q) || Contains(g.Culture,q) || Contains(g.Seat,q) ||
                (g.Unit!=null && Contains(g.Unit.Name,q)) || (g.Record!=null && (Contains(g.Record.Number,q) ||
                Contains(g.Record.Unit,q) || Contains(g.Record.Name,q) || q=="#"+g.Record.Number));
        }
        private void FilterGenerals42(string focus)
        {
            var q=generalSearch42.Trim();
            var rows=officers42.Values.Where(g=>Matches42(g,q)).ToList();
            generalTabs42.Clear();
            for(int i=0;i<General42.Types.Length;i++)
            {
                int tab=i;
                generalTabs42.Add(new RosterChoiceVM(tab.ToString(),General42.Types[i],tab==role42,r=>{
                    if(!GeneralOpen42 || !generalTabs42.Contains(r) || role42==tab)return;
                    role42=tab;FilterGenerals42(null);
                },count:rows.Count(x=>x.Listed(tab)).ToString()));
            }
            generalList42=rows.Where(g=>g.Listed(role42)).OrderBy(g=>g.Role)
                .ThenByDescending(g=>g.Seat=="主将"?2:g.Seat=="副将"?1:0)
                .ThenByDescending(g=>g.WithParty).ThenByDescending(g=>g.Level)
                .ThenBy(g=>g.Name,StringComparer.Ordinal).ThenBy(g=>g.Id,StringComparer.Ordinal).ToList();
            generalPage42=Math.Max(0,generalList42.FindIndex(g=>g.Id==focus))/PageSize;
            PageGenerals42(focus);
        }
        private void PageGenerals42(string focus)
        {
            generalRows42.Clear();
            var page=generalList42.Skip(generalPage42*PageSize).Take(PageSize).ToList();
            var select=page.FirstOrDefault(g=>g.Id==focus)??page.FirstOrDefault();
            foreach(var item in page)
            {
                var g=item;
                string label=g.Unit==null?Parts42(g.State,g.Place):Parts42(g.Unit.Name,g.Seat);
                if(label=="")label=Parts42(g.House,g.Culture);
                generalRows42.Add(new RosterChoiceVM(g.Id,Clip(g.Name,10),g==select,r=>{
                    if(GeneralOpen42 && generalRows42.Contains(r))ChooseGeneral42(g);
                },Clip(label,19),g.Portrait(art),Initial41(g.Name),g.Kind,g.LevelText));
            }
            ChooseGeneral42(select);
            Notify("GeneralTabs42","GeneralRows42","GeneralPage42","GeneralCount42","GeneralCanPrev42","GeneralCanNext42");
        }
        private void ChooseGeneral42(General42 g)
        {
            selected42=g;
            foreach(var row in generalRows42)row.Active=g!=null && row.Key==g.Id;
            generalSkills42.Clear();
            if(g!=null)
            {
                g.ReadSkills();
                for(int i=0;i<General42.Labels.Length;i+=2)
                    if(g.Skill(i)!="" || g.Skill(i+1)!="")
                        generalSkills42.Add(new RosterChoiceVM(i.ToString(),General42.Labels[i],false,null,
                            General42.Labels[i+1],state:g.Skill(i+1),count:g.Skill(i)));
            }
            Notify("GeneralHasCard42","GeneralMissing42","GeneralHasImage42","GeneralHasRecord42","GeneralHasCamp42",
                "GeneralName42","GeneralImage42","GeneralRole42","GeneralPlace42","GeneralCamp42",
                "GeneralService42","GeneralStats42","GeneralSkills42");
        }
    }
}
