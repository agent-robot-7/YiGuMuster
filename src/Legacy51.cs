using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private static string Specialties51(Leader50 l,int level)
        {
            var list=new List<string>{l.Specialty};
            if(level>=2)list.Add(l.Field51<0?"军务待定":Career51.Label(Career51.Field[l.Field51]));
            if(level>=3)list.Add(l.Command51<0?"统军待定":Career51.Label(Career51.Command[l.Command51]));
            return String.Join(" · ",list);
        }
        private static int Shared51(Leader50 l,int no)
        {
            Attachment50 bond;
            return l.Followers.TryGetValue(no,out bond)?bond.Shared:0;
        }
        internal void OfficePage51(Leader50 l,int start=0)
        {
            if(!OnFile51(l))return;
            Push50(()=>{
                var job=CurrentJob50(l);
                int level=job.HasValue?book.Rank51(job.Value.Key,job.Value.Value,l):-1;
                bool senior=job.HasValue && job.Value.Value>=0 && level==3;
                bool field=level>=2;
                int tab=field?Tabs50("任内军务","传承谱","旧部去向"):Tabs50("传承谱","旧部去向")+1;
                DutySide51(l,"军中传承",level>0?Specialties51(l,level):"师承与故旧",
                    "同阵旧部 "+l.Followers.Count+" 人\n荐任将校 "+book.Leaders50.Values.Count(x=>x.Patron51==l.Id)+" 人");
                if(tab==2){Whereabouts51(l);return;}
                if(tab==1){Tree51(l);return;}
                Head50="任内军务";
                Subhead50="点开簿册办事。改任或改习专精，原有所学仍保留。";
                Action edit=()=>EditLeader50(job.Value.Key,job.Value.Value,l);
                string[] descriptions={"核对负伤日期与此后归阵的记录","回顾交锋、伤亡与旧部恩仇","查历次攻守城池的军情",
                    "选一场旧战，照原班人马列阵","清点缺额、空职与可调回的旧部","按同阵经历与领兵表现荐人"};
                int a=l.Field51,b=l.Command51;
                if(a>=0)Entry50(Career51.Charges[a],descriptions[a],Career51.Label(Career51.Field[a]),"翻阅",()=>OpenDutyBook51(l,false),mark:"簿");
                else Entry50("军务待定","医术、侦察、工程择一","屯长起","选专精",edit,mark:"令");
                if(level>=3 && b>=0 && b!=2)Entry50(Career51.Charges[b+3],descriptions[b+3],Career51.Label(Career51.Command[b]),"查看",()=>OpenDutyBook51(l,true),mark:"令");
                if(level>=3 && b<0)Entry50("统军待定","战术、管理、统御择一","队率起","选专精",edit,mark:"令");
                if(senior)
                {
                    bool named=l.Heir51>0 && l.HeirCamp51==book.Corps.IndexOf(job.Value.Key) && l.HeirPost51==job.Value.Value;
                    Entry50("指定继任",b==2?descriptions[5]:"从本队两名屯长中择一，殉职后由你裁定",
                        named?"曾荐 "+book.All[l.Heir51-1].Name:"尚未指定","选人",()=>HeirPage51(l),mark:"传");
                }
                Entry50("举荐部属","从曾一同出阵的部属中择优荐任","核对空职","阅荐书",()=>Letters51(null,l),mark:"荐");
                Foot50="只有武艺传给部属。军务与统军本领由本人在实战中修习。";
                Actions50("更改专精",edit,"重聚故部",()=>Gather51(l));
            },start);
        }
        private void Tree51(Leader50 l)
        {
            Head50="军中传承";
            Subhead50="沿获准的第一封荐书追溯师承。点将士姓名可循谱往来。";
            Foot50="只记亲自授职的举荐。曾经统带、尚未举荐者另列在后。";
            var seen=new HashSet<string>{l.Id};
            var lineage=new List<Leader50>{l};
            var cursor=l;
            while(book.Leaders50.TryGetValue(cursor.Patron51,out cursor) && seen.Add(cursor.Id))lineage.Add(cursor);
            lineage.Reverse();
            var children=book.Leaders50.Values.Where(x=>x.Patron51==l.Id).OrderBy(x=>x.No).ToList();
            foreach(var who in lineage.Concat(children))
            {
                var soldier=who.No>0?book.All[who.No-1]:null;
                string relation=who==l?"本人":who.Patron51==l.Id?"门下":who.Id==l.Patron51?"举主":"前辈";
                Leader50 sponsor;
                string text=book.Leaders50.TryGetValue(who.Patron51,out sponsor)?
                    book.OfficerName50(sponsor)+"荐任 · "+who.PatronDate51:"最早在册";
                var job=CurrentJob50(who);
                string label=job.HasValue?Book.Job50(job.Value.Value):who.Death>=0?"殉职":"曾任";
                Entry50(book.OfficerName50(who),text,relation+" · "+label,who==l?"领兵录":"循谱",
                    ()=>{if(who==l)OfficerPage50(who,soldier,1);else OfficePage51(who,book.Highest51(who)>=2?1:0);},
                    soldier,"将",LeaderImage50(who,soldier,""));
                seen.Add(who.Id);
            }
            foreach(var link in l.Followers.Values.OrderByDescending(x=>x.Shared).ThenBy(x=>x.No))
            {
                var p=book.All[link.No-1];var other=book.Officer50(p);
                if(other==null || seen.Contains(other.Id) || !book.Posts50.Any(x=>x.Id==other.Id && x.Since>link.First))continue;
                Entry50(p.Name,"旧部领兵 · 同阵 "+link.Shared+" 战",p.State,"领兵录",()=>OfficerPage50(other,p,1),p);
            }
            Actions50("历任长官",l.No==0?null:(Action)(()=>OfficerPage50(l,book.All[l.No-1],2)),"重聚故部",()=>Gather51(l));
        }
        // Recommendations are scoped to an office and never reserve it or displace its incumbent.
        private IEnumerable<Person> Heirs51(Command40 board,int key,Leader50 l)
        {
            if(board==null || key<0 || key%4!=3 || !board.Posts.ContainsKey(key))yield break;
            foreach(var item in board.Posts.Where(x=>x.Key%4==2 && x.Value.Chief>0).OrderBy(x=>x.Key))
            {
                int n=item.Value.Chief;
                if(n==l.No || !board.Holds(item.Key,n) || !board.Holds(key,n))continue;
                var p=book.All[n-1];
                if(Book.Regular40(p) && book.Assigned40(board,p) && book.CanAppoint42(board,key,p)==null)yield return p;
            }
        }
        internal void HeirPage51(Leader50 l)
        {
            Push50(()=>{
                var job=CurrentJob50(l);
                if(!job.HasValue || job.Value.Value<0 || job.Value.Value%4!=3)
                {Head50="继任人选";EmptyHint50="仅在任队率可从本队屯长中指定继任人。";return;}
                int key=job.Value.Value;var camp=job.Value.Key;
                int index=book.Corps.IndexOf(camp);
                var board=book.Preview42(camp);
                var list=Heirs51(board,key,l).ToList();
                bool advise=l.Command51==2;
                if(advise)list=list.OrderByDescending(x=>Shared51(l,x.No)).ThenByDescending(x=>book.Ratings50(book.Officer50(x),x).Lead)
                    .ThenByDescending(x=>x.CombatCount).ThenBy(x=>x.No).ToList();
                int named=index==l.HeirCamp51 && key==l.HeirPost51?l.Heir51:0;
                DutySide51(l,"传令托付","队率 · 继任人选",named==0?"尚未指定":book.All[named-1].Name+"   "+(list.Any(x=>x.No==named)?"受托":"已离任")+"\n"+l.HeirDate51);
                Tabs50("本队屯长");
                Head50="指定继任";
                Subhead50=advise?"统御荐才，先看同阵经历，再看统兵与战历。可另选其人。":"可指定一位本队屯长。若队率殉职，军报优先呈上遗荐。";
                Foot50="不会自动授职。继任时须仍为本队屯长，且队率之位空缺。";
                EmptyHint50="暂无合适人选。请先在本队任命不同于队率本人的屯长。";
                Action<Person> designate=p=>{
                    if(book.At50(camp,key)!=l || l.Death>=0 || (p!=null && !Heirs51(book.Preview42(camp),key,l).Contains(p)))
                    {Build50("任职已变，请重新确认。");return;}
                    l.Heir51=p==null?0:p.No;l.HeirCamp51=p==null?-1:index;l.HeirPost51=p==null?-1:key;l.HeirDate51=p==null?"":date;
                    undo41=null;Build50(p==null?"已撤回托付。":"已指定"+p.Name+"。");
                };
                foreach(var person in list)
                {
                    int score=book.Ratings50(book.Officer50(person),person).Lead;
                    bool selected=person.No==named;
                    Entry50(person.Name,"同阵 "+Shared51(l,person.No)+" 战    统兵 "+score+"    参战 "+person.CombatCount+" 场",
                        (advise && person==list[0]?"首荐 · ":"")+Book.Job50(Command40.Key(board.Seats[person.No].Slot,2)),
                        selected?"已指定":"指定",selected?(Action)(()=>OpenCard50(person)):
                        ()=>Question50("指定继任","将"+Book.Job50(key)+"的继任托付给"+person.Name+"？原有托付会被替换。",s=>designate(person)),person);
                }
                if(named>0)Actions50("撤回托付",()=>Question50("撤回","撤回对"+book.All[named-1].Name+"的托付？",s=>designate(null)));
            });
        }
        private int Will51(Command40 board,Leader50 l)
        {
            if(l.Heir51<=0 || l.HeirCamp51!=l.LastCamp || l.HeirPost51!=l.LastPost)return 0;
            var p=book.All[l.Heir51-1];
            bool valid=!p.Wounded && Heirs51(board,l.LastPost,l).Contains(p);
            string why="故将遗荐 · 同阵 "+Shared51(l,p.No)+" 战";
            Entry50(p.Name,why,valid?"荐任队率":p.Wounded?"养伤中":"已离任",valid?"采纳遗荐":"查看军籍",
                ()=>{if(valid)Nominate50(board,l.LastPost,p,why,l);else OpenCard50(p);},p);
            return p.No;
        }
    }
}
