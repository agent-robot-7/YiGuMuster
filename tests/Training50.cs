using System;
using System.Linq;
using System.Reflection;
using YiGuMuster;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

internal static partial class Scenarios
{
    private static UnitKind Horseman50()
    {return new UnitKind{Id="tk_new_army_7",Label="白马义从",Mounted=true};}
    private static Book TrainingBook50(int count=10)
    {
        var b=new Book(500);b.Reconcile(Stock(Horseman50(),count));
        string[] names={"吕阳","张远","马靖","李直","韩武","赵晏","陶毅","刘贺","叶青","于晖",
            "李清河","梁望","马铁","赵武","王霸","薛安","陆定","朱然","李应","朱雷"};
        foreach(var p in b.All)p.Name=p.No<=names.Length?names[p.No-1]:"李"+p.No;
        b.Names.Clear();foreach(var p in b.All)b.Names.Add(p.Name);
        Check(b.CreateCorps("同甘营","建安六年正月初六",b.All)==null,"enrol entire company");
        var u=b.Corps.Single();b.Arrange40(u,b.Pending40(u),"建安六年正月初七");
        var c=b.Commands40[u];
        b.Appoint40(c,0,b.All[0],0,"建安六年正月初八");
        b.ObservePosts50("建安六年正月初八");b.Officer50(b.All[0]).Spec=6;
        b.Basis50=(x,i)=>x.No==1 || x.No==6?210:x.Kind=="horse5"?165:90;
        return b;
    }
    // Keep TrainingBook50 as a 5.0 file-leader fixture. A section is the
    // smallest command that can teach a weapon specialty in 5.1.
    private static Book SectionBook51(int count)
    {
        var b=TrainingBook50(count);var u=b.Corps.Single();var c=b.Commands40[u];
        const string when="建安六年正月初九";
        b.Appoint40(c,0,null,1,when);
        b.Appoint40(c,1,b.All[0],0,when);b.ObservePosts50(when);
        Check(c.Posts[0].Chief==0 && c.Posts[1].Chief==1 && b.Officer50(b.All[0]).Spec==6,
            "promotion to section leader keeps the former riding selection");
        return b;
    }
    private static WarReport Joint50(Book b,Action<WarReport> setup=null,string action="野战进攻",string result="胜利")
    {
        int n=b.Reports.Count;
        var r=new WarReport{Day=51+n,Date="建安六年二月"+(n%28+1)+"日",Own=true,Witness=new Witness50(),
            Title="虎牢关附近 · "+action+" · 对阵张辽 · "+result};
        foreach(var p in b.All.Where(x=>x.Active || x.Detached))
            r.Rows.Add(new WarRow{No=p.No,Unit=p.Unit,Fought=true,CommandSource40=p.Detached?"c/col":March.Main,
                Kills=p.No==1?4:p.No==2?3:1});
        if(setup!=null)setup(r);
        foreach(var row in r.Rows)
        {
            var p=b.All[row.No-1];
            row.Credit(p,action=="守城");p.Battles++;
            if(row.Dead)
            {
                p.Exit="阵亡";p.LeftDay=r.Day;b.Members(p.Kind).Remove(p);
                LastBlow.Write(p,r.Date,"张辽");
            }
        }
        b.Reports.Add(r);b.Audit40(r.Date);
        Check(!b.Lock40 && b.Settled50==n+1,"exactly one command settlement "+n);
        return r;
    }
    private static void CheckDrill50()
    {
        var b=SectionBook51(11);var u=b.Corps[0];var c=b.Commands40[u];
        var t=b.All[0];var p=b.All[1];var l=b.Officer50(t);
        Check(b.Chain50(p).First().Key==l && !b.Chain50(t).Any(),"direct command and no self appointment");
        Joint50(b,r=>r.Rows[0].Fought=false);
        Joint50(b,r=>r.Rows[0].Inferred=true);
        Joint50(b,r=>r.Rows[0].CommandSource40="c/other");
        Joint50(b,r=>r.Rows[1].Inferred=true);
        Joint50(b,r=>r.Rows[1].Fought=false);
        Check(!l.Followers.ContainsKey(p.No) && p.Training50.Credit.Sum()==0 && p.Training50.Gain.Sum()==0,
            "no instruction across parties or for inferred/reserve participants");
        Joint50(b);Joint50(b);
        Check(p.Training50.Gain[6]==1 && p.Training50.Gain.Sum()==1 && b.Total50(p,6)==91 && l.Followers[2].Shared==2 &&
            l.Followers[2].Direct==2 && l.Followers[2].Taught[6]==1 && b.All[5].Training50.Gain[6]>0 &&
            b.All[10].Training50.Gain.Sum()==0 && b.All[10].Training50.Credit.Sum()==0,
            "one riding point in both files, no training outside the section");
        b.Audit40("今日");b.Audit40("今日");
        Check(p.Training50.Gain[6]==1 && l.Followers[2].Shared==2,"repeated audits have no effects");
        var orig=p.Training50.Credit[6];
        l.Spec=2;Joint50(b);Joint50(b);
        Check(p.Training50.Gain[2]>0 && p.Training50.Credit[6]==orig && p.Training50.Gain[6]==1,
            "switch discipline retains earlier learning");
        var a=Horseman50();var up=new UnitKind{Id="horse5",Label="白马锐骑",Mounted=true};
        var upgraded=Stock(up,11);upgraded.Change(a,up,11);b.Reconcile(upgraded);
        Check(b.All.Count==11 && b.All[1]==p && p.Kind==up.Id && b.Total50(p,6)==166 && p.Training50.Credit[6]==orig,
            "ordinary roster promotion preserves improvement and progress on stronger template");
        b.Reconcile(Stock(up,0),Move("洛阳",Stock(up,0),Stock(up,11)));
        Check(p.Stationed && b.Total50(p,6)==166,"riding retained in garrison");
        b=ViaSave(b);u=b.Corps.Single();p=b.All[1];l=b.Officer50(b.All[0]);
        Check(!b.Lock40 && p.Stationed && l.Spec==2 && p.Training50.Gain[6]==1 && l.Followers[2].Shared==4,
            "genuine campaign serializer retains per-person ledgers");
        b.Reconcile(Stock(up,11),Move("洛阳",Stock(up,11),Stock(up,0)));
        b.Reconcile(Stock(up,0),ToColumn(Stock(up,0),Stock(up,11)));
        Check(p.Detached && p.Training50.Gain[6]==1 && p.Training50.Credit[6]==orig,"transfer to a companion retains training");
        b.Reconcile(Stock(up,11),ToColumn(Stock(up,11),Stock(up,0)));
        Check(p.Active && p.Training50.Gain[6]==1 && b.CorpsOf(p)==u,"normal party return restores the same record");
        b=SectionBook51(50);u=b.Corps.Single();c=b.Commands40[u];
        b.Appoint40(c,2,b.All[5],0,"四月");b.ObservePosts50("四月");
        var senior=b.Officer50(b.All[5]);senior.Spec=3;p=b.All[1];
        Joint50(b);Joint50(b);
        Check(p.Training50.Gain[6]==1 && p.Training50.Credit[3]==0 && senior.Followers[2].Shared==2 &&
            senior.Followers[2].Direct==0 && b.All[17].Training50.Gain[3]>0 && !senior.Followers.ContainsKey(6),
            "senior leads all fifty, nearest commander teaches once");
        Joint50(b,r=>r.Rows[0].Fought=false);Joint50(b,r=>r.Rows[0].Fought=false);
        Check(p.Training50.Gain[3]==1 && p.Training50.Gain[6]==1,"senior can cover a missing junior");
        for(int i=0;i<110;i++)Joint50(b,r=>{r.Rows[0].Officers=new[]{"徐晃"};},i<20?"攻城":"守城");
        l=b.Officer50(b.All[0]);
        Check(p.Training50.Gain[6]==30 && p.Training50.Credit[6]==0 &&
            b.Ratings50(l).Traits.Length==3 && l.Followers[2].Taught[6]==30,"skill hard cap and three acquired traits");
        Check(b.Colours50(u).Honors.Count>=7 && b.Colours50(u).Battles==114,"team honors in actual combat");
        Check(b.Bestow50(u,"千人斩","今日")!=null && b.Bestow50(u,"百阵长旌","今日")!=null &&
            b.Bestow50(u,"朔风玄旌","今日")==null && b.Colours50(u).Title=="朔风玄旌" &&
            b.Bestow50(u,"朔风玄旌","今日")!=null && b.StandardTitle50("朔风玄旌"),"personal and automatic titles reserved");
        b=ViaSave(b);b.Audit40("明日");l=b.Officer50(b.All[0]);
        Check(!b.Lock40 && b.All[1].Training50.Gain[6]==30 && b.Colours50(b.Corps[0]).Title=="朔风玄旌" &&
            l.Followers[2].Taught[6]==30 && b.Settled50==114,"large archive has no replay");
        CheckMirrors50(b);CheckOverlaps50();CheckDriven50();CheckLegacy50();CheckGenerals50();
        Console.WriteLine("PASS 5.0 individual and joint drill, old gear, upgrade, handoffs, casualty, honors, leadership, field effects, recovery");
    }
    private static void CheckMirrors50(Book b)
    {
        var field=typeof(MusterBehavior).GetField("book",BindingFlags.NonPublic|BindingFlags.Instance);
        var store=new MemoryStore{IsSaving=true};
        var owner=new MusterBehavior();field.SetValue(owner,b);owner.SyncData(store);store.IsSaving=false;
        Func<Book> load=()=>{var x=new MusterBehavior();x.SyncData(store);return (Book)field.GetValue(x);};
        store.Values["yg_muster_40_4_0"]="damaged";
        var one=load();
        Check(!one.Lock40 && one.All[1].Training50.Gain[6]==30,"use a surviving training mirror");
        store.Values.Remove("yg_muster_40_5_0");var bad=load();
        var damaged=store.Values;store=new MemoryStore{IsSaving=true};
        field.SetValue(owner,bad);owner.SyncData(store);store.IsSaving=false;
        Check(bad.Lock40 && load().Lock40 && new[]{0,1,2,3}.All(i=>Equals(
            damaged["yg_muster_40_"+i+"_0"],store.Values["yg_muster_40_"+i+"_0"])),
            "damage in both training copies freezes the exact intact armory and office bytes");
    }
    private static void CheckGenerals50()
    {
        var b=SectionBook51(11);var u=b.Corps[0];
        Check(b.OfficerCorps(u,false,"zhao","赵云")==null,"general assigned");
        b.ObservePosts50("今日");var l=b.General50("zhao","赵云");l.Spec=7;
        Action<WarReport> same=r=>r.Witness.Generals["zhao"]=new Witness50.Presence{
            Source=March.Main,Snapshot=Enumerable.Repeat(200,8).ToArray()};
        Joint50(b);Check(l.Led==0,"general in reserve cannot teach");
        Joint50(b,same);Joint50(b,r=>{same(r);r.Witness.Victory("zhao",true,true);});
        Check(l.Struck==1 && l.PersonalKills==1 && l.Kills>l.PersonalKills && b.Ratings50(l).Valor==15,
            "general bravery comes from actual personal kills, never unit totals");
        Check(l.Led==2 && l.Followers.Count==11 && b.All[10].Training50.Gain[7]>0 && b.All[2].Training50.Gain[7]==0,
            "present general instructs only those not already taught");
        b=ViaSave(b);
        Check(!b.Lock40 && b.At50(b.Corps[0],-1).Spec==7,"general identity persists");
        l=b.At50(b.Corps[0],-1);
        b.Basis50=(x,i)=>90;
        var wounded=Joint50(b,r=>{same(r);r.Witness.Generals["zhao"].By="武将 张辽";});
        Check(l.Death<0 && !wounded.Commanders50.Single(a=>a.Id==l.Id).Dead,"a blow alone never confirms the death of a general");
        var vm=new RosterVM(b,84,"建安六年三月初一","徐凤年",_=>{},(identity,no)=>"");
        vm.OpenReport(wounded);vm.ExecuteMerits50();
        vm.Sections50.Single(x=>x.Title=="领兵与传习").ExecuteChoose();
        vm.Entries50.Single(x=>x.Title=="赵云").ExecuteChoose();
        Check(vm.Head50.Contains("旧部") && vm.Sections50.Select(x=>x.Title).SequenceEqual(new[]{"旧部","统兵","履职","特性"}),
            "non-roster generals open directly into relevant records only");
        foreach(string name in new[]{"统兵","履职","特性"})
        {
            vm.Sections50.Single(x=>x.Title==name).ExecuteChoose();
            Check(vm.Entries50.Count>0 && !vm.Message50.Contains("未能"),"general page: "+name);
        }
        vm.OnFinalize();
        int oldPoints=l.Points;int oldCredit=b.All[10].Training50.Credit[7];
        var death=Joint50(b,r=>{
            same(r);var g=r.Witness.Generals["zhao"];
            g.Confirmed=true;g.Attacker="zhang";g.By="武将 张辽";g.Kills=2;
        });
        Check(l.Death==b.Reports.Count-1 && l.LastKills==2 && l.Points==oldPoints &&
            b.All[10].Training50.Credit[7]==oldCredit && !b.Chain50(b.All[10]).Any(x=>x.Key==l),
            "confirmed external commander death cannot instruct or remain in active field chain");
        vm=new RosterVM(b,85,"建安六年三月初二","徐凤年",_=>{},(identity,no)=>"");
        vm.OpenReport(death);vm.ExecuteMerits50();
        Check(vm.Head50=="殉职将校" && vm.Entries50.Single().Title=="赵云","includes general without creating a recruit");
        vm.Entries50.Single().ExecuteChoose();
        Check(vm.Entries50.Any(x=>x.Title=="最后一战") && vm.Entries50.Any(x=>x.Title=="致命一击") && vm.First50 && vm.Second50,
            "last battle and verified fatal attacker");
        vm.ExecuteFirst50();vm.ExecuteStamp50();vm.ExecuteSecond50();vm.ExecuteStamp50();
        Check(l.PosthumousRank && l.PosthumousHonor && !vm.First50 && !vm.Second50,"both honors apply only once");
        vm.OnFinalize();
        Joint50(b,r=>{r.Rows[2].Officers=new[]{"张辽"};r.Witness.Record(3,"wrong-id",false);});
        Check(!l.Followers[3].Avenged,"namesake attacker is not the killer");
        Joint50(b,r=>{r.Rows[2].Officers=new[]{"张辽"};r.Witness.Record(3,"zhang",false);});
        Check(l.Followers[3].Avenged && b.All[2].Extra40.Contains("雪刃报故"),"avenge general with no personal roster entry");
        b=ViaSave(b);l=b.General50("zhao","赵云");
        Check(!b.Lock40 && l!=null && l.PosthumousRank && l.PosthumousHonor && l.Followers[3].Avenged &&
            l.LastKills==2 && l.Death>=0 && b.All.Count==11,"independent memorial, honors and revenge persist");
        var max=new Drill50();
        for(int j=0;j<100;j++) {max.Train(6,30,500);Check(max.Credit[6]<Drill50.Need(max.Gain[6]),"valid progress remainder");}
        Check(max.Gain[6]==30 && Drill50.Ceiling(5,100,100)==0 && Drill50.Ceiling(150,100,100)==30,"bounded training");
    }
    private static void CheckOverlaps50()
    {
        var b=TrainingBook50(20);var u=b.Corps[0];
        b.ToggleSignal50(u,0);b.ToggleSignal50(u,1);b.ToggleSignal50(u,-1);
        Check(b.Outfits50().Count()==1 && b.Signals50(u,0),"no duplicate groups across levels");
        b.ToggleSignal50(u,20);b.ToggleSignal50(u,40);b.ToggleSignal50(u,60);
        Check(b.Outfits50().Count()==3 && !b.Signals50(u,60),"three units max");
        b.Colours50(u).Cloak="2";b=ViaSave(b);
        Check(b.Outfits50().Count()==3 && !b.Lock40 && b.Colours50(b.Corps[0]).Cloak=="2","lineup and livery saved");
    }
    private static void CheckLegacy50()
    {
        var b=TrainingBook50();var u=b.Corps[0];
        Joint50(b);Joint50(b);var leader=b.All[0];var heir=b.All[1];var l=b.Officer50(leader);
        var last=Joint50(b,r=>{r.Rows[0].Dead=true;r.Witness.Record(1,"zhang",true);});
        Check(l.Death==2 && l.KillerId=="zhang" && last.Commanders50.Single().Dead && l.Followers[2].Shared==3 &&
            b.Successors50(l,b.Preview42(u),0).Any() && b.Heir50(leader,heir),"death and succession by actual shared service "+l.Death+" / "+l.KillerId+" / "+l.Followers[2].Shared+" / "+last.Commanders50.Count+" / "+b.Commands40[u].Posts[0].Chief);
        Check(b.RememberFallen50(leader,true,"夜")==null && b.RememberFallen50(leader,true,"夜")!=null &&
            b.RememberFallen50(leader,false,"夜")==null,"one rank and one posthumous title");
        Joint50(b,r=>{r.Rows[0].Officers=new[]{"张辽"};r.Witness.Record(2,"lookalike",false);});
        Check(!l.Followers[2].Avenged,"a namesake never counts as revenge");
        Joint50(b,r=>{r.Rows[0].Officers=new[]{"张辽"};r.Witness.Record(2,"zhang",false);});
        Check(l.Followers[2].Avenged && heir.Extra40.Contains("雪刃报故"),"verified vengeance");
        b=ViaSave(b);
        Check(!b.Lock40 && b.Officer50(b.All[0]).Followers[2].Avenged && b.All[0].Extra40.Contains("追授什长"),
            "posthumous honors and verified enemy survive load");
    }
    private static void CheckDriven50()
    {
        var props=new AgentDrivenProperties();
        props.SetStat(DrivenProperty.AttributeRiding,120f);props.SetStat(DrivenProperty.MountSpeed,50f);
        props.SetStat(DrivenProperty.SwingSpeedMultiplier,1f);props.SetStat(DrivenProperty.WeaponInaccuracy,1f);
        var onFoot=new Driven50();var horse=new Driven50();
        Check(onFoot.Apply(props,10,0,2,20,1) && props.GetStat(DrivenProperty.AttributeRiding)==130f &&
            props.GetStat(DrivenProperty.SwingSpeedMultiplier)>1f,"combat values increased");
        for(int i=0;i<30;i++)Check(!onFoot.Apply(props,10,0,2,20,1),"stable real driven properties");
        onFoot.Apply(props,10,0,3,20,1);
        Check(props.GetStat(DrivenProperty.SwingSpeedMultiplier)==1f &&
            props.GetStat(DrivenProperty.WeaponInaccuracy)<1f,"weapon switch drops melee benefit");
        props.SetStat(DrivenProperty.AttributeRiding,140f);onFoot.Apply(props,10,0,-1,0,0);
        Check(props.GetStat(DrivenProperty.AttributeRiding)==150f,"respect game stat refresh");
        onFoot.Apply(props,0,0,-1,0,0);horse.Horse(props,15,140);
        Check(props.GetStat(DrivenProperty.AttributeRiding)==140f && props.GetStat(DrivenProperty.MountSpeed)>50f,
            "remove bonus without touching revised base");
        horse.Horse(props,0,0);Check(props.GetStat(DrivenProperty.MountSpeed)==50f,"unmounted horse recovers base");
    }
}
