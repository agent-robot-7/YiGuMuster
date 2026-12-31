using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterChoiceVM
    {
        internal int TreeDepth42;
        internal bool TreeOfficer42;
        [DataSourceProperty] public bool TreeFirst42 {get{return TreeDepth42>=1;}}
        [DataSourceProperty] public bool TreeSecond42 {get{return TreeDepth42>=2;}}
        [DataSourceProperty] public bool TreeThird42 {get{return TreeDepth42>=3;}}
        [DataSourceProperty] public bool TreeRoot42 {get{return TreeOfficer42;}}
        [DataSourceProperty] public bool TreeUnit42 {get{return !TreeOfficer42;}}
        [DataSourceProperty] public bool TeamSwap42 {get;internal set;}
        [DataSourceProperty] public bool TeamLocked42 {get{return !TeamSwap42;}}
    }
    public sealed partial class RosterVM
    {
        [DataSourceProperty] public string TeamSearch42 {get{return SquadMode42?"查番号、姓名或军籍":"查人选、兵种或军籍";}}
        [DataSourceProperty] public string DutyAvatar42 {get;private set;}
        [DataSourceProperty] public bool DutyHasImage42 {get{return !String.IsNullOrEmpty(DutyAvatar42);}}
        [DataSourceProperty] public bool DutyFallback42 {get{return !DutyHasImage42 && DutyHasChief;}}
        [DataSourceProperty] public string DutyPersonMark42 {get{return DutyHasChief?Initial41(DutyIncumbent):"";}}
        [DataSourceProperty] public string DutyStandings42 {get{return DutyHasChief?DutyIncumbent:"空缺";}}
        [DataSourceProperty] public string TeamTitle42 {get{return DutyTeams42?Command40.Label(key41):"";}}
        [DataSourceProperty] public string TeamStrength42 {get{return DutyTeams42?members41.Count+" / 5 人":"";}}
        [DataSourceProperty] public string TeamChief42 {get{return !DutyTeams42?"":Post41==null?"未满伍":
            Chief41==0?"伍长待任":"伍长   "+Clip(book.All[Chief41-1].Name,8);}}
        [DataSourceProperty] public bool TeamCanAdd42 {get;private set;}
        private IEnumerable<Person> CampTroops42()
        {
            if(roster41==null)return Enumerable.Empty<Person>();
            return roster41.Seats.Keys.Select(n=>book.All[n-1]);
        }
        private string InFile42(Person p)
        {
            return Command40.Label(Command40.Key(roster41.Seats[p.No].Slot,0));
        }
        private void FillTeams42()
        {
            members41=book.Group40(roster41,key41).ToList();
            amount41=members41.Count;right41=0;
            var others=CampTroops42().Where(p=>!roster41.Holds(key41,p.No)).ToList();
            TeamCanAdd42=members41.Count<5 && others.Any(p=>book.CanMove42(roster41,p,key41,null)==null);
            foreach(var p in members41)
            {
                bool swap=others.Any(x=>book.CanMove42(roster41,x,key41,p)==null);
                var duty=book.Duty40(p);
                var row=new RosterChoiceVM(p.Number,Clip(p.Name,8),false,r=>{
                    if(DutyTeams42 && !PickOpen && dutyPeople.Contains(r) && r.TeamSwap42)PickMove42(p);
                },p.Number+"   "+Clip(p.Unit,10),art.Portrait(p.Kind,p.No),Initial41(p.Name),Clip(March.Origin(p),8),
                    swap?"对调":(others.Count==0?"":"留任"),p){
                    DutyLocation=Chief41==p.No?"伍长":duty!=""?duty:"军士",
                    DutyBattles=p.CombatCount+" 战",DutyKills=p.TotalKills+" 杀",TeamSwap42=swap
                };
                row.Inspect41=r=>{if(DutyTeams42 && dutyPeople.Contains(r))Visit40(p);};
                dutyPeople.Add(row);
            }
        }
        public void ExecuteDutyTeams()
        {
            if(!DutyDesk || roster41==null)return;
            int next=key41<0?None41:Command40.Key(key41/4,0);
            bool leave=SquadMode42;
            key41=next;empty41=false;message41=query41="";right41=left41=0;
            level41=leave?-1:5;
            RefreshDuty41(true);
        }
        public void ExecuteTeamAdd42(){if(DutyTeams42 && TeamCanAdd42 && !PickOpen)PickMove42(null);}
        private void PickMove42(Person swap)
        {
            var c=roster41;int target=key41;
            string label=swap==null?"调入"+TeamTitle42:TeamTitle42+" · 与"+Clip(swap.Name,7)+"对调";
            var pool=CampTroops42().Where(p=>book.CanMove42(c,p,target,swap)==null)
                .OrderBy(p=>c.Seats[p.No].Slot);
            PickOne41(label,pool,p=>{
                if(doing41 || !DutyTeams42 || c!=roster41 || target!=key41)return;
                doing41=true;
                try
                {
                    Func<bool> undo;
                    string text=book.Move42(c,p,target,swap,date,out undo);
                    if(undo!=null)
                    {
                        hallDirty=true;
                        undo41=()=>{if(!undo())return false;level41=5;key41=target;return true;};
                    }
                    AfterAction41(text);
                }
                finally{doing41=false;}
            },swap==null?"确认调入":"确认对调",p=>InFile42(p)+"    "+Clip(March.Origin(p),8)+"    "+book.Duty40(p));
        }
    }
}
