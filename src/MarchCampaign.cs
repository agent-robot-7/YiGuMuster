using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        private sealed class Endpoint
        {
            internal MobileParty Party;
            internal string Key,Name,Leader;
            internal Settlement Fort;
        }
        private Dictionary<string,Endpoint> MarchParties()
        {
            var result=new Dictionary<string,Endpoint>();
            var main=MobileParty.MainParty;
            if(main!=null)result[March.Main]=new Endpoint{Key=March.Main,Name="主队",Leader="",Party=main};
            foreach(var party in MobileParty.AllLordParties)
            {
                string id,name,owner;
                if(party==null || !party.IsActive || party.IsDisbanding || party.LeaderHero==null ||
                    !TryColumn(party,out id,out name,out owner))continue;
                string key="c/"+id;
                result[key]=new Endpoint{Key=key,Name=name,Leader=owner,Party=party};
            }
            return result;
        }
        private Endpoint MarchSource(Person p,Dictionary<string,Endpoint> all)
        {
            Endpoint src;
            if(p.Stationed)
            {
                var site=Settlement.Find(p.Post);
                if(site==null || site.Town==null)return null;
                return new Endpoint{Key=March.Location(p),Name=March.Origin(p),Leader=Owner(site),
                    Party=site.Town.GarrisonParty,Fort=site};
            }
            return all.TryGetValue(March.Location(p),out src)?src:null;
        }
        private string MarchGate(Endpoint x,Person p)
        {
            var main=MobileParty.MainParty;
            var hero=Hero.MainHero;
            if(hero==null || main==null || !main.IsActive || hero.IsPrisoner || hero.PartyBelongedTo!=main)
                return "主角暂时无法带队";
            if(x==null)return "部队已解散或换将";
            if(x.Fort!=null)return RecallGate(p,x.Fort,main,false);
            var party=x.Party;
            if(party==null || !party.IsActive || party.IsDisbanding || party.MemberRoster==null)
                return "部队正在解散";
            if(party!=main)
            {
                string id,name,leader;
                if(party.LeaderHero==null || party.LeaderHero.IsPrisoner || !TryColumn(party,out id,out name,out leader) ||
                    x.Key!="c/"+id || x.Leader!=leader)return "主将或所属家族变化";
                if(party.IsCurrentlyUsedByAQuest)return "部队正在执行任务";
            }
            if(party.MapEvent!=null || ColumnBusy(party) || party.SiegeEvent!=null ||
                (party.CurrentSettlement!=null && party.CurrentSettlement.IsUnderSiege))return "交战或围城中";
            if(party.IsCurrentlyAtSea || party.IsInRaftState || party.IsTransitionInProgress)return "须在陆地交接";
            return null;
        }
        private static int MarchHours(Endpoint src,Endpoint dst)
        {
            if(src.Party==dst.Party)return 0;
            if(dst.Party.CurrentSettlement!=null &&
                (src.Fort??src.Party.CurrentSettlement)==dst.Party.CurrentSettlement)return 1;
            float ratio;
            var model=Campaign.Current.Models.MapDistanceModel;
            float d=src.Fort==null?model.GetDistance(src.Party,dst.Party,MobileParty.NavigationType.Default,out ratio):
                model.GetDistance(dst.Party,src.Fort,false,MobileParty.NavigationType.Default,out ratio);
            return MarchPlan.Duration(d);
        }
        internal static List<MarchPlan> MarchChoices(List<Person> selected)
        {
            var owner=Live;
            if(owner==null || !owner.live || owner.failed || owner.recallsPaused || owner.pendingTransfer!=null ||
                owner.currentBattle!=null || selected.Count==0)return new List<MarchPlan>();
            var options=new List<MarchPlan>();
            try
            {
                var world=owner.MarchParties();
                long now=RecallHour();
                foreach(var end in world.Values.OrderBy(x=>x.Key!=March.Main).ThenBy(x=>x.Name))
                {
                    var plan=new MarchPlan{To=end.Key,Name=end.Name,Leader=end.Leader,Hour=now};
                    plan.People.AddRange(selected.Where(p=>March.Location(p)!=end.Key));
                    plan.InPlace=selected.Count-plan.People.Count;
                    if(plan.People.Count==0)continue;
                    options.Add(plan);
                    try
                    {
                        plan.Error=owner.MarchGate(end,null)??"";
                        if(plan.Error.Length>0)continue;
                        int reserved=owner.book.Marching.Count(p=>p.OnMarch && p.Marching.To==end.Key && p.Marching.Leader==end.Leader);
                        if(end.Key==March.Main)reserved+=owner.book.Orders().Count();
                        plan.Capacity(end.Party.Party.NumberOfAllMembers,end.Party.Party.PartySizeLimit,reserved);
                        if(plan.Error.Length!=0)continue;
                        foreach(var group in plan.People.GroupBy(March.Location))
                        {
                            var first=group.First();
                            var source=owner.MarchSource(first,world);
                            string error=owner.MarchGate(source,first);
                            if(error!=null){plan.Error=March.Origin(first)+" · "+error;break;}
                            if(group.Any(p=>p.OnMarch || p.Ordered || (!p.Stationed && March.Owner(p)!=source.Leader) ||
                                (p.Stationed && p.PostOwner.Length!=0 && p.PostOwner!=source.Leader)))
                            {plan.Error="军籍或调令有变";break;}
                            int hours=MarchHours(source,end);
                            if(hours<=0){plan.Error="未找到陆路";break;}
                            plan.Travel[group.Key]=hours;
                        }
                    }
                    catch(Exception e){plan.Error="路径或兵力待核对";Debug.Print("[YiGuMuster] Route: "+e);}
                }
            }
            catch(Exception error){Debug.Print("[YiGuMuster] Dispatch: "+error);return new List<MarchPlan>();}
            return options;
        }
        private string NativeMarch(Person p,Endpoint from,Endpoint to)
        {
            // Both parties and the route were just checked by ProcessMarches.
            // Count including heroes is re-read after each individual handoff.
            if(from.Party==to.Party)return "部队已变化";
            if(to.Party.Party.NumberOfAllMembers>=to.Party.Party.PartySizeLimit)return "接收方满员，等候空位";
            var troop=CharacterObject.Find(p.Kind);
            if(!Regular(troop))return "兵种不可用";
            var list=from.Party.MemberRoster;
            int i=list.FindIndexOfTroop(troop);
            if(i<0)return "原队兵种待核对";
            int hurt=list.GetElementWoundedNumber(i);
            var roster=p.Active?book.Active[p.Kind]:p.Detached?book.Columns[p.ColumnId]:book.Posts[p.Post];
            int known=roster.Count(s=>s.Kind==p.Kind && s.Wounded==p.Wounded);
            if(known>(p.Wounded?hurt:list.GetElementNumber(i)-hurt))return "兵力或伤情待核对";
            bool uncertain;
            var error=RecallTransfer.Move(list,to.Party.MemberRoster,troop,p.Wounded,out uncertain);
            if(uncertain)
            {
                recallsPaused=true;
                Message("调兵后人数无法核实，已暂停全部调令。请勿覆盖旧档。",Colors.Red);
            }
            return error;
        }
        // Invoked only by the safe hourly map callback shared with garrison recalls.
        private void ProcessMarches(long now)
        {
            book.AuditMarches(Date);
            if(book.Marching.Count==0 || recallsPaused || failed)return;
            var world=MarchParties();
            int arrived=0,canceled=0,waiting=0;
            string first="",why="",pause="";
            var routes=new Dictionary<Tuple<string,string>,bool>();
            foreach(var p in book.Marching.OrderBy(x=>x.Marching.Due).ThenBy(x=>x.No).ToArray())
            {
                if(failed || recallsPaused)break;
                var order=p.Marching;
                if(!p.OnMarch || order==null)continue;
                Endpoint dest;
                var src=MarchSource(p,world);
                string cancel=null;
                if(!world.TryGetValue(order.To,out dest) || dest.Leader!=order.Leader)
                    cancel="接收部队解散、换将或已离开家族";
                else if(src==null || (order.FromOwner.Length>0 && src.Leader!=order.FromOwner) ||
                    (src.Fort!=null && src.Fort.OwnerClan!=Clan.PlayerClan))
                    cancel="原部队或驻地归属有变";
                if(cancel!=null)
                {
                    book.CancelMarch(p,Date,cancel);if(canceled++==0)why=cancel;continue;
                }
                if(now<order.Due)continue;
                string prior=order.Wait;
                try
                {
                    bool ok=book.DeliverMarch(p,now,Date,delegate(Person member,March ticket){
                        var reason=MarchGate(src,p)??MarchGate(dest,null);
                        if(reason!=null)return reason;
                        var key=Tuple.Create(ticket.From,ticket.To);
                        bool land;
                        if(!routes.TryGetValue(key,out land))routes[key]=land=MarchHours(src,dest)>0;
                        return land?NativeMarch(member,src,dest):"陆路暂不可通行";
                    });
                    if(ok)
                    {
                        dirty=true;
                        if(arrived++==0)first=p.Name+" 已抵达"+order.Name;
                    }
                }
                catch(Exception ex){Debug.Print("[YiGuMuster] Handoff: "+ex);order.Wait="交接条件待核对";}
                if(p.OnMarch && order.Wait.Length>0 && prior!=order.Wait && waiting++==0)pause=order.Wait;
            }
            if(arrived>0)
            {
                Capture(true);
                Message(arrived==1?first+"。":arrived+" 名将士已按调令抵达。",Colors.Cyan);
            }
            if(canceled>0)Message(canceled+" 份调令已撤销 · "+why,Colors.Yellow);
            if(waiting>0)Message(waiting+" 人暂缓调遣 · "+pause+"，可在调令中查看。",Colors.Yellow);
        }
    }
}
