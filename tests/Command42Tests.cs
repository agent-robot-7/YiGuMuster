using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckNewMembers42(Book b,int count)
    {
        int n=b.All.Count;
        for(int i=1;i<=count;i++)
        {
            var p=BindingSoldier(n+i);p.Name="补"+p.No;p.Exit="";p.LeftDay=-1;b.Register(p);
        }
        Check(b.EnlistCorps(b.Corps[0],"补员",b.All.Skip(n))==null,"additional unposted command members");
    }
    internal static void CheckCommand42()
    {
        Func<bool> undo,retry;
        var b=Soldiers40(101);var u=b.Corps[0];var p=b.All[100];
        var view=b.Preview42(u);
        var initial=CommandArchive40(b);
        Check(view.Seats.Count==101 && view.Posts.Count==33 && !view.Posts.ContainsKey(400) &&
            b.Group40(view,400).Single()==p && !b.Commands40.Any() && b.All.All(x=>x.History.Count==1),
            "all available posts visible on open, one member left in the last file");
        foreach(int key in new[]{0,1,2,3})
            Check(b.All.All(x=>b.CanAppoint42(view,key,x)==null),"all ordinary members eligible before first appointment");
        Check(initial.SequenceEqual(CommandArchive40(b)),"eligibility is read-only");
        b.Appoint42(view,0,p,0,"初一",out undo);
        var c=b.Commands40[u];
        Check(undo!=null && c.Posts[0].Chief==p.No && c.Holds(0,p.No) && c.Seats.Count==101 &&
            b.Group40(c,400).Single()!=p && p.History.Count(x=>x.Contains("编伍"))==1,
            "appoint before automatic formation without a temporary posting in the history");
        b.Appoint42(view,1,p,0,"初一",out retry);
        Check(retry==null && undo() && !undo() && !b.Commands40.Any() && initial.SequenceEqual(CommandArchive40(b)),
            "no duplicate submission and complete first appointment undo");
        b.Appoint42(view,0,p,0,"旧行",out retry);Check(retry==null,"old view cannot be replayed after undo");
        b.Appoint42(b.Preview42(u),3,p,0,"初二",out undo);
        c=b.Commands40[u];
        int file=Command40.Key(c.Seats[p.No].Slot,0);
        b.Appoint42(b.Preview42(u),file,p,0,"初二",out retry);
        Check(!undo() && retry!=null && c.Posts[file].Chief==p.No && c.Posts[3].Chief==p.No,
            "simultaneous local ranks and invalidate earlier undo");
        Check(b.CanAppoint42(b.Preview42(u),0,p)!=null &&
            b.CanMove42(b.Preview42(u),p,0,b.All[0])!=null,"do not break an existing command");
        var before=CommandArchive40(b);
        b.Appoint42(b.Preview42(u),file,null,p.No,"初二",out undo);
        Check(c.Posts[file].Chief==0 && undo()!=false && before.SequenceEqual(CommandArchive40(b)),
            "dismiss and undo exact prior posts");
        var last=b.Group40(c,400).Single();
        var member=b.Group40(c,0).First();
        view=b.Preview42(u);
        Check(b.CanMove42(view,last,0,null)!=null && b.CanMove42(view,last,0,member)==null,
            "full file requires a named swap with lone final member");
        b.Move42(view,last,0,member,"初三",out undo);
        Check(undo!=null && c.Holds(0,last.No) && c.Holds(400,member.No) &&
            member.History.Last().Contains("调入") && last.History.Last().Contains("调入") && undo() &&
            before.SequenceEqual(CommandArchive40(b)),"swap and restore both members");
        var first=b.All[0];
        view=b.Preview42(u);view.Seats[first.No].Slot=120;
        b.Appoint42(view,0,first,0,"错误",out retry);
        Check(retry==null && before.SequenceEqual(CommandArchive40(b)),"tampered view cannot be posted");
        view=b.Preview42(u);first.Wounded=true;b.Move42(view,last,0,first,"错误",out retry);
        Check(retry==null && before.SequenceEqual(CommandArchive40(b)),"health changed after opening");
        first.Wounded=false;view=b.Preview42(u);
        b.Appoint42(view,0,first,5,"错误",out retry);
        Check(retry==null && before.SequenceEqual(CommandArchive40(b)),"expected chief must match");
        b.Lock40=true;
        b.Move42(view,last,0,first,"错误",out retry);
        Check(retry==null && before.SequenceEqual(CommandArchive40(b)),"frozen office");
        b.Lock40=false;
        b.Appoint42(b.Preview42(u),0,first,0,"初三",out undo);
        first.Note("初四","另有记载");
        Check(!undo() && first.History.Last().Contains("另有记载"),"undo never deletes later notes");

        b=Soldiers40(11);u=b.Corps[0];b.Arrange40(u,b.Pending40(u),"旧制");
        c=b.Commands40[u];b.Appoint40(c,0,b.All[0],0,"旧制");
        b.Appoint40(c,20,b.All[5],0,"旧制");b.Appoint40(c,1,b.All[1],0,"旧制");
        var previous=CommandArchive40(b);
        RestoreCommand40(b,previous);
        Check(previous.SequenceEqual(CommandArchive40(b)),"4.1 layout reads and writes unchanged");
        c=b.Commands40[u];
        foreach(int no in new[]{3,4,7,8})
        {
            b.Move42(b.Preview42(u),b.All[no-1],40,null,"移入",out undo);
            Check(undo!=null && c.Holds(40,no) && c.Posts[0].Chief==1 && c.Posts[1].Chief==2 &&
                c.Posts[20].Chief==6 && c.Posts.ContainsKey(40)==(no==8),"fill tail without changing other chiefs");
            var copy=ViaSave(b);
            Check(!copy.Lock40 && CommandArchive40(b).SequenceEqual(CommandArchive40(copy)),
                "eleven members can load after positions twelve through fifteen");
        }
        Check(c.BySlot[14]==8 && c.Posts[40].Chief==0,"first promotion only on full third file");
        b.Appoint42(b.Preview42(u),40,b.All[10],0,"任职",out undo);
        CheckNewMembers42(b,4);
        var plan=b.Plan41(u);
        Check(plan.Open==0 && plan.Pending==4,"fill lower holes without inventing vacancies");
        b.ApplyPlan41(plan,"新兵");
        Check(c.Seats.Count==15 && c.BySlot[14]==8 && c.Posts[40].Chief==11 && c.Posts.Count==4,
            "recruitment preserves prior numbers and offices");

        b=Soldiers40(6);u=b.Corps[0];
        foreach(var person in b.All.Take(4))
        {
            b.Move42(b.Preview42(u),person,20,null,"整伍",out undo);
            Check(undo!=null && !b.Commands40[u].Posts.ContainsKey(1),"slot ten alone cannot open a squad");
        }
        c=b.Commands40[u];
        Check(c.Posts.ContainsKey(0) && c.Posts.ContainsKey(20) && c.BySlot.ContainsKey(9) &&
            !ViaSave(b).Lock40,"two historical files but fewer than ten men");
        CheckNewMembers42(b,4);plan=b.Plan41(u);
        Check(plan.Open==3 && b.Preview42(u).Posts.ContainsKey(1),"a squad becomes full when a lower hole is filled");
        b.ApplyPlan41(plan,"全员");
        Check(c.Posts.Count==3 && plan.Nominations.All(x=>x.Value.No==c.Posts[x.Key].Chief),
            "automatic plan matches actual strength and exact nominations");

        var corrupt=CommandArchive40(b);
        // Header plus camp index/count, first term and number, then first slot.
        Array.Copy(BitConverter.GetBytes(10),0,corrupt,32,4);
        bool refused=false;
        try{RestoreCommand40(b,corrupt);}catch(InvalidDataException){refused=true;}
        Check(refused,"seat beyond the rounded last file remains invalid");
        CheckCommandSave42();
        CheckOptionalGenerals42();
    }
}
