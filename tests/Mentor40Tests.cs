using System;
using System.IO;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static WarReport LessonReport40(Book b,Person t,Person s,int kills,bool paired=true,string officer="")
    {
        int day=50+b.Reports.Count;
        var r=new WarReport{Day=day,Date="建安七年九月"+day,Title="虎牢 · 守城战 · 胜利",Own=true};
        if(paired)r.Rows.Add(new WarRow{No=t.No,Fought=true,Kills=1,Unit=t.Unit});
        r.Rows.Add(new WarRow{No=s.No,Fought=true,Kills=kills,Unit=s.Unit,
            Officers=officer==""?new string[0]:new[]{officer}});
        b.Reports.Add(r);
        b.SettleMentor40(r);
        return r;
    }
    internal static void CheckMentor40()
    {
        CheckMentorHall40();
        var book=new Book(440);
        var kind=new UnitKind{Id="tk_new_army_7",Label="弓骑兵"};
        book.Reconcile(Stock(kind,6));
        var t=book.All[0];var p=book.All[1];var alt=book.All[2];var q=book.All[3];
        Check(book.Tutor40(t)=="" && book.MentorBonus40(t)==0,"old soldier has no inferred mentor");
        var early=LessonReport40(book,t,p,30);
        Check(book.Apprentice40(t,t,1,"甲")!="","no self tuition");
        t.Wounded=true;
        Check(book.Apprentice40(t,p,1,"甲")!="","wounded teacher");
        t.Wounded=false;
        Check(book.Apprentice40(t,p,5,"甲")=="" && book.IsPupil40(p,t) && !book.IsPupil40(t,p),"new apprentice");
        Check(book.Apprentice40(alt,p,3,"甲")!="" && book.Apprentice40(t,q,1,"甲")!="","one master and capacity");
        Check(book.Apprentice40(p,t,3,"甲")!="","no training loops");
        Check(book.RenameSchool40(p,"飞羽门","甲") && book.School40(t)=="飞羽门" &&
            !book.RenameSchool40(t,"<错误>","甲"),"one safe school name");
        var b=book.Study40(p);
        book.SettleMentor40(early);
        LessonReport40(book,t,p,10,false);
        var escort=new WarReport{Day=52,Own=true};
        escort.Rows.Add(new WarRow{No=t.No});escort.Rows.Add(new WarRow{No=p.No,Fought=true,Kills=10});
        book.Reports.Add(escort);book.SettleMentor40(escort);
        Check(b.Practice==0 && b.Kills==0,"past reports, solo appearances and escorts excluded");
        for(int i=0;i<15;i++)
        {
            var r=LessonReport40(book,t,p,i==0?3:1,true,i==1?"吕布":"");
            book.SettleMentor40(r);
            Check(b.Practice==i+1 && b.Shared==b.Practice && book.MentorBonus40(p)==(i>=7?2:i>=2?1:0),"each joint report once");
        }
        Check(b.Level==2 && b.Kills==17 && b.Surpassed && b.Special==1 && b.Officer==1 && b.TeacherKills==15,
            "skill and duel victories independent of graduation");
        LessonReport40(book,t,p,3);
        Check(b.Level==3 && book.MentorBonus40(p)==3 && !book.DismissMentor40(b,"丙") && book.Teaching40(t)==0,
            "graduate remains a disciple without occupying a place");
        Check(book.Apprentice40(p,q,0,"丁")=="" && book.Root40(q)==t && book.School40(q)=="飞羽门","second generation lineage");
        for(int i=0;i<15;i++)LessonReport40(book,p,q,2);
        Check(book.Study40(q).Special==3 && book.Study40(q).Level==3,"archer practice by troop category");
        Check(book.Apprentice40(alt,book.All[4],1,"丁")=="" && book.DismissMentor40(book.Study40(book.All[4]),"戊") &&
            book.Apprentice40(t,book.All[4],3,"己")=="" && !book.IsPupil40(book.All[4],alt),"dissolve then sign again");
        var orphan=book.All[4];
        t.Exit="阵亡";t.LeftDay=50+book.Reports.Count;
        LastBlow.Write(t,"庚","武将 马超");
        LessonReport40(book,t,orphan,1,true,"马超");
        var oath=book.Study40(orphan);
        Check(!oath.Avenged && oath.Lost>0 && oath.Shared==1 && oath.Status=="承志","death battle not revenge");
        LessonReport40(book,t,orphan,1,false,"马超之弟");
        Check(oath.Practice==2 && oath.Shared==1 && !oath.Avenged,"carry on alone and match full officer name");
        LessonReport40(book,t,orphan,1,false,"马超");
        Check(oath.Avenged && oath.Level==1 && oath.Special==1,"revenge after teacher's death");
        orphan.Exit=Commission.Granted;
        Career.First(orphan,"辛",false,1,false,false,true,true);
        Check(book.IsPupil40(orphan,t) && book.MentorBonus40(orphan)==0,"companion keeps lineage but no regular bonus");
        byte[] bytes;
        using(var buffer=new MemoryStream())
        using(var w=new BinaryWriter(buffer)){book.WriteMentor40(w);w.Flush();bytes=buffer.ToArray();}
        var loaded=new Book(book.Seed);
        loaded.All.AddRange(book.All);loaded.Reports.AddRange(book.Reports);
        using(var r=new BinaryReader(new MemoryStream(bytes)))loaded.ReadMentor40(r);
        loaded.SettleMentor40(loaded.Reports.Last());
        Check(loaded.Study40(orphan).Avenged && loaded.Study40(orphan).Practice==3 && loaded.School40(q)=="飞羽门" &&
            loaded.Record40(orphan).Count()==2,"all links, progress and cursor restored");
        var prior=loaded.Study40(orphan);
        bool refused=false;
        try{using(var r=new BinaryReader(new MemoryStream(bytes,0,bytes.Length-1)))loaded.ReadMentor40(r);}
        catch(InvalidDataException){refused=true;}
        Check(refused && loaded.Study40(orphan)==prior,"truncated mentor block leaves current relationships untouched");
    }
    private static void CheckMentorHall40()
    {
        var book=new Book(441);
        book.Reconcile(Stock(new UnitKind{Id="tk_new_army_7",Label="弓骑兵"},18));
        var t=book.All[0];var s=book.All[11];
        var hurt=book.All[3];hurt.Wounded=true;
        var vm=new RosterVM(book,50,"建安六年","陈昭",ignored=>{},(k,n)=>"");
        vm.SearchText="#"+s.Number;
        vm.ExecuteDossierMentor();
        Check(vm.HallBrowse && vm.HallSubject==s.Name && !vm.PickOpen,"open the current pupil's record directly");
        vm.HallRows.Single(x=>x.Title=="择师").ExecuteChoose();
        Check(vm.PickOpen && vm.PickNext && !vm.PickCanAccept,"mentor picker paginates, no teacher preselected");
        vm.PickSearch=s.Number;
        Check(vm.PickRows.Count==0,"cannot choose oneself as teacher");
        vm.PickSearch=hurt.Number;
        Check(vm.PickRows.Count==0,"injured teacher is not offered");
        vm.PickSearch=t.Number;
        vm.PickRows.Single().ExecuteChoose();
        Check(vm.PickOpen && !book.IsPupil40(s,t),"pick teacher before selecting a discipline");
        vm.ExecutePickAccept();
        Check(!vm.PickOpen && vm.HallTitle=="选择研习方向" && vm.HallRows.Count==7,"teacher picker enters seven disciplines");
        vm.HallRows.Single(x=>x.Title=="骑战").ExecuteChoose();
        Check(vm.HallAsk && !book.IsPupil40(s,t),"preview before signing");
        vm.ExecuteHallBack();
        Check(!book.IsPupil40(s,t),"cancel apprenticeship");
        vm.HallRows.Single(x=>x.Title=="骑战").ExecuteChoose();
        vm.ExecuteHallYes();
        Check(book.IsPupil40(s,t) && vm.HallTutor.Contains(t.Name),"confirmation refreshes identity");
        vm.ExecuteHallBack();
        Check(vm.HallBrowse && vm.HallRows.Any(x=>x.Title.StartsWith("师父 ")),"return from discipline to the updated pupil record");
        vm.HallRows.Single(x=>x.Title=="师门题名").ExecuteChoose();
        vm.HallAnswer="飞熊门";vm.ExecuteHallYes();
        Check(book.School40(t)=="飞熊门","school naming from the pupil's record");
        vm.HallRows.Single(x=>x.Title=="师门谱系").ExecuteChoose();
        Check(vm.HallRows.Count==2 && vm.HallRows[1].Title==s.Name,"lineage order");
        vm.ExecuteHallClose();
        for(int i=0;i<3;i++)LessonReport40(book,t,s,9);
        Check(book.Study40(s).Combined && book.Study40(s).Special==3,"combined and cavalry achievements");
        Check(vm.ShowCard && vm.Card.Person==s,"return to the same pupil after naming the school");
        vm.ExecuteDossierMentor();
        vm.HallRows.Single(x=>x.Title.StartsWith("师父 ")).ExecuteChoose();
        vm.HallRows.Single(x=>x.Title=="师徒同战").ExecuteChoose();
        Check(vm.HallRows.Count==3,"personal school report list");
        vm.HallRows[0].ExecuteChoose();
        Check(!vm.HallOpen && vm.Brief && vm.Card.Person==s && vm.CanReturnFromReport,
            "school report opens exact pupil in battle with return route");
        vm.ExecuteReturnFromReport();
        Check(vm.ShowCard && vm.Card.Person==s,"back from school report to pupil");
        vm.OnFinalize();
    }
}
