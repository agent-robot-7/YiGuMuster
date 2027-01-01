using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace YiGuMuster
{
    // Persistent identity belongs to a service number. Templates, agents, hero
    // objects and current ranks are never owners of a soldier's practice.
    internal sealed class Drill50
    {
        internal readonly int[] Gain=new int[8],Credit=new int[8];
        internal static readonly string[] Names={"单手","双手","长杆","弓术","弩术","投掷","骑术","跑动"};
        internal static string Label(int i){return i<0 || i>=8?"未定":Names[i];}
        internal static SkillObject Skill(int i)
        {
            switch(i)
            {
                case 0:return DefaultSkills.OneHanded;
                case 1:return DefaultSkills.TwoHanded;
                case 2:return DefaultSkills.Polearm;
                case 3:return DefaultSkills.Bow;
                case 4:return DefaultSkills.Crossbow;
                case 5:return DefaultSkills.Throwing;
                case 6:return DefaultSkills.Riding;
                case 7:return DefaultSkills.Athletics;
                default:return null;
            }
        }
        internal static int Index(SkillObject skill)
        {
            if(skill!=null)for(int i=0;i<8;i++)if(skill==Skill(i))return i;
            return -1;
        }
        internal static int Need(int n){return n<10?14:n<20?22:32;}
        internal const int Limit=30;
        internal static int Ceiling(int teacher,int pupil,int practice)
        {
            // Equal-rank peers can still learn technique from an appointed
            // leader. A weaker instructor cannot improve a stronger template.
            return teacher<0 || pupil<0 || teacher<pupil?0:
                Math.Min(Limit,teacher-pupil+6+practice/5);
        }
        internal int Train(int i,int cap,int amount)
        {
            if(i<0 || i>=8 || Gain[i]>=cap || Gain[i]>=Limit || amount<=0)return 0;
            Credit[i]+=Math.Min(Need(Gain[i]),amount);
            if(Credit[i]<Need(Gain[i]))return 0;
            Credit[i]-=Need(Gain[i]);Gain[i]++;
            if(Gain[i]>=Limit)Credit[i]=0;
            return 1;
        }
        internal string Summary()
        {
            return String.Join("   ",Enumerable.Range(0,8).Where(i=>Gain[i]>0).Select(i=>Names[i]+" +"+Gain[i]));
        }
    }
    internal sealed partial class Person
    {
        internal readonly Drill50 Training50=new Drill50();
        internal int Permanent50(int index)
        {return Additional51(index,Earned51(index)>0?Book.Template50(this,index):0);}
    }
    internal sealed class Attachment50
    {
        internal int No,Shared,Direct,First,Last;
        internal readonly int[] Taught=new int[8];
        internal bool Avenged;
        internal string Learned
        {
            get{return String.Join("  ",Enumerable.Range(0,8).Where(i=>Taught[i]>0)
                .Select(i=>Drill50.Names[i]+" +"+Taught[i]));}
        }
    }
    internal sealed class Leader50
    {
        internal string Id="",Name="",KillerId="",Killer="";
        internal int No,Spec=-1,Led,Won,Steady,Streak,First,Siege,Defense,Riders,Archers,Hard,Retreat,Points,Struck;
        internal int Field51=-1,Command51=-1,Case51=-1,Heir51,HeirCamp51=-1,HeirPost51=-1;
        internal string Patron51="",PatronDate51="",HeirDate51="";
        internal int Death=-1,LastPost=-1,LastCamp=-1,LastKills;
        internal bool PosthumousRank,PosthumousHonor;
        internal long Men,Lost,Kills,EarlierLoss,PersonalKills;
        internal long TotalLoss {get{return Lost+EarlierLoss;}}
        internal readonly Dictionary<int,Attachment50> Followers=new Dictionary<int,Attachment50>();
        internal Attachment50 Link(int n,int report)
        {
            Attachment50 a;
            if(!Followers.TryGetValue(n,out a))
                Followers.Add(n,a=new Attachment50{No=n,First=report});
            a.Last=report;
            return a;
        }
        internal string Specialty {get{return Drill50.Label(Spec);}}
    }
    internal sealed class CommandTraits50
    {
        internal int Lead,Valor,Order,Drill,Fame;
        internal string[] Traits;
        internal bool Has(string tag){return Array.IndexOf(Traits,tag)>=0;}
        internal string Style {get{return Traits.Length==0?"初掌兵符":String.Join("  ·  ",Traits);}}
        internal static int Score(long n){return (int)Math.Max(0L,Math.Min(100L,n));}
        internal int Tactics {get{return Math.Min(6,1+Valor/30+(Has("身先士卒") || Has("斩将先锋")?1:0));}}
        internal int Spirit {get{return Math.Min(6,1+Lead/35+Fame/45+(Has("百战宿将")?1:0));}}
        internal int Guard {get{return Math.Min(4,Order/35+(Has("爱兵如子") || Has("治军严明")?1:0));}}
        internal int Pace(int level,int spec)
        {
            return 9+Drill/25+(level==0?2:level==4?1:0)+
                (Has("桃李满门") || (spec==6 && Has("骁骑宿将")) || ((spec==3 || spec==4) && Has("神射教头"))?2:0);
        }
        internal static readonly string[] Names={"百战宿将","桃李满门","斩将先锋","陷阵之志","固若金汤","断后之将",
            "临危不乱","骁骑宿将","神射教头","身先士卒","治军严明","爱兵如子"};
        internal static readonly int[] Goals={100,10,3,5,5,3,3,10,10,5,8,10};
        internal static int[] Progress(Leader50 l,int led,int safe)
        {
            return new[]{led,l.Followers.Values.Count(x=>x.Taught.Sum()>=3),l.Struck,l.Siege,l.Defense,l.Retreat,
                l.Hard,l.Riders,l.Archers,l.First,l.Streak,safe};
        }
        internal static string Meaning(string tag)
        {
            switch(tag)
            {
                case "身先士卒":return "五次领衔斩敌，同袍临阵技艺更精";
                case "爱兵如子":return "十次全员生还，部属防护增强";
                case "陷阵之志":return "五次破城立功，攻城时多得两点专精";
                case "固若金汤":return "五次守城得胜，守城时部属防护增强";
                case "骁骑宿将":return "十战骑兵占半数以上，骑术进益加快";
                case "神射教头":return "十战弓弩手占半数以上，弓弩进益加快";
                case "斩将先锋":return "三次击败敌将，临阵专精增强";
                case "临危不乱":return "三战折损至少三成，倒下时减轻动摇";
                case "桃李满门":return "十人各受训三点，传习更快";
                case "百战宿将":return "领军百战，部属士气更振";
                case "断后之将":return "三次撤退斩敌，主官倒下时减轻动摇";
                default:return "连续八战无人阵亡，部属防护增强";
            }
        }
    }
    internal sealed class Succession50
    {
        internal int Camp,Post,Since;
        internal string Id="",Name="",Date="",Former="";
    }
    internal sealed class Citation50
    {
        internal string Title="",Date="",Reason="";
        internal int Battle=-1;
        internal bool Custom;
    }
    internal sealed class Banner50
    {
        internal readonly List<Citation50> Honors=new List<Citation50>();
        internal int Battles,Victories,Streak,Sacked,Defended,Heroes,Rebuild;
        internal string Chosen="",Cloak="",CloakName="";
        internal long Kills;
        internal string Title {get{return Chosen.Length>0?Chosen:Honors.Count==0?"":Honors[Honors.Count-1].Title;}}
    }
    internal sealed partial class Book
    {
        internal readonly Dictionary<string,Leader50> Leaders50=new Dictionary<string,Leader50>(StringComparer.Ordinal);
        internal readonly Dictionary<CorpsUnit,Banner50> Banners50=new Dictionary<CorpsUnit,Banner50>();
        internal readonly List<Succession50> Posts50=new List<Succession50>();
        internal bool Skills50=true,Presence50=true,Morale50=true,Uniform50=true;
        internal string Signal50="";
        internal int Settled50;
        internal Leader50 Officer50(Person p,bool create=false)
        {
            if(!Known40(p))return null;
            return Officer50("s"+p.No,p.Name,p.No,create);
        }
        private Leader50 Officer50(string id,string name,int no,bool create)
        {
            Leader50 l;
            if(!Leaders50.TryGetValue(id,out l) && create)
                Leaders50.Add(id,l=new Leader50{Id=id,No=no,Name=name??""});
            if(l!=null && create && !String.IsNullOrEmpty(name))l.Name=name;
            return l;
        }
        internal Leader50 General50(string id,string name,bool create=false)
        {
            if(String.IsNullOrWhiteSpace(id) || DeputyToken51(id))return null;
            Leader50 existing;
            if(!create && Leaders50.TryGetValue("h"+id,out existing))return existing;
            var p=All.FirstOrDefault(x=>x.Exit==Commission.Granted && x.HeroId==id);
            return p!=null?Officer50(p,create):Officer50("h"+id,name,0,create);
        }
        internal Banner50 Colours50(CorpsUnit u)
        {
            Banner50 flag;
            if(!Banners50.TryGetValue(u,out flag))Banners50.Add(u,flag=new Banner50());
            return flag;
        }
        internal string OfficerName50(Leader50 l)
        {return l==null?"未任":l.No>0?All[l.No-1].Name:l.Name;}
        internal Leader50 At50(CorpsUnit u,int post,bool create=false)
        {
            if(post==-1)return General50(u.ChiefId,u.ChiefName,create);
            if(post==-2)
            {
                if(DeputyToken51(u.DeputyId))return Officer50(SoldierDeputy51(u),create);
                return General50(u.DeputyId,u.DeputyName,create);
            }

            Command40 c;Command40.Office o;
            if(!Commands40.TryGetValue(u,out c) || !c.Posts.TryGetValue(post,out o) || o.Chief==0)return null;
            return Officer50(All[o.Chief-1],create);
        }
        internal static string Job50(int post){return post==-1?"主将":post==-2?"副将":Command40.Label(post)+Command40.Rank[post%4];}
        internal static int Level50(int post){return post<0?post==-1?5:4:post%4;}
        internal IEnumerable<int> Appointments50(CorpsUnit camp)
        {
            if(camp.ChiefId.Length!=0)yield return -1;
            if(camp.DeputyId.Length!=0)yield return -2;
            Command40 c;
            if(Commands40.TryGetValue(camp,out c))
                foreach(var x in c.Posts)if(x.Value.Chief>0)yield return x.Key;
        }
        internal void Remember50(CorpsUnit u,int post,Leader50 leader,string date,bool force=false)
        {
            if(leader==null)return;
            int index=Corps.IndexOf(u);
            var prior=Posts50.LastOrDefault(x=>x.Camp==index && x.Post==post);
            if(!force && prior!=null && prior.Id==leader.Id)return;
            Posts50.Add(new Succession50{Camp=index,Post=post,Since=Reports.Count,Date=date??"",Id=leader.Id,
                Name=OfficerName50(leader),Former=prior==null || prior.Id==leader.Id?"":prior.Id});
        }
        internal void ObservePosts50(string date)
        {
            foreach(var u in Corps)foreach(int key in Appointments50(u))
                Remember50(u,key,At50(u,key,true),date);
        }
        // Undo the specialty and the appointment as one decision. No training
        // is awarded for moving seats, editing specialties or opening a page.
        internal Func<bool> Install50(CorpsUnit u,int post,Leader50 leader,int choice,string date,Func<bool> undo,bool fill=false)
        {
            if(leader==null || choice<0 || At50(u,post)!=leader)return undo;
            int old=leader.Spec,oldF=leader.Field51,oldC=leader.Command51,index=Posts50.Count;
            Career51.Assign(leader,Rank51(u,post,leader),choice,fill);
            int now=leader.Spec,field=leader.Field51,command=leader.Command51;
            Remember50(u,post,leader,date,true);
            var entry=Posts50.Last();
            if(undo==null)return null;
            return delegate{
                if(Posts50.Count!=index+1 || Posts50.Last()!=entry || leader.Spec!=now || leader.Field51!=field || leader.Command51!=command ||
                    entry.Since!=Reports.Count || Lock40 || !undo())return false;
                Posts50.RemoveAt(index);leader.Spec=old;leader.Field51=oldF;leader.Command51=oldC;return true;
            };
        }
        internal bool Heir50(Person p,Person heir)
        {
            if(!Known40(p) || !Known40(heir) || p==heir)return false;
            var l=Officer50(p);
            return (l!=null && (l.Followers.ContainsKey(heir.No) ||
                Posts50.Any(x=>x.Former==l.Id && x.Id=="s"+heir.No))) || IsPupil40(heir,p);
        }
        internal CommandTraits50 Ratings50(Leader50 l,Person candidate=null)
        {
            if(l==null)l=new Leader50();
            var p=candidate??(l.No==0?null:All[l.No-1]);
            CommandScore40 old;
            if(p==null || !CommandScores40.TryGetValue(p.No,out old))old=new CommandScore40();
            int led=l.Led>0?l.Led:old.Battles,safe=l.Led>0?l.Steady:old.Safe;
            int fought=p==null?l.Led:p.CombatCount;
            long kills=p==null?l.PersonalKills:p.TotalKills;
            int honors=p==null?0:p.Badges.Count;
            int lostRate=(int)Math.Min(50,100*l.Lost/Math.Max(1L,l.Men));
            var amounts=CommandTraits50.Progress(l,led,safe);
            var tags=CommandTraits50.Names.Where((name,i)=>amounts[i]>=CommandTraits50.Goals[i]);
            return new CommandTraits50{
                Lead=CommandTraits50.Score(10+2L*led+fought/3),
                Valor=CommandTraits50.Score(8+kills/2+7L*l.Struck+(p!=null && p.OfficerVictory?4:0)),
                Order=CommandTraits50.Score(12+safe*3L+l.Streak+(led>0?15:0)-lostRate),
                Drill=CommandTraits50.Score(10+led+2L*(int)Math.Sqrt(l.Points*4.0)),
                Fame=CommandTraits50.Score(5+honors*4L+fought/2+2L*l.Won+led/3),
                Traits=tags.Take(3).ToArray()};
        }
    }
}
