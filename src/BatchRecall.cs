using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // A former posting, birthplace or battlefield must not put a soldier
        // into a cross-page recall. Historical text remains searchable in 全册.
        private bool CurrentStationMatch(Person p,string q)
        {
            int n;
            if(q.StartsWith("#",StringComparison.Ordinal) && Int32.TryParse(q.Substring(1),out n))
                return p.No==n;
            if(q.StartsWith("驻地 ",StringComparison.Ordinal))
                return p.Stationed && Contains(Place(p),q.Substring(3).Trim());
            if(q=="未分批")return p.Stationed && p.Posting==null;
            if((q.StartsWith("第",StringComparison.Ordinal) && q.EndsWith("批",StringComparison.Ordinal) &&
                Int32.TryParse(q.Substring(1,q.Length-2),out n)) ||
                (q.StartsWith("批次",StringComparison.Ordinal) && Int32.TryParse(q.Substring(2),out n)))
                return p.Stationed && p.Posting!=null && p.Posting.Id==n;
            if(OrdersList && (Contains(March.Origin(p),q) || (p.OnMarch && Contains(p.Marching.Route,q)) ||
                (p.Ordered && Contains("主队",q))))return true;
            return (p.Stationed && Contains(Place(p),q)) || Contains(p.Number,q) || Contains(p.Name,q) ||
                Contains(p.Unit,q) || Contains(p.DisplayTitle,q) || InUnit(p,q);
        }

        // Selection is temporary and completely separate from a soldier's battle squad.
        private readonly HashSet<Person> recallPicked=new HashSet<Person>();
        private bool recallPicking;
        private sealed class OrderLine
        {
            internal Person Person;
            internal PostBatch Posting;
            internal string Post,Owner,Reason;
            internal int Days;
            internal long Hour;
            internal bool Ready {get{return Reason.Length==0;}}
            internal bool Same(OrderLine x)
            {
                return x!=null && x.Person==Person && x.Post==Post && x.Owner==Owner && x.Posting==Posting &&
                    x.Days==Days && x.Reason==Reason;
            }
        }
        private List<OrderLine> quote=new List<OrderLine>();
        private readonly List<RosterChoiceVM> routes=new List<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> shownRoutes=new MBBindingList<RosterChoiceVM>();
        private const int RouteCount=7;
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> RecallRoutes {get{return shownRoutes;}}
        [DataSourceProperty] public bool RecallTools {get{return section==1;}}
        [DataSourceProperty] public bool SquadButton {get{return ShowCard && !RecallTools;}}
        [DataSourceProperty] public bool RecallSheet {get{return detail==30;}}
        [DataSourceProperty] public bool RoutePaging {get{return RecallSheet&&routes.Count>RouteCount;}}
        [DataSourceProperty] public bool CanCallGroup {get{return RecallTools&&ShowCard&&recallPicked.Count>0;}}
        [DataSourceProperty] public string RecallCallText {get{return WholePosting?"整批调回":recallPicked.Count==0?"批量调回":"调回 "+recallPicked.Count+" 人";}}
        [DataSourceProperty] public string CallTotal {get{return quote.Count+" 人";}}
        [DataSourceProperty] public string CallReady {get{return quote.Count(x=>x.Ready)+" 人";}}
        [DataSourceProperty] public string CallBlocked {get{return quote.Count(x=>!x.Ready)+" 人";}}
        private void NotifyRecall()
        {
            Notify("RecallTools","SquadButton","RecallSheet","RoutePaging","CanCallGroup","RecallCallText",
                "CallTotal","CallReady","CallBlocked","RecordAction","PostingPreview","PostingSummary","CanRecallHere");
        }
        private void ClearRecallSelection()
        {
            recallPicked.Clear();recallPicking=false;quote.Clear();routes.Clear();shownRoutes.Clear();
            reviewedPosting=null;reviewedSite=null;
        }
        private void NarrowSelection()
        {
            if(!RecallTools || recallPicked.Count==0)return;
            recallPicked.IntersectWith(visible);
            recallPicked.RemoveWhere(p=>!p.Stationed || p.Ordered || p.OnMarch);
        }
        private void ToggleRecallPerson(Person p)
        {
            if(!RecallTools || !recallPicking || !book.AtPost(p))return;
            if(p.Ordered || p.OnMarch){Tip("此人已有调令，不重复下令。");return;}
            if(!recallPicked.Remove(p))recallPicked.Add(p);
            Redraw(false);
            Tip("已选 "+recallPicked.Count+" 人，点姓名可增减。确认后才会下达调令。");
        }
        private void MarkForRecall(IEnumerable<Person> candidates)
        {
            if(!RecallTools || !ShowCard)return;
            recallPicking=true;
            foreach(var p in candidates)if(p.Stationed&&!p.Ordered&&!p.OnMarch)recallPicked.Add(p);
            Redraw(false);
            Tip("已选 "+recallPicked.Count+" 人，略过已有调令者。点姓名可增减，缩小范围会取消范围外勾选。");
        }
        public void ExecuteRecallPage(){MarkForRecall(Soldiers.Select(x=>x.Person));}
        public void ExecuteClearCalls()
        {
            if(!RecallTools || !ShowCard)return;
            ClearRecallSelection();Redraw(false);Tip("已清空本次选择，原有调令不变。");
        }
        private List<OrderLine> QuoteSelection()
        {
            var lines=new List<OrderLine>();
            var distances=new Dictionary<string,RecallPlan>();
            bool native=PlanRecall==(Func<Person,RecallPlan>)MusterBehavior.QuoteRecall;
            foreach(var p in RecallCandidates().OrderBy(x=>x.No))
            {
                var plan=!book.AtPost(p)?RecallPlan.Refused("已离开驻地"):
                    (p.Ordered||p.OnMarch)?RecallPlan.Refused("已有调令"):
                    native?MusterBehavior.QuoteForGroup(p,distances):PlanRecall(p);
                lines.Add(new OrderLine{Person=p,Posting=p.Posting,Post=p.Post,Owner=p.PostOwner,Days=plan.Days,Hour=plan.Hour,Reason=plan.Error??""});
            }
            return lines;
        }
        private void ShowRoutes()
        {
            shownRoutes.Clear();
            foreach(var row in routes.Skip(detailPage*RouteCount).Take(RouteCount))shownRoutes.Add(row);
        }
        private void ShowQuote(List<OrderLine> next)
        {
            quote=next;
            routes.Clear();
            foreach(var g in next.GroupBy(x=>new{x.Post,x.Days,x.Reason}).OrderBy(x=>x.Key.Reason.Length>0)
                .ThenBy(x=>x.Key.Days).ThenBy(x=>x.Key.Post))
            {
                bool ok=g.First().Ready;
                routes.Add(new RosterChoiceVM("",Clip(Place(g.First().Person),8),ok,null,
                    ok?"预计 "+g.Key.Days+" 天后归队":Clip(g.Key.Reason,15),"","","",g.Count()+" 人"));
            }
            string title=reviewedPosting==null?"批量调回驻军":"调回第"+reviewedPosting.Id+"批";
            OpenDetail(30,title,"令",Enumerable.Repeat("",(routes.Count+RouteCount-1)/RouteCount));
            ShowRoutes();
            Tip(quote.Any(x=>x.Ready)?"仅向可调人员下令，暂不可调者留守原驻地。":"所选驻军暂不可调动，请核对驻地与战况。");
        }
        public void ExecuteCallGroup()
        {
            if(!CanRecallHere)return;
            reviewedPosting=WholePosting?SelectedPosting:null;
            reviewedSite=reviewedPosting==null?null:visible[0].Post;
            var next=QuoteSelection();
            if(next.Count==0){RefreshGroups(true);Tip("本批已无驻军。");return;}
            ShowQuote(next);
        }
        private void CommitGroup()
        {
            if(!RecallTools || !RecallSheet || !quote.Any(x=>x.Ready))return;
            var current=QuoteSelection();
            if(current.Count==0 || (reviewedPosting==null && quote.Any(x=>x.Person.Posting!=x.Posting)))
            {
                ClearRecallSelection();RefreshGroups(true);Tip("调防批次已变，请重新选择。本次未下令。");return;
            }
            if(current.Count!=quote.Count || !current.Zip(quote,(x,y)=>x.Same(y)).All(ok=>ok))
            {
                ShowQuote(current);Tip("驻地、归期或可调人数已变，请重新核对。本次未下令。");return;
            }
            int sent=0;
            foreach(var line in current.Where(x=>x.Ready))
            {
                SetRecallOrder(line.Person,line.Hour,line.Days);sent++;
            }
            ClearRecallSelection();RefreshGroups(true);Notify("OrderLabel");
            Tip("已下达 "+sent+" 份调令，略过 "+(current.Count-sent)+" 人。可在「调令」中查看归期。");
        }
        private void SetRecallOrder(Person p,long hour,int days)
        {
            p.DueHour=hour+24L*days;
            p.WaitReason="";
            p.Note(date,"调回主队 · 从"+Place(p)+"奉调 · 预计 "+days+" 天");
        }
    }
}
