using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        internal void WriteMentor40(BinaryWriter w)
        {
            w.Write(1);w.Write(Seed);w.Write(settled40);
            w.Write(schools40.Count);
            foreach(var pair in schools40.OrderBy(x=>x.Key)){w.Write(pair.Key);w.Write(pair.Value);}
            w.Write(bonds40.Count);
            foreach(var b in bonds40)
            {
                w.Write(b.Teacher.No);w.Write(b.Student.No);w.Write(b.Path);w.Write(b.Start);
                w.Write(b.Shared);w.Write(b.Practice);w.Write(b.Kills);w.Write(b.TeacherKills);
                w.Write(b.Officer);w.Write(b.Special);w.Write(b.Peak);w.Write(b.Closed);w.Write(b.Lost);
                w.Write(b.Avenged);w.Write(b.Surpassed);w.Write(b.Combined);w.Write(b.Began);
            }
            w.Write("EndMentor40");
        }
        private Person MemberMentor40(BinaryReader r)
        {
            int no=r.ReadInt32();
            if(no<1 || no>All.Count || All[no-1].No!=no)throw new InvalidDataException("Mentor identity");
            return All[no-1];
        }
        private static bool ReadBondFlag40(BinaryReader r)
        {
            byte value=r.ReadByte();
            if(value>1)throw new InvalidDataException("Mentor flag");
            return value!=0;
        }
        internal void ReadMentor40(BinaryReader r)
        {
            try{ReadSchool40(r);}
            catch(EndOfStreamException ex){throw new InvalidDataException("Truncated mentor records",ex);}
            catch(IOException ex){throw new InvalidDataException("Unreadable mentor records",ex);}
            catch(FormatException ex){throw new InvalidDataException("Invalid mentor records",ex);}
            catch(ArgumentException ex){throw new InvalidDataException("Invalid mentor data",ex);}
        }
        private void ReadSchool40(BinaryReader r)
        {
            if(r.ReadInt32()!=1 || r.ReadInt32()!=Seed)throw new InvalidDataException("Wrong mentor index");
            int cursor=r.ReadInt32(),named=r.ReadInt32();
            if(cursor<0 || cursor>Reports.Count || named<0 || named>All.Count)throw new InvalidDataException("Mentor header");
            var schools=new Dictionary<int,string>();
            for(int i=0;i<named;i++)
            {
                int no=MemberMentor40(r).No;
                string label=r.ReadString();
                if(schools.ContainsKey(no)||!SchoolValid40(label))throw new InvalidDataException("Mentor school");
                schools.Add(no,label);
            }
            int n=r.ReadInt32();
            if(n<0 || n>1000000)throw new InvalidDataException("Mentor count");
            var bonds=new List<MentorBond40>();
            var teachers=new Dictionary<int,MentorBond40>();
            var students=new Dictionary<int,List<MentorBond40>>();
            var until=new Dictionary<int,int>();
            for(int i=0;i<n;i++)
            {
                var b=new MentorBond40{Teacher=MemberMentor40(r),Student=MemberMentor40(r),
                    Path=r.ReadInt32(),Start=r.ReadInt32(),Shared=r.ReadInt32(),Practice=r.ReadInt32(),
                    Kills=r.ReadInt32(),TeacherKills=r.ReadInt32(),Officer=r.ReadInt32(),Special=r.ReadInt32(),
                    Peak=r.ReadInt32(),Closed=r.ReadInt32(),Lost=r.ReadInt32(),Avenged=ReadBondFlag40(r),
                    Surpassed=ReadBondFlag40(r),Combined=ReadBondFlag40(r),Began=r.ReadString()};
                int prior;
                if(b.Student==b.Teacher || b.Path<0 || b.Path>=Paths40.Length ||
                    b.Start<0 || b.Start>Reports.Count || b.Began.Length>256 ||
                    (b.Closed!=-1 && (b.Closed<b.Start || b.Closed>Reports.Count || b.Level==3)) ||
                    (b.Lost!=-1 && (b.Lost<b.Start || b.Lost>cursor)) || (b.Avenged && b.Lost<0) ||
                    (until.TryGetValue(b.Student.No,out prior) && prior>b.Start) ||
                    b.Shared<0 || b.Practice<b.Shared || (b.Shared!=b.Practice && b.Lost<0) ||
                    b.Practice>Math.Max(0,(b.Closed<0?cursor:Math.Min(cursor,b.Closed))-b.Start) ||
                    b.Kills<0 || b.TeacherKills<0 || b.Officer<0 || b.Peak<0 || b.Peak>b.Kills ||
                    b.Special<0 || b.Special>Required40[b.Path] || b.Special>b.Practice)
                    throw new InvalidDataException("Invalid mentorship");
                until[b.Student.No]=b.Closed<0?Int32.MaxValue:b.Closed;
                IndexBond40(b,teachers,students);bonds.Add(b);
            }
            var verified=new HashSet<int>();
            foreach(int start in teachers.Keys)
            {
                if(verified.Contains(start))continue;
                var chain=new HashSet<int>();
                int current=start;
                MentorBond40 next;
                while(!verified.Contains(current) && teachers.TryGetValue(current,out next))
                {
                    if(!chain.Add(current))throw new InvalidDataException("Mentor cycle");
                    current=next.Teacher.No;
                }
                verified.UnionWith(chain);
            }
            if(r.ReadString()!="EndMentor40")throw new InvalidDataException("Mentor trailer");
            schools40=schools;bonds40=bonds;master40=teachers;pupils40=students;settled40=cursor;
        }
    }
}
