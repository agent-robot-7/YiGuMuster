using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // A dispatch is an instruction to hand off a real member at a later hour.
    // The source remains authoritative for combat, promotion and manual moves.
    internal sealed class March
    {
        internal const string Main="main";
        internal string From,FromOwner,FromName,To,Leader,Name,Wait="";
        internal int Batch;
        internal long Start,Due;
        internal static string Location(Person p)
        {
            return p.Active?Main:p.Detached?"c/"+p.ColumnId:p.Stationed?"g/"+p.Post:"";
        }
        internal static string Owner(Person p){return p.Detached?p.ColumnLeader:p.Stationed?p.PostOwner:"";}
        internal static string Origin(Person p){return p.Detached?p.ColumnName:p.Stationed?p.PostName+"驻军":"主队";}
        internal static bool Destination(string id,string leader)
        {
            return id==Main?leader=="":id!=null && id.StartsWith("c/",StringComparison.Ordinal) &&
                id.Length>2 && !String.IsNullOrEmpty(leader);
        }
        internal bool Current(Person p)
        {
            return From.Length!=0 && From!=To && Location(p)==From && FromOwner==Owner(p) && !p.Ordered;
        }
        internal string Route {get{return FromName+" 至 "+Name;}}
        internal static string Span(long hours)
        {
            return hours<=0?"待交接":hours<24?hours+" 时":hours/24+" 天"+(hours%24==0?"":" "+hours%24+" 时");
        }
    }

    internal sealed partial class Person
    {
        internal March Marching;
        internal bool OnMarch {get{return Marching!=null && Marching.Current(this);}}
    }

    internal sealed class MarchPlan
    {
        internal string To,Name,Leader="",Error="";
        internal long Hour;
        internal int Free,Reserved,Size,Limit;
        internal readonly Dictionary<string,int> Travel=new Dictionary<string,int>();
        internal readonly List<Person> People=new List<Person>();
        internal int InPlace;
        internal bool Ready {get{return Error.Length==0 && People.Count>0 && Free>=People.Count;}}
        internal int Hours(Person p){return Travel[March.Location(p)];}
        internal string Timing
        {
            get
            {
                if(Travel.Count==0)return "待核对";
                int lo=Travel.Values.Min(),hi=Travel.Values.Max();
                return March.Span(lo)+(hi==lo?"":" 至 "+March.Span(hi));
            }
        }
        internal bool Same(MarchPlan other)
        {
            return other!=null && Ready && other.Ready && To==other.To && Leader==other.Leader &&
                Name==other.Name && Free==other.Free && InPlace==other.InPlace &&
                People.SequenceEqual(other.People) && Travel.Count==other.Travel.Count &&
                Travel.All(pair=>other.Travel.ContainsKey(pair.Key) && other.Travel[pair.Key]==pair.Value);
        }
        internal static int Duration(float distance)
        {
            if(float.IsNaN(distance)||float.IsInfinity(distance)||distance<0||distance>96000)return 0;
            return distance<=1f?1:Math.Max(1,(int)Math.Ceiling(distance/96.0))*24;
        }
        internal void Capacity(int size,int limit,int reserved)
        {
            Size=size;Limit=limit;Reserved=reserved;
            Free=Math.Max(0,limit-size-reserved);
            if(Free<People.Count && Error.Length==0)Error="缺 "+(People.Count-Free)+" 个名额";
        }
    }

    internal sealed partial class Book
    {
        internal readonly HashSet<Person> Marching=new HashSet<Person>();
        internal void CancelMarch(Person p,string date,string why)
        {
            if(p==null || !Marching.Remove(p))return;
            var order=p.Marching;p.Marching=null;
            if(order!=null && p.Exit.Length==0)p.Note(date,"撤销调令 · "+order.Route+" · "+why);
        }
        // Native troop management can complete an outstanding march early.
        // A compatible named order takes priority within the same injury pool.
        private static int ManualRank(Person p,Transfer t)
        {
            if(!p.OnMarch)return 1;
            if(t==null)return p.Marching.To==March.Main?0:2;
            return t.Column && p.Marching.To=="c/"+t.Id && p.Marching.Leader==t.Owner?0:2;
        }
        private bool ManualMarch(Person p,Transfer target,string date)
        {
            if(!p.OnMarch)return false;
            if(ManualRank(p,target)!=0){CancelMarch(p,date,"另行调动");return false;}
            p.Note(date,"调遣抵达 · "+p.Marching.Route+" · "+p.Unit+" · 提前交接");
            Marching.Remove(p);p.Marching=null;
            return true;
        }
        internal int LeaderRelief(string key,string leader,string date)
        {
            var invalid=Marching.Where(p=>(p.Marching.To==key && p.Marching.Leader!=leader) ||
                (p.Marching.From==key && p.Marching.FromOwner!=leader)).ToList();
            foreach(var p in invalid)CancelMarch(p,date,"分队主将已更换");
            return invalid.Count;
        }
        internal void AuditMarches(string date)
        {
            foreach(var p in Marching.Where(x=>!x.OnMarch).ToArray())
                CancelMarch(p,date,"军籍或所部已变更");
        }
        internal bool GiveOrders(MarchPlan plan,string date)
        {
            if(plan==null || !plan.Ready || !March.Destination(plan.To,plan.Leader) ||
                String.IsNullOrEmpty(plan.Name) || plan.Hour<0 || plan.Hour>int.MaxValue-24001 ||
                plan.People.Distinct().Count()!=plan.People.Count)return false;
            foreach(var p in plan.People)
            {
                int hours;
                if(!OwnSoldier(p) || p.Ordered || p.Marching!=null || March.Location(p)=="" ||
                    March.Location(p)==plan.To || !plan.Travel.TryGetValue(March.Location(p),out hours) ||
                    hours<=0 || hours>24000)return false;
            }
            var used=new HashSet<int>(Marching.Select(p=>p.Marching.Batch));
            int batch=1;while(used.Contains(batch))batch++;
            foreach(var p in plan.People)
            {
                var order=p.Marching=new March{From=March.Location(p),FromOwner=March.Owner(p),
                    FromName=March.Origin(p),To=plan.To,Leader=plan.Leader,Name=plan.Name,
                    Start=plan.Hour,Due=plan.Hour+plan.Hours(p),Batch=batch};
                Marching.Add(p);
                p.Note(date,"奉调 · "+order.Route+" · "+p.Unit+" · 预计 "+March.Span(order.Due-order.Start));
            }
            return true;
        }
        internal bool DeliverMarch(Person p,long now,string date,Func<Person,March,string> move)
        {
            if(!OwnSoldier(p) || !Marching.Contains(p) || !p.OnMarch || now<p.Marching.Due)return false;
            var order=p.Marching;
            List<Person> source,dest;
            bool found=p.Active?Active.TryGetValue(p.Kind,out source):p.Detached?
                Columns.TryGetValue(p.ColumnId,out source):Posts.TryGetValue(p.Post,out source);
            bool home=order.To==March.Main;
            if(!found || !source.Contains(p) || !March.Destination(order.To,order.Leader))
            {order.Wait="军籍待核对";return false;}
            string id=home?"":order.To.Substring(2);
            if((home?Active.TryGetValue(p.Kind,out dest):Columns.TryGetValue(id,out dest)) &&
                (dest.Contains(p) || (!home && dest.Any(x=>x.ColumnLeader!=order.Leader))))
            {order.Wait="收兵方军籍待核对";return false;}
            var error=move(p,order);
            if(error!=null){order.Wait=error;return false;}
            source.Remove(p);
            if(p.Active){if(source.Count==0)Active.Remove(p.Kind);}
            else if(p.Detached){if(source.Count==0)Columns.Remove(p.ColumnId);p.ClearColumn();}
            else{if(source.Count==0)Posts.Remove(p.Post);Unpost(p);}
            if(home)Members(p.Kind).Add(p);
            else
            {
                p.ColumnId=id;p.ColumnName=order.Name;p.ColumnLeader=order.Leader;
                p.Squad=false;Column(id).Add(p);
            }
            Marching.Remove(p);p.Marching=null;
            p.Note(date,"调遣抵达 · "+order.Route+" · "+p.Unit+(p.Wounded?" · 负伤":""));
            return true;
        }
    }
}
