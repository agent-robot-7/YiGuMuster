using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private IEnumerable<KeyValuePair<string,string>> AvailableHeroes41()
        {
            var held=new HashSet<string>(book.Corps.SelectMany(u=>new[]{u.ChiefId,u.DeputyId}));
            foreach(var pair in heroes41)
            {
                if(held.Contains(pair.Key))continue;
                var p=book.All.FirstOrDefault(x=>x.Exit==Commission.Granted && x.HeroId==pair.Key);
                if(p!=null && (!Book.CorpsEligible(p) || (book.CorpsOf(p)!=null && book.CorpsOf(p)!=camp41)))continue;
                yield return pair;
            }
        }
        private static string Initial41(string s)
        {return String.IsNullOrEmpty(s)?"将":System.Globalization.StringInfo.GetNextTextElement(s);}
        private IEnumerable<Person> Candidates41()
        {
            if(!DutyMilitary)return Enumerable.Empty<Person>();
            var people=Book.Recommend40(CampTroops42().Where(p=>p.No!=Chief41 && book.CanAppoint42(roster41,key41,p)==null));
            if(query41.Length>0 && !Contains(DutyPostName,query41))return people.Where(PersonMatch41);
            return people;
        }
        private bool HeroFilter41(string key)
        {
            if(heroFilter41==0)return true;
            bool raised=book.All.Any(p=>p.Exit==Commission.Granted && p.HeroId==key);
            return heroFilter41==2?raised:!raised;
        }
        private void FilterGenerals41(int filter)
        {
            if(!DutyGeneral)return;
            heroFilter41=filter;right41=0;FillRight41();PaintDuty41();
        }
        public void ExecuteDutyEvery(){FilterGenerals41(0);}
        public void ExecuteDutyFamily(){FilterGenerals41(1);}
        public void ExecuteDutyRaised(){FilterGenerals41(2);}
        private void FillRight41()
        {
            dutyPeople.Clear();TeamCanAdd42=false;DutyAvatar42="";
            if(DutyTeams42){FillTeams42();return;}
            if(DutyHasChief)DutyAvatar42=DutyGeneral?GeneralPortrait42(GeneralId41):art.Portrait(book.All[Chief41-1].Kind,Chief41);
            members41=DutyMilitary?book.Group40(roster41,key41).ToList():new List<Person>();
            if(DutyPlan){FillPreview41();return;}
            bool occupied=DutyHasChief;
            var heroes=DutyGeneral?AvailableHeroes41().Where(x=>HeroFilter41(x.Key)).Where(x=>query41.Length==0 || Contains(DutyPostName+DutyIncumbent,query41) ||
                Contains(x.Value,query41)).ToList():new List<KeyValuePair<string,string>>();
            var people=Candidates41().ToList();
            var captains=CandidatesDeputy51().ToList();
            amount41=heroes.Count+people.Count+captains.Count;
            right41=Math.Min(right41,Pages41(amount41,Right41)-1);
            string verb=occupied?"改任":"任命";
            int seat=key41,was=Chief41;string former=GeneralId41;
            if(DutyGeneral)
            {
                // Put local captains on the first page, before the hero directory.
                // The two filtered views remain exclusively for real heroes.
                int offset=right41*Right41;
                foreach(var captain in captains.Skip(offset).Take(Right41))AddDeputyRow51(captain,former);
                foreach(var pair in heroes.Skip(Math.Max(0,offset-captains.Count)).Take(Right41-dutyPeople.Count))
                {
                    var choice=pair;
                    var person=book.All.FirstOrDefault(p=>p.Exit==Commission.Granted && p.HeroId==pair.Key);
                    string role=GeneralDetail42(pair.Key);
                    if(String.IsNullOrEmpty(role))role=person==null?"家族同伴":"册封同伴";
                    string image=GeneralPortrait42(pair.Key),loc=GeneralRoleOf42(pair.Key);
                    string command=GeneralSkill42(pair.Key,false),tactics=GeneralSkill42(pair.Key,true);
                    if(heroes41.Count(x=>x.Value==choice.Value)>1)
                        role="同名将领  "+(heroes41.IndexOf(choice)+1);
                    dutyPeople.Add(new RosterChoiceVM(pair.Key,Clip(pair.Value,8),false,row=>{
                        if(!DutyDesk || seat!=key41 || !dutyPeople.Contains(row))return;
                        SelectGeneral50(choice.Key,choice.Value,former);
                    },role,image,Initial41(pair.Value),Clip(loc,9),verb,person){
                        DutyLocation=person==null?"":person.Number,DutyBattles=person==null?command:person.CombatCount+" 战",
                        DutyKills=person==null?tactics:person.TotalKills+" 杀",DutyBadge=""});
                }
                return;
            }
            foreach(var member in people.Skip(right41*Right41).Take(Right41))
            {
                var p=member;
                var role=book.Duty40(p);
                string badge=p.Wounded?"伤":p==people[0]?"荐":"";
                var row=new RosterChoiceVM(p.Number,Clip(p.Name,7),p==focus41,r=>{
                    if(!DutyMilitary || key41!=seat || !dutyPeople.Contains(r))return;
                    SelectSoldier50(p,was);
                },p.Number+"   "+Clip(p.Unit,9),art.Portrait(p.Kind,p.No),Initial41(p.Name),
                    InFile42(p)+"  "+Clip(role,4),verb,p){
                        DutyLocation=Clip(March.Origin(p),9),DutyBadge=badge,
                        DutyBattles=p.CombatCount+" 战",DutyKills=p.TotalKills+" 杀"};
                row.TellDutyTransfer42(roster41,key41,members41.Count);
                row.Inspect41=r=>{
                    if(!DutyMilitary || !dutyPeople.Contains(r) || seat!=key41 || PickOpen)return;
                    ChooseBy41(ExecutePickName);
                    FocusCandidate41(p);
                };
                dutyPeople.Add(row);
            }
        }

        // Resolve a vacancy with one click. A single undo belongs to exactly
        // this camp and roster revision and may not remove unrelated history.
        private void Soldier41(Person who,int was,int choice=-1)
        {
            if(!DutyMilitary || doing41 || book.Lock40 || was!=Chief41 || Post41==null)return;
            int k=key41;
            doing41=true;
            try
            {
                Func<bool> undo;
                string text=book.Appoint42(roster41,key41,who,was,date,out undo);
                if(undo!=null)
                {
                    hallDirty=true;
                    if(who!=null)undo=book.Install50(camp41,k,book.Officer50(who,true),choice,date,undo);
                    undo41=()=>{if(!undo())return false;key41=k;level41=-1;return true;};
                }
                AfterAction41(text);
            }
            finally{doing41=false;}
        }
        private void General41(string id,string name,string expected,int choice=-1)
        {
            if(!DutyGeneral || doing41 || book.Lock40 || GeneralId41!=expected)return;
            int k=key41;bool deputy=k==Deputy41;
            var u=camp41;string prior=GeneralName41;
            doing41=true;
            try
            {
                ReadCamp41();
                if(id!="" && !AvailableHeroes41().Any(x=>x.Key==id && x.Value==name))
                {AfterAction41("该将领已无法任职，请重新选择。");return;}
                Func<bool> restore=null;
                var error=deputy && Book.DeputyToken51(expected)
                    ?book.RelieveDeputy51(u,id,name,expected,date,out restore)
                    :book.OfficerCorps(u,deputy,id,name,date);
                if(error==null)
                {
                    hallDirty=true;
                    undo41=()=>{
                        if(u!=camp41 || (deputy?u.DeputyId:u.ChiefId)!=id)return false;
                        if(restore!=null){if(!restore())return false;}
                        else
                        {
                            if(expected!="" && !OfficerSource().Any(x=>x.Key==expected))return false;
                            if(book.OfficerCorps(u,deputy,expected,prior,date)!=null)return false;
                        }
                        key41=k;level41=4;return true;
                    };
                    if(id!="")undo41=book.Install50(u,k,book.General50(id,name,true),choice,date,undo41);
                }
                AfterAction41(error??(id==""?prior+" 已卸任"+DutyPostName:name+" 出任"+u.Name+DutyPostName));
            }
            finally{doing41=false;}
        }
        private void AfterAction41(string text)
        {
            message41=text;
            query41="";right41=0;
            ReadCamp41();RefreshDuty41(true);
        }
        public void ExecuteDutyRemove()
        {
            if(!DutyHasChief)return;
            if(DutyGeneral)General41("","",GeneralId41);
            else Soldier41(null,Chief41);
        }
        public void ExecuteDutyUndo()
        {
            if(!DutyDesk || doing41 || book.Lock40 || undo41==null)return;
            var action=undo41;undo41=null;
            bool ok=action();
            if(ok)empty41=false;
            AfterAction41(ok?"已撤销。":"军职已有变动，未能撤销。");
        }
        private void Filter41(int level)
        {
            if(!DutyDesk)return;
            level41=level;query41=message41="";right41=left41=0;
            if(level==4)heroFilter41=0;
            if(level==4)key41=Main41;
            else if(level==-1)empty41=false;
            else if(focus41!=null && roster41!=null && book.Assigned40(roster41,focus41))
                key41=Command40.Key(roster41.Seats[focus41.No].Slot,level);
            RefreshDuty41(true);
        }
        public void ExecuteDutyAll(){Filter41(-1);}
        public void ExecuteDutyFiles(){Filter41(0);}
        public void ExecuteDutyTens(){Filter41(1);}
        public void ExecuteDutyFifties(){Filter41(2);}
        public void ExecuteDutyHundreds(){Filter41(3);}
        public void ExecuteDutyGenerals(){Filter41(4);}
        public void ExecuteDutyVacancies()
        {
            if(!DutyDesk)return;
            empty41=!empty41;right41=0;RefreshDuty41(true);
        }
        public void ExecuteDutyClear(){if(DutyDesk)DutySearch="";}
        public void ExecuteDutyLeftPrev(){if(DutyDesk && DutyLeftPrevious)TurnLeft41(-1);}
        public void ExecuteDutyLeftNext(){if(DutyDesk && DutyLeftNext)TurnLeft41(1);}
        private void TurnLeft41(int by)
        {
            left41+=by;key41=offices41[left41*Left41];right41=0;RefreshDuty41(false);
        }
        public void ExecuteDutyRightPrev(){if(DutyOpen && DutyRightPrevious){right41--;FillRight41();PaintDuty41();}}
        public void ExecuteDutyRightNext(){if(DutyOpen && DutyRightNext){right41++;FillRight41();PaintDuty41();}}
        public void ExecuteDutySection(){if(DutyMilitary || DutyTeams42)ShowSection40(roster41,key41);}
        public void ExecuteDutyGuide(){if(DutyDesk)CommandHonors40(Chief41>0?book.All[Chief41-1]:focus41);}
        public void ExecuteDutySwitch()
        {
            if(!DutyDesk || !DutyCanSwitch)return;
            Page40("切换部曲","",()=>{
                foreach(var camp in book.Corps)
                {
                    var u=camp;
                    Row40(u.Name,"在册 "+MemberCount42(u)+" 人    主将 "+(u.ChiefName==""?"待任":u.ChiefName),
                        ()=>{SetCamp41(u);ExecuteHallBack();},u==camp41?"当前":"切换");
                }
            });
        }
        public void ExecuteDutyBuild()
        {
            if(!DutyDesk || book.Lock40)return;
            var u=camp41;
            Leave40();BeginArchive(3,focus41);
            if(u==null)NewCamp();else{camp27=u;FillArchive();}
        }
        public void ExecuteDutyBack()
        {
            if(!DutyOpen || doing41)return;
            if(DutyPlan){proposal41=null;right41=0;RefreshDuty41(false);return;}
            if(SquadMode42){ExecuteDutyTeams();return;}
            if(fromCamp41)
            {
                var u=camp41;
                Leave40();BeginArchive(3,focus41);
                if(u!=null && (!Contains(u.Name,savedCampQuery41) && !Contains(u.ChiefName,savedCampQuery41)
                    && !Contains(u.DeputyName,savedCampQuery41)))savedCampQuery41="";
                SetArchiveQuery(savedCampQuery41);camp27=u;FillArchive();
                refreshRoster=true;return;
            }
            Leave40();
        }
    }
}
