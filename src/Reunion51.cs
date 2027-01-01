using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // Identity comes from a fixed battle row or a documented relationship.
        // Present-day membership, names and troop kinds cannot establish either.
        private enum Where51 { All, Main, Garrison, Column, Ordered, Companion, Fallen, Left }
        private static readonly string[] WhereNames51={"全员","主队","驻军","分队","奉调","册封","阵亡","离队"};

        private static Where51 WhereNow51(Person p)
        {
            if(Book.IsMartyr(p))return Where51.Fallen;
            if(p.Exit==Commission.Granted)return Where51.Companion;
            if(p.Ordered || p.OnMarch)return Where51.Ordered;
            if(p.Stationed)return Where51.Garrison;
            if(p.Detached)return Where51.Column;
            return p.Active?Where51.Main:Where51.Left;
        }
        private static string Location51(Person p)
        {
            if(p.OnMarch)return "奉调 · "+Clip(p.Marching.FromName,8)+" 至 "+Clip(p.Marching.Name,8);
            if(p.Ordered)return "奉调 · "+Clip(p.PostName,8)+"驻军 至 主队";
            if(p.Active)return p.Wounded?"主队 · 养伤":"主队";
            if(p.Detached || p.Stationed)return (p.Detached?"分队 · ":"驻军 · ")+
                Clip(p.Detached?p.ColumnName:p.PostName,12)+(p.Wounded?" · 养伤":"");
            return Book.ComradeStatus(p);
        }
        private bool CanReturn51(Person p)
        {
            return book.Known40(p) && (p.Detached || p.Stationed) && Available31(p) && p.Marching==null;
        }
        private bool OnFile51(Leader50 l)
        {
            Leader50 current;
            return l!=null && book.Leaders50.TryGetValue(l.Id,out current) && l==current;
        }
        internal void Reunion51(WarReport r,Leader50 l)
        {
            if(r==null || !book.Reports.Contains(r) || (l!=null && !OnFile51(l)))return;
            Push50(()=>ReunionList51(r,l,false));
        }
        internal void Gather51(Leader50 l)
        {
            if(OnFile51(l))Push50(()=>ReunionList51(null,l,false));
        }

        private Dictionary<int,WarRow> RosterOf51(WarReport r,Leader50 l)
        {
            var members=new Dictionary<int,WarRow>();
            if(l!=null && !OnFile51(l))return members;
            if(r==null)
            {
                if(l!=null)foreach(var pair in l.Followers)
                    if(pair.Value.Shared>0 && pair.Key!=l.No && book.Known40(ByNumber(pair.Key)))members[pair.Key]=null;
                return members;
            }
            int n=book.Reports.IndexOf(r);
            if(n<0)return members;
            var served=l==null?null:new HashSet<int>(book.Served51(l,n));
            foreach(var row in r.Rows)
            {
                if(row==null || !row.Fought || !book.Known40(ByNumber(row.No)))continue;
                if(l!=null && (row.No==l.No || !Book.Actual50(row) || !served.Contains(row.No)))continue;
                if(!members.ContainsKey(row.No))members.Add(row.No,row);
            }
            return members;
        }
        private static string MarkOf51(Person p,WarRow row,Leader50 leader)
        {
            if(row==null)return "同阵 "+leader.Followers[p.No].Shared+" 战";
            return (row.Officers.Length>0?"破将 "+row.Officers.Length+" 次 · ":"")+"本场 "+row.TotalKills+" 杀";
        }
        private void ReunionList51(WarReport r,Leader50 l,bool past)
        {
            var roster=RosterOf51(r,l);
            var people=roster.Keys.Select(ByNumber).ToList();
            var count=new int[WhereNames51.Length];
            count[0]=people.Count;
            foreach(var p in people)count[(int)WhereNow51(p)]++;
            var h=r==null?null:new ReportHeading(r);
            BattleFlank50=l==null;
            string name=l==null?(h.Foe==""?h.Action:"对阵"+h.Foe):book.OfficerName50(l);
            Flank50("重聚故部",name,r==null?"历任所部 · 同阵将士":h.ShortFight,
                r==null?"曾领 "+people.Count+" 人":r.Date,l==null?"":LeaderImage50(l,ByNumber(l.No),""),
                l==null?"战":Initial41(name));
            Explanation50="可点选调回 "+people.Count(CanReturn51)+" 人";
            Aside50=(r==null?"传习 "+l.Points+" 点    旧部 "+people.Count+" 人":
                "斩敌 "+roster.Values.Sum(x=>(long)x.TotalKills)+" 人    破将 "+roster.Values.Sum(x=>(long)x.Officers.Length)+" 次")+
                "\n今在主队 "+count[1]+" 人    阵亡 "+count[6]+" 人";
            // The existing page has six tabs. The two historic rolls have their
            // own leaf, so Back restores even a paged or searched source list.
            int start=past?6:0;
            var tabs=WhereNames51.Skip(start).Take(past?2:6).Select((s,i)=>s+" "+count[start+i]).ToArray();
            var chosen=(Where51)(Tabs50(tabs)+start);
            var shown=people.Where(p=>chosen==Where51.All || WhereNow51(p)==chosen)
                .OrderByDescending(CanReturn51)
                .ThenByDescending(p=>r==null?l.Followers[p.No].Shared:roster[p.No].TotalKills)
                .ThenBy(p=>p.No).ToList();
            Head50=(past?WhereNames51[(int)chosen]+"名录":r==null?"重聚故部":l==null?"昔日同袍":"当时所部")+"  ·  "+shown.Count+" 人";
            Subhead50=r==null?"曾随将军一同出阵的将士，按今日去向列名。":
                "兵种与战功依当日军报，去向以今日军籍为准。点姓名可查军籍。";
            EmptyHint50=people.Count==0?(l!=null && r!=null?"这场军报未留下可核对的所部姓名。":"暂无同阵将士。"):
                "暂无"+WhereNames51[(int)chosen]+"将士。";
            foreach(var p in shown)
            {
                var row=roster[p.No];
                string label=p.Number+"   "+Clip(row==null?p.Unit:row.Unit,9)+"   "+MarkOf51(p,row,l);
                string status=Location51(p);
                if(row!=null && row.Unit!=p.Unit)status+="  ·  今为"+Clip(p.Unit,9);
                Entry50(p.Name,label,status,"军籍",()=>{
                    if(ExistingDraft51()){Build50("请先办完当前调令或结束选兵。");return;}
                    OpenCard50(p);
                },p);
            }
            if(past)
            {
                Actions50("返回名录",()=>Pop50());
                Foot50="点姓名查其军籍。返回后保留原来的筛选与页码。";
                return;
            }
            var positions=shown.Where(CanReturn51).ToDictionary(p=>p,p=>Tuple.Create(March.Location(p),March.Owner(p)));
            Foot50=positions.Count>0?"可点选驻军和分队军士。已有调令者另列，核对后才发令。":"仅可调回尚无调令的驻军和分队将士。";
            Actions50("调回主队",positions.Count==0?null:(Action)(()=>ChooseReturn51(r,l,positions)),
                "阵亡录  "+count[6],()=>Push50(()=>ReunionList51(r,l,true),0),
                "离队录  "+count[7],()=>Push50(()=>ReunionList51(r,l,true),1));
        }
        private bool ExistingDraft51()
        {
            return Confirmable || RecallSheet || MarchSheet || picking31 || recallPicking ||
                (ArchiveOpen && !CanBrowseArchive) || book.Lock40 || Nominee!=null;
        }
        private bool AtSource51(Person p,Dictionary<Person,Tuple<string,string>> positions)
        {
            Tuple<string,string> old;
            return CanReturn51(p) && positions.TryGetValue(p,out old) &&
                old.Item1==March.Location(p) && old.Item2==March.Owner(p);
        }
        private void ChooseReturn51(WarReport r,Leader50 l,Dictionary<Person,Tuple<string,string>> positions)
        {
            if(ExistingDraft51()){Build50("请先办完当前调令或结束选兵。");return;}
            var page=leaf50;
            string query=page.Search.Trim().TrimStart('#');
            var eligible=entries50.Where(x=>query=="" || Contains(x.Key,query)).Select(x=>x.Person)
                .Where(positions.ContainsKey).Distinct().ToList();
            if(eligible.Count==0){Build50("筛中无人可调回主队。");return;}
            var roster=RosterOf51(r,l);
            if(!eligible.All(p=>roster.ContainsKey(p.No) && AtSource51(p,positions))){Build50("名单有变，请重新核对。");return;}
            Picker41 basket=null;
            PickMany41("重聚故部 · 调回主队",eligible,list=>{
                if(!Desk50 || page!=leaf50 || ExistingDraft51() || list.Count==0)return;
                var current=RosterOf51(r,l);
                if(list.Any(p=>!current.ContainsKey(p.No) || !AtSource51(p,positions)))
                {Build50("军籍、驻地或所属有变，请重新点选。");return;}
                var plans=PlanMarch(list);
                var plan=plans==null?null:plans.FirstOrDefault(x=>x.To==March.Main);
                if(plan==null){Build50("主队暂无法接收将士，请稍后再试。");return;}
                if(!plan.Ready)
                {
                    // Keep the choice and filters when only some need to stay.
                    pick41=basket;
                    pick41.Title=Clip(plan.Free<list.Count && plan.Limit>0?
                        "主队余 "+plan.Free+" 席 · 请减选":plan.Error==""?"暂无法调回":plan.Error,18);
                    FilterPick41(false);
                    return;
                }
                if(plan.InPlace!=0 || plan.Leader!="" || !plan.People.SequenceEqual(list) ||
                    list.Any(p=>!plan.Travel.ContainsKey(March.Location(p)) || plan.Hours(p)<=0))
                {Build50("调遣名单或路程有变，请重新核对。");return;}
                CloseRoll50();
                if(GeneralOpen42)ExecuteGeneralBack42();
                if(HallOpen)Leave40();
                if(ArchiveOpen)CloseArchive27();
                // CommitMarch rechecks the exact names, destination, distance,
                // free seats and permissions when the player signs the order.
                sending31=list;Confirm31(plan);
            },"核对调令",p=>March.Origin(p)+" · "+MarkOf51(p,roster[p.No],l));
            basket=pick41;
        }
    }
}
