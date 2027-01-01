using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Person
    {
        internal string ColumnId="", ColumnName="", ColumnLeader="";
        internal string CaptorId="", CaptorName="";
        internal bool Detached {get{return Exit.Length==0 && ColumnId.Length!=0;}}
        internal void ClearColumn(){ColumnId=ColumnName=ColumnLeader="";}

        // Keep the v5 record width. A reserved namespace in the three location
        // strings survives an older reader, without adding a saveable game type.
        // In 3.0 it is decoded before registration, never added to Posts.
        private const string FieldPrefix="~ygm3:field/";
        private const string HeldPrefix="~ygm3:held/";
        internal void WritePosting(BinaryWriter w)
        {
            if(ColumnId.Length!=0)
            {
                if(!Detached || Post.Length!=0 || ColumnLeader.Length==0 || ColumnName.Length==0 || DueHour!=0)
                    throw new InvalidDataException("Ambiguous detachment");
                w.Write(FieldPrefix+ColumnId); w.Write(ColumnName); w.Write(ColumnLeader);
            }
            else if(Exit=="被俘" && CaptorId.Length!=0)
            {
                w.Write("");w.Write(CaptorName);w.Write(HeldPrefix+CaptorId);
            }
            else {w.Write(Post);w.Write(PostName);w.Write(PostOwner);}
        }
        internal void ReadPosting()
        {
            if(Post.StartsWith(FieldPrefix,StringComparison.Ordinal))
            {
                ColumnId=Post.Substring(FieldPrefix.Length);
                ColumnName=PostName;ColumnLeader=PostOwner;
                if(!Detached || ColumnName.Length==0 || ColumnLeader.Length==0)
                    throw new InvalidDataException("Invalid detachment");
                Post=PostName=PostOwner="";
            }
            else if(Exit=="被俘" && Post.Length==0 && PostOwner.StartsWith(HeldPrefix,StringComparison.Ordinal))
            {
                CaptorId=PostOwner.Substring(HeldPrefix.Length);
                CaptorName=PostName;PostOwner=PostName="";
            }
        }
    }

    internal sealed partial class Book
    {
        internal readonly Dictionary<string,List<Person>> Columns=new Dictionary<string,List<Person>>();
        private List<Person> Column(string id)
        {
            List<Person> list;
            if(!Columns.TryGetValue(id,out list))Columns.Add(id,list=new List<Person>());
            return list;
        }
        internal void EndColumnService(Person p)
        {
            List<Person> list;
            if(Columns.TryGetValue(p.ColumnId,out list))
            {
                list.Remove(p);
                if(list.Count==0)Columns.Remove(p.ColumnId);
            }
            p.ClearColumn();
        }
        private void LoseContact(Person p,Roll now,string why)
        {
            p.Note(now.Date,"离队 · "+p.ColumnName+" · "+why);
            EndColumnService(p);
            p.Exit="离队";p.LeftDay=now.Day;p.Wounded=false;p.Squad=false;
        }
        internal void EndColumn(string id,Roll now,string why)
        {
            List<Person> list;
            if(Columns.TryGetValue(id,out list))
                foreach(var p in list.ToArray())LoseContact(p,now,why);
        }
        internal void ColumnCaptured(Person p,int day,string date,string captorId,string captorName)
        {
            if(!p.Detached || String.IsNullOrEmpty(captorId))return;
            p.Note(date,"被俘 · "+p.ColumnName+" · "+captorName);
            EndColumnService(p);
            p.Exit="被俘";p.LeftDay=day;p.Wounded=false;p.Squad=false;
            p.CaptorId=captorId;p.CaptorName=captorName??"";
            TrackPrisoner(p);
        }
        internal readonly Dictionary<string,List<Person>> Held=new Dictionary<string,List<Person>>();
        internal void TrackPrisoner(Person p)
        {
            List<Person> list;
            if(!Held.TryGetValue(p.CaptorId,out list))Held.Add(p.CaptorId,list=new List<Person>());
            list.Add(p);
        }
        internal void CheckPrisoners(string id,Roll stock,Roll now,string escapedKind=null)
        {
            List<Person> held;
            if(!Held.TryGetValue(id,out held))return;
            foreach(var bucket in held.GroupBy(p=>p.Kind))
            {
                Group g;
                int count=stock!=null && stock.Groups.TryGetValue(bucket.Key,out g)?g.Count:0;
                foreach(var p in bucket.Skip(count))
                {
                    bool escape=p.Kind==escapedKind;
                    if(escape)escapedKind=null; // A native escape callback accounts for one departure.
                    p.Note(now.Date,escape?"脱俘 · 逃离"+p.CaptorName+"，尚未归队":"离队 · 不在"+p.CaptorName+"俘虏名下，去向未明");
                    p.Exit="离队";p.CaptorName=p.CaptorId="";
                }
            }
            held.RemoveAll(p=>p.CaptorId.Length==0);
            if(held.Count==0)Held.Remove(id);
        }

        // Never fill an AI roster from scratch. Its size bounds the known
        // soldiers, but all positive differences belong to untracked troops.
        internal void CheckColumn(string id,string owner,Roll stock,Roll now)
        {
            List<Person> list;
            if(stock==null || !Columns.TryGetValue(id,out list))return;
            foreach(var p in list.ToArray())
                if(p.ColumnLeader!=owner)LoseContact(p,now,"原部队已改编，去向未明");
            foreach(var bucket in list.GroupBy(p=>p.Kind))
            {
                int healthy=Number(stock,bucket.Key,false),hurt=Number(stock,bucket.Key,true);
                var overflow=new List<Person>();
                foreach(var p in bucket.OrderBy(p=>p.No))
                {
                    if(p.Wounded && hurt>0)hurt--;
                    else if(!p.Wounded && healthy>0)healthy--;
                    else overflow.Add(p);
                }
                foreach(var p in overflow)
                {
                    if(healthy+hurt<=0){LoseContact(p,now,"编制变动，去向未明");continue;}
                    p.Wounded=hurt>0;
                    if(p.Wounded)hurt--;else healthy--;
                    p.Note(now.Date,(p.Wounded?"分队负伤":"分队伤愈")+" · "+p.ColumnName);
                }
            }
        }
        // Promote only the part of a confirmed native upgrade which cannot
        // be accounted for by unnamed soldiers. Never infer from headcount alone.
        internal void ColumnUpgrade(string id,string owner,string from,UnitKind to,int oldCount,int healthy,int moved,string date,UpgradeTree55 tree=null)
        {
            List<Person> list;
            if(!Columns.TryGetValue(id,out list)||moved<=0||healthy<moved||oldCount<healthy||from==to.Id)return;
            var pool=list.Where(p=>p.Kind==from && p.ColumnLeader==owner).OrderBy(p=>p.No).ToList();
            if(pool.Count>oldCount)return;
            foreach(var p in pool.Where(p=>p.Wounded).Skip(oldCount-healthy).ToArray())
            {
                p.Wounded=false;
                p.Note(date,"分队伤愈 · "+p.ColumnName);
            }
            int tracked=Math.Max(0,Math.Min(healthy,pool.Count(p=>!p.Wounded))-(healthy-moved));
            if(tracked==0)return;
            var eligible=pool.Where(p=>!p.Wounded).ToList();
            var plan=new Promotion55(tree??new UpgradeTree55(),OfficerLines55(eligible));
            var moves=new[]{new Promotion{From=from,To=to.Id,Count=tracked}};
            foreach(var p in plan.Split(eligible,moves)[to.Id])
            {
                p.Note(date,"晋升 · "+p.Unit+" → "+to.Label+" · "+p.ColumnName);
                p.Kind=to.Id;p.Unit=to.Label;
            }
        }
    }
}
