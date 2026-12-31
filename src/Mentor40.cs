using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // Archive only. No new contracts, passive bonuses or settlement handlers.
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
        internal bool IsPupil40(Person learner,Person teacher)
        {
            var b=Study40(learner);
            return b!=null && b.Teacher==teacher;
        }
        internal static bool SchoolValid40(string name)
        {
            return !String.IsNullOrWhiteSpace(name) && name.Length<=8 && name.Trim()==name &&
                name.All(c=>Char.IsLetterOrDigit(c) || c=='·');
        }
        private static void IndexBond40(MentorBond40 b,Dictionary<int,MentorBond40> master,
            Dictionary<int,List<MentorBond40>> pupils)
        {
            if(b.Closed<0)master.Add(b.Student.No,b);
            List<MentorBond40> group;
            if(!pupils.TryGetValue(b.Teacher.No,out group))pupils.Add(b.Teacher.No,group=new List<MentorBond40>());
            group.Add(b);
        }

    }
}
