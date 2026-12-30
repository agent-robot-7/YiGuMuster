using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private const int OfficerPageSize=7;
        private readonly MBBindingList<RosterChoiceVM> shownOfficers=new MBBindingList<RosterChoiceVM>();
        private readonly List<RosterChoiceVM> officerList=new List<RosterChoiceVM>();
        private HashSet<int> officerRoster;
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> OfficerRows {get{return shownOfficers;}}
        [DataSourceProperty] public bool OfficerPage {get{return detail==35 || detail==36 || detail==37;}}
        [DataSourceProperty] public bool HasOfficerRecord
        {
            get
            {
                if(!HaveCard)return false;
                if(officerRoster==null)officerRoster=new HashSet<int>(book.Reports.SelectMany(r=>r.Rows)
                    .Where(x=>x.Officers.Length!=0).Select(x=>x.No));
                return officerRoster.Contains(Card.Person.No);
            }
        }
        [DataSourceProperty] public bool NoOfficerRecord {get{return !HasOfficerRecord;}}
        [DataSourceProperty] public string OfficerButton {get;private set;}
        [DataSourceProperty] public bool BattleOfficers {get{return Brief && currentReport!=null && !String.IsNullOrEmpty(OfficerButton);}}
        [DataSourceProperty] public string OfficerCaption {get;private set;}
        [DataSourceProperty] public string OfficerColumn {get{return detail==35?"立功将士":"交战地点";}}
        [DataSourceProperty] public string OfficerTotal {get;private set;}
        private void UpdateOfficers()
        {
            shownOfficers.Clear();
            if(OfficerPage)
                foreach(var row in officerList.Skip(detailPage*OfficerPageSize).Take(OfficerPageSize))shownOfficers.Add(row);
            Notify("OfficerPage","OfficerTotal","OfficerCaption","OfficerColumn","OfficerButton","BattleOfficers",
                "HasOfficerRecord","NoOfficerRecord");
        }
        private void OfficerDetail(int screen,string title,string caption)
        {
            OfficerCaption=FontText.Visible(caption);
            OfficerTotal="共 "+officerList.Count+" 次";
            var pages32=new List<string>();
            for(int i=0;i<officerList.Count;i+=OfficerPageSize)
                pages32.Add(String.Join("\n",officerList.Skip(i).Take(OfficerPageSize)
                    .Select(x=>x.Title+" · "+x.Subtitle+" · 击败敌将 "+x.Count)));
            OpenDetail(screen,title,"将",pages32);
            Tip(screen==35?"点将士姓名查看军籍。敌将负伤退场也记一次击败。":"点战役查看当场军报。击败敌将包含击倒与击杀。");
        }
        public void ExecuteBattleOfficers()
        {
            if(!BattleOfficers)return;
            officerList.Clear();
            var battle=currentReport;
            foreach(var r in battle.Rows.Where(x=>x.Officers.Length>0).OrderByDescending(x=>x.Officers.Length).ThenBy(x=>x.No))
            {
                var p=ByNumber(r.No);
                if(p==null)continue;
                foreach(string opponent in r.Officers)
                    officerList.Add(new RosterChoiceVM(p.Number,Clip(p.Name,9),false,
                        choice=>FocusOfficer(battle,p),p.Number+"  "+Clip(r.Unit,11),"","", "",Clip(opponent,13)));
            }
            if(officerList.Count!=0)OfficerDetail(35,"本场击败敌将",Clip(battle.Title.Replace(" · ","·"),19));
        }
        public void ExecutePersonalOfficers()
        {
            if((!ShowCard && !Dossier) || !HasOfficerRecord)return;
            var person=Card.Person;
            officerList.Clear();
            foreach(var battle in book.Reports.AsEnumerable().Reverse())
            {
                var r=battle.Rows.FirstOrDefault(x=>x.No==person.No);
                if(r==null)continue;
                foreach(string opponent in r.Officers)
                    officerList.Add(new RosterChoiceVM(person.Number,Clip(battle.Title,14),false,
                        choice=>FocusOfficer(battle,person),Clip(battle.Date.Replace(" ",""),14),"","","",Clip(opponent,13)));
            }
            if(officerList.Count!=0)OfficerDetail(Dossier?37:36,Clip(person.Name,7)+" · 击败敌将","军籍 "+person.Number+"  ·  历次战功");
        }
        private void FocusOfficer(WarReport battle,Person person)
        {
            if(!OfficerPage)return;
            bool fromBattle=detail==35;
            if(fromBattle)
            {
                if(search.Length!=0)SearchText="";
                scope=8;SortPeople();
            }
            else OpenReport(battle);
            int index=visible.IndexOf(person);
            if(index<0)return;
            soldierPage=index/PageSize;ShowPeople(index%PageSize);
            if(!fromBattle)ShowBrief();
            Tip("军籍 "+person.Number+"  ·  "+person.Name+"  ·  "+rows[person.No].OfficerLine);
        }
    }
}
