using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // A closed contract stays in both soldiers' records but grants no benefits.
    // Shared counts actual joint deployments, Practice also includes carrying on
    // after a confirmed loss. Neither is inferred from roster presence.
    internal sealed class MentorBond40
    {
        internal Person Teacher,Student;
        internal int Path,Start,Shared,Practice,Kills,TeacherKills,Officer,Special,Peak;
        internal int Closed=-1,Lost=-1;
        internal bool Avenged,Surpassed,Combined;
        internal string Began="";
        internal int Level {get{return Practice>=15 && Kills>=20?3:Practice>=8?2:Practice>=3?1:0;}}
        internal string Rank {get{return Level==3?"出师":Level==2?"亲传":Level==1?"入门":"初学";}}
        internal string Status {get{return Closed>=0?"已解约":Book.IsMartyr(Student)?"阵亡":Level==3?"出师":
            Book.IsMartyr(Teacher)?"承志":Rank;}}
        internal string Foe
        {
            get
            {
                string by=LastBlow.Of(Teacher);
                return by.StartsWith("武将 ",StringComparison.Ordinal)?by.Substring(3).Trim():"";
            }
        }
    }

    internal sealed partial class Book
    {
        internal static readonly string[] Paths40={"弓术","生存","攻城","守城","骑战","破将","带兵"};
        internal static readonly string[] Lessons40={"以弓弩兵种杀敌的战斗满 3 场","连续 5 战未负伤","攻城战中有斩获 1 场",
            "守城战中有斩获 1 场","以骑兵兵种杀敌的战斗满 3 场","击败敌将 1 次","随军获胜 3 场，须实际出阵"};
        internal static readonly string[] SkillNames40={"百步穿杨","临险不伤","登城锐士","城头铁卫","纵马破阵","阵前夺将","三战三捷"};
        internal static readonly int[] Required40={3,5,1,1,3,1,3};
        private List<MentorBond40> bonds40=new List<MentorBond40>();
        private Dictionary<int,MentorBond40> master40=new Dictionary<int,MentorBond40>();
        private Dictionary<int,List<MentorBond40>> pupils40=new Dictionary<int,List<MentorBond40>>();
        private Dictionary<int,string> schools40=new Dictionary<int,string>();
        private int settled40;
        internal MentorBond40 Study40(Person p)
        {
            MentorBond40 link;
            return ListedComrade(p)&&master40.TryGetValue(p.No,out link)?link:null;
        }
        internal IEnumerable<MentorBond40> Pupils40(Person p)
        {
            List<MentorBond40> links;
            return ListedComrade(p)&&pupils40.TryGetValue(p.No,out links)?links:Enumerable.Empty<MentorBond40>();
        }
        internal int Teaching40(Person p)
        {
            return Pupils40(p).Count(b=>b.Closed<0 && b.Level<3 && ServingComrade(b.Student));
        }
        internal IEnumerable<MentorBond40> Record40(Person p)
        {
            return bonds40.Where(b=>b.Student==p || b.Teacher==p);
        }
        internal bool IsPupil40(Person learner,Person teacher)
        {
            var b=Study40(learner);
            return b!=null && b.Teacher==teacher;
        }
        internal string Tutor40(Person p)
        {
            var b=Study40(p);
            if(b!=null)return "师从"+b.Teacher.Name+" · "+b.Status;
            int n=Pupils40(p).Count(x=>x.Closed<0);
            return n==0?"":"门下 "+n+" 人";
        }
        internal int MentorBonus40(Person p)
        {
            var b=Study40(p);
            return b==null || !p.Active?0:b.Level;
        }
        internal Person Root40(Person p)
        {
            MentorBond40 b;
            while((b=Study40(p))!=null)p=b.Teacher;
            return p;
        }
        internal string School40(Person p)
        {
            var root=Root40(p);
            string name;
            return schools40.TryGetValue(root.No,out name)?name:root.Name+"一门";
        }
        internal static bool SchoolValid40(string name)
        {
            return !String.IsNullOrWhiteSpace(name) && name.Length<=8 && name.Trim()==name &&
                name.All(c=>Char.IsLetterOrDigit(c) || c=='·');
        }
        internal bool RenameSchool40(Person p,string name,string date)
        {
            if(!ListedComrade(p) || !SchoolValid40(name))return false;
            var root=Root40(p);
            if(School40(root)==name)return true;
            schools40[root.No]=name;
            root.Note(date,"师门定名 · "+name);
            return true;
        }
        internal bool ReadyMentor40(Person p)
        {
            if(!ListedComrade(p)||!ServingComrade(p)||p.Wounded||p.OnMarch||p.Ordered)return false;
            return p.Active || (p.Career!=null && p.Career.Main && !p.Career.Captive);
        }
        internal string CanTeach40(Person teacher,Person student)
        {
            if(teacher==student)return "不可自拜为师";
            if(!ReadyMentor40(teacher)||!ReadyMentor40(student))return "须二人同在主队、健康且未奉调";
            if(Study40(student)!=null)return "已有师承";
            var b=Study40(teacher);
            if(b!=null && b.Level<3)return "尚未出师";
            if(Root40(teacher)==student)return "不可以师为徒";
            if(Pupils40(student).Any(x=>x.Closed<0))return "已开门授业";
            int limit=PupilLimit40(teacher);
            if(limit<=0)return "尚无授业名额";
            return Teaching40(teacher)>=limit?"授业名额已满":"";
        }
        private static void IndexBond40(MentorBond40 b,Dictionary<int,MentorBond40> master,
            Dictionary<int,List<MentorBond40>> pupils)
        {
            if(b.Closed<0)master.Add(b.Student.No,b);
            List<MentorBond40> group;
            if(!pupils.TryGetValue(b.Teacher.No,out group))pupils.Add(b.Teacher.No,group=new List<MentorBond40>());
            group.Add(b);
        }
        internal string Apprentice40(Person teacher,Person student,int path,string date)
        {
            string reason=CanTeach40(teacher,student);
            if(reason.Length!=0)return reason;
            if(path<0||path>=Paths40.Length)return "请选择研习方向";
            var b=new MentorBond40{Teacher=teacher,Student=student,Start=Reports.Count,Path=path,Began=date??""};
            IndexBond40(b,master40,pupils40);bonds40.Add(b);
            teacher.Note(date,"授业 · 收"+student.Name+"为徒 · "+Paths40[path]);
            student.Note(date,"拜师 · 师从"+teacher.Name+" · "+Paths40[path]);
            return "";
        }
        internal bool DismissMentor40(MentorBond40 b,string date)
        {
            if(b==null||Study40(b.Student)!=b||b.Level==3||IsMartyr(b.Student))return false;
            b.Closed=Reports.Count;master40.Remove(b.Student.No);
            b.Student.Note(date,"辞师 · 与"+b.Teacher.Name+"解约");
            if(!IsMartyr(b.Teacher))b.Teacher.Note(date,"解约 · "+b.Student.Name+"离开师门");
            return true;
        }
        private static void AdvanceLesson40(MentorBond40 b,WarRow row,ReportHeading h)
        {
            if(b.Special>=Required40[b.Path])return;
            bool credit=false;
            switch(b.Path)
            {
                case 0:case 4:
                    if(row.TotalKills==0)return;
                    var category=UnitFacet.Lookup(b.Student.Kind).Category??"";
                    credit=b.Path==0?(category.Contains("弓")||category.Contains("弩")):category.Contains("骑");
                    break;
                case 1:
                    if(row.Wounded||row.Dead){b.Special=0;return;}
                    credit=true;break;
                case 2:credit=h.Action.Contains("攻城") && row.TotalKills>0;break;
                case 3:credit=h.Action.Contains("守城") && row.TotalKills>0;break;
                case 5:credit=row.Officers.Length!=0;break;
                case 6:credit=h.Result=="胜利";break;
            }
            if(credit)b.Special++;
        }
        internal void SettleMentor40(WarReport r)
        {
            if(r==null||bonds40.Count==0||Reports.Count==0)return;
            int number=Reports.Count;
            if(r!=Reports[number-1])number=Reports.IndexOf(r)+1;
            if(number<=settled40)return;
            var rows=new Dictionary<int,WarRow>();
            foreach(var row in r.Rows)if(row.Fought)rows[row.No]=row;
            var h=new ReportHeading(r);
            foreach(var b in bonds40)
            {
                if(b.Closed>=0 || b.Start>=number)continue;
                var t=b.Teacher;var s=b.Student;
                WarRow a,z;
                bool pupil=rows.TryGetValue(s.No,out z),taught=rows.TryGetValue(t.No,out a);
                if(IsMartyr(t) && b.Lost<0)
                {
                    // A hero death can be confirmed after the battle report.
                    // Do not turn the fatal encounter itself into revenge.
                    int day=t.Career==null?t.LeftDay:t.Career.End;
                    bool earlier=day>=0 && day<r.Day;
                    if(!earlier && day==r.Day && !taught)
                        for(int i=number-2;i>=b.Start && Reports[i].Day==day;i--)
                        {
                            var oldDeath=ComradeRow(Reports[i],t.No);
                            if(oldDeath!=null && oldDeath.Dead){earlier=true;break;}
                        }
                    b.Lost=earlier?number-1:number;
                    if(!IsMartyr(s))s.Note(r.Date,(b.Level<3?"承志":"悼师")+" · 恩师"+t.Name+"阵亡");
                }
                if(!pupil)continue;
                bool after=b.Lost>=0 && number>b.Lost;
                if(!taught && !after)continue;
                int before=b.Level;
                if(taught){b.Shared++;b.TeacherKills+=a.TotalKills;}
                b.Practice++;b.Kills+=z.TotalKills;b.Peak=Math.Max(b.Peak,z.TotalKills);b.Officer+=z.Officers.Length;
                if(taught && !b.Combined && a.TotalKills>0 && z.TotalKills>0 && (long)a.TotalKills+z.TotalKills>=10)
                {
                    b.Combined=true;
                    Award40(t,"师徒合璧",r.Date);Award40(s,"师徒合璧",r.Date);
                }
                if(after && !b.Avenged)
                {
                    string foe=b.Foe;
                    if(foe.Length!=0 && z.Officers.Contains(foe))
                    {
                        b.Avenged=true;
                        s.Note(r.Date,"为师雪恨 · 击败"+foe+" · "+h.ShortFight);
                        Award40(s,"为师雪恨",r.Date);
                    }
                }
                if(IsMartyr(s))continue;
                int old=b.Special;
                AdvanceLesson40(b,z,h);
                if(old<Required40[b.Path] && b.Special==Required40[b.Path])
                    Award40(s,SkillNames40[b.Path],r.Date);
                if(b.Level>before)
                {
                    s.Note(r.Date,"师承 · "+Paths40[b.Path]+b.Rank+" · "+h.ShortFight);
                    if(!IsMartyr(t))t.Note(r.Date,"授业 · "+s.Name+b.Rank+" · "+h.ShortFight);
                    if(b.Level==3)
                    {
                        Award40(s,after?"继承遗志":"学有所成",r.Date);
                        if(after)s.Note(r.Date,"承志出师 · 师从"+t.Name+" · "+School40(s));
                        Award40(t,"开宗授业",r.Date);
                        var lineage=Study40(t);
                        if(lineage!=null && lineage.Level==3)Award40(lineage.Teacher,"薪火相传",r.Date);
                    }
                }
                if(taught && !b.Surpassed && z.TotalKills>=3 && z.TotalKills>a.TotalKills)
                {
                    b.Surpassed=true;
                    Award40(s,"青出于蓝",r.Date);
                }
            }
            settled40=number;
        }
    }
}
