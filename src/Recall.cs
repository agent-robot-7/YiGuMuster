using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using TaleWorlds.Library;

namespace YiGuMuster
{
    internal sealed partial class Person
    {
        // No shadow party or spare troop is created. A pending soldier remains
        // in the real garrison until a successful, verified roster transfer.
        internal long DueHour;
        internal string WaitReason="";
        internal bool Ordered {get{return Stationed && DueHour>0;}}
        internal void ClearOrder(){DueHour=0;WaitReason="";}
    }

    internal sealed partial class Book
    {
        internal IEnumerable<Person> Orders()
        {
            return Posts.Values.SelectMany(post=>post).Where(p=>p.Ordered);
        }
        internal bool AtPost(Person p)
        {
            List<Person> list;
            return p!=null && p.Stationed && p.No>=1 && p.No<=All.Count && All[p.No-1]==p &&
                Posts.TryGetValue(p.Post,out list) && list.Contains(p);
        }
        internal void WriteOrders(System.IO.BinaryWriter writer)
        {
            var orders=Orders().ToArray();
            // A zero-length block still delimits the following optional archive.
            writer.Write((byte)1);
            writer.Write(orders.Length);
            foreach(var p in orders){writer.Write(p.No);writer.Write(p.DueHour);}
        }
        internal void ReadOrders(System.IO.BinaryReader reader)
        {
            int extension=reader.BaseStream.ReadByte();
            if(extension<0)return;
            if(extension!=1)throw new InvalidDataException("Unknown order extension");
            int count=reader.ReadInt32();
            if(count<0 || count>All.Count)throw new InvalidDataException("Order count");
            for(int i=0;i<count;i++)
            {
                int n=reader.ReadInt32();long due=reader.ReadInt64();
                if(n<1 || n>All.Count || due<=0 || due>int.MaxValue || !All[n-1].Stationed || All[n-1].Ordered)
                    throw new InvalidDataException("Invalid recall");
                All[n-1].DueHour=due;
            }
        }
        // Only the transaction callback touches the native parties. It must
        // either verify both sides of a one-unit move or report a failure.
        internal bool TryArrive(Person p,long hour,string date,Func<Person,string> move)
        {
            if(!AtPost(p) || !p.Ordered || hour<p.DueHour)return false;
            var post=Posts[p.Post];
            List<Person> group;
            if(Active.TryGetValue(p.Kind,out group) && group.Contains(p))return false;
            var reason=move(p);
            if(reason!=null){p.WaitReason=reason;return false;}
            string name=p.PostName;
            post.Remove(p);
            if(post.Count==0)Posts.Remove(p.Post);
            Unpost(p);
            Members(p.Kind).Add(p);
            p.Note(date,"奉调从"+name+"归队 · "+p.Unit+(p.Wounded?" · 负伤":""));
            return true;
        }
    }

    internal sealed class RecallPlan
    {
        internal string Error="";
        internal int Days;
        internal long Hour;
        internal static RecallPlan Refused(string reason){return new RecallPlan{Error=reason};}
        internal static RecallPlan Route(double distance,long hour)
        {
            // Fixed marching speed of four campaign distance units per hour.
            if(distance<0 || double.IsNaN(distance) || double.IsInfinity(distance) || distance>96000)
                return Refused("未找到可通行的陆路。");
            return new RecallPlan{Days=Math.Max(1,(int)Math.Ceiling(distance/96.0)),Hour=hour};
        }
    }

    public sealed partial class RosterVM
    {
        internal Func<Person,RecallPlan> PlanRecall=MusterBehavior.QuoteRecall;
        internal Func<long> ReadHour=MusterBehavior.RecallHour;
        private Person subject,recallAnchor41;
        private string recallPost41,recallOwner41;
        private PostBatch recallPosting41;
        private int proposedDays;
        [DataSourceProperty] public string OrderLabel {get{return "调令 "+(book.Orders().Count()+book.Marching.Count(p=>p.OnMarch));}}
        [DataSourceProperty] public bool OrderPanel {get{return detail==12 || detail==13;}}
        [DataSourceProperty] public bool TextPanel {get{return RegularPanel && !OrderPanel;}}
        [DataSourceProperty] public string OriginLabel {get{return subject==null?"":Clip(Place(subject),7);}}
        [DataSourceProperty] public string CalledName {get{return subject==null?"":FontText.Visible(subject.Name);}}
        [DataSourceProperty] public string CalledNumber {get{return subject==null?"":"军籍 "+subject.Number;}}
        [DataSourceProperty] public string CalledUnit {get{return subject==null?"":Clip(subject.Unit,13);}}
        [DataSourceProperty] public string CalledState {get{return subject==null?"":subject.Wounded?"负伤":"健康";}}
        [DataSourceProperty] public string ArrivalText {get{return subject==null?"":subject.Ordered?Duration(subject):"预计 "+proposedDays+" 天后归队";}}
        [DataSourceProperty] public string OrderHint {get{return detail==13?"撤令后继续留守原驻地":"按当前陆路距离计算，确认后开始计时";}}
        public void ExecuteOrders()
        {
            SwitchSection(11);
            Tip("点「查看调令」查进度。驻军召回可逐人撤销，分队调遣还可整批撤令。");
        }
        private string OrderStatus(Person p)
        {
            long left=p.DueHour-ReadHour();
            return left>24?"余 "+((left+23)/24)+" 天":left>0?"余 "+left+" 时":"待归队";
        }
        private string Duration(Person p)
        {
            long left=p.DueHour-ReadHour();
            if(left<=0)return p.WaitReason.Length==0?"已到期，等待下次核对。":"暂缓归队 · "+p.WaitReason;
            long days=left/24,h=left%24;
            return "预计还需 "+(days>0?days+" 天 ":"")+(h>0?h+" 小时":"");
        }
        private void Blocked(string reason)
        {
            OpenDetail(14,"暂不能下令","令",new[]{reason+"\n\n士兵仍在原驻地，未扣减兵力。"});
            Tip("确认驻地权限与战况后再试。");
        }
        public void ExecuteRecall()
        {
            if(!ShowCard || GraphOpen || !book.AtPost(Card.Person))return;
            if(Card.Person.OnMarch){ReadMarch(Card.Person,false);return;}
            ReviewRecall41(Card.Person);
        }
        private void PickRecall41()
        {
            if(!ShowCard || GraphOpen || PickOpen)return;
            var candidates=book.Posts.Values.SelectMany(list=>list)
                .Where(p=>p.Stationed && !p.OnMarch && !p.Ordered).OrderBy(p=>p.No).ToList();
            if(candidates.Count==0){Tip("暂无可调回的驻军，请核对已有调令。");return;}
            PickOne41("从驻军调回部队",candidates,p=>{
                if(!ShowCard || !book.AtPost(p) || p.OnMarch || p.Ordered)
                {Tip("驻军状态变化，请重新选择。");return;}
                ReviewRecall41(p);
            },"核对归期",p=>Place(p)+(p.Posting==null?"":" · 第"+p.Posting.Id+"批")+(p.Wounded?" · 负伤":""));
        }
        private void ReviewRecall41(Person p)
        {
            // Keep the roster selection untouched. The order belongs to the ID
            // on the review sheet, even if the roster is filtered to another fort.
            subject=p;recallAnchor41=Card.Person;
            recallPost41=p.Post;recallOwner41=p.PostOwner;recallPosting41=p.Posting;
            if(p.Ordered)
            {
                OpenDetail(13,"调令详情","令",new[]{""});
                Tip("查看调令不会改变归队时间，按 Esc 可返回。");return;
            }
            var plan=PlanRecall(p);
            if(plan.Error.Length>0){Blocked(plan.Error);return;}
            proposedDays=plan.Days;
            OpenDetail(12,"调回部队","令",new[]{""});
            Tip("确认后可在右上方「调令」查看进度。");
        }
        private void CommitRecall()
        {
            if(!HaveCard || !ShowValidOrder()){ExecuteBack();Tip("驻军状态变化，请重新选择。");return;}
            var p=subject;
            bool cancel=detail==13;
            if(cancel){p.ClearOrder();p.Note(date,"撤销调令 · 留守"+Place(p));}
            else
            {
                var plan=PlanRecall(p);
                if(plan.Error.Length>0){Blocked(plan.Error);return;}
                if(plan.Days!=proposedDays){ReviewRecall41(p);Tip("距离发生变化，请核对新的归队时间。");return;}
                SetRecallOrder(p,plan.Hour,plan.Days);
            }
            subject=null;
            Redraw(section==11);
            Notify("OrderLabel");
            Tip(cancel?p.Name+" 已撤令，继续留守"+Place(p)+"。":p.Name+" 已接令，预计 "+proposedDays+" 天后归队。");
        }
        private bool ShowValidOrder()
        {
            return subject!=null && Card.Person==recallAnchor41 && book.AtPost(subject) &&
                subject.Post==recallPost41 && subject.PostOwner==recallOwner41 && subject.Posting==recallPosting41 &&
                !subject.OnMarch && subject.Ordered==(detail==13);
        }
    }
}
