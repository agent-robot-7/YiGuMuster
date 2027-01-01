using System;
using System.Collections.Generic;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Book DutyFixture51()
    {
        var b=TrainingBook50(101);var u=b.Corps.Single();var c=b.Commands40[u];
        b.Appoint40(c,3,b.All[5],0,"建安六年正月初九");b.ObservePosts50("建安六年正月初九");
        var l=b.Officer50(b.All[5]);l.Field51=0;l.Command51=0;l.Spec=2;
        string[] sites={"南阳郡-宛县","博望","虎牢关","南阳郡-宛县","官渡附近","陈留郡-陈留","襄阳","新野附近"};
        string[] actions={"攻城战","攻城战","守城战","守城战","野战进击","攻城战","攻城战","驰援友军"};
        string[] foes={"张辽","郭嘉","张辽","许褚","张辽","许褚","徐晃","张辽"};
        for(int n=0;n<sites.Length;n++)
        {
            Joint50(b,r=>{
                r.Title=sites[n]+" · "+actions[n]+" · 对阵"+foes[n]+" · "+(n==3?"我方撤退":"胜利");
                r.Field=new FieldRecord{FoeId=n==4?"other":foes[n],Foe=foes[n],Ours=450+n*17,Enemy=327+n*38};
                if(n==7)r.Name43="新野解围";
                foreach(var row in r.Rows)
                {
                    row.Kills=(row.No+n)%3;
                    if(row.No==1 || row.No==5)row.Kills+=3;
                    if(row.No==99){row.Fought=false;row.Wounded=true;continue;}
                    if(row.No==100){row.Inferred=true;row.Wounded=true;continue;}
                    if(row.No==101){row.Wounded=true;continue;}
                    row.Wounded=row.No==n+10 || (n==7 && row.No>=2 && row.No<=4);
                    if(row.No==19 && n==7)row.Dead=true;
                }
            });
        }
        var p=b.All[1];p.Note(b.Reports.Last().Date,"参战 · "+b.Reports.Last().Title);
        p.Note("建安六年二月十一","伤愈归列");
        b.All[2].Wounded=true;b.All[16].Wounded=true;
        foreach(var no in new[]{4,14,71})
        {
            var man=b.All[no-1];man.Post="wan";man.PostName="宛城";man.PostOwner="xu";b.Members(man.Kind).Remove(man);
        }
        b.Columns.Add("chen",new List<Person>());
        foreach(var no in new[]{10,20,21})
        {
            var man=b.All[no-1];man.ColumnName="陈盛所部";man.ColumnId="chen";man.ColumnLeader="sheng";
            b.Members(man.Kind).Remove(man);b.Columns["chen"].Add(man);
        }
        return b;
    }
    private static RosterVM DutiesWindow51(Book b)
    {return new RosterVM(b,80,"建安六年三月初一","徐凤年",_=>{},(identity,no)=>"");}
    private static void DutyExamples51(Dictionary<string,object> views)
    {
        var b=DutyFixture51();var l=b.Officer50(b.All[5]);var vm=DutiesWindow51(b);
        Action<string> snap=name=>{
            Check(vm.Desk50 && !vm.Empty50 && vm.Head50.Length>0 && !vm.Message50.Contains("未能"),"sample "+name);
            views[name]=CaptureDesk(vm);
        };
        foreach(var name in new[]{"v51-medical","v51-scout","v51-siege"})
        {
            vm.OpenDutyBook51(l,false);snap(name);vm.ExecutePrior50();l.Field51++;
        }
        l.Field51=2;l.Case51=b.Reports.Count-1;
        vm.OpenDutyBook51(l,true);snap("v51-case");vm.Entries50.First().ExecuteChoose();
        snap("v51-roll");vm.ExecutePrior50();vm.ExecutePrior50();
        l.Command51=1;vm.OpenDutyBook51(l,true);snap("v51-supply");vm.OnFinalize();
    }
    private static void CheckDuties51()
    {
        var b=DutyFixture51();var captain=b.All[5];var l=b.Officer50(captain);var vm=DutiesWindow51(b);
        Action<string> show=title=>vm.Sections50.Single(t=>t.Title==title).ExecuteChoose();
        var report=b.Reports.Last();
        vm.OpenDutyBook51(l,false);
        Check(vm.Head50.Contains("负伤") && vm.Entries50[0].Status.Contains("负伤 4 人"),"only documented members included");
        vm.Entries50[0].ExecuteChoose();
        Check(vm.Entries50.Select(x=>x.Person.No).SequenceEqual(new[]{2,3,4,17}),"wounded by service number");
        Check(vm.Entries50[0].Status.Contains("二月十一") && vm.Entries50[1].Status.Contains("养伤") &&
            vm.Entries50[2].Status.Contains("宛城") && !vm.Entries50[2].Status.Contains("二月"),"dated recovery only with proof");
        vm.ExecutePrior50();show("仍在养伤");
        Check(vm.Entries50.Count==2 && vm.Entries50.All(x=>x.Person.Wounded),"still wounded tab");
        show("旧部去向");vm.Search50="#0004";
        Check(vm.Entries50.Single().Person==b.All[3] && vm.Entries50[0].Status.Contains("驻军"),"old guard search and garrison");
        vm.ExecutePrior50();
        l.Field51=1;vm.OpenDutyBook51(l,false);
        Check(vm.Head50=="历次交锋" && vm.Entries50[0].Title=="张辽","foe ledger newest first");
        show("再遇");var contact=vm.Entries50.Single(x=>x.Title=="张辽");
        Check(contact.Subtitle.Contains("交手 3 战"),"enemy group does not merge namesakes");
        contact.ExecuteChoose();Check(vm.Entries50.Count==3,"past encounters");
        vm.Entries50.First().ExecuteChoose();Check(vm.Entries50.Count>0 && vm.Head50.Contains("将士"),"battle participants");
        vm.ExecutePrior50();vm.ExecutePrior50();show("宿敌");Check(vm.Empty50,"no deaths fabricated");
        vm.ExecutePrior50();
        l.Field51=2;vm.OpenDutyBook51(l,false);
        Check(vm.Entries50.Count==6 && !vm.More50,"no field battles in siege return");show("守城");
        Check(vm.Entries50.Count==2 && vm.Entries50.Any(x=>x.Subtitle.Contains("撤退")),"retreat is not victory");
        vm.ExecutePrior50();
        var latest=report.Commanders50.Single(x=>x.Id==l.Id);var actual=latest.Served51;
        latest.Served51=null;vm.OpenDutyBook51(l,true);vm.Entries50.First().ExecuteChoose();vm.ExecuteFirst50();
        Check(l.Case51==b.Reports.Count-1 && !vm.First50 && vm.Empty50,"no roster invented from legacy report");
        vm.ExecutePrior50();vm.ExecutePrior50();latest.Served51=actual;
        b.All[100].Squad=true;vm.OpenDutyBook51(l,true);vm.ExecuteFirst50();
        Check(vm.Ask50 && b.All[100].Squad,"review before replacing self-selection");
        vm.ExecutePrior50();Check(!vm.Ask50 && b.All[100].Squad,"cancel retains squad");
        vm.ExecuteFirst50();b.All[98].Squad=true;vm.ExecuteStamp50();
        Check(vm.Message50.Contains("名单已变") && b.All[100].Squad && b.All[98].Squad && !captain.Squad,"stale approval");
        vm.ExecuteFirst50();vm.ExecuteStamp50();
        var expected=new HashSet<int>(actual.Concat(new[]{captain.No}).Where(n=>b.All[n-1].Active));
        Check(captain.Squad && b.All[2].Squad && !b.All[98].Squad && !b.All[99].Squad && !b.All[100].Squad &&
            expected.SetEquals(b.All.Where(p=>p.Squad).Select(p=>p.No)),"Ctrl+B: re-form by historical ids including captain and wounded");
        vm.ExecutePrior50();
        l.Command51=1;vm.OpenDutyBook51(l,true);
        Check(vm.Entries50.Any(x=>x.Title=="缺员 1 人") && vm.Entries50.Any(x=>x.Title=="在外旧部"),
            "vacancies count real losses, never away soldiers");
        show("可调旧部");Check(vm.Entries50.Count==6 && vm.Entries50.All(x=>!x.Person.Active),"only eligible away men");
        show("空职");Check(vm.Entries50.Count>0 && vm.First50,"vacancies actionable");vm.Entries50[0].ExecuteChoose();
        Check(!vm.Desk50 && vm.DutyDesk && vm.DutyNeedsChief && vm.DutyMilitary,"direct unfilled appointment link");
        vm.OnFinalize();
        Console.WriteLine("PASS officer duty ledgers, injury proof, opponent identity, siege, formation and supply links.");
    }
}
