using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Book Soldiers40(int count)
    {
        var book=new Book(4091);
        for(int i=1;i<=count;i++)
        {
            var p=BindingSoldier(i);
            p.Name="徐"+i;p.Exit="";p.LeftDay=-1;
            book.Register(p);
        }
        Check(book.CreateCorps("白马营","昨日",book.All)==null,"command camp");
        return book;
    }
    private static byte[] CommandArchive40(Book b)
    {
        using(var ms=new MemoryStream())
        using(var w=new BinaryWriter(ms)){b.WriteCommand40(w);w.Flush();return ms.ToArray();}
    }
    private static void RestoreCommand40(Book b,byte[] bytes)
    {
        using(var ms=new MemoryStream(bytes))
        using(var reader=new BinaryReader(ms))b.ReadCommand40(reader);
    }
    private static void CommandClick40(RosterVM vm,string text)
    {
        var row=vm.HallRows.FirstOrDefault(x=>x.Title==text);
        Check(row!=null,"missing command row "+text+" on "+vm.HallTitle+": "+vm.HallHint);
        row.ExecuteChoose();
    }
    internal static void CheckCommand40()
    {
        var b=Soldiers40(102);var u=b.Corps[0];
        var a=b.All[0];var second=b.All[1];var third=b.All[2];
        a.CustomTitle="白马先锋";second.CombatCount=25;
        Check(b.PupilLimit40(a)==1 && b.Duty40(a)=="" && b.CommandBonus40(a)==0,"old unorganized corps");
        b.Arrange40(u,b.Pending40(u),"今晨");
        var c=b.Commands40[u];
        Check(c.Posts.Count==33 && c.Seats.Count==102 && b.Group40(c,400).Count()==2 && !c.Posts.ContainsKey(400),
            "20 files, ten squads, two platoons, one company and two unfilled seats");
        Check(b.Nominations40(c).First().Value==second,"health and experience recommendation");
        b.Appoint40(c,0,b.All[5],0,"今日");
        Check(c.Posts[0].Chief==0,"another file cannot hold office");
        var old=b.Nominations40(c);
        b.Appoint40(c,0,a,0,"今日");
        b.FillPosts40(c,old,"今日");
        Check(c.Posts.Values.Count(x=>x.Chief!=0)==1 && b.PupilLimit40(a)==2 && b.Duty40(a)=="伍长" &&
            b.CommandBonus40(second)==1 && b.CommandBonus40(a)==0 && b.CommandBonus40(b.All[5])==0,
            "stale nominations rejected and bonuses local to subordinates");
        b.Appoint40(c,1,a,0,"今日");
        Check(b.PupilLimit40(a)==3 && b.Duty40(a)=="什长" && b.CommandBonus40(second)==2,"highest rank only");
        b.Appoint40(c,2,a,0,"今日");
        Check(b.PupilLimit40(a)==5 && b.Duty40(a)=="屯长" && b.CommandBonus40(b.All[49])==3 &&
            b.CommandBonus40(b.All[50])==0,"platoon boundary");
        b.Appoint40(c,3,a,0,"今日");
        Check(b.PupilLimit40(a)==5 && b.Duty40(a)=="队率" && b.CommandBonus40(b.All[99])==3 &&
            b.CommandBonus40(b.All[100])==0 && a.CustomTitle=="白马先锋","captain and personal title coexist");
        second.Post="fort";second.PostName="许昌";
        Check(b.CommandBonus40(second)==0,"no cross-garrison bonus");
        a.Wounded=true;b.AuditCommand40("次日");
        Check(b.Duty40(a)=="队率" && b.Duty40(third)=="代队率" && b.PupilLimit40(third)==5 &&
            b.CommandBonus40(b.All[3])==3 && b.CommandBonus40(a)==0,"acting leader from same party");
        int lines=third.History.Count;b.AuditCommand40("又一日");
        Check(third.History.Count==lines,"do not repeat acting notices");
        byte[] saved=CommandArchive40(b);RestoreCommand40(b,saved);
        c=b.Commands40[u];
        Check(b.Duty40(third)=="代队率" && c.Posts[3].Acting==third.No && CommandArchive40(b).SequenceEqual(saved),
            "deterministic command round trip");
        second.Post="";second.PostName="";
        a.Wounded=false;b.AuditCommand40("伤愈");
        Check(b.Duty40(third)=="" && third.History.Last().Contains("交还军职"),"office returns on recovery");
        Check(b.NameCorps(u,"白马亲卫")==null && b.Duty40(a)=="队率","camp rename leaves appointments intact");
        for(int i=0;i<30;i++)
        {
            var report=new WarReport{Own=true,Day=i+1,Date="今日",Title="野战进攻"};
            report.Rows.Add(new WarRow{No=a.No,Fought=true,Kills=5,CommandSource40="main"});
            report.Rows.Add(new WarRow{No=second.No,Fought=true,Kills=3,CommandSource40="main"});
            report.Rows.Add(new WarRow{No=third.No,Fought=true,Kills=50,CommandSource40="c/different"});
            report.Rows.Add(new WarRow{No=b.All[100].No,Fought=true,Kills=12,CommandSource40="main"});
            b.Reports.Add(report);b.SettleCommand40(report);b.SettleCommand40(report);
        }
        var score=b.CommandScores40[a.No];
        Check(score.Battles==30 && score.Safe==30 && score.Front==30 && score.Kills==90 && score.Loss==0,
            "one credit per battle, excludes self, other party and other company");
        Check(new[]{"将才初显","爱兵如子","以身作则","一军之胆"}.All(x=>a.History.Count(h=>h.Contains(x))==1),
            "command honors granted exactly once");
        saved=CommandArchive40(b);RestoreCommand40(b,saved);b.SettleCommand40(b.Reports.Last());
        Check(b.CommandScores40[a.No].Kills==90,"persist last credited battle");
        c=b.Commands40[u];
        foreach(var data in new[]{saved.Take(saved.Length-2).ToArray(),(byte[])saved.Clone()})
        {
            data[data.Length-1]^=1;
            bool rejected=false;
            try{RestoreCommand40(b,data);}catch(InvalidDataException){rejected=true;}
            Check(rejected && b.Commands40[u]==c && b.CommandScores40[a.No].Battles==30,"atomic command load on damage");
        }
        Check(b.LeaveCorps(u,"今晨",new[]{a})==null && b.EnlistCorps(u,"今夕",new[]{a})==null,"same-day new term");
        b.AuditCommand40("今夕");
        Check(!c.Seats.ContainsKey(a.No) && c.Posts[3].Former==a.No && b.Duty40(a)=="" && b.CommandBonus40(second)==0,
            "no inheritance by rejoining");
        b.Arrange40(u,b.Pending40(u),"今夕");
        Check(c.Seats[a.No].Slot==0 && c.Seats[second.No].Slot==1 && c.Posts[3].Chief==0,"refill holes, retain unit numbers");
        b.Appoint40(c,3,second,0,"今夕");
        Check(second.History.Last().Contains("接替"+a.Name),"succession notice");
        second.Exit=Commission.Granted;
        b.AuditCommand40("今日");
        Check(b.PupilLimit40(second)==8 && b.Duty40(second)=="" && c.Posts[3].Chief==0 && !c.Seats.ContainsKey(second.No),
            "commission releases ordinary office");
        b.Appoint40(c,3,third,0,"今日");
        third.Exit="阵亡";
        var fatal=new WarReport{Day=33,Date="战后"};
        fatal.Rows.Add(new WarRow{No=third.No,Fought=true,Dead=true,CommandSource40="main"});
        fatal.Rows.Add(new WarRow{No=a.No,Fought=true,Kills=3,CommandSource40="main"});
        b.Reports.Add(fatal);b.SettleCommand40(fatal);
        Check(b.CommandScores40[third.No].Battles==1 && b.CommandScores40[third.No].Safe==0 &&
            c.Posts[3].Chief==0 && c.Posts[3].Former==third.No,"final battle, vacancy and no false safe battle");
        b.FillPosts40(c,b.Nominations40(c),"今日");
        Check(c.Posts.Values.All(x=>x.Chief>0),"confirm full slate of recommended successors");
        CheckCommandMenu40();
    }
    private static void CheckCommandMenu40()
    {
        var b=Soldiers40(10);var u=b.Corps[0];
        var vm=new RosterVM(b,36,"今日","主公",_=>{},(k,n)=>"");
        vm.PlanMarch=list=>new List<MarchPlan>{Plan31(list)};
        vm.ReadHour=()=>600;
        vm.ExecuteCorps();Command27(vm,"军职任免");
        Check(vm.DutyDesk && !vm.DutyIntro && vm.DutyCamp==u.Name && vm.DutyCanAuto &&
            b.Commands40.Count==0 && vm.DutyPosts.Count==5,
            "unorganized company opens immediately with two generals and three projected offices");
        vm.ExecuteDutyAuto();
        Check(vm.DutyPlan && b.Commands40.Count==0 && b.Pending40(u).Count==10,"command preview is read-only");
        vm.ExecuteDutyBack();
        Check(vm.DutyDesk && !vm.DutyPlan && b.Commands40.Count==0,"cancel formation");
        vm.ExecuteDutyAuto();vm.ExecuteDutyConfirm();PickSkill50(vm);
        Check(vm.DutyDesk && b.Commands40[u].Seats.Count==10 && b.Commands40[u].Posts.Values.Count(x=>x.Chief>0)==3,
            "command menu organizes and fills all three offices");
        vm.ExecuteDutyFiles();
        Check(vm.DutyFiles && vm.DutyPosts.Count==2 && vm.DutyPosts[0].Title=="第1伍","show both files");
        vm.DutyPosts[0].ExecuteChoose();vm.ExecuteDutySection();
        Check(vm.HallBrowse && !vm.DutyOpen && vm.HallTitle.Contains("第1伍"),"open the selected file roster");
        b.All[9].Squad=true;
        CommandClick40(vm,"加入自选队");vm.ExecuteHallYes();
        Check(b.All.Count(x=>x.Squad)==6 && b.All[9].Squad && b.All.Take(5).All(x=>x.Squad),"append only selected file");
        CommandClick40(vm,"整部调遣");
        Check(!vm.HallOpen && vm.MarchTargets && b.Marching.Count==0,"reuse dispatch preview before issuing");
        vm.MarchRows[0].ExecuteChoose();vm.ExecuteCommit();
        Check(b.Marching.Count==5 && b.All.Take(5).All(x=>x.OnMarch) && u.Last.Count==10,
            "file dispatch only changes order list, preserves camp service");
        vm.OnFinalize();
    }
}
