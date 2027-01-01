using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static RosterVM CareerDesk51(Book b)
    {return new RosterVM(b,75,"建安六年二月廿五","徐凤年",_=>{},(identity,no)=>"");}

    private static Book CareerCamp51(bool commander)
    {
        // No.1 still carries a remembered riding choice from 5.0.
        var b=TrainingBook50(100);var u=b.Corps.Single();var c=b.Commands40[u];
        b.Names.Remove(b.All[50].Name);b.All[50].Name="陆丰";b.Names.Add("陆丰");
        b.Basis50=(p,i)=>p.No==20?210:p.No==3 || p.No==51?190:p.No==6?170:90;
        const string when="建安六年正月初九";
        b.Appoint40(c,1,b.All[5],0,when);
        b.Appoint40(c,2,b.All[2],0,when);
        b.Appoint40(c,202,b.All[50],0,when);
        if(commander)b.Appoint40(c,3,b.All[19],0,when);
        b.ObservePosts50(when);
        Career51.Assign(b.At50(u,1),1,2);
        Career51.Assign(b.At50(u,2),2,Career51.Pack(3,1,-1));
        Career51.Assign(b.At50(u,202),2,Career51.Pack(0,0,-1));
        if(commander)Career51.Assign(b.At50(u,3),3,Career51.Pack(6,2,2));
        return b;
    }

    private static void CheckCareer51()
    {
        var b=CareerCamp51(true);var u=b.Corps[0];var c=b.Commands40[u];
        var file=b.All[0];var soldier=b.All[1];var section=b.All[5];var company=b.All[2];var chief=b.All[19];
        var general=b.At50(u,3);
        int accrued=0,orders=0;
        foreach(var size in new[]{1000,1001,2000,2001,3000,3001,-1})
        {
            var r=Joint50(b,x=>x.Field=new FieldRecord{Ours=400,Enemy=size<0?-1:size-400});
            int n=size<0?1:size<=1000?1:size<=2000?2:size<=3000?3:4;
            accrued+=n;orders+=3;
            Check(chief.Earned51(6)==accrued && chief.Earned51(17)==orders && chief.Earned51(13)==orders &&
                company.Earned51(3)==accrued && company.Earned51(9)==orders && company.Merit51.Sum()==accrued+orders &&
                section.Earned51(2)==accrued && section.Merit51.Sum()==accrued &&
                file.Merit51==null && soldier.Merit51==null,"all ranks use combined strength at "+size);
            var after=r.Commanders50.Single(x=>x.Id==general.Id);
            Check(after.Progress51.Contains("骑术 +"+n) && after.Progress51.Contains("工程 +3") &&
                after.Progress51.Contains("统御 +3") && after.Served51.Length==99 &&
                !after.Served51.Contains(chief.No),"exact progress and unit membership "+size);
            b.Audit40("当天");b.Audit40("明日");
            Check(chief.Earned51(6)==accrued && chief.Earned51(17)==orders,"no repeat credit "+size);
        }
        Check(b.At50(u,0).Spec==6 && b.At50(u,0).Points==0 && file.Training50.Gain[2]>0 &&
            soldier.Training50.Gain[2]>0 && soldier.Training50.Gain[6]==0 &&
            b.At50(u,1).Followers[1].Taught[2]==file.Training50.Gain[2],
            "old file specialty is dormant and file leaders train with the section");
        Check(soldier.Training50.Gain[2]*14+soldier.Training50.Credit[2]>
            b.All[7].Training50.Gain[2]*14+b.All[7].Training50.Credit[2],"file leader accelerates his own file");
        Joint50(b,x=>x.Rows[19].Fought=false);Joint50(b,x=>x.Rows[19].Inferred=true);
        Check(chief.Earned51(6)==accrued && chief.Earned51(13)==orders,"reserve and unverified presence earn nothing");
        Career51.Assign(general,3,Career51.Pack(1,0,1));
        Joint50(b);
        Check(chief.Earned51(6)==accrued && chief.Earned51(17)==orders && chief.Earned51(13)==orders &&
            chief.Earned51(1)==1 && chief.Earned51(16)==3 && chief.Earned51(15)==3,"change course without converting old gains");
        var gains=chief.Merit51.ToArray();
        b.Appoint40(c,3,null,chief.No,"初九");Joint50(b);
        Check(gains.SequenceEqual(chief.Merit51) && b.Highest51(general)==-1,"vacating freezes the officer record");
        b.Appoint40(c,3,chief,0,"初十");b.ObservePosts50("初十");
        b=ViaSave(b);u=b.Corps.Single();chief=b.All[19];general=b.At50(u,3);
        Check(!b.Lock40 && gains.SequenceEqual(chief.Merit51) && general.Spec==1 && general.Field51==0 &&
            general.Command51==1 && b.Served51(general,0).Count()==99 && b.Reports[0].Commanders50
                .Single(x=>x.Id==general.Id).Progress51.Contains("工程 +3"),"service history and choices survive serialization");
        b.Basis50=(p,i)=>p.No==20?(i==1?298:i==16?296:340):90;
        Joint50(b,x=>x.Field=new FieldRecord{Ours=1000,Enemy=2000});Joint50(b);
        Check(chief.Earned51(1)==2 && chief.Earned51(16)==4 && chief.Earned51(15)==3 &&
            b.Total50(chief,1)==300 && b.Total50(chief,16)==300 && b.Total50(chief,15)==340,
            "clamp growth at 300 without reducing higher template values");
        chief.Training50.Gain[1]=5;
        Check(chief.Additional51(1,150)==7 && chief.Additional51(16,150)==4,
            "commission includes both soldier training and officer gains");
        chief.Exit=Commission.Granted;
        Check(chief.Additional51(1,150)==0 && chief.Additional51(16,150)==0,"no duplicate commissioned growth");
        CareerStory51(null);
        Console.WriteLine("PASS 5.1 officer ranks, growth, evidence, recommendations, succession, lineage and command UI");
    }

    private static void CareerExamples51(Dictionary<string,object> views)
    {CareerStory51(views);}

    private static void CareerStory51(Dictionary<string,object> views)
    {
        var b=CareerCamp51(false);var u=b.Corps.Single();var c=b.Commands40[u];
        var p=b.All[19];var heir=b.All[2];var pupil=b.All[6];
        var vm=CareerDesk51(b);
        Action<string> snap=name=>{
            Check(vm.Desk50 && vm.Head50!="" && !vm.Message50.Contains("未能"),"career preview "+name);
            if(views!=null)views[name]=CaptureDesk(vm);
        };
        vm.SearchText="#"+b.All[0].Number;OpenDuty42(vm);
        vm.ExecuteDutyFiles();vm.DutyPosts.Single(x=>x.Key=="0").ExecuteChoose();
        vm.DutySearch="#"+b.All[1].Number;vm.DutyPeople.Single().ExecuteChoose();
        Check(vm.File51 && !vm.Company51 && vm.FirstFour50.Count==0,"file leader has no weapon selection");
        snap("v51-file");vm.ExecutePrior50();
        Check(c.Posts[0].Chief==1 && b.At50(u,0).Spec==6,"cancel leaves the existing file officer alone");
        Action assign=()=>{
            vm.ExecuteDutyHundreds();vm.DutySearch="#"+p.Number;vm.DutyPeople.Single().ExecuteChoose();
            Check(vm.Senior51 && vm.Fields51.Count==3 && vm.Commands51.Count==3,"all three courses together");
            vm.LastFour50[2].ExecuteChoose();vm.Fields51[2].ExecuteChoose();vm.Commands51[2].ExecuteChoose();
        };
        assign();snap("v51-courses");var stale=vm.Commands51[0];
        vm.ExecutePrior50();stale.ExecuteChoose();vm.ExecuteIssue51();
        Check(!vm.Order50 && c.Posts[3].Chief==0,"stale options and confirm cannot appoint");
        assign();vm.ExecuteIssue51();
        var l=b.Officer50(p);
        Check(vm.DutyUndo && c.Posts[3].Chief==p.No && l.Spec==6 && l.Field51==2 && l.Command51==2,
            "captain commissioned in one action");
        vm.ExecuteDutyUndo();
        Check(c.Posts[3].Chief==0 && l.Spec==-1 && l.Field51==-1 && l.Command51==-1,"undo restores every specialty");
        assign();vm.ExecuteIssue51();vm.OnFinalize();
        for(int i=0;i<5;i++)Joint50(b,r=>{
            if(i==0)r.Rows[50].Fought=false;
            if(i==4){r.Rows[6].Kills=8;r.Rows[6].Officers=new[]{"张辽"};}
        });
        var sponsor=b.Officer50(heir);
        vm=CareerDesk51(b);vm.SearchText="#"+p.Number;
        vm.ExecuteDossierTraining50();vm.ExecuteThird50();
        Check(vm.Head50=="任内军务" && vm.Entries50.Any(x=>x.Title=="城战簿"),"command office by service number");
        snap("v51-office");
        vm.Entries50.Single(x=>x.Title=="指定继任").ExecuteChoose();
        Check(vm.Head50=="指定继任" && vm.Entries50.Count==2 && vm.Entries50[0].Person==heir &&
            vm.Entries50[0].Status.Contains("首荐"),"leadership recommends by shared service");
        snap("v51-heir");
        vm.Entries50[1].ExecuteChoose();vm.ExecutePrior50();
        Check(l.Heir51==0 && !vm.Ask50,"cancel designation");
        vm.Entries50[1].ExecuteChoose();vm.ExecuteStamp50();
        Check(l.Heir51==51 && c.Posts[3].Chief==p.No,"player may overrule the first recommendation");
        vm.ExecuteFirst50();vm.ExecuteStamp50();Check(l.Heir51==0,"withdraw designated successor");
        vm.Entries50[0].ExecuteChoose();vm.ExecuteStamp50();vm.OnFinalize();
        Check(l.Heir51==heir.No && l.HeirPost51==3 && l.HeirCamp51==0,"designation scoped to this command");
        vm=CareerDesk51(b);vm.OpenReport(b.Reports.Last());vm.ExecuteMerits50();vm.ExecuteSecond50();
        var letter=vm.Entries50.Single(x=>x.Person==pupil);
        letter.ExecuteChoose();
        Check(vm.Head50==heir.Name+"荐"+pupil.Name && vm.SideAction50=="查看军籍" &&
            vm.OtherAction50=="暂不考虑","specific recommendation from the actual field commander");
        snap("v51-letter");vm.ExecuteThird50();letter.ExecuteChoose();
        Check(vm.Head50=="屯长举荐" && c.Posts[20].Chief==0,"defer keeps the appointment vacant");
        vm.Entries50.Single(x=>x.Person==pupil).ExecuteChoose();vm.ExecuteFirst50();
        Check(vm.File51 && c.Posts[20].Chief==0,"recommended soldier still needs a signed order");
        vm.ExecuteIssue51();vm.OnFinalize();
        Check(c.Posts[20].Chief==pupil.No && b.Officer50(pupil).Patron51==sponsor.Id &&
            pupil.History.Any(x=>x.Contains("举荐") && x.Contains(heir.Name)) &&
            heir.History.Any(x=>x.Contains("举荐") && x.Contains(pupil.Name)),"both records name the accepted promotion");

        b=ViaSave(b);u=b.Corps.Single();c=b.Commands40[u];l=b.At50(u,3);
        Check(!b.Lock40 && l.Heir51==3 && b.Officer50(b.All[6]).Patron51==b.At50(u,2).Id,
            "pending successor and first patron persist");
        b.Basis50=(man,k)=>130;
        int before=b.All[19].Earned51(6);
        var loss=Joint50(b,r=>{r.Rows[19].Dead=true;r.Witness.Record(20,"zhang",true);});
        Check(l.Death==5 && c.Posts[3].Chief==0 && b.All[19].Earned51(6)==before,"death leaves a vacancy without extra skill");
        CheckInvalidWill51(ViaSave(b));
        vm=CareerDesk51(b);vm.OpenReport(loss);vm.ExecuteMerits50();vm.Entries50.Single().ExecuteChoose();
        var will=vm.Entries50.First(x=>x.Person!=null);
        Check(will.Person.No==3 && will.Subtitle.Contains("故将遗荐") && will.Count=="采纳遗荐" &&
            vm.Entries50.Count(x=>x.Person!=null)>1,"the named successor comes first, alternatives remain");
        snap("v51-will");will.ExecuteChoose();
        Check(vm.Senior51 && c.Posts[3].Chief==0 && vm.FirstFour50[3].Active && vm.Fields51[1].Active,
            "inherit the post only on acceptance and preserve the successor's courses");
        vm.Commands51[0].ExecuteChoose();vm.ExecuteIssue51();
        Check(c.Posts[3].Chief==3 && b.At50(u,3).Patron51==l.Id && b.At50(u,3).Command51==0 &&
            vm.Entries50.Any(x=>x.Title=="继任"),"signed will updates the succession register");
        vm.OnFinalize();
        b=ViaSave(b);u=b.Corps.Single();l=b.Officer50(b.All[19]);sponsor=b.At50(u,3);
        var junior=b.Officer50(b.All[6]);
        Check(!b.Lock40 && junior.Patron51==sponsor.Id && sponsor.Patron51==l.Id,"three generations after reload");
        vm=CareerDesk51(b);vm.OfficePage51(junior);
        Check(vm.Head50=="军中传承" && vm.Entries50.Take(3).Select(x=>x.Person.No).SequenceEqual(new[]{20,3,7}),
            "ordered lineage is based only on approved recommendations");
        snap("v51-tree");
        vm.Entries50[1].ExecuteChoose();Check(vm.Name50==b.All[2].Name && vm.Head50=="军中传承","follow patron");
        vm.Entries50.Single(x=>x.Person==b.All[6]).ExecuteChoose();
        Check(vm.Name50==b.All[6].Name,"follow descendant");vm.OnFinalize();
        b.Attach51(junior,b.All[19],"翌日","军士");
        Check(l.Patron51=="","lineage links cannot form a cycle");
    }

    private static void CheckInvalidWill51(Book b)
    {
        var c=b.Commands40[b.Corps.Single()];var former=b.All[2];var vm=CareerDesk51(b);
        vm.OpenReport(b.Reports.Last());vm.ExecuteMerits50();vm.Entries50.Single().ExecuteChoose();
        vm.Entries50.Single(x=>x.Count=="采纳遗荐").ExecuteChoose();
        Check(vm.Senior51,"review a previously valid will");
        b.Appoint40(c,2,null,former.No,"初七");vm.ExecuteIssue51();
        Check(c.Posts[3].Chief==0 && b.Officer50(former).Patron51=="" &&
            vm.Entries50.Any(x=>x.Person==former && x.Status=="已离任" && x.Count=="查看军籍"),
            "a dismissed successor cannot take command using a stale confirmation");
        vm.OnFinalize();
    }
}
