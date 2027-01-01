using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Watch53 Town53()
    {
        return new Watch53{Id="wan",Name="宛城",Hour=1270,Started=1266,Siege=true,CanSeal=true,Office="主将",
            Commander="赵云",Chief="赵云",Deputy="吕阳",Camp="同甘营",Enemy="曹仁",Date="建安八年秋八月初五",
            Own=628,Foes=1270,Grain=9};
    }
    private static void CheckCourier53()
    {
        var b=TrainingBook50(100);var u=b.Corps.First();var soldier=b.All[0];
        u.ChiefId="old";u.DeputyId="ygm:deputy51:1";soldier.Post="fort";b.Posts["fort"]=new List<Person>{soldier};
        var noHero=new Dictionary<string,string>();
        var signed=new Watch53{Id="fort"};b.Sign53(signed,noHero,"曹洪");
        Check(signed.Commander==soldier.Name && signed.Office=="副将代领","healthy ranked soldier signs from his own fort");
        soldier.Wounded=true;signed=new Watch53{Id="fort"};b.Sign53(signed,noHero,"曹洪");
        Check(signed.Commander=="曹洪","wounded deputy cannot sign");
        soldier.Wounded=false;signed=new Watch53{Id="other"};b.Sign53(signed,noHero,"");
        Check(signed.Commander=="守城军吏","a remote deputy cannot sign");
        signed=new Watch53{Id="fort"};b.Sign53(signed,new Dictionary<string,string>{{"old","赵云"}},"");
        Check(signed.Commander=="赵云" && signed.Deputy==soldier.Name,"chief and deputy in the same fort");
        var m=new Courier53();var s=Town53();s.Siege=false;
        var o=m.Observe(s);Check(m.Letters.Count==0 && o.Decide(200)==0,"no unsolicited changes before siege");
        Check(m.ChangeOrder(o,s,3,500,7) && o.Decide(499)==2 && o.Decide(0)==1 && o.Decide(500)==1 &&
            !m.ChangeOrder(o,s,3,500,7) && !m.ChangeOrder(o,s,4,0,8),"strict threshold with unknown army and idempotence");
        s.Siege=true;m.Observe(s);var first=m.Letters.Last();
        for(int i=0;i<24;i++){s.Hour++;m.Observe(s);}
        Check(m.Unread==1 && m.Alert && first.Due,"do not repeat siege alerts each hour");
        s.Fighting=true;Check(!m.ReplyTo(first,s,2),"no change during an active fight");
        s.Fighting=false;s.Player=true;Check(!m.ReplyTo(first,s,2),"manual battle takes precedence");
        s.Player=false;Check(m.ReplyTo(first,s,2) && o.Decide(1270)==2 && !m.ReplyTo(first,s,1),"one answer, receipt");
        s.Commander="吕阳";s.Office="副将代领";m.Observe(s);
        Check(m.Letters.Last().Kind==Letter53.Succession && m.Letters.Last().From=="吕阳","handover");
        s.Grain=7;m.Observe(s);var low=m.Letters.Last();
        Check(low.Kind==Letter53.Food && m.Letters.Count(l=>l.Due)==1,"food crisis supersedes old request");
        s.Foes=320;m.Observe(s);
        Check(o.Mode==1 && !low.Due && !m.ReplyTo(low,s,2),"prior permission cannot carry into a changed front");
        var change=m.Letters.Last();Check(m.ReplyTo(change,s,1) && o.Decide(300)==1,"override earlier automatic permission");
        m.Sortie(o,s);m.Sortie(o,s);
        Check(m.Letters.Count(l=>l.Kind==Letter53.Sortie)==1,"actual battle confirmation only once");
        o.Relief="a";o.ReliefName="援军";m.ReliefReport(o,s,0,"");Check(o.Relief=="a","relief en route");
        m.ReliefReport(o,s,2,"改道");m.ReliefReport(o,s,2,"改道");
        Check(m.Letters.Count(l=>l.Body=="改道")==1 && o.Relief=="","interruption recorded once");
        s.Started++;m.Observe(s);
        Check(o.Mode==0 && o.Policy==3 && o.Decide(320)==2 && !m.Active(first,o,s),"new siege resets temporary stance");
        var pending=m.Letters.Last();m.End(o,s,true);
        Check(!pending.Due && m.Order(s.Id)==null && !m.ReplyTo(pending,s,1),"fall of city invalidates orders");
        var newOrder=m.Observe(s);
        Check(newOrder.Policy==0 && !m.Active(pending,newOrder,s),"reconquest does not restore old authority");
        for(int i=0;i<250;i++)m.Write(newOrder,s,Letter53.Receipt,"回执","报");
        Check(m.Letters.Count==240 && m.Letters.Any(x=>x.Due),"retention keeps petitions");
        m.Locked=true;Check(m.Observe(Town53())==null && !m.ChangeOrder(newOrder,s,1,500,7),"frozen mail is isolated");
    }
    private static void CourierViews53(Dictionary<string,object> views)
    {
        IntelViews53(views);
        OrderViews54(views);
        var b=SectionBook51(20);var m=b.Mail53;
        var s=Town53();var f=Town53();f.Id="fan";f.Name="樊城";f.Enemy="夏侯惇";f.Foes=403;f.Commander="关平";
        f.Chief="";f.Deputy="关平";f.Office="副将代领";f.Date="建安八年秋八月初三";
        m.Posts=()=>new List<Watch53>{s,f};
        var old=m.Observe(f);m.ReplyTo(m.Letters.Last(),f,1);
        m.Write(old,f,Letter53.Relief,"援军奉令","黄忠所部奉命驰援。");
        m.Observe(s);
        var o=m.Order(s.Id);o.Policy=2;m.Letters.Last().Policy=2;
        var vm=DutiesWindow51(b);
        vm.ExecuteCourier53();
        Check(vm.Desk50 && vm.Entries50.Count==4 && vm.Inbox53.Contains("3"),"inbox and unread count");
        views["v53-inbox"]=CaptureDesk(vm);
        vm.Entries50.First().ExecuteChoose();
        Check(vm.Leaf53 && vm.LetterHead53.Contains("宛城") && vm.First50 && vm.Second50 && vm.Third50,"one-page response");
        views["v53-letter"]=CaptureDesk(vm);
        vm.ExecuteFirst50();Check(o.Mode==1 && vm.Return53.Contains("坚守"),"issue a hold and read the receipt");
        vm.ExecutePrior50();vm.Sections50[2].ExecuteChoose();
        vm.Entries50.First(x=>x.Title=="宛城").ExecuteChoose();
        Check(vm.Head50.Contains("先请后战"),"set strategy directly from the city list");
        vm.Entries50[3].ExecuteChoose();Check(o.Policy==3 && o.Mode==0,"replacing the policy clears a temporary reply");
        vm.Entries50[4].ExecuteChoose();vm.Input50="850";vm.ExecuteStamp50();
        Check(o.Limit==850 && vm.Entries50.Count==6,"numeric custom order");
        views["v53-rule"]=CaptureDesk(vm);
        vm.ExecutePrior50();vm.Sections50[0].ExecuteChoose();
        var total=m.Letters.Count;
        vm.ExecuteThird50();vm.Entries50.First().ExecuteChoose();
        Check(vm.BannerText50=="沙盘演令","isolated practice command");
        vm.ExecuteThird50();Check(vm.Entries50.Count==2,"practice relief candidates");
        views["v53-relief"]=CaptureDesk(vm);
        vm.Entries50.First().ExecuteChoose();vm.ExecuteStamp50();
        Check(vm.Leaf53 && vm.Aside50.Contains("驰援中") && m.Letters.Count==total && o.Relief=="","sandbox never moves a campaign party");
        vm.ExecuteSecond50();Check(vm.Return53.Contains("准其") && o.Mode==0,"practice reply is separate");
        vm.ExecutePrior50();vm.ExecutePrior50();vm.ExecutePrior50();
        Check(vm.Under50,"return through drill, mail and roster");
        vm.OnFinalize();
        var reportBook=SectionBook51(20);var report=Joint50(reportBook);
        var journal=reportBook.Mail53;var active=journal.Observe(s);
        journal.ReplyTo(journal.Letters.Last(),s,1);
        var outcome=journal.Write(active,s,Letter53.Battle,"守城战报","我方得胜。详见随信军报。");
        outcome.Report=reportBook.Reports.IndexOf(report)+1;
        vm=DutiesWindow51(reportBook);vm.ExecuteCourier53();vm.Entries50.First().ExecuteChoose();
        Check(vm.RecordLink53,"only matched records link to an actual battle");
        vm.ExecuteReadRecord53();
        Check(vm.Brief && vm.Under50,"native dispatch link opens battle roster");
        vm.OnFinalize();
    }
}
