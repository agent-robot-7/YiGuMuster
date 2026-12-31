using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private void ShowMentor40(Person p)
        {
            if(p==null)return;
            Page40(p.Name+" · 师承","同战满 3 场入门，8 场亲传，15 场且徒弟受教斩敌 20 人出师。",delegate{
                var link=book.Study40(p);
                bool ready=book.ReadyMentor40(p);
                int n=book.Teaching40(p),max=book.PupilLimit40(p);
                var children=book.Pupils40(p).Where(b=>b.Closed<0).ToList();
                if(link!=null)BondEntry40(link,true);
                else if(ready && children.Count==0)
                    Row40("择师","从主队挑一位师父，选定研习方向",()=>PickMentor40(p,true),"拜师");
                if(ready && (link==null || link.Level==3) && n<max)
                    Row40("收徒","在学 "+n+" / "+max+" 人 · 弟子出师后腾出名额",()=>PickMentor40(p,false),"点名");
                else if(ready && link!=null && link.Level<3)
                    Row40("授业","出师后即可自立门户，收徒授业");
                else if(ready && n>=max)
                    Row40("名额已满","在学 "+n+" / "+max+" 人 · 出师后可再收徒");
                if(!ready)Row40("拜师与收徒","须师徒同在主队、健康且未奉调");
                if(link!=null || children.Count>0)
                {
                    Row40("师门谱系",book.School40(p)+" · 查阅同门与各代传人",()=>SchoolTree40(p),"谱系");
                    Row40("师门题名","师门共用 · 当前为"+book.School40(p),()=>Input40("师门题名","全门共用，限 1 至 8 个汉字、字母或数字。",book.School40(p),8,
                        s=>Refresh40(book.RenameSchool40(p,(s??"").Trim(),date)?"师门题名已记入谱系。":"题名无效。")));
                }
                foreach(var child in children)BondEntry40(child,false);
                Row40("传习章程","研习方向、承志与师门荣誉",RulesMentor40);
                foreach(var old in book.Record40(p).Where(x=>x.Closed>=0))
                    BondEntry40(old,old.Student==p);
            });
        }
        private void RulesMentor40()
        {
            Page40("传习章程","师徒同战方可进修，随军不计。师父阵亡后弟子可独自出阵承志。",delegate{
                Row40("入门与亲传","入门 3 战，亲传 8 战，启用加成后生命加 1、2 点");
                Row40("出师","15 战且受教斩敌 20 人，生命加成升至 3 点，可收徒");
                Row40("师徒合璧","同一战师徒各有斩获，合计不少于 10 人");
                Row40("青出于蓝","同一战弟子斩敌至少 3 人且超过师父");
                Row40("开宗授业","教出一名弟子，师父获誉");
                Row40("薪火相传","徒孙出师时，师祖获誉");
                Row40("为师雪恨","师亡后击败军籍所记凶将，按武将全名核对");
                Row40("方向修习","出师不必先达成专长，出师后仍可继续修习");
                for(int i=0;i<Book.Paths40.Length;i++)
                    Row40(Book.Paths40[i],Book.Lessons40[i],null,Book.SkillNames40[i]);
            });
        }
        private void PickMentor40(Person p,bool chooseTeacher)
        {
            Page40(chooseTeacher?"为"+p.Name+"择师":"为"+p.Name+"选徒","按资历列出可选将士，点姓名选择方向。拜师不改变兵种或经验。",delegate{
                int n=0;
                foreach(var member in Book.Recommend40(book.All.Where(book.ReadyMentor40)))
                {
                    var teacher=chooseTeacher?member:p;
                    var student=chooseTeacher?p:member;
                    if(book.CanTeach40(teacher,student)!="")continue;
                    n++;
                    Row40(member.Name,member.Number+" · "+member.Unit+" · "+member.CombatCount+" 战 "+member.TotalKills+" 杀",
                        ()=>SelectLesson40(teacher,student),book.Duty40(member));
                }
                if(n==0)Row40("暂无合适人选","请核对健康、调令、师承和授业名额");
            });
        }
        private void SelectLesson40(Person teacher,Person student)
        {
            Page40("选择研习方向",student.Name+" 拜 "+teacher.Name+" 为师 · 方向决定专长荣誉，兵种按实际出阵时核对。",delegate{
                if(book.IsPupil40(student,teacher)){BondEntry40(book.Study40(student),true);return;}
                for(int i=0;i<Book.Paths40.Length;i++)
                {
                    int path=i;
                    Row40(Book.Paths40[path],Book.Lessons40[path],()=>Confirm40("立下师约",
                        student.Name+" 拜 "+teacher.Name+" 为师，研习"+Book.Paths40[path]+"。从下一战起计。",delegate{
                            string reason=book.Apprentice40(teacher,student,path,date);
                            Refresh40(reason.Length==0?"师约已立，已记入双方军籍。":reason);
                        }),Book.SkillNames40[path]);
                }
            });
        }
        private void BondEntry40(MentorBond40 b,bool teacher)
        {
            Row40((teacher?"师父 ":"弟子 ")+(teacher?b.Teacher:b.Student).Name,Book.Paths40[b.Path]+" · 同战 "+b.Shared+" 场 · 受教斩敌 "+b.Kills+" 人",
                ()=>BondPage40(b),b.Status);
        }
        private void BondPage40(MentorBond40 b)
        {
            var p=b.Student;var t=b.Teacher;
            Page40("师徒战历",p.Name+" 师从 "+t.Name+" · "+b.Began+" · "+Book.Paths40[b.Path],delegate{
                Row40("师父 "+t.Name,t.Number+" · "+t.Unit+" · "+Book.ComradeStatus(t),()=>Visit40(t),"军籍");
                Row40("弟子 "+p.Name,p.Number+" · "+p.Unit+" · "+Book.ComradeStatus(p),()=>Visit40(p),"军籍");
                Row40(b.Status,"受教 "+b.Practice+" / 15 战 · 斩敌 "+b.Kills+" / 20 人",RulesMentor40,"章程");
                Row40("师徒同战",b.Shared+" 场 · 师父斩敌 "+b.TeacherKills+" 人 · 弟子单场最高 "+b.Peak+" 人",
                    ()=>MentorReports40(b),b.Combined?"师徒合璧":"查军报");
                Row40("破将战功","受教期间击败敌将 "+b.Officer+" 次",null,b.Surpassed?"青出于蓝":"");
                Row40(Book.SkillNames40[b.Path],Book.Lessons40[b.Path],null,b.Special+" / "+Book.Required40[b.Path]);
                if(b.Closed>=0 || Book.IsMartyr(p))return;
                if(Book.IsMartyr(t))
                {
                    Row40("承志","独自出阵 "+(b.Practice-b.Shared)+" 场 · 承师遗志继续修习");
                    string enemy=b.Foe;
                    Row40("为师雪恨",enemy.Length==0?"未记致命敌将，不以敌军兵种代认":"军籍所记敌将 · "+enemy,null,b.Avenged?"已雪恨":"");
                }
                if(b.Level<3)
                    Row40("解除师约","原师约留档，受教进度与加成不再生效",()=>Confirm40("解除师约",
                        p.Name+" 离开师门，原战历保留。另拜新师需重新修习。",()=>Refresh40(book.DismissMentor40(b,date)?"师约已解。":"师约已变更。")));
            });
        }
        private void MentorReports40(MentorBond40 b)
        {
            Page40("师门军报",b.Teacher.Name+" 与 "+b.Student.Name+" · 点战场阅读军报，含承志后独自出阵的战功。",delegate{
                int count=0;
                for(int i=(b.Closed<0?book.Reports.Count:b.Closed)-1;i>=b.Start;i--)
                {
                    var r=book.Reports[i];
                    var pupil=r.Rows.FirstOrDefault(x=>x.No==b.Student.No && x.Fought);
                    if(pupil==null)continue;
                    var teacher=r.Rows.FirstOrDefault(x=>x.No==b.Teacher.No && x.Fought);
                    if(teacher==null && (b.Lost<0 || i+1<=b.Lost))continue;
                    var heading=new ReportHeading(r);
                    var tally=teacher==null?"承志":"师斩 "+teacher.TotalKills;
                    Row40(heading.ShortFight,r.Date+" · "+tally+" · 徒斩 "+pupil.TotalKills,delegate{
                        Leave40();
                        if(HaveCard)FollowReport(r);else OpenReport(r);
                        FocusListedMember(b.Student);ShowBrief();
                    },heading.Result);
                    count++;
                }
                if(count==0)Row40("尚未同战","立下师约后，两人实际参战的军报会记在这里");
            });
        }
        private void SchoolTree40(Person p)
        {
            Page40(book.School40(p)+" · 谱系","按辈分列出各代师承，点姓名查阅军籍。",delegate{
                var line=new Queue<KeyValuePair<Person,int>>();
                line.Enqueue(new KeyValuePair<Person,int>(book.Root40(p),1));
                while(line.Count!=0)
                {
                    var entry=line.Dequeue();var member=entry.Key;
                    var link=book.Study40(member);
                    string detail=link==null?"开山":link.Teacher.Name+"门下 · "+Book.Paths40[link.Path]+" · "+link.Status;
                    Row40(member.Name,detail+" · "+Book.ComradeStatus(member),()=>Visit40(member),"第"+entry.Value+"代");
                    foreach(var x in book.Pupils40(member).Where(b=>b.Closed<0))
                        line.Enqueue(new KeyValuePair<Person,int>(x.Student,entry.Value+1));
                }
            });
        }
    }
}
