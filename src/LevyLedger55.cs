using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        internal bool CanGuard55(Person p)
        {
            List<Person> pool;
            return !Lock40 && OwnSoldier(p) && p.Active && !p.Wounded && !IsDeputy51(p) &&
                p.Marching==null && p.DueHour==0 && Active.TryGetValue(p.Kind,out pool) && pool.Contains(p);
        }

        // One synchronous, verified purchase. A column can also contain anonymous
        // troops of exactly the same type. Never turn the rest of the stack into recruits.
        internal string RegisterLevy55(CorpsUnit unit,string chief,string id,string leader,string name,
            UnitKind kind,Roll now,int batch,string site,int before,int after,int wounded,out int number)
        {
            number=0;
            if(Lock40 || !Corps.Contains(unit) || unit==null || String.IsNullOrEmpty(chief) ||
                unit.ChiefId!=chief || String.IsNullOrEmpty(id) || String.IsNullOrEmpty(leader) ||
                String.IsNullOrWhiteSpace(name) || String.IsNullOrWhiteSpace(site) || batch<=0 ||
                kind==null || String.IsNullOrEmpty(kind.Id) || now==null || serving.ContainsKey(All.Count+1))
                return "主将或营籍有变，暂缓登记";
            if(before<0 || after<=0 || after-1!=before || wounded<0 || wounded>before)
                return "未核实本次募得的实兵";
            List<Person> list;
            if(Columns.TryGetValue(id,out list) && (list.Any(p=>p.ColumnLeader!=leader) ||
                list.Count(p=>p.Kind==kind.Id)>before))return "原部军籍与实兵不符";

            var pNew=new Person { No=All.Count+1,Kind=kind.Id,Unit=kind.Label,Initial=kind.Label,
                Joined=now.Date,JoinedDay=now.Day,ColumnId=id,ColumnLeader=leader,ColumnName=name,
                Source="奉令募兵 · "+name+"于"+site+"招募 · 第"+batch+"批" };
            Stories.Compose(pNew,kind,this);
            pNew.Note(now.Date,pNew.Source+" · "+pNew.Initial);
            Register(pNew);
            // New, exclusively owned identity. All JoinCorps preconditions are satisfied.
            number=pNew.No;
            return EnlistCorps(unit,now.Date,new[]{pNew});
        }

        private void AssignEscort55(Person p,string id,string leader,string name)
        {
            var list=Active[p.Kind];
            list.Remove(p);
            if(list.Count==0)Active.Remove(p.Kind);
            p.ColumnId=id;p.ColumnLeader=leader;p.ColumnName=name;p.Squad=false;
            Column(id).Add(p);
        }
        private void TakeHome55(Person p)
        {
            EndColumnService(p);
            Members(p.Kind).Add(p);
        }

        // Move the native soldier first. Only then move that same Person between indexes.
        // Departures are one batch. A full main party may take deliveries in several visits.
        internal string HandoffLevy55(string id,string leader,string name,IEnumerable<int> numbers,
            int batch,string date,bool home,int free,Func<Person,bool,string> move,out int moved)
        {
            moved=0;
            if(Lock40 || numbers==null || move==null || batch<=0 || String.IsNullOrEmpty(id) ||
                String.IsNullOrEmpty(leader) || String.IsNullOrEmpty(name))return "请先核对募兵令";
            var ids=numbers.ToList();
            if(ids.Any(no=>no<=0 || no>All.Count) || ids.Distinct().Count()!=ids.Count)
                return "军籍号无效或重复";
            var people=ids.Select(no=>All[no-1]).ToList();
            List<Person> list;
            Columns.TryGetValue(id,out list);
            string label="募兵第"+batch+"批 · "+name;
            if(home)
            {
                // Losses, prisoners, transfers and previous arrivals never get replaced
                // with another anonymous soldier from the same troop stack.
                foreach(var p in people.Where(x=>x.Detached && x.ColumnId==id))
                {
                    List<Person> dest;
                    if(!OwnSoldier(p) || list==null || !list.Contains(p) || p.ColumnLeader!=leader ||
                        p.Marching!=null || p.DueHour!=0 || Active.TryGetValue(p.Kind,out dest) && dest.Contains(p))
                        return "所部或调令有变，请核对军籍";
                    if(moved>=free)return "主队名额不足，余员等候交接";
                    string error=move(p,true);
                    if(error!=null)return error;
                    TakeHome55(p);
                    moved++;
                    p.Note(date,label+"归队 · "+p.Unit+(p.Wounded?" · 负伤":""));
                }
                return null;
            }
            if(list!=null && list.Count!=0)return "分队已有在籍将士";
            if(people.Count==0 || people.Any(p=>!CanGuard55(p)))return "护兵已负伤、另有调令或不在主队";
            if(people.Count>free)return "分队名额不足";
            var chosen=new HashSet<Person>(people.Where(p=>p.Squad));
            foreach(var p in people)
            {
                string error=move(p,false);
                if(error!=null)
                {
                    while(moved>0)
                    {
                        var earlier=people[moved-1];
                        string undo=move(earlier,true);
                        if(undo!=null)
                        {
                            foreach(var held in people.Take(moved))held.Note(date,label+" · 待交接归队");
                            return error+"，尚有 "+moved+" 名护兵待归队 · "+undo;
                        }
                        TakeHome55(earlier);earlier.Squad=chosen.Contains(earlier);
                        moved--;
                    }
                    return error;
                }
                AssignEscort55(p,id,leader,name);
                moved++;
            }
            foreach(var p in people)p.Note(date,label+"随行护卫 · "+p.Unit);
            return null;
        }
    }

    public sealed partial class MusterBehavior
    {
        internal bool CanGuard55(Person p){return book!=null && book.CanGuard55(p);}

        private string LevyColumn55(MobileParty party,out Endpoint field)
        {
            field=null;
            if(!live || failed || book.Lock40 || recallsPaused || processingOrders || currentBattle!=null ||
                pendingTransfer!=null || Campaign.Current==null ||
                Campaign.Current.SaveHandler!=null && Campaign.Current.SaveHandler.IsSaving)
                return "军籍交接中，请稍后再试";
            string id,name,leader;
            if(party==null || party.LeaderHero==null || !TryColumn(party,out id,out name,out leader))
                return "募兵队主将或归属有变";
            field=new Endpoint{Key="c/"+id,Name=name,Leader=leader,Party=party};
            return MarchGate(field,null);
        }

        internal string LevyHire55(MobileParty party,CorpsUnit unit,CharacterObject troop,int batch,
            string site,int before,out int number)
        {
            number=0;
            Endpoint field;
            string error=LevyColumn55(party,out field);
            if(error!=null)return error;
            if(!Regular(troop))return "只登记普通士兵";
            var roster=party.MemberRoster;
            int index=roster.FindIndexOfTroop(troop);
            if(index<0)return "未找到已招募的士兵";
            return book.RegisterLevy55(unit,HeroBinding.Key(party.LeaderHero),party.StringId,field.Leader,
                field.Name,Kind(troop),ColumnClock(),batch,site,before,roster.GetElementNumber(index),
                roster.GetElementWoundedNumber(index),out number);
        }

        internal string LevyGuards55(MobileParty party,IEnumerable<int> numbers,int batch)
        {
            int moved;
            return LevyTransfer55(party,numbers,batch,false,0,out moved);
        }
        internal string LevyReturn55(MobileParty party,IEnumerable<int> numbers,int batch,out int moved,int reserve=0)
        {
            return LevyTransfer55(party,numbers,batch,true,reserve,out moved);
        }
        private string LevyTransfer55(MobileParty party,IEnumerable<int> numbers,int batch,bool home,int reserve,out int moved)
        {
            moved=0;
            Endpoint field;
            string error=LevyColumn55(party,out field);
            var main=new Endpoint{Key=March.Main,Name="主队",Leader="",Party=MobileParty.MainParty};
            if(error!=null || (error=MarchGate(main,null))!=null)return error;
            if(party.CurrentSettlement==null || party.CurrentSettlement!=main.Party.CurrentSettlement)
            {
                float ratio;
                float d=Campaign.Current.Models.MapDistanceModel.GetDistance(party,main.Party,MobileParty.NavigationType.Default,out ratio);
                if(!(d>=0f && d<=3f))return "两队尚未会合";
            }
            if(!home)
            {
                var roster=party.MemberRoster;
                for(int i=0;i<roster.Count;i++)
                    if(roster.GetElementNumber(i)>0 && roster.GetCharacterAtIndex(i)!=party.LeaderHero.CharacterObject)
                        return "护兵须随新建的募兵队出发";
            }
            processingOrders=true;
            try
            {
                Capture(true);
                List<Person> existing;
                if(home && book.Columns.TryGetValue(party.StringId,out existing) &&
                    existing.All(p=>p.ColumnLeader==field.Leader))
                    book.CheckColumn(party.StringId,field.Leader,ColumnStock(party.MemberRoster,existing),ColumnClock());
                var dest=home?main:field;
                var receiving=dest.Party.Party;
                int reserved=book.Marching.Count(p=>p.OnMarch && p.Marching.To==dest.Key && p.Marching.Leader==dest.Leader);
                if(home)reserved+=book.Orders().Count()+Math.Max(0,reserve);
                int free=receiving.PartySizeLimit-receiving.NumberOfAllMembers-reserved;
                return book.HandoffLevy55(party.StringId,field.Leader,field.Name,numbers,batch,Date,home,free,
                    delegate(Person p,bool returning)
                    {
                        if(recallsPaused || failed)return "调兵已暂停，请保留原存档";
                        try{return returning?NativeMarch(p,field,main):NativeMarch(p,main,field);}
                        catch(Exception e){Warn(e);return "交接中断，请核对军籍";}
                    },out moved);
            }
            finally
            {
                processingOrders=false;
                if(moved!=0)dirty=true;
            }
        }
    }
}
