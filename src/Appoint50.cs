using System;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private static readonly string[] notes50={"单手兵刃挥刺","双手兵刃挥刺","长兵挥刺","张弓与准头","上弦与准头","出手与准头","驭马与转向","步战与奔行"};
        private string Compare50(Leader50 old)
        {
            if(old==null)return "此职空缺，受命后即可领兵。";
            var t=book.Ratings50(old);
            return "现任  "+Clip(book.OfficerName50(old),7)+"    统兵 "+t.Lead+"    勇武 "+t.Valor+"    治军 "+t.Order+
                "    练兵 "+t.Drill+"    威望 "+t.Fame+"\n领兵 "+old.Led+" 战    所部斩敌 "+old.Kills+" 人    折损 "+old.TotalLoss+" 人";
        }
        private string LeaderImage50(Leader50 l,Person p,string hero)
        {
            if(hero!="" && hero!=null)return GeneralPortrait42(hero)??"";
            if(p!=null)return art.Portrait(p.Kind,p.No)??"";
            if(l!=null && l.No==0 && l.Id.Length>1)return GeneralPortrait42(l.Id.Substring(1))??"";
            return "";
        }
        private void ChooseStat50(string title,string name,Person p,string hero,Leader50 old,string details,
            Action<int> issue,bool editing=false,bool many=false,int level=1)
        {
            if(Order50 || book.Lock40 || PickOpen)return;
            int[] selected={-1,-1,-1};
            Push50(()=>{
                var l=p!=null?book.Officer50(p):book.General50(hero,name);
                var page=leaf50;
                Order50=true;
                var rating=book.Ratings50(l,p);
                int previous=l==null?-1:l.Spec;
                Flank50(editing?"更定专精":many?"全营补缺":"点将授职",name,title,
                    previous>=0?"现习  ·  "+Drill50.Label(previous):"一将一艺",
                    LeaderImage50(l,p,hero),many?"营":Initial41(name));
                CampFlank50=many;
                if(!many)Measures50(rating);else Explanation50=editing?"只补未定的专精":"仅授新任，现任不变";
                Aside50=many?(level==0?"本次只补伍长":level==1?"共用一项武艺\n仍可逐人更改":"按军职补齐专精\n仍可逐人更改"):
                    p==null?"全营同阵，方可传习":p.Number+"   "+Clip(p.Unit,12)+"\n参战 "+p.CombatCount+" 场    斩敌 "+p.TotalKills+" 人";
                Head50=many && editing?"为在任军官补定专精":editing?"更定专精":many?"为新任军官定专精":"选择武艺专精";
                Subhead50=Clip(details,122);
                Foot50=many && editing?"点选后即生效。已有专精和已获训练均保留。":many?"点一项确认补任，原有军官与所学尽数保留。":
                    editing?"点选后即生效，已学本领保留。":"点一项即任命。专精由本人所兼各职共用，部属已有所得保留。";
                Memo50=many && editing?"只为本营尚未定专精的军官设置，原有职务不变。":editing?"只改变往后的训练方向，不会扣除旧部学过的本领。":many?
                    "补任名单与待编将士将在授职前一并复核。":Compare50(old);
                var g=String.IsNullOrEmpty(hero)?null:GeneralFor42(hero);
                int[] skills=new int[8];
                for(int j=0;j<8;j++)
                {
                    skills[j]=-1;
                    try
                    {
                        if(g!=null && g.Native!=null)skills[j]=g.Native.CharacterObject.GetSkillValue(Drill50.Skill(j));
                        else if(p!=null && p.Exit!=Commission.Granted)skills[j]=book.Total50(p,j);
                    }
                    catch(Exception){}
                }
                Courses51(level,selected,l,p,skills,issue,editing,many);
                if(level==0)return;
                if(level>=2)previous=selected[0];
                int strongest=skills.Max();
                for(int j=0;j<8;j++)
                {
                    int i=j;
                    var row=new RosterChoiceVM(j.ToString(),Drill50.Names[j],previous==i,x=>{
                        if(!Desk50 || !Order50 || page!=leaf50 || (!top50.Contains(x) && !bottom50.Contains(x)))return;
                        if(level>=2){selected[0]=i;Build50();return;}
                        Run50(()=>{Pop50();issue(i);});
                    },notes50[j],mark:previous==j?"现习":strongest>0 && skills[j]==strongest?"擅长":"",
                        count:skills[j]<0?"":skills[j].ToString());
                    row.SkillId431=skillIds431[j];
                    (j<4?top50:bottom50).Add(row);
                }
            });
        }
        private void PersonalOrder50(Person p,CorpsUnit u,int key,string action,string question,bool remove,Action<int> accept)
        {
            if(remove){Confirm40(action,question,()=>accept(-1));return;}
            ChooseStat50(u.Name+" · "+Book.Job50(key),p.Name,p,key<0?p.HeroId:"",book.At50(u,key),question,accept,level:key<0?1:Book.Level50(key));
        }
        private void SelectSoldier50(Person p,int expected)
        {
            if(!DutyMilitary || p==null || doing41 || !Under50 || Chief41!=expected)return;
            int k=key41;var c=camp41;var board=roster41;
            string move;
            if(book.PersonalMove42(board,k,p,out move)!=null)return;
            var old=book.At50(c,k)??(expected==0?null:new Leader50{No=expected});
            string note=expected==0?"本职空缺。":"将接替"+book.All[expected-1].Name+"（"+book.All[expected-1].Number+"）。";
            if(move!="")note+=" 调伍时"+move+"。";
            if(p.Wounded)note+=" 伤愈前由同部军士代理。";
            ChooseStat50(c.Name+" · "+Book.Job50(k),p.Name,p,"",old,note,i=>{
                if(!DutyMilitary || c!=camp41 || key41!=k || board!=roster41 || Chief41!=expected)return;
                Soldier41(p,expected,i);
            },level:Book.Level50(k));
        }
        private void SelectGeneral50(string id,string name,string expected)
        {
            if(!DutyGeneral || doing41 || !Under50 || GeneralId41!=expected)return;
            int k=key41;var c=camp41;var general=GeneralFor42(id);
            string note=expected==""?"全营同队实战者可受教。":"将接替"+GeneralName41+"，负责全营将士的传习。";
            ChooseStat50(c.Name+" · "+Book.Job50(k),name,general==null?null:general.Record,id,book.At50(c,k),note,i=>{
                if(DutyGeneral && c==camp41 && key41==k && GeneralId41==expected)General41(id,name,expected,i);
            });
        }
        [DataSourceProperty] public string DutyArt50
        {
            get
            {
                if(!DutyHasChief)return "";
                var l=book.At50(camp41,key41);
                if(l!=null && l.Death>=0)return "身后事";
                if(book.Rank51(camp41,key41,l)==0)return "领伍详情";
                return l==null || l.Spec<0?"定专精":book.Rank51(camp41,key41,l)>1?"军职专精":"改专精 · "+l.Specialty;
            }
        }
        public void ExecuteDutyArt50()
        {
            if(!DutyHasChief || !Under50 || PickOpen || book.Lock40)return;
            var u=camp41;int k=key41;
            var l=book.At50(u,k,true);
            if(l!=null && l.Death>=0){OfficerPage50(l,l.No<=0?null:book.All[l.No-1],4);return;}
            if(book.Rank51(u,k,l)==0){ExecuteFieldRecord50();return;}
            EditLeader50(u,k,l);
        }
        private void EditLeader50(CorpsUnit u,int post,Leader50 l)
        {
            if(l==null || book.At50(u,post)!=l)return;
            if(l.Death>=0){Tip("故将已殉职，请另选继任者。");return;}
            string id=post>=0?"":post==-1?u.ChiefId:u.DeputyId;
            int prev=l.Spec,priorField=l.Field51,priorCommand=l.Command51,rank=book.Rank51(u,post,l);
            if(rank==0)return;
            if(rank>1)id="";
            ChooseStat50(u.Name+" · "+Book.Job50(post),book.OfficerName50(l),l.No==0?null:book.All[l.No-1],
                id,null,"长官与部属同队、同场出阵，战后按此项传习。每战只随一人学艺。",i=>{
                    if(book.At50(u,post)!=l || l.Spec!=prev || l.Field51!=priorField || l.Command51!=priorCommand || book.Lock40)return;
                    Career51.Assign(l,rank,i);hallDirty=true;
                    if(DutyOpen){undo41=null;AfterAction41(book.OfficerName50(l)+" · 专精已定为"+l.Specialty+"。");}
                    if(Desk50)Build50("专精已定为"+l.Specialty+"。");
                },true,false,rank);
        }
        public void ExecuteFieldRecord50()
        {
            if(!DutyHasChief || !Under50 || PickOpen || book.Lock40)return;
            var person=book.At50(camp41,key41,true);
            if(person!=null)OfficerPage50(person,person.No==0?null:book.All[person.No-1],0);
        }
        private Leader50[] Unset50(CorpsUnit u)
        {
            return book.Appointments50(u).Select(k=>book.At50(u,k))
                .Where(l=>{
                    if(l==null || l.Death>=0)return false;
                    int rank=book.Highest51(l);
                    return rank>=1 && l.Spec<0 || rank>=2 && l.Field51<0 || rank>=3 && l.Command51<0;
                }).Distinct().OrderBy(l=>l.Id,StringComparer.Ordinal).ToArray();
        }
        [DataSourceProperty] public bool DutyCatchup50
        {get{return DutyDesk && !DutyUndo && !SquadMode42 && camp41!=null && !book.Lock40 && Unset50(camp41).Length>0;}}
        public void ExecuteDutyCatchup50()
        {
            if(!Under50 || !DutyCatchup50 || doing41 || PickOpen)return;
            var u=camp41;var waiting=Unset50(u);
            string names=String.Join("、",waiting.Take(6).Select(x=>Clip(book.OfficerName50(x),6)));
            if(waiting.Length>6)names+="等";
            ChooseStat50("待定 "+waiting.Length+" 人",u.Name,null,"",null,
                names+"共 "+waiting.Length+" 人。也可返回任免页，逐人点「定专精」。",i=>{
                    if(!DutyDesk || u!=camp41 || !waiting.SequenceEqual(Unset50(u)) || book.Lock40)
                    {if(DutyDesk)AfterAction41("任职有变，请重新核对。");return;}
                    foreach(var l in waiting)Career51.Assign(l,book.Highest51(l),i,true);
                    hallDirty=true;AfterAction41("已为 "+waiting.Length+" 名军官补定专精。");
                },true,true,waiting.Max(x=>book.Highest51(x)));
        }
        private void DecidePlan50()
        {
            if(!DutyPlanReady || doing41 || book.Lock40 || !Under50)return;
            var plan=proposal41;
            if(plan.Nominations.Count==0){Approve41(false);return;}
            ChooseStat50("补任 "+plan.Nominations.Count+" 职",camp41.Name,null,"",null,
                "本次补任 "+plan.Nominations.Count+" 职，编入待编军士 "+plan.Pending+" 人。原任军官继续领兵。",
                i=>{if(proposal41==plan)Approve41(false,i);},false,true,plan.Nominations.Max(x=>Book.Level50(x.Key)));
        }
    }
}
