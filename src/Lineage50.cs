using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private string TrainingLabel50(Person p)
        {
            var l=book.Officer50(p);
            if(l!=null && l.Spec>=0 && book.Highest51(l)>0)return "统兵专精  ·  "+l.Specialty;
            var current=book.Chain50(p).Where(x=>x.Value>0).Select(x=>x.Key).FirstOrDefault(x=>x.Spec>=0);
            if(current!=null)return "随"+book.OfficerName50(current)+"习"+current.Specialty;
            return p.Training50.Summary();
        }
        public void ExecuteDossierTraining50()
        {
            if(!Under50 || !CanStart42 || !ShowCard || book.Lock40 || !book.Known40(Card.Person))return;
            var p=Card.Person;var l=book.Officer50(p);
            OfficerPage50(l,p,l!=null && l.Death>=0?4:l!=null && l.Followers.Count!=0?1:0);
        }
        public void ExecuteTraining43()
        {
            if(Under50 && AttributesOpen43 && book.Known40(subject40))
                OfficerPage50(book.Officer50(subject40),subject40,0);
        }
        public void ExecuteOfficerRoll50()
        {
            if(!Under50 || !GeneralHasCard42 || selected42==null || book.Lock40)return;
            var g=selected42;var l=book.General50(g.Id,g.Name);
            if(l==null && g.Record==null){GeneralNote50(g);return;}
            OfficerPage50(l,g.Record,l!=null && l.Followers.Count>0?1:0);
        }
        private void GeneralNote50(General42 g)
        {
            Push50(()=>{
                Flank50("领兵纪略",g.Name,g.Kind,"尚无统带记录",g.Portrait(art),Initial41(g.Name));
                Head50="历任军职";Subhead50="本人尚无在营统带记录。";
                EmptyHint50="到部曲任命主将或副将，同阵后就能在此查看旧部。";
                Foot50="只有亲自出阵的部属才会记入共同战历。";
                Explanation50="尚未领军";Tabs50("军职");
            });
        }
        private void OfficerPage50(Leader50 leader,Person p,int tab)
        {
            if(leader==null && p==null)return;
            if(p==null && leader!=null)
            {
                if(leader.Death>=0 && tab==0)tab=4;
                if(tab==0)tab=leader.Followers.Count>0?1:3;
                tab=tab==1?0:Math.Max(0,tab-2);
            }
            Push50(()=>DrawOfficer50(leader??book.Officer50(p),p),tab);
        }
        private KeyValuePair<CorpsUnit,int>? CurrentJob50(Leader50 l)
        {
            if(l!=null && l.Death<0)foreach(var u in book.Corps)
                foreach(int k in book.Appointments50(u).OrderByDescending(Book.Level50))
                    if(book.At50(u,k)==l)return new KeyValuePair<CorpsUnit,int>(u,k);
            return null;
        }
        private void DrawOfficer50(Leader50 l,Person p)
        {
            var job=CurrentJob50(l);
            var name=p==null?book.OfficerName50(l):p.Name;
            string role=job.HasValue?job.Value.Key.Name+" · "+Book.Job50(job.Value.Value):
                p==null?(l.Death>=0?"殉职 · "+Book.Job50(l.LastPost):"旧将"):Book.IsMartyr(p)?"阵亡 · "+Clip(p.Unit,10):PersonalDutyBrief42(p)+" · "+p.State;
            bool lost=l!=null && l.Death>=0 && (p==null || Book.IsMartyr(p));
            string id=l!=null && l.No==0?l.Id.Substring(1):p!=null && p.Exit==Commission.Granted?p.HeroId:"";
            int level=job.HasValue?book.Rank51(job.Value.Key,job.Value.Value,l):-1;
            Flank50(lost?"故将遗风":l==null?"军中传习":"领兵纪略",name,role,
                level>0?Specialties51(l,level):p==null?"历任将校":Clip(TrainingLabel50(p),17),
                LeaderImage50(l,p,id),Initial41(name));
            if(l!=null)
            {
                Measures50(book.Ratings50(l));
                Aside50="领兵 "+l.Led+" 战    所部斩敌 "+l.Kills+" 人\n传习 "+l.Points+" 点    旧部 "+l.Followers.Count+" 人";
            }
            else
            {
                Explanation50=Clip(p.Unit,12);
                Aside50="军籍 "+p.Number+"    参战 "+p.CombatCount+" 场\n"+Clip(p.Training50.Summary(),20);
            }
            int tab=p==null?new[]{1,3,4,5}[Tabs50("旧部","统兵",lost?"身后事":"履职","特性")]:
                Tabs50(l==null?new[]{"所学","历任长官"}:lost?
                new[]{"所学","旧部","历任长官","统兵","身后事","特性"}:new[]{"所学","旧部","历任长官","统兵","履职","特性"});
            Action home=p==null?null:(Action)(()=>OpenCard50(p));
            if(level>0)Actions50(l.Spec<0 || level>=2 && l.Field51<0 || level>=3 && l.Command51<0?"定专精":"更改专精",()=>EditLeader50(job.Value.Key,job.Value.Value,l),home==null?"":"查看军籍",home);
            else if(home!=null)Actions50("查看军籍",home);
            if(tab==0)Learning50(l,p);
            else if((l==null && tab==1) || tab==2)Superiors50(p);
            else if(tab==1)Followers50(l,p,home);
            else if(tab==3)Traits50(l);
            else if(tab==5)Potential50(l);
            else if(lost)Memorial50(l,p);
            else PostsPage50(l);
            if(l!=null && third50==null)
            {
                OtherAction50=level>=2?"军务与传承":"军中传承";
                third50=()=>OfficePage51(l);
            }
        }
        private void Learning50(Leader50 l,Person p)
        {
            Head50="军中所学";
            Subhead50=p==null?"武将原有的技艺可传给同阵部属。":p.Exit==Commission.Granted?
                "册封时所学已计入武将技能，此处留存旧日练兵记录。":"升阶时改用新兵种的底子，训练所得随军籍保留。";
            Foot50="每战随一位长官习一艺，受训至多增三十点。任职所修另计。";
            if(p==null){EmptyHint50="可在「旧部」查授艺，在「统兵」查特性。";return;}
            var current=book.Chain50(p).Where(x=>x.Value>0 && x.Key.Spec>=0).ToList();
            var drill=p.Training50;
            var choices=new Dictionary<int,KeyValuePair<Leader50,int>>();
            var limits=new Dictionary<int,int>();
            int first=-1;
            foreach(var pair in current)
            {
                int i=pair.Key.Spec;
                int baseValue=book.Basis50(p,i),teacher=-1;
                if(pair.Key.No>0 && Book.Regular40(book.All[pair.Key.No-1]))teacher=book.Total50(book.All[pair.Key.No-1],i);
                else
                {
                    string id=pair.Key.No>0?book.All[pair.Key.No-1].HeroId:pair.Key.Id.Substring(1);
                    var g=GeneralFor42(id);
                    if(g!=null && g.Native!=null && g.Native.CharacterObject!=null)
                        teacher=g.Native.CharacterObject.GetSkillValue(Drill50.Skill(i));
                }
                int cap=teacher<0 || baseValue<0?-1:Drill50.Ceiling(teacher,baseValue,book.Ratings50(pair.Key).Drill);
                int saved;
                if(limits.TryGetValue(i,out saved) && (saved<0 || saved>drill.Gain[i]))continue;
                choices[i]=pair;limits[i]=cap;
                if(first<0 && (cap<0 || cap>drill.Gain[i]) && drill.Gain[i]<Drill50.Limit)first=i;
            }
            int level=book.Highest51(l);
            if(level>0)Distinction50=Specialties51(l,level);
            else if(first>=0)Distinction50="随"+Clip(book.OfficerName50(choices[first].Key),8)+"习"+Drill50.Label(first);
            else if(p.Exit!=Commission.Granted)Distinction50=Clip(drill.Summary(),16);
            var active=new List<int>();
            if(level>0 && l.Spec>=0)active.Add(l.Spec);
            if(level>=2 && l.Field51>=0)active.Add(Career51.Field[l.Field51]);
            if(level>=3 && l.Command51>=0)active.Add(Career51.Command[l.Command51]);
            bool more=false;
            foreach(int i in active.Concat(Enumerable.Range(0,18).OrderByDescending(k=>k==first)
                .ThenByDescending(k=>p.Earned51(k)+(k<8?drill.Gain[k]:0)).ThenByDescending(k=>k<8?drill.Credit[k]:0)).Distinct())
            {
                int n=i<8?drill.Gain[i]:0,credit=i<8?drill.Credit[i]:0,earned=p.Earned51(i);
                KeyValuePair<Leader50,int> pair;choices.TryGetValue(i,out pair);
                if(n==0 && credit==0 && pair.Key==null && earned==0 && !active.Contains(i))continue;
                int baseValue=book.Basis50(p,i);
                string result=n==Drill50.Limit?"已大成":"进度 "+credit+"/"+Drill50.Need(n);
                string sum=baseValue<0 || p.Exit==Commission.Granted?"修得 +"+(n+earned):"本领 "+book.Total50(p,i)+"   兵种 "+baseValue+(n>0?"   受训 +"+n:"");
                string line="往日所学";
                if(earned>0 || active.Contains(i))
                {
                    result=active.Contains(i)?i<8?"武艺专精":Career51.Field.Contains(i)?"军务专精":"统军专精":"历任所修";
                    line="任职修得 +"+earned;
                    if(active.Contains(i))line+=book.Total50(p,i)>=300?"   已精通":i<8?"   随战阵规模精进":"   每战 +3";
                }
                if(pair.Key!=null)
                {
                    var leader=pair.Key;
                    int ceiling=limits[i];
                    string status=i==first?"主修":n>=Drill50.Limit?"圆满":ceiling>=0 && n>=ceiling?"暂难精进":"候补";
                    line=(earned>0?"任职 +"+earned+"   ":"")+status+" · "+Clip(book.OfficerName50(leader),7);
                    if(ceiling>n && earned==0)line+="   可习至 +"+ceiling;
                    if(status=="候补")more=true;
                }
                Entry50(Career51.Label(i),line,sum,pair.Key==null?"":"看长官",
                    pair.Key==null?null:(Action)(()=>OfficerPage50(pair.Key,pair.Key.No==0?null:book.All[pair.Key.No-1],1)));
                entries50.Last().StudyProgress50=result;entries50.Last().SkillMark50=true;entries50.Last().SkillId431=skillIds431[i];
            }
            if(more)Foot50="同队同阵优先随直属长官修习。主修长官缺阵或无法再教时，才跟随候补。";
            if(p!=null)
            {
                var old=book.Study40(p);
                if(old!=null)Entry50("旧时师承",old.Teacher.Name+" · "+old.Began+" · "+old.Rank,"旧籍留存","查军籍",
                    ()=>OpenCard50(old.Teacher),old.Teacher);
                foreach(var bond in book.Pupils40(p))
                {
                    var student=bond.Student;
                    Entry50(student.Name,"往日门生 · "+bond.Began,bond.Rank+"   同阵 "+bond.Shared+" 战",
                        "查军籍",()=>OpenCard50(student),student);
                }
            }
            EmptyHint50="尚未受训。把军士编入部曲，为军官选定专精，一同出阵即可。";
        }
        private void Superiors50(Person p)
        {
            Head50="历任长官";Subhead50="直属在前，同阵和受教分别记载。";
            Foot50="点长官可查看其所领将士与历任军职。";
            if(p==null)return;
            var now=book.Chain50(p).Select(x=>x.Key).Distinct().ToList();
            var before=book.Leaders50.Values.Where(x=>x.Followers.ContainsKey(p.No))
                .OrderByDescending(x=>x.Followers[p.No].Direct).ThenByDescending(x=>x.Followers[p.No].Last);
            foreach(var one in now.Concat(before).Distinct())
            {
                var l=one;
                Attachment50 bond;l.Followers.TryGetValue(p.No,out bond);
                int shared=bond==null?0:bond.Shared;
                string learned=bond==null?"":bond.Learned;
                string status=l.Death>=0?"故将":now.FirstOrDefault()==l?"直属":now.Contains(l)?"在任":"前任";
                var person=l.No==0?null:book.All[l.No-1];
                Entry50(book.OfficerName50(l),status+" · 同阵 "+shared+" 战"+
                    (bond!=null && bond.Direct!=0?" · 直属 "+bond.Direct+" 战":""),
                    learned==""?(book.Highest51(l)==0?"督练本伍":l.Specialty):learned,"领兵录",()=>OfficerPage50(l,person,1),person,"将",LeaderImage50(l,person,""));
            }
            EmptyHint50="暂未随长官出阵。";
        }
        private void Followers50(Leader50 l,Person p,Action home)
        {
            var soldiers=l.Followers.Values.OrderByDescending(x=>x.Shared).ThenBy(x=>x.No).ToArray();
            int dead=soldiers.Count(x=>Book.IsMartyr(book.All[x.No-1]));
            var promoted=new HashSet<string>(book.Posts50.Select(x=>x.Id));
            int newLeaders=soldiers.Count(x=>promoted.Contains("s"+x.No) && book.Posts50.Any(y=>y.Id=="s"+x.No && y.Since>x.First));
            int heroes=soldiers.Count(x=>book.All[x.No-1].Exit==Commission.Granted);
            Head50="旧部 "+soldiers.Length+" 人";
            Subhead50="在役 "+soldiers.Count(x=>Book.CorpsEligible(book.All[x.No-1]))+" 人    阵亡 "+dead+" 人    后任军官 "+newLeaders+" 人    册封 "+heroes+" 人";
            Foot50="仅列实际一同出阵者。点姓名可查军籍，传习按当时的长官记功。";
            foreach(var x in soldiers)
            {
                var person=book.All[x.No-1];
                string learned=x.Learned;
                Entry50(person.Name,person.Number+"   "+Clip(person.Unit,9)+"   同阵 "+x.Shared+" 战"+
                    (x.Avenged?" · 已雪恨":""),learned!=""?learned:Parts42(book.Duty40(person),person.State),"军籍",()=>OpenCard50(person),person);
            }
            if((p==null || p.Exit==Commission.Granted) && l.Death<0 && soldiers.Length>0)
                Actions50("召集旧部",()=>Call50(l,p),home==null?"":"查看军籍",home);
            else if(soldiers.Length>0)Actions50("重聚故部",()=>Gather51(l),home==null?"":"查看军籍",home);
            EmptyHint50="尚未带兵同阵。留守、随军和未出场的预备军士不计入旧部。";
        }
        private string Independent50(Leader50 l,Person p)
        {
            string id=p==null?l.Id.Substring(1):p.HeroId;
            var g=GeneralFor42(id);
            if(g==null || !g.Appointable || g.Native==null || HeroBinding.Key(g.Native)!=id ||
                g.Native.PartyBelongedTo==null || g.Native.PartyBelongedTo.LeaderHero!=g.Native)return "";
            return g.Native.StringId;
        }
        internal Func<Leader50,Person,string> ColumnLeader50=null;
        private void Call50(Leader50 l,Person p)
        {
            string id=ColumnLeader50!=null?ColumnLeader50(l,p):Independent50(l,p);
            if(String.IsNullOrEmpty(id)){Build50("须先由这位将领独立带领家族部队。");return;}
            var candidates=l.Followers.Values.OrderByDescending(x=>x.Shared).ThenBy(x=>x.No)
                .Select(x=>book.All[x.No-1]).Where(x=>Available31(x) && (!x.Detached || x.ColumnLeader!=id)).ToList();
            if(candidates.Count==0){Build50("旧部均已归队、已有调令或已离营。");return;}
            PickMany41("召集 · "+book.OfficerName50(l)+"旧部",candidates,list=>{
                if(!Desk50 || list.Count==0)return;
                var leader=ColumnLeader50!=null?ColumnLeader50(l,p):Independent50(l,p);
                var plan=PlanMarch(list).FirstOrDefault(x=>x.Leader==id && x.To!=March.Main);
                if(leader!=id || !list.All(x=>l.Followers.ContainsKey(x.No) && Available31(x)) || plan==null || plan.InPlace>0 ||
                    plan.People.Count!=list.Count || !plan.People.All(list.Contains))
                {Build50("接收部队或军籍已变，请重新核对。");return;}
                if(!plan.Ready)
                {Build50(plan.Error!=""?plan.Error:"余位 "+plan.Free+" 席，所选 "+list.Count+" 人。请减少人数。");return;}
                CloseRoll50();
                if(GeneralOpen42)ExecuteGeneralBack42();
                if(HallOpen)Leave40();
                if(ArchiveOpen)CloseArchive27();
                if(InBattle)SwitchSection(6);
                sending31=list;Confirm31(plan);
            },"核对调令",x=>March.Origin(x)+" · 同阵 "+l.Followers[x.No].Shared+" 战");
        }
        private void Potential50(Leader50 l)
        {
            Head50="统兵特性";
            Subhead50="战绩达到条件便可形成。多项同获时，依本页次序取前三项。";
            Foot50="以实战为准。连续无损按最近战绩计算，折损指阵亡。";
            var traits=book.Ratings50(l);
            var progress=CommandTraits50.Progress(l,l.Led,l.Steady);
            for(int i=0;i<progress.Length;i++)
            {
                string tag=CommandTraits50.Names[i];
                string state=traits.Has(tag)?"已成":progress[i]>=CommandTraits50.Goals[i]?"已达":"尚差 "+(CommandTraits50.Goals[i]-progress[i]);
                Entry50(tag,CommandTraits50.Meaning(tag),state+"    "+progress[i]+" / "+CommandTraits50.Goals[i],
                    mark:traits.Has(tag)?"勋":Initial41(tag));
            }
        }
        private void Traits50(Leader50 l)
        {
            Head50="统兵之道";
            var t=book.Ratings50(l);
            Subhead50="领军 "+l.Led+" 战    全员生还 "+l.Steady+" 战    连续无损 "+l.Streak+" 战";
            Foot50="统兵与威望振士气，勇武助临阵，治军护甲，练兵加速传习。";
            var job=CurrentJob50(l);
            int level=job.HasValue?Book.Level50(job.Value.Value):l.Death>=0?Book.Level50(l.LastPost):0;
            var effect=FieldBonus50.From(l,t,level,false,false);
            foreach(string trait in t.Traits)Entry50(trait,CommandTraits50.Meaning(trait),"已成",mark:Initial41(trait));
            Entry50("同阵激励","所部入阵时受鼓舞，军官倒下时直属部属士气动摇",book.Morale50?"士气 +"+effect.Spirit:"士气已停用",mark:"气");
            if(level==0 && (job.HasValue || l.Death>=0))
                Entry50("督练本伍","同阵时协助上官练兵，自己也可受训","演训进度 +"+(1+t.Drill/25)+"    身甲 +"+effect.Guard,mark:"练");
            else Entry50("临阵指点","同阵时临时生效，多位长官取较强者",!book.Presence50?"指挥已停用":(l.Spec<0?"未定专精":l.Specialty+" +"+effect.Amount)+"    身甲 +"+effect.Guard,mark:"令");
            Entry50("部属战果","斩敌 "+l.Kills+" 人    折损 "+l.TotalLoss+" 人","传习 "+l.Points+" 点",mark:"功");
            if(l.No==0)Entry50("亲阵之功","亲斩 "+l.PersonalKills+" 人    破将 "+l.Struck+" 次","仅计有据战功",mark:"战");
            if(t.Traits.Length==0)Entry50("尚无特性","率军立功、善守、爱兵都能形成统兵风格","最多三项",mark:"风");
        }
        private void PostsPage50(Leader50 l)
        {
            Head50="履职";Subhead50="官职依受命先后记录，兼任与接替均列在册。";
            foreach(var term in book.Posts50.Where(x=>x.Id==l.Id).Reverse())
            {
                var u=book.Corps[term.Camp];
                Entry50(Book.Job50(term.Post),u.Name+" · "+term.Date,
                    term.Former==""?"受命":"接替"+book.OfficerName50(book.Leaders50[term.Former]),"看营旗",()=>OpenBanner50(u),mark:"令");
            }
        }
    }
}
