using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // Work only with confirmed upgrade counts. Never touch native money, XP,
    // troops or equipment. An instance lives for a single roster transaction.
    internal sealed class Promotion55
    {
        private readonly UpgradeTree55 tree;
        private readonly Dictionary<int,string[]> lines;
        internal Promotion55(UpgradeTree55 tree,Dictionary<int,string[]> lines)
        {
            this.tree=tree;this.lines=lines;
        }

        internal sealed class Route
        {
            internal string Goal;
            internal string[] Next;
        }
        private readonly Dictionary<string,Dictionary<string,Route>> routes=
            new Dictionary<string,Dictionary<string,Route>>(StringComparer.Ordinal);
        private Route RouteTo(string from,string goal)
        {
            if(String.IsNullOrEmpty(from) || String.IsNullOrEmpty(goal) || from==goal)return null;
            Dictionary<string,Route> byGoal;
            if(!routes.TryGetValue(from,out byGoal))routes.Add(from,byGoal=new Dictionary<string,Route>(StringComparer.Ordinal));
            Route saved;
            if(byGoal.TryGetValue(goal,out saved))return saved;
            var next=tree.Children(from).Select(id=>new {Id=id,Steps=tree.Distance(id,goal)})
                .Where(x=>x.Steps>=0).OrderBy(x=>x.Steps).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            return byGoal[goal]=next.Length==0?null:new Route{Goal=goal,Next=next.Select(x=>x.Id).ToArray()};
        }
        internal Route For(Person person)
        {
            string[] chain;
            if(!lines.TryGetValue(person.No,out chain))return null;
            foreach(string goal in chain)
            {
                var route=RouteTo(person.Kind,goal);
                if(route!=null)return route;
            }
            return null;
        }

        private sealed class Place
        {
            internal int Free;
            internal readonly List<Person> Members=new List<Person>();
            internal readonly List<Choice> Flexible=new List<Choice>();
        }
        private sealed class Choice
        {
            internal Person Soldier;
            internal Route Path;
            internal Place Assigned;
        }

        // If two lines rejoin at a later tier, a soldier may have more than
        // one valid next step. Move him to a free alternative before rejecting
        // a comrade who can only take his slot. Never move a healthy pick for
        // a wounded one or displace somebody onto an unrelated branch.
        private static bool Match(Choice pick,Dictionary<string,Place> seats,HashSet<Place> seen)
        {
            foreach(var id in pick.Path.Next)
            {
                Place seat;
                if(!seats.TryGetValue(id,out seat) || seat.Free<=0)continue;
                seat.Free--;
                pick.Assigned=seat;
                if(pick.Path.Next.Length>1)seat.Flexible.Add(pick);
                return true;
            }
            foreach(var id in pick.Path.Next)
            {
                Place seat;
                if(!seats.TryGetValue(id,out seat) || seat.Flexible.Count==0 || !seen.Add(seat))continue;
                for(int i=seat.Flexible.Count-1;i>=0;i--)
                {
                    if(!Match(seat.Flexible[i],seats,seen))continue;
                    seat.Flexible.RemoveAt(i);
                    pick.Assigned=seat;
                    if(pick.Path.Next.Length>1)seat.Flexible.Add(pick);
                    return true;
                }
            }
            return false;
        }

        internal Dictionary<string,List<Person>> Split(IEnumerable<Person> soldiers,IList<Promotion> confirmed)
        {
            var seats=confirmed.ToDictionary(x=>x.To,x=>new Place{Free=x.Count},StringComparer.Ordinal);
            var choices=soldiers.OrderBy(x=>x.No).Select(x=>new Choice{Soldier=x,Path=For(x)}).ToList();
            // Preserve the old event order when there is no officer preference.
            var order=confirmed.Select(x=>x.To);
            if(choices.Any(x=>x.Path!=null))order=order.OrderBy(id=>id,StringComparer.Ordinal);
            var targets=order.Select(id=>seats[id]).ToList();
            var seen=new HashSet<Place>();
            foreach(bool hurt in new[]{false,true})
            {
                var pool=choices.Where(c=>c.Soldier.Wounded==hurt).ToList();
                foreach(var c in pool)
                {
                    if(c.Path==null)continue;
                    seen.Clear();
                    Match(c,seats,seen);
                }
                // Spend other quotas on uncommitted soldiers first. For
                // example, save a spearman for later if only swords were bought.
                int at=0;
                foreach(var c in pool.Where(x=>x.Assigned==null).OrderBy(x=>x.Path!=null))
                {
                    while(at<targets.Count && targets[at].Free==0)at++;
                    if(at==targets.Count)break;
                    c.Assigned=targets[at];c.Assigned.Free--;
                }
                foreach(var c in pool)if(c.Assigned!=null)c.Assigned.Members.Add(c.Soldier);
                foreach(var seat in targets)seat.Flexible.Clear();
                if(!targets.Any(x=>x.Free>0))break;
            }
            return seats.ToDictionary(x=>x.Key,x=>x.Value.Members,StringComparer.Ordinal);
        }
    }

    internal sealed partial class Book
    {
        private void ApplyPromotions55(Roll roll)
        {
            if(roll.Changes.Count==0)return;
            var batches=roll.Changes.GroupBy(x=>x.From).OrderBy(g=>roll.Groups[g.Key].Kind.Tier)
                .Select(g=>new{From=g.Key,Moves=g.GroupBy(x=>x.To).Select(t=>
                    new Promotion{From=g.Key,To=t.Key,Count=t.Sum(x=>x.Count)}).ToList()}).ToList();
            // Snapshot before changing the first officer, including returnees
            // from garrisons and detachments already restored by PrepareTransfer.
            var lines=OfficerLines55(batches.SelectMany(g=>Members(g.From)));
            var plan=new Promotion55(roll.Tree55??new UpgradeTree55(),lines);
            bool progressed;
            do
            {
                progressed=false;
                foreach(var group in batches)
                {
                    var from=Members(group.From);
                    if(from.Count==0 || group.Moves.All(m=>m.Count==0))continue;
                    var picks=plan.Split(from,group.Moves);
                    var taken=new HashSet<Person>(picks.Values.SelectMany(x=>x));
                    if(taken.Count==0)continue;
                    from.RemoveAll(taken.Contains);
                    foreach(var move in group.Moves)
                    {
                        var unit=roll.Groups[move.To].Kind;
                        var to=Members(move.To);
                        foreach(var p in picks[move.To])
                        {
                            p.Note(roll.Date,"晋升 · "+p.Unit+" → "+unit.Label);
                            p.Kind=unit.Id;p.Unit=unit.Label;to.Add(p);
                            move.Count--;
                        }
                    }
                    progressed=true;
                }
            }while(progressed && batches.Any(g=>g.Moves.Any(m=>m.Count>0)));
        }

        // Planning is read-only. Show headcounts, not a claim that every
        // man has enough XP, equipment or money to upgrade today.
        internal List<string> PromotionGuide55(Person p,UpgradeTree55 tree,Func<string,string> label)
        {
            var result=new List<string>();
            if(!Regular40(p))return result;
            List<Person> pool;
            if(!p.Active || !Active.TryGetValue(p.Kind,out pool))pool=new List<Person>{p};
            var plan=new Promotion55(tree,OfficerLines55(pool));
            var route=plan.For(p);
            if(route!=null)
            {
                result.Add("此人优先    "+label(route.Next[0]));
                if(route.Next[0]!=route.Goal)result.Add("长官兵种    "+label(route.Goal));
            }
            if(!p.Active || pool.Count<2)return result;
            var fit=pool.Where(x=>!x.Wounded).ToList();
            var advice=fit.Select(plan.For).Where(x=>x!=null).Select(x=>x.Next[0]).ToList();
            if(advice.Count==0)return result;
            result.Add("主队"+p.Unit+"    可战 "+fit.Count+" 人");
            foreach(var g in advice.GroupBy(x=>x).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal))
                result.Add("宜升    "+label(g.Key)+"    "+g.Count()+" 人");
            if(advice.Count<fit.Count)result.Add("未定兵系    "+(fit.Count-advice.Count)+" 人");
            result.Add("实升人数以部队界面为准。");
            return result;
        }
    }
}
