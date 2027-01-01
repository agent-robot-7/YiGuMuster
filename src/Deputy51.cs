using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        // A military deputy occupies the existing camp seat. This is a discriminated
        // roster reference, never a Hero id or a synthetic companion. HeroBinding.Key
        // starts with a decimal random value followed by '@'.
        private const string DeputyPrefix51="ygm:deputy51:";
        internal static bool DeputyToken51(string id)
        {return id!=null && id.StartsWith(DeputyPrefix51,StringComparison.Ordinal);}
        private static string DeputyKey51(int no)
        {return DeputyPrefix51+no.ToString(CultureInfo.InvariantCulture);}

        // A casualty has already left the party at settlement. Retain the numbered
        // person through that last report, then clear the office in AuditCommand40.
        internal Person SoldierDeputy51(CorpsUnit camp)
        {
            if(camp==null || !DeputyToken51(camp.DeputyId))return null;
            int no;CorpsTerm term;
            if(!Int32.TryParse(camp.DeputyId.Substring(DeputyPrefix51.Length),NumberStyles.None,
                CultureInfo.InvariantCulture,out no) || no<1 || no>All.Count || DeputyKey51(no)!=camp.DeputyId ||
               !camp.Last.TryGetValue(no,out term) || term.Until>=0 || All[no-1].No!=no)return null;
            return All[no-1];
        }
        internal bool IsDeputy51(Person p)
        {
            var u=CorpsOf(p);
            return u!=null && SoldierDeputy51(u)==p;
        }
        internal string DeputyName51(CorpsUnit u)
        {
            var p=SoldierDeputy51(u);
            return p==null?u.DeputyName:p.Name;
        }
        private void ValidateDeputy51(CorpsUnit camp)
        {
            if(DeputyToken51(camp.ChiefId))throw new InvalidDataException("Invalid soldier as chief");
            if(!DeputyToken51(camp.DeputyId))return;
            var p=SoldierDeputy51(camp);
            if(p==null || !Regular40(p))throw new InvalidDataException("Invalid deputy service");
        }
        private void ValidateDeputySeats51(Dictionary<CorpsUnit,Command40> incoming)
        {
            foreach(var camp in Corps)
            {
                if(!DeputyToken51(camp.DeputyId))continue;
                var p=SoldierDeputy51(camp);Command40 c;
                if(p==null || !incoming.TryGetValue(camp,out c) || !Assigned40(c,p) ||
                   c.Posts.Values.Any(o=>o.Chief==p.No || o.Acting==p.No))
                    throw new InvalidDataException("Invalid deputy seat");
            }
        }
        private void AuditDeputies51(string date)
        {
            foreach(var u in Corps)
            {
                if(!DeputyToken51(u.DeputyId))continue;
                var p=SoldierDeputy51(u);
                if(p==null)throw new InvalidDataException("Invalid deputy reference");
                if(Regular40(p) && CorpsOf(p)==u){u.DeputyName=p.Name;continue;}
                // A commissioned deputy may retain the same appointment if the
                // actual hero is now known. The officer ledger remains s<No>.
                if(p.Exit==Commission.Granted && CorpsEligible(p) && !String.IsNullOrWhiteSpace(p.HeroId) &&
                    !DeputyToken51(p.HeroId) && p.HeroId.Length<=512 && !p.HeroId.Any(Char.IsControl) &&
                    !Corps.Any(x=>x.ChiefId==p.HeroId || x.DeputyId==p.HeroId) &&
                    All.Count(x=>x.Exit==Commission.Granted && x.HeroId==p.HeroId)==1)
                {
                    u.DeputyId=p.HeroId;u.DeputyName=p.Name;
                    p.Note(date,"留任 · "+u.Name+"副将 · 册封后续任");
                }
                else
                {
                    u.DeputyId=u.DeputyName="";
                    var l=Officer50(p);
                    if(l==null || l.Death<0)p.Note(date,"卸任 · "+u.Name+"副将 · "+(p.Exit==""?"调离":p.Exit));
                }
            }
        }
        internal int CaptainPost51(Command40 c,Person p)
        {
            if(c==null || !Known40(p) || !Assigned40(c,p) || p.Wounded || IsDeputy51(p))return -1;
            int key=Command40.Key(c.Seats[p.No].Slot,3);Command40.Office o;
            return c.Posts.TryGetValue(key,out o) && o.Chief==p.No?key:-1;
        }

        // Neither appointments nor their undo may reconstruct an old roster.
        // In particular a commission, dispatch or casualty invalidates the offer.
        internal string PromoteDeputy51(Command40 view,Person p,string expected,string date,out Func<bool> undo)
        {
            undo=null;
            if(!Unchanged42(view) || view.Camp.DeputyId!=expected || CaptainPost51(view,p)<0)return Recheck42;
            var u=view.Camp;Command40 c;
            if(!Commands40.TryGetValue(u,out c) || CaptainPost51(c,p)<0)return Recheck42;
            var leader=Officer50(p);
            if(leader!=null && leader.Death>=0)return Recheck42;
            var previous=SoldierDeputy51(u);
            string priorName=u.DeputyName;
            var saved=Clone42(c);
            var counts=u.Last.Keys.Select(n=>All[n-1]).ToDictionary(x=>x,x=>x.History.Count);
            int positions=Posts50.Count;
            Action rollback=()=>{
                u.DeputyId=expected;u.DeputyName=priorName;
                Restore42(u,saved,counts);
                if(Posts50.Count>positions)Posts50.RemoveRange(positions,Posts50.Count-positions);
                if(leader==null)Leaders50.Remove("s"+p.No);
            };
            changing42=true;
            try
            {
                u.DeputyId=DeputyKey51(p.No);u.DeputyName=p.Name;
                if(previous!=null)previous.Note(date,"卸任 · "+u.Name+"副将");
                foreach(var pair in c.Posts)
                {
                    var o=pair.Value;
                    if(o.Chief==p.No)
                    {
                        o.Former=o.Chief;o.Chief=0;
                        p.Note(date,"卸任 · "+OfficerLine40(c,pair.Key)+" · 升任副将");
                    }
                    if(o.Acting==p.No || (o.Chief==0 && o.Acting!=0))
                        AuditOffice40(c,pair.Key,o,date);
                }
                p.Note(date,"任职 · "+u.Name+"副将 · 由队率擢升");
                var chosen=Officer50(p,true);
                Remember50(u,-2,chosen,date,true);
                var record=Posts50.Last();
                int revision=++revision42;
                var after=State42(u);
                undo=()=>{
                    if(Lock40 || changing42 || revision42!=revision || !Corps.Contains(u) ||
                        !after.SequenceEqual(State42(u)) || Posts50.Count!=positions+1 || Posts50.Last()!=record ||
                        (expected!="" && Corps.Any(x=>x.ChiefId==expected || x.DeputyId==expected)))return false;
                    rollback();revision42++;return true;
                };
                return p.Name+" 已擢升为"+u.Name+"副将，原职留空。";
            }
            catch
            {
                rollback();undo=null;throw;
            }
            finally{changing42=false;}
        }

        // A hero can succeed a military deputy. Only undo may put the former
        // deputy straight back; the normal command path never accepts a token.
        internal string RelieveDeputy51(CorpsUnit u,string id,string name,string expected,string date,out Func<bool> undo)
        {
            undo=null;
            var prior=SoldierDeputy51(u);
            if(Lock40 || changing42 || prior==null || u.DeputyId!=expected || !IsDeputy51(prior))return Recheck42;
            int count=prior.History.Count;
            string error=OfficerCorps(u,true,id,name,date);
            if(error!=null)return error;
            int revision=++revision42;
            var state=State42(u);
            undo=()=>{
                if(Lock40 || changing42 || revision!=revision42 || !Corps.Contains(u) || !state.SequenceEqual(State42(u)) ||
                   !Regular40(prior) || CorpsOf(prior)!=u || prior.History.Count!=count+1)return false;
                u.DeputyId=expected;u.DeputyName=prior.Name;
                prior.History.RemoveAt(count);revision42++;return true;
            };
            return null;
        }
    }

    public sealed partial class RosterVM
    {
        private Person DeputyRecord51(string id)
        {
            if(!Book.DeputyToken51(id))return null;
            return book.SoldierDeputy51(book.Corps.FirstOrDefault(u=>u.DeputyId==id));
        }
        private IEnumerable<Person> CandidatesDeputy51()
        {
            if(!DutyGeneral || key41!=Deputy41 || heroFilter41!=0 || roster41==null)yield break;
            foreach(var pair in roster41.Posts.OrderBy(x=>x.Key))
            {
                if(pair.Key%4!=3 || pair.Value.Chief==0)continue;
                var p=book.All[pair.Value.Chief-1];
                if(book.CaptainPost51(roster41,p)!=pair.Key)continue;
                if(query41.Length==0 || PersonMatch41(p) || Contains("队率擢升副将",query41))yield return p;
            }
        }
        private void AddDeputyRow51(Person p,string expected)
        {
            int key=book.CaptainPost51(roster41,p);
            if(key<0)return;
            Action<RosterChoiceVM> open=r=>{
                if(!DutyGeneral || key41!=Deputy41 || doing41 || !Under50 || PickOpen ||
                    !dutyPeople.Contains(r) || GeneralId41!=expected)return;
                OfferDeputy51(roster41,p,expected,false);
            };
            var row=new RosterChoiceVM(p.Number,Clip(p.Name,7),false,open,
                p.Number+"   "+Clip(p.Unit,9),art.Portrait(p.Kind,p.No),Initial41(p.Name),
                Command40.Label(key)+" · 队率","擢升",p){
                    DutyLocation=Clip(March.Origin(p),9),DutyBadge="率",
                    DutyBattles=p.CombatCount+" 战",DutyKills=p.TotalKills+" 杀"};
            row.Inspect41=open;
            dutyPeople.Add(row);
        }
        private static string DeputyStudy51(Leader50 l)
        {
            if(l==null)return "专精待定";
            return Career51.Label(l.Spec)+"    "+(l.Field51<0?"待定":Career51.Label(Career51.Field[l.Field51]))+
                "    "+(l.Command51<0?"待定":Career51.Label(Career51.Command[l.Command51]));
        }
        private void OfferDeputy51(Command40 view,Person p,string expected,bool personal)
        {
            int key=book.CaptainPost51(view,p);
            if(key<0 || !Under50 || view.Camp.DeputyId!=expected)return;
            var u=view.Camp;
            string former=book.DeputyName51(u);
            string current=String.Join("、",view.Posts.Where(pair=>pair.Value.Chief==p.No)
                .OrderByDescending(pair=>pair.Key%4).Select(pair=>Command40.Rank[pair.Key%4]));
            Push50(()=>{
                var l=book.Officer50(p);
                Flank50("擢升副将",p.Name,u.Name+" · "+Command40.Label(key)+"队率",
                    DeputyStudy51(l),LeaderImage50(l,p,""),Initial41(p.Name));
                Measures50(book.Ratings50(l,p));
                Aside50=p.Number+"   "+Clip(p.Unit,12)+"\n参战 "+p.CombatCount+" 场    斩敌 "+p.TotalKills+" 人";
                Head50=u.Name+" · 副将";
                Subhead50="拟擢 "+p.Name+" 为本营副将，协助主将统领全营。";
                Tabs50("任命详情");
                Entry50("本营副将",former==""?"现有空缺":former+" 将卸任",p.Name+" 接任",mark:"将");
                Entry50("原职留空",current,"可在任免中补任",mark:"印");
                Entry50("保留所学",DeputyStudy51(l),"沿用队率三项专精",mark:"学");
                Entry50("军籍不变",p.Number+"    "+p.Unit,"仍为军士，不占同伴名额",mark:"籍");
                Actions50("确认擢升",()=>{
                    Pop50();
                    if(!Under50 || doing41)return;
                    if(personal)
                    {
                        if(!HallBrowse || subject40!=p)return;
                        Func<bool> ignored;
                        PersonalRefresh42(book.PromoteDeputy51(view,p,expected,date,out ignored));
                        return;
                    }
                    if(!DutyGeneral || key41!=Deputy41 || view!=roster41)return;
                    doing41=true;
                    try
                    {
                        Func<bool> undo;
                        var text=book.PromoteDeputy51(view,p,expected,date,out undo);
                        if(undo!=null)
                        {
                            hallDirty=true;
                            undo41=()=>{
                                if(expected!="" && !Book.DeputyToken51(expected) && !OfficerSource().Any(x=>x.Key==expected))return false;
                                if(!undo())return false;
                                key41=Deputy41;level41=4;return true;
                            };
                        }
                        AfterAction41(text);
                    }
                    finally{doing41=false;}
                },"查看军籍",()=>OpenCard50(p));
                Foot50="只指挥同队出战的本营将士。负伤期间保留军职，养好伤再领兵。";
            });
        }
    }
}
