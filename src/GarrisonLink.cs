using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // One transient receipt per native call. It never owns or modifies a native roster.
    internal sealed class GarrisonLink
    {
        internal string ColumnId,Leader,ColumnName,Site,Owner,SiteName;
        internal Roll BeforeField,BeforePost,AfterField,AfterPost;
        internal bool Taking,Disband,Handled;

        // LeaveTroopsToGarrison raises a receipt with the exact units transferred.
        // Rebuild the two earlier totals without writing to either native roster.
        internal static Roll Adjust(Roll stock,Roll delta,int sign)
        {
            var result=new Roll();
            foreach(var g in stock.Groups.Values)
            {
                var copy=result.Get(g.Kind);
                copy.Count=g.Count;copy.Wounded=g.Wounded;
            }
            foreach(var row in delta.Groups.Values)
            {
                var copy=result.Get(row.Kind);
                copy.Count+=sign*row.Count;copy.Wounded+=sign*row.Wounded;
                if(copy.Wounded<0 || copy.Count<copy.Wounded)return null;
            }
            return result;
        }
        internal bool Receipt(Roll donated)
        {
            if(donated==null || donated.Groups.Count==0 || AfterPost==null || AfterField==null)return false;
            BeforePost=Adjust(AfterPost,donated,-1);
            BeforeField=Adjust(AfterField,donated,1);
            return BeforePost!=null && BeforeField!=null;
        }

        // Split an army withdrawal into disjoint portions. Never count the same
        // decrease from the post twice when multiple family parties visit together.
        internal Roll Allocate(Roll remaining,Roll actual)
        {
            var portion=new Roll();
            foreach(var prior in remaining.Groups.Values)
            {
                Group after,old,post;
                if(!AfterField.Groups.TryGetValue(prior.Kind.Id,out after))continue;
                BeforeField.Groups.TryGetValue(prior.Kind.Id,out old);
                actual.Groups.TryGetValue(prior.Kind.Id,out post);
                int injured=Math.Min(prior.Wounded-(post==null?0:post.Wounded),
                    after.Wounded-(old==null?0:old.Wounded));
                int healthy=Math.Min(prior.Count-prior.Wounded-(post==null?0:post.Count-post.Wounded),
                    after.Count-after.Wounded-(old==null?0:old.Count-old.Wounded));
                if(healthy<=0 && injured<=0)continue;
                var row=portion.Get(prior.Kind);
                row.Wounded=Math.Max(injured,0);row.Count=row.Wounded+Math.Max(healthy,0);
            }
            if(portion.Groups.Count==0)return remaining;
            BeforePost=remaining;AfterPost=Adjust(remaining,portion,-1);
            return AfterPost??remaining;
        }
    }

    internal sealed partial class Book
    {
        // Both sides have to agree on the kind and wound state. A one-sided
        // reduction (desertion, casualties or dismissal) is not a transfer.
        internal int FollowGarrison(GarrisonLink link,Roll now)
        {
            if(link==null || link.Handled || now==null)return 0;
            link.Handled=true;
            if(String.IsNullOrEmpty(link.Site) || String.IsNullOrEmpty(link.SiteName) ||
                String.IsNullOrEmpty(link.ColumnId) || String.IsNullOrEmpty(link.Leader) ||
                String.IsNullOrEmpty(link.ColumnName) || String.IsNullOrEmpty(link.Owner) ||
                link.BeforeField==null || link.BeforePost==null || link.AfterField==null || link.AfterPost==null ||
                (link.Disband && link.Taking))return 0;
            List<Person> source;
            if(!(link.Taking?Posts.TryGetValue(link.Site,out source):Columns.TryGetValue(link.ColumnId,out source)))return 0;
            var before=link.Taking?link.BeforePost:link.BeforeField;
            var after=link.Taking?link.AfterPost:link.AfterField;
            var received=link.Taking?link.AfterField:link.AfterPost;
            var prior=link.Taking?link.BeforeField:link.BeforePost;
            // A skipped call, a cancelled donation or a no-op must not fire
            // reconciliation while the game is still arranging the parties.
            if(!source.Any(p=>Moved(before,after,received,prior,p.Kind,true)>0 ||
                    Moved(before,after,received,prior,p.Kind,false)>0))return 0;

            CheckPost(link.Site,link.Owner,link.BeforePost,now);
            CheckColumn(link.ColumnId,link.Leader,link.BeforeField,now);
            if(!(link.Taking?Posts.TryGetValue(link.Site,out source):Columns.TryGetValue(link.ColumnId,out source)))return 0;
            var target=new Transfer{Column=link.Taking,Id=link.ColumnId,Owner=link.Leader};
            var moved=new List<Person>();
            foreach(var group in source.GroupBy(p=>new{p.Kind,p.Wounded}))
            {
                var k=group.Key;
                int count=Number(before,k.Kind,k.Wounded);
                int left=Number(after,k.Kind,k.Wounded);
                int n=Moved(before,after,received,prior,k.Kind,k.Wounded);
                if(n<=0 || count<group.Count() || left<0)continue;
                // Match a compatible pending order first. For otherwise indistinguishable
                // slots prefer registered people, then anonymous slots, then conflicting
                // orders. Never generate a person for an anonymous slot.
                var matching=group.OrderBy(p=>ManualRank(p,target))
                    .ThenBy(p=>p.Marching==null?long.MaxValue:p.Marching.Due).ThenBy(p=>p.No).ToList();
                int available=matching.Count(p=>!p.Ordered && ManualRank(p,target)<2);
                int known=Math.Min(n,Math.Max(available,n-(count-group.Count())));
                moved.AddRange(matching.OrderBy(p=>p.Ordered).Take(known));
            }
            if(moved.Count>0)
            {
                var chosen=new HashSet<Person>(moved);
                source.RemoveAll(chosen.Contains);
                if(source.Count==0)
                {
                    if(link.Taking)Posts.Remove(link.Site);
                    else Columns.Remove(link.ColumnId);
                }
                var dest=link.Taking?Column(link.ColumnId):At(link.Site);
                PostBatch posting=null;
                foreach(var p in moved)
                {
                    if(p.Ordered)p.Note(now.Date,"撤销调令 · 已随"+link.ColumnName+"离开驻地");
                    bool early=ManualMarch(p,target,now.Date);
                    if(link.Taking)
                    {
                        Unpost(p);
                        p.ColumnId=link.ColumnId;p.ColumnLeader=link.Leader;p.ColumnName=link.ColumnName;
                        if(!early)p.Note(now.Date,"调入"+link.ColumnName+" · 自"+link.SiteName+"驻军调出 · "+p.Unit);
                    }
                    else
                    {
                        p.ClearColumn();p.ClearOrder();
                        p.Post=link.Site;p.PostOwner=link.Owner;p.PostName=link.SiteName;
                        EnlistPost(ref posting,p,now.Date,link.ColumnName,link.ColumnName+
                            (link.Disband?"解散，编入驻军":"留兵驻守")+" · "+p.Unit);
                    }
                    p.Squad=false;
                    dest.Add(p);
                }
            }
            CheckPost(link.Site,link.Owner,link.AfterPost,now);
            CheckColumn(link.ColumnId,link.Leader,link.AfterField,now);
            AuditMarches(now.Date);
            return moved.Count;
        }
        private static int Moved(Roll before,Roll after,Roll received,Roll prior,string kind,bool hurt)
        {
            return Math.Min(Number(before,kind,hurt)-Number(after,kind,hurt),
                Number(received,kind,hurt)-Number(prior,kind,hurt));
        }

        // A peaceful change of ownership can keep the actual garrison in place.
        // A conquest must never give the old identities to the conqueror's soldiers.
        internal void ReassignPost(string id,string former,string next,Roll stock,Roll now,bool kept,bool own)
        {
            List<Person> people;
            if(!Posts.TryGetValue(id,out people) || former==next || String.IsNullOrEmpty(next))return;
            foreach(var p in people.ToArray())
            {
                if(p.PostOwner==next)continue;
                if(!kept || stock==null || p.PostOwner!=former)
                {
                    EndPosting(p,now,"驻地易主，去向未明");
                    continue;
                }
                if(p.OnMarch)CancelMarch(p,now.Date,"驻地易主");
                if(p.Ordered){p.ClearOrder();p.Note(now.Date,"撤销调令 · 驻地易主");}
                p.PostOwner=next;
                p.Note(now.Date,"调防 · "+p.PostName+"易主，仍在原城驻守"+(own?"":"，已不属本家"));
            }
            people.RemoveAll(p=>!p.Stationed);
            if(people.Count==0)Posts.Remove(id);
            else if(stock!=null)CheckPost(id,next,stock,now);
            AuditMarches(now.Date);
        }
    }
}
