using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Finding53 Sight53(string id,int rank=2)
    {
        return new Finding53{Id=id,Area="博望",From="主将  赵云",Subject="大股敌军",Own=176,Size=330,Rank=rank,Kind=2,
            Body="行至博望，遥见夏侯惇所部。敌军数百，正在道旁集结。"};
    }
    private static void CheckIntel53()
    {
        var b=new Book(530);var m=b.Mail53;int t=120;m.Clock53=()=>t;
        var sight=Sight53("alpha");var relay=Sight53("alpha",1);relay.Size=400;
        m.ObserveIntel(t,"",new[]{relay,sight});var l=m.Letters.Single();
        Check(l.Trail=="alpha" && l.Foes==330 && l.Kind==0 && !l.Due && m.Alert && m.Orders.Count==0,
            "two scouts crossing paths report once, highest priority wins");
        m.Alert=false;
        for(int i=0;i<12;i++)m.ObserveIntel(t+=3,"",new[]{sight});
        Check(m.Unread==1 && !m.Alert,"same column remains visible for days without spam");
        sight.Area="樊城";sight.Size=480;
        m.ObserveIntel(t+=3,"",new[]{sight});
        Check(m.Unread==2 && l.Name=="博望" && l.Foes==330,"a change produces a new immutable report");
        m.Quiet53=true;
        m.ObserveIntel(t+=3,"",new[]{Sight53("quiet"),Sight53("urgent",3)});
        Check(m.Unread==3 && m.Letters.Last().Trail=="urgent","quiet setting passes urgent field reports");
        Check(!m.Follow53(l,true),"old report cannot start fresh watch");
        l=m.Letters.Last(x=>x.Trail=="alpha");
        m.CanDirect53=()=>false;Check(!m.Follow53(l,true),"no watch orders in captivity");m.CanDirect53=null;
        Check(m.Follow53(l,true) && !m.Follow53(l,true),"idempotent follow");
        var loaded=new Book(530);CourierStorage53.Load(WriteCourier53(b),loaded);
        m=loaded.Mail53;m.Clock53=()=>t;l=m.Letters.First();
        Check(m.Trace53(l).Focus==t+24 && m.Quiet53,"focus and filters survive save/load");
        m.ObserveIntel(t+=3,"",new[]{sight});m.ObserveIntel(t+=3,"",new[]{sight});
        Check(m.Unread==4,"directed observation sends once after six hours");
        for(int i=0;i<8;i++)m.ObserveIntel(t+=3,"",new Finding53[0]);
        Check(m.Unread==4 && !m.Follow53(l,true),"do not infer positions after contact lost");
        m.ObserveIntel(t+=3,"",new[]{sight});Check(m.Unread==4,"focus automatically expires");
        m.ObserveIntel(t+=180,"",new Finding53[0]);
        Check(m.Scouts.Count==0 && m.Trace53(l)==null && m.Letters.Contains(l),"expire tracks independently of history");
        m=new Courier53();
        for(int i=0;i<5;i++)m.ObserveIntel(3*i,"",Enumerable.Range(0,12).Select(n=>Sight53("party"+n)));
        Check(m.Letters.Count==6 && m.Letters.Select(x=>x.Trail).Distinct().Count()==6,"rolling daily limit");
        var emergency=Sight53("party1",3);emergency.Kind=4;
        m.ObserveIntel(15,"",new[]{emergency});m.ObserveIntel(15,"",new[]{emergency});
        Check(m.Letters.Count==7,"raid escalates past quiet cap exactly once");
        m.Locked=true;m.ObserveIntel(30,"",new[]{Sight53("blocked",3)});
        Check(m.Letters.Count==7 && !m.Follow53(m.Letters.Last(),true),"locked intelligence cannot be changed");
    }

    private static void IntelViews53(Dictionary<string,object> views)
    {
        int hour=123;
        var b=SectionBook51(12);var m=b.Mail53;m.Clock53=()=>hour;
        var f=Sight53("column");
        f.Party="ly";
        f.Area="新野";m.ObserveIntel(102,"建安八年秋八月初四",new[]{f});
        f.Area="博望";f.From="副将  吕阳";f.Subject="友军接战";f.Kind=3;f.Rank=3;f.Size=410;
        f.Battle="bo";
        f.Body="行至博望，见夏侯惇领军与关平所部交锋。敌众我寡，若主公欲援，宜早作决断。";
        m.ObserveIntel(120,"建安八年秋八月初五",new[]{f});
        var vm=DutiesWindow51(b);vm.ExecuteCourier53();
        vm.Sections50[3].ExecuteChoose();vm.ExecuteFirst50();
        Check(m.Quiet53 && vm.Entries50.Count==2 && vm.Head50.Contains("只收"),"quiet mode preserves prior letters");
        vm.Entries50.First().ExecuteChoose();
        Check(vm.Leaf53 && vm.ThirdMetric53=="目击距今" && vm.Supplies53=="3 小时" && vm.Instruction53.Contains("新野"),"compare last sighting");
        views["v53-intel"]=CaptureDesk(vm);
        vm.ExecuteCommand54();
        Check(vm.Entries50.First().Title=="支援友军" && vm.Entries50.Count==4,"order choices match the incident");
        views["v54-orders"]=CaptureDesk(vm);
        vm.ExecutePrior50();
        vm.ExecuteFirst50();Check(vm.Return53.Contains("24"),"issue watch in one action");
        vm.ExecuteThird50();Check(vm.LetterHead53.Contains("新野") && vm.Return53.Contains("24"),"backtrack the same target");
        vm.ExecuteThird50();Check(vm.LetterHead53.Contains("博望"),"return to latest without stacking pages");
        vm.ExecuteFirst50();vm.ExecuteSecond50();
        Check(m.Scouts["column"].Focus==0 && vm.Entries50.Count==2 && m.Unread==0,"cancel, leave letter and retain section");
        vm.ExecutePrior50();Check(vm.Under50,"clean back stack");
        vm.OnFinalize();
    }
}
