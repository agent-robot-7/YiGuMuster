using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TaleWorlds.Core;
using TaleWorlds.CampaignSystem.Party;
using YiGuMuster;

internal static partial class Scenarios
{
    static Roll Stock(UnitKind k,int n,int hurt=0,int day=41)
    {
        var r=new Roll { Day=day,Date="建安六年二月十三" };
        if(n!=0) {r.Get(k).Count=n;r.Get(k).Wounded=hurt;}
        return r;
    }
    static Transfer Move(string city,Roll before,Roll after)
    {
        return new Transfer {Id="id"+city,Name=city,Owner="owner",Before=before,After=after};
    }
    static bool Sound(Book b)
    {
        var rows=b.Active.Values.SelectMany(l=>l).Concat(b.Posts.Values.SelectMany(l=>l))
            .Concat(b.All.Where(p=>p.Exit.Length!=0)).ToList();
        return rows.Distinct().Count()==rows.Count && rows.Count==b.All.Count &&
            b.All.All(p=>p==b.All[p.No-1]) &&
            b.Active.All(pair=>pair.Value.All(p=>p.Active&&p.Kind==pair.Key)) &&
            b.Posts.All(pair=>pair.Value.All(p=>p.Stationed&&p.Post==pair.Key));
    }
    static void Upgrade(UnitKind a,UnitKind b,UnitKind h,UnitKind archers,Book demo,string sample)
    {
        // One synthetic soldier serialized with the actual unmodified 1.0.0 DLL.
        const string legacy="H4sIAAAAAAAACuOOdNf1LS0uSS3SNcxhZmBgZGRgYABhtpdzep9Na+d7unPv0+3zDm1/tm3/y+aF0k929z3d0P9i+/zncxued2x7smvT09bdL1euedzQJPR0966n6zqftq59unPLk109z+Z0sDMwMPA83TXlaff8J7v6XkyezwMx7mn3/KetW2VzquIr80urMvJL4z3z0hLzSooq40MM43NLkzLz0lGUMjL8////P8hdRpi2KBzaroBsCZiPpJndNS8lKD8nBwAhko2I7AAAAA==";
        var store=new MemoryStore();
        store.Values.Add("yg_muster_1_count",1);store.Values.Add("yg_muster_1_0",legacy);
        var behavior=new MusterBehavior(); behavior.SyncData(store);
        var old=(Book)typeof(MusterBehavior).GetField("book",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(behavior);
        Check(old.All.Count==1 && old.Seed==876 && old.All[0].Name=="霍文" && old.All[0].Wounded &&
            old.All[0].EstimatedKills==0 && old.All[0].Kills==0 && old.Posts.Count==0,"v1 read");
        old=ViaSave(old);
        old.Reconcile(Stock(a,0),Move("蓟",Stock(a,0),Stock(a,1,1)));
        Check(old.All[0].Stationed && old.All.Count==1 && old.All[0].Days(52)==45,"v1 posted");
        old.CheckPost("id蓟","owner",Stock(a,1),Stock(a,1));
        old.Reconcile(Stock(a,1),Move("蓟",Stock(a,1),Stock(a,0)));
        Check(!old.All[0].Wounded && old.All.Single().Name=="霍文"&&old.All[0].Active,"healed return");

        var book=new Book(918);
        book.Reconcile(Stock(h,100,4));
        var originals=book.All.Select(p=>p.Name+p.Bio).ToList();
        book.All[99].Kills=8;book.All[99].EstimatedKills=3;
        var send=Move("洛阳",Stock(h,50),Stock(h,80,2));
        book.Reconcile(Stock(h,70,2),send);
        Check(Sound(book) && book.Members(h.Id).Count==70&&book.Posts["id洛阳"].Count==30 &&
            book.Posts["id洛阳"].Count(p=>p.Wounded)==2 && book.All.Last().Stationed,"100 to 70/30");
        book=ViaSave(book);
        book.Reconcile(Stock(h,80,3),Move("洛阳",Stock(h,80,2),Stock(h,70,1)));
        Check(book.All.Count==100&&book.Members(h.Id).Count==80&&book.Posts["id洛阳"].Count==20 &&
            book.Posts["id洛阳"].Count(p=>p.Wounded)==1&&Sound(book),"return ten");
        book.Reconcile(Stock(h,65,3),Move("蓟",Stock(h,0),Stock(h,15)));
        var ji=book.Posts["id蓟"].ToList();
        book.Reconcile(Stock(h,85,4),Move("洛阳",Stock(h,70,1),Stock(h,50)));
        Check(book.All.Last().Active && book.All.Last().Kills==8 && book.All.Last().EstimatedKills==3 &&
            book.All.Count==100&&book.Posts.Count==1&&ji.All(p=>p.Post=="id蓟"),"two towns, keep kills");
        book=ViaSave(book);
        book.Reconcile(Stock(h,100,4),Move("蓟",Stock(h,15),Stock(h,0)));
        Check(Sound(book)&&book.All.All(p=>p.Active)&&originals.SequenceEqual(book.All.Select(p=>p.Name+p.Bio)),"roundtrip all names");
        book.Reconcile(Stock(h,103,4),Move("洛阳",Stock(h,50),Stock(h,47)));
        Check(book.All.Count==103 && book.All.Last().Source.Contains("洛阳"),"unknown garrison troops registered once");
        book.Reconcile(Stock(h,103,4),Move("洛阳",Stock(h,50),Stock(h,53)));
        Check(book.All.Count==103 && book.Posts.Count==0,"unmatched garrison increase");
        book.Reconcile(Stock(h,103,4),Move("洛阳",Stock(h,53),Stock(h,50)));
        Check(book.All.Count==103&&book.Posts.Count==0,"unmatched garrison decrease");
        book.Reconcile(Stock(h,100,4),Move("蓟",Stock(h,0),Stock(h,3)));
        book.CheckPost("id蓟","owner",Stock(h,2),Stock(h,0));
        Check(book.Posts["id蓟"].Count==2&&book.All.Count(p=>p.Exit=="离队")==1,"garrison shrunk");
        book.CheckPost("id蓟","other",Stock(h,5),Stock(h,0));
        Check(book.Posts.Count==0&&book.All.Count(p=>p.Exit=="离队")==3&&Sound(book),"conquest");
        var split=new Book(57);
        split.Reconcile(Stock(a,4,1));
        var mixed=Stock(a,2,1);mixed.Change(a,b,2);
        split.Reconcile(mixed,Move("成都",Stock(b,0),Stock(b,2)));
        Check(split.All.Count==4&&split.Posts["id成都"].All(p=>p.Kind==b.Id&&p.Initial==a.Label)&&Sound(split),"promote and post");
        var incoming=Stock(a,2,1);incoming.Get(b).Count=2;
        split.Reconcile(incoming,Move("成都",Stock(b,2),Stock(b,0)));
        Check(split.Posts.Count==0&&split.All.Count==4&&Sound(split),"return promoted");

        var fight=new Book(824);
        fight.Reconcile(Stock(h,9,1));
        var main=Stock(h,7,1);main.Get(a).Count=3;
        fight.Reconcile(main,Move("洛阳",Stock(h,0),Stock(h,2)));
        var field=new BattleLedger(fight,444);
        var s1=new object();var s2=new object();
        var first=field.Bind(s1,h.Id);var second=field.Bind(s2,h.Id);
        Check(first!=second && first==field.Bind(s1,h.Id)&&!first.Wounded&&!second.Wounded,"identity");
        field.Tally(s1,h.Id);field.Tally(s1,h.Id);field.Tally(s2,h.Id);
        field.Lost(s1,h.Id,true);field.Lost(s2,h.Id,false);
        for(int i=0;i<50;i++) field.Tally(null,h.Id);
        field.Tally(null,b.Id);
        var result=Stock(h,6,2);result.Get(h).Deaths=1;result.Get(a).Count=3;
        field.Commit(result,result.Date,"野战");field.Commit(result,result.Date,"野战");
        fight.Reconcile(result);
        Check(first.Kills==2&&first.Exit=="阵亡"&&second.Kills==1&&second.Wounded,"killed and injured identities");
        Check(fight.All.Sum(p=>p.Kills)==3&&fight.All.Sum(p=>p.EstimatedKills)==50,"one credit per death");
        Check(fight.All.Where(p=>p.Wounded||!p.Active||p.Kind!=h.Id).All(p=>p.EstimatedKills==0),"exclude ineligible");
        Check(fight.All.Count(p=>p.EstimatedKills>0)>1 && Sound(fight),"random share");
        Check(CombatHooks.Opposed(BattleSideEnum.Attacker,BattleSideEnum.Defender) &&
             !CombatHooks.Opposed(BattleSideEnum.Attacker,BattleSideEnum.Attacker),"hostile sides");
        Check(CombatHooks.Confirmed(true,true,false,true,true) &&
            !CombatHooks.Confirmed(true,true,false,false,true) && !CombatHooks.Confirmed(true,true,true,true,true)
            &&!CombatHooks.Confirmed(false,true,false,true,true)&&!CombatHooks.Confirmed(true,true,false,true,false),
            "simulation requires matching death; ignore knockouts, allies and real-time hits");
        fight=ViaSave(fight);
        Check(fight.All.Sum(p=>p.EstimatedKills)==50&&fight.All.Sum(p=>p.Kills)==3,"kills persist");

        // A populated sample uses the same domain operations and renderer as the DLL.
        var roll=new Roll{Day=37,Date="建安六年二月初九"};
        foreach(var p in demo.All.Where(p=>p.Active))
        {
            var group=roll.Get(new UnitKind{Id=p.Kind,Label=p.Unit});
            group.Count++;if(p.Wounded) group.Wounded++;
        }
        var battle=new BattleLedger(demo,1);
        var star=new object();var featured=battle.Bind(star,h.Id);
        for(int i=0;i<6;i++)battle.Tally(star,h.Id);
        for(int i=0;i<5;i++)battle.Tally(null,h.Id);
        for(int i=0;i<4;i++)battle.Tally(null,archers.Id);
        for(int i=0;i<9;i++)battle.Tally(null,a.Id);
        battle.Commit(roll,roll.Date,"襄阳城外野战");
        roll.Date="建安六年二月初十";roll.Day=38;
        roll.Get(h).Count-=3;roll.Get(h).Wounded--;
        demo.Reconcile(roll,Move("洛阳",Stock(h,11),Stock(h,14,1)));
        roll.Date="建安六年二月十一";roll.Day=39;
        roll.Get(archers).Count-=2;
        demo.Reconcile(roll,Move("襄阳",Stock(archers,0),Stock(archers,2)));
        roll.Date="建安六年二月十三";roll.Day=41;
        roll.Get(h).Count++;
        demo.Reconcile(roll,Move("洛阳",Stock(h,14,1),Stock(h,13,1)));
        Check(demo.All.Count==32&&demo.Posts.Count==2&&Sound(demo),"sample");
        Check(featured.Active&&featured.History.Any(line=>line.Contains("调回")),"sample veteran returned");
        menu=new Menu(demo,41,roll.Date,"陈昭");menu.Open();Choose("驻军名册");Choose("洛阳");
        Check(list.InquiryElements.Count==2,"post filter");menu.Open();Choose("战绩排行");
        Check(list.InquiryElements.First().Identifier==featured,"top kills");
        menu.Open();Choose("搜索全册");search.AffirmativeAction("洛阳");menu.Step();
        Check(list.InquiryElements.Count>=2,"search locations");menu.Close();
        CheckSampleWindow(demo,featured);
        demo.Active[featured.Kind].Remove(featured);
        featured.Exit=Commission.Granted;featured.LeftDay=42;
        featured.Note("建安六年二月十四","册封为同伴 · "+featured.Unit+" · 军籍 "+featured.Number);
        Career.First(featured,"建安六年二月十四",false,14,false,false,true,true);
        var siege=new BattleLedger(demo,76);
        siege.HeroAction(featured,true,false);
        siege.HeroAction(featured,true,false);
        siege.Bind(new object(),a.Id);
        siege.Commit(roll,"建安六年二月十八","虎牢关 · 守城战 · 对阵曹操 · 胜利");
        featured.Career.Refresh(featured,"建安六年二月十八",15,true,false,true,true);
        featured.Career.Refresh(featured,"建安六年二月廿一",15,false,false,true,true);
        var raid=new BattleLedger(demo,77);
        raid.HeroAction(featured,false,false);
        raid.Commit(roll,"建安六年二月廿五","新野附近 · 迎击敌袭 · 对阵张辽 · 敌军撤退");
        var attack=new BattleLedger(demo,78);
        attack.HeroAction(featured,true,true);
        attack.Commit(roll,"建安六年三月初七","宛城 · 攻城战 · 对阵曹仁 · 胜利 · 自动战斗");
        File.WriteAllText(sample,Report.Render(demo,"陈昭","建安六年三月初七",65,true),new UTF8Encoding(false));
        ExercisePosts(h);
    }
    private static void ExercisePosts(UnitKind unit)
    {
        var book=new Book(894);
        int[] stock={120,0,0,0},wounds={18,0,0,0};
        book.Reconcile(Stock(unit,120,18));
        var rnd=new Random(18);
        for(int turn=0;turn<250;turn++)
        {
            int city=rnd.Next(1,4);
            bool send=rnd.Next(2)==1;
            int source=send?0:city;
            int injuries=rnd.Next(0,Math.Min(wounds[source],6)+1);
            int count=injuries+rnd.Next(0,Math.Min(stock[source]-wounds[source],14)+1);
            int sign=send?1:-1;
            Roll before=Stock(unit,stock[city],wounds[city]);
            stock[0]-=count*sign; wounds[0]-=injuries*sign;
            stock[city]+=count*sign;wounds[city]+=injuries*sign;
            var after=Stock(unit,stock[city],wounds[city]);
            book.Reconcile(Stock(unit,stock[0],wounds[0]),Move(city.ToString(),before,after));
            if(turn%23==0) book=Storage.Unpack(Storage.Pack(book));
            Check(book.All.Count==120&&book.All.All(p=>p.Exit.Length==0)&&Sound(book)&&
                Enumerable.Range(0,4).All(s=>book.All.Count(p=>p.Post==(s==0?"":"id"+s))==stock[s] &&
                    book.All.Count(p=>p.Post==(s==0?"":"id"+s) && p.Wounded)==wounds[s]),
                    "250 mixed transfers with saves, step "+turn);
        }
    }
}
