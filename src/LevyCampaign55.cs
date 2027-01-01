using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

namespace YiGuMuster
{
    internal sealed class LevySite55
    {
        internal string Id,Name;
        internal bool Town;
        internal float Distance;
        internal readonly List<string> Stock=new List<string>();
    }
    internal sealed class LevyPlan55
    {
        internal Levy55 Order=new Levy55();
        internal List<LevySite55> Sites=new List<LevySite55>();
        internal Dictionary<string,string> Troops=new Dictionary<string,string>();
        internal string Problem="";
        internal int Advance,Space;
    }

    public sealed partial class MusterBehavior
    {
        private const MobileParty.NavigationType Road55=MobileParty.NavigationType.Default;
        private bool ticking55;
        internal bool HasLevy55(MobileParty p)
        {
            if(!live || failed || book==null || book.Lock40 || book.Mail53.Locked ||
                book.Mail53.Field.Locked || book.Mail53.Levy.Locked || book.Mail53.Levy.Orders.Count==0)return false;
            var id=LeaderKey54(p);
            return id!=null && book.Mail53.Levy.Orders.Any(o=>o.Party==id);
        }
        private bool MayMuster55 {get{return Available54 && !book.Mail53.Levy.Locked &&
            !recallsPaused && !processingOrders && currentBattle==null && pendingTransfer==null &&
            MobileParty.MainParty!=null && MobileParty.MainParty.IsActive && Hero.MainHero.PartyBelongedTo==MobileParty.MainParty &&
            !Hero.MainHero.IsPrisoner && MobileParty.MainParty.MapEvent==null;}}
        private static Hero Captain55(CorpsUnit u)
        {
            if(u==null || String.IsNullOrEmpty(u.ChiefId) || Clan.PlayerClan==null)return null;
            return Clan.PlayerClan.Heroes.Concat(Clan.PlayerClan.Companions).Distinct().SingleOrDefault(h=>
                h!=null && h!=Hero.MainHero && h.IsAlive && !h.IsDisabled && !h.IsChild &&
                h.Clan==Clan.PlayerClan && HeroBinding.Key(h)==u.ChiefId);
        }
        private static bool Safe55(Settlement s)
        {
            return s!=null && (s.IsTown || s.IsVillage) && !String.IsNullOrEmpty(s.StringId) &&
                s.IsActive && s.IsVisible && s.MapFaction!=null && s.MapFaction==Hero.MainHero.MapFaction &&
                !s.IsUnderSiege && !s.IsUnderRaid && !s.IsRaided && (!s.IsTown || (!s.InRebelliousState && !s.IsStarving)) &&
                s.Party!=null && s.Party.MapEvent==null && s.GatePosition.IsOnLand && s.GatePosition.IsValid();
        }
        private static Settlement Market55(string id)
        {return Settlement.All.FirstOrDefault(s=>s.StringId==id);}
        private static bool Route55(MobileParty p,Settlement site)
        {
            if(!Safe55(site))return false;
            if(p.CurrentSettlement==site)return true;
            float ratio;
            float d=Campaign.Current.Models.MapDistanceModel.GetDistance(p,site,false,Road55,out ratio);
            return d>=0f && d<=96000f;
        }
        private static bool Free55(MobileParty p)
        {
            return Relief53.Available(p) && p.SiegeEvent==null && !p.ForceAiNoPathMode &&
                !p.Party.IsStarving && Relief53.CanRedirect(p.DefaultBehavior,p.ShortTermBehavior);
        }
        private string Eligibility55(CorpsUnit u,Hero h,Levy55 o)
        {
            var m=book.Mail53;
            if(!MayMuster55 || !m.MayOrder54 || ticking55)return "军务暂缓，待主队安全时再发令";
            if(!LevyPurchase55.Ready)return "募兵接口未就绪，未调兵扣钱";
            if(h==null || o.Chief!=u.ChiefId || h.IsPrisoner || h.IsWounded || h.PartyBelongedTo==null)
                return "请任命随主队或独立领军的健康主将";
            var p=h.PartyBelongedTo;
            if(m.Levy.Orders.Any(x=>x.Camp==o.Camp || x.Chief==o.Chief))return "此营或主将已有募兵令";
            if(o.Temporary!=(p==MobileParty.MainParty))return "主将所属已变，请重新开令";
            if(o.Temporary)return LevyParty55.CanRaise(h,Math.Max(1,o.Guards.Count));
            if(p.LeaderHero!=h || o.Party==null || LeaderKey54(p)!=o.Party || m.Assigned54(o.Party) || !Free55(p))
                return "主将须独立领军且没有其他军务";
            return null;
        }
        internal LevyPlan55 Plan55(CorpsUnit u)
        {
            var plan=new LevyPlan55();var o=plan.Order;
            var h=Captain55(u);
            o.Camp=book.Corps.IndexOf(u);o.Chief=u.ChiefId;o.Name=u.Name;o.ChiefName=u.ChiefName;
            var p=h==null?null:h.PartyBelongedTo;
            o.Temporary=p!=null && p==MobileParty.MainParty;
            o.Party=o.Temporary?"":LeaderKey54(p);
            if(o.Temporary)plan.Advance=LevyParty55.Advance(h);
            plan.Problem=Eligibility55(u,h,o);
            if(plan.Problem!=null)return plan;
            plan.Space=o.Temporary?0:Math.Max(0,p.Party.PartySizeLimit-p.Party.NumberOfAllMembers);
            var cache=new Dictionary<string,CharacterObject>();
            foreach(var s in Settlement.All.Where(Safe55))
            {
                var site=new LevySite55{Id=s.StringId,Name=Intake.Text(s.Name),Town=s.IsTown,
                    Distance=s.GatePosition.DistanceSquared(p.Position.ToVec2())};
                foreach(var source in s.Notables)
                {
                    if(source==null || !source.IsAlive || source.IsPrisoner || source.CurrentSettlement!=s || !source.CanHaveRecruits || source.VolunteerTypes==null)continue;
                    int slots=LevyPurchase55.SlotLimit(Campaign.Current.Models.VolunteerModel.MaximumIndexHeroCanRecruitFromHero(h,source,-101),source.VolunteerTypes.Length);
                    foreach(var raw in source.VolunteerTypes.Take(slots).Where(Regular))
                    {
                        string key=s.StringId+"/"+raw.StringId;
                        CharacterObject t;
                        if(!cache.TryGetValue(key,out t))cache[key]=t=LevyPurchase55.Effective(raw,p,s);
                        if(!Regular(t))continue;
                        site.Stock.Add(t.StringId);
                        plan.Troops[t.StringId]=Intake.Text(t.Name);
                    }
                }
                plan.Sites.Add(site);
            }
            plan.Sites=plan.Sites.OrderBy(x=>x.Distance).ToList();
            if(plan.Sites.Count==0)plan.Problem="暂无本势力可安全招募的城镇或村庄";
            return plan;
        }
        internal string Issue55(LevyPlan55 plan,CorpsUnit u)
        {
            var o=plan.Order;var m=book.Mail53;
            if(m.Levy.Next>=Int32.MaxValue || m.Levy.Orders.Count>=512)return "募兵令已满";
            if(o.Batch!=0 || o.Camp<0 || book.Corps.IndexOf(u)!=o.Camp || book.Lock40)return "令稿已变，请重新开令";
            var h=Captain55(u);
            var error=Eligibility55(u,h,o);
            if(error!=null)return error;
            var p=h.PartyBelongedTo;
            var site=Market55(o.Site);
            if(!Route55(p,site) || !Regular(CharacterObject.Find(o.Kind)))return "请重新选择可达的募兵地点与兵种";
            if(o.Count<1 || o.Count>500 || o.Days<1 || o.Days>90 || o.Budget<1 || o.Budget>99999999)
                return "请核对人数、天数和预算";
            if(o.Refill)
            {
                o.Gaps=m.Levy.Gaps(book,u).Where(x=>x.Kind==o.Kind).Select(x=>x.No).Take(o.Count).ToList();
                if(o.Gaps.Count!=o.Count)return "本营缺额有变，请重选兵种";
            }
            else o.Gaps.Clear();
            if(o.Temporary && (o.Guards.Count==0 || o.Guards.Count>4096 || o.Guards.Any(n=>n<=0 || n>book.All.Count || !CanGuard55(book.All[n-1])) ||
                o.Guards.Distinct().Count()!=o.Guards.Count || plan.Advance!=LevyParty55.Advance(h)))return "请核对主将军资并重选护兵";
            if(!o.Temporary && (o.Guards.Count!=0 || p.Party.NumberOfAllMembers>=p.Party.PartySizeLimit))return "领军分队没有空位";
            o.Route=new List<string>{o.Site};
            o.Route.AddRange(Settlement.All.Where(s=>s!=site && Safe55(s)).OrderBy(s=>s.GatePosition.DistanceSquared(site.GatePosition.ToVec2()))
                .Take(11).Select(s=>s.StringId));
            o.Batch=m.Levy.Next++;o.Until=m.Now53+o.Days*24;o.Next=m.Now53;
            if(o.Temporary)
            {
                string note;
                if(!LevyParty55.Raise(h,o.Guards.Count,out p,out note)){o.Batch=0;return note??"未能成军";}
                o.Party=LeaderKey54(p);
                try
                {
                    error=String.IsNullOrEmpty(o.Party)?"主将身份未明":LevyGuards55(p,o.Guards,o.Batch);
                }
                catch(Exception e){MailError53(e);error="护兵交接中断";}
                if(error!=null)
                {
                    if(LevyParty55.Abort(p,o.Party,plan.Advance,out note)){o.Batch=0;return error+"。"+note;}
                    if(String.IsNullOrEmpty(o.Party) || LeaderKey54(p)!=o.Party)return error+"，请在家族页核对分队";
                    o.Guards=o.Guards.Where(n=>book.All[n-1].Detached && book.All[n-1].ColumnId==p.StringId).ToList();
                    o.Waiting.AddRange(o.Guards);
                    m.Levy.Orders.Add(o);
                    Return55(o,error+"，取消招募");
                    return null;
                }
                o.Waiting.AddRange(o.Guards);
            }
            m.Levy.Orders.Add(o);
            m.Signal55(o,"领令出发",o.ChiefName+"奉命，赴"+o.Place+(o.Roving?"一带巡募":"募兵")+"，限期 "+o.Days+" 日。");
            return null;
        }
        private void End55(Levy55 o,string title,string note)
        {
            var m=book.Mail53;
            m.Levy.Orders.Remove(o);
            m.Signal55(o,title,note);
        }
        internal bool Release55(Levy55 o)
        {
            if(ticking55 || !MayMuster55 || !book.Mail53.Levy.Orders.Contains(o))return false;
            var p=FindField54(o.Party);
            if(p!=null && p.MapEvent==null && p.Army==null && p.Ai!=null && !book.Mail53.Field.Orders.ContainsKey(o.Party) &&
                !MobileParty.IsFleeBehavior(p.ShortTermBehavior) && p.ShortTermBehavior!=AiBehavior.EngageParty &&
                (p.DefaultBehavior==AiBehavior.EscortParty && p.TargetParty==MobileParty.MainParty ||
                 p.DefaultBehavior==AiBehavior.GoToSettlement && p.TargetSettlement!=null && o.Route.Contains(p.TargetSettlement.StringId)))
            {p.SetMoveModeHold();p.Ai.RethinkAtNextHourlyTick=true;}
            End55(o,"撤销募兵令","停止催调。所部留在原队，已募将士保留军籍，改由主公自行调遣。");
            return true;
        }
        private void Return55(Levy55 o,string reason)
        {
            o.Back=true;o.Next=book.Mail53.Now53+48;
            book.Mail53.Signal55(o,"收兵回师",reason+"。请在陆上会合并留出主队空位。");
        }
        private void Deliver55(Levy55 o,MobileParty p,int hour)
        {
            var m=book.Mail53;var main=MobileParty.MainParty;
            if(main.IsCurrentlyAtSea || main.IsInRaftState || main.SiegeEvent!=null || main.IsTransitionInProgress ||
                main.CurrentSettlement!=null && main.CurrentSettlement.IsUnderSiege)return;
            float ratio;
            float d=p.CurrentSettlement!=null && p.CurrentSettlement==main.CurrentSettlement?0:
                Campaign.Current.Models.MapDistanceModel.GetDistance(p,main,Road55,out ratio);
            if(!(d>=0f && d<=96000f))return;
            if(d>3)
            {
                if((p.TargetParty!=main || p.DefaultBehavior!=AiBehavior.EscortParty) && Relief53.CanRedirect(p.DefaultBehavior,p.ShortTermBehavior))
                    SetPartyAiAction.GetActionForEscortingParty(p,main,Road55,false,false);
                return;
            }
            if(o.Pending!=0 && hour<o.Next)return;
            int moved=0;
            string problem=o.Waiting.Count==0?null:LevyReturn55(p,o.Waiting,o.Batch,out moved,o.Temporary?1:0);
            o.Handed+=moved;
            o.Waiting.RemoveAll(n=>!book.All[n-1].Detached || book.All[n-1].ColumnId!=p.StringId);
            if(problem==null && o.Waiting.Count>0)problem="仍有将士未交接，请核对分队";
            if(problem==null && o.Temporary)
            {
                problem=book.Marching.Any(q=>q.OnMarch && q.Marching.To=="c/"+p.StringId)?
                    "尚有向此队进发的将士，请先处理调令":LevyParty55.CanMerge(p,o.Party,0);
                string note;
                if(problem==null && !LevyParty55.Merge(p,o.Party,out note))problem=note??"请自行接回主将";
            }
            if(problem!=null)
            {
                o.Next=hour+6;
                if(o.Pending==0 || o.Note!=problem)m.Signal55(o,"归队待交接",problem,true);
                return;
            }
            if(!o.Temporary && p.TargetParty==main && p.Ai!=null)
            {p.SetMoveModeHold();p.Ai.RethinkAtNextHourlyTick=true;}
            End55(o,"募兵复命","本批已交接 "+o.Handed+" 人"+(o.Temporary?"（含护兵），主将已归队。":"，原分队恢复自行领兵。")+
                (o.Handed<o.Hired.Count+o.Guards.Count?"伤亡或已调离者未另补。":""));
        }

        private void Arrived55(MobileParty p,Settlement site,Hero hero)
        {
            if(p!=null && p.CurrentSettlement==site && HasLevy55(p))TickOrders55(p);
        }
        private void Hour55(){TickOrders55(null);}
        private void TickOrders55(MobileParty entering)
        {
            if(ticking55 || !live || failed || book==null || book.Mail53.Levy.Orders.Count==0 || !MayMuster55)return;
            ticking55=true;
            try
            {
                foreach(var o in book.Mail53.Levy.Orders.ToArray())
                {
                    if(entering!=null && (o.Back || o.Party!=LeaderKey54(entering)))continue;
                    try{Step55(o,entering);}
                    catch(Exception e)
                    {
                        MailError53(e);
                        End55(o,"暂止募兵","交接未能核清，已停止自动调动与扣费。请在家族页核对现有分队。");
                    }
                }
            }
            finally{ticking55=false;}
        }
        private void Step55(Levy55 o,MobileParty entering)
        {
            var m=book.Mail53;int hour=m.Now53;
            var p=entering??FindField54(o.Party);
            if(p==null || p.IsDisbanding || p.MapFaction!=Hero.MainHero.MapFaction || HeroBinding.Key(p.LeaderHero)!=o.Chief)
            {End55(o,"募兵令失效","分队已失联、易主或解散。原令作废，不再支取军资。");return;}
            var u=book.Corps[o.Camp];
            if(!o.Back && (o.Until<=hour || u.ChiefId!=o.Chief || !LevyPurchase55.Ready))
                Return55(o,o.Until<=hour?"期满停募":u.ChiefId!=o.Chief?"本营换将":"募兵接口已变");
            if(o.Back && hour>=o.Next && o.Pending==0)
                m.Signal55(o,"尚未会师","归途受阻。请在安全陆地等候，或自行接管分队。",true);
            if(p.MapEvent!=null || ColumnBusy(p) || p.Army!=null || p.AttachedTo!=null || p.SiegeEvent!=null ||
                p.IsCurrentlyUsedByAQuest || p.IsCurrentlyAtSea || p.IsInRaftState || p.IsTransitionInProgress ||
                p.IsDisorganized || p.LeaderHero.IsWounded || p.Ai==null || p.Ai.IsDisabled || p.Ai.DoNotMakeNewDecisions ||
                MobileParty.IsFleeBehavior(p.ShortTermBehavior) || p.ShortTermBehavior==AiBehavior.EngageParty ||
                p.CurrentSettlement!=null && p.CurrentSettlement.IsUnderSiege || m.Field.Orders.ContainsKey(o.Party))return;
            if(!o.Back && (p.Party.IsStarving || p.Party.NumberOfAllMembers>=p.Party.PartySizeLimit))
                Return55(o,p.Party.IsStarving?"军粮已尽":"分队已满");
            if(o.Back){if(entering==null)Deliver55(o,p,hour);return;}
            if(o.Pending!=0 || hour<o.Next)return;
            Endpoint field;
            if(LevyColumn55(p,out field)!=null)return;
            var s=Market55(o.Route[o.Cursor]);
            if(!Safe55(s) || (p.CurrentSettlement!=s && !Route55(p,s)))
            {Advance55(o,"目的地易主、遇袭或陆路不通");return;}
            if(p.CurrentSettlement!=s)
            {
                if(entering==null && (p.TargetSettlement!=s || p.DefaultBehavior!=AiBehavior.GoToSettlement) && Relief53.CanRedirect(p.DefaultBehavior,p.ShortTermBehavior))
                    SetPartyAiAction.GetActionForVisitingSettlement(p,s,Road55,false,false);
                return;
            }
            // Commit each receipt before touching another volunteer. Never repeat
            // a failed order, even if a native callback partially changed a stack.
            List<Person> onFile;
            if(book.Columns.TryGetValue(p.StringId,out onFile) && (onFile.Any(x=>x.ColumnLeader!=field.Leader) ||
                onFile.GroupBy(x=>x.Kind).Any(g=>{
                    var troop=CharacterObject.Find(g.Key);
                    return troop==null || g.Count()>p.MemberRoster.GetTroopCount(troop);
                })))return;
            int old=o.Hired.Count;
            while(o.Hired.Count<o.Count)
            {
                CharacterObject troop;int paid,before,number;string reason;
                int result=LevyPurchase55.TryOne(p,s,t=>Regular(t) && o.Accepts(t.StringId),
                    o.Budget-o.Spent,out troop,out paid,out reason,out before);
                if(result==-3){End55(o,"募兵异常停令",reason+"。请核对分队和钱粮。");return;}
                if(result<0){Return55(o,reason);return;}
                if(result==0)break;
                var problem=LevyHire55(p,u,troop,o.Batch,Intake.Text(s.Name),before,out number);
                if(problem!=null){End55(o,"军籍待核",problem+"。已停令，请核对实兵与军资。");return;}
                o.Record(m.Levy,number,paid);
                if(o.Spent>=o.Budget){Return55(o,"募资用尽");return;}
            }
            if(o.Hired.Count==o.Count){Return55(o,"奉令募足");return;}
            Advance55(o,Intake.Text(s.Name)+"本次募得 "+(o.Hired.Count-old)+" 人，尚缺 "+(o.Count-o.Hired.Count)+" 人");
        }
        private void Advance55(Levy55 o,string reason)
        {
            int width=Math.Min(o.Route.Count,o.Roving?o.Hold==0?6:12:1);
            if(o.Cursor+1<width){o.Cursor++;return;}
            o.Cursor=0;
            book.Mail53.Signal55(o,"兵源不足，请示",reason+"。可候一日、改巡附近各地，或准募同阶同类。限期一到即回师。",true);
        }
    }
}
