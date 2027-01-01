using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.CampaignSystem;
using YiGuMuster;

internal static class TestEntry
{
    static int Main(string[] args)
    {
        string bin=args[0];
        AppDomain.CurrentDomain.AssemblyResolve += (s,e)=>{
            string name=new AssemblyName(e.Name).Name;
            if(name=="TaleWorlds.MountAndBlade.View")
                return Assembly.LoadFrom(Path.Combine(bin,"..","..","Modules","Native","bin","Win64_Shipping_Client",name+".dll"));
            if(name=="0Harmony" || name.StartsWith("MonoMod.") || name.StartsWith("Mono.Cecil"))
            {
                string lib=Path.Combine(args[3],name+".dll");
                return File.Exists(lib)?Assembly.LoadFrom(lib):null;
            }
            if(!name.StartsWith("TaleWorlds.",StringComparison.Ordinal) && name!="System.Numerics.Vectors") return null;
            string file=Path.Combine(bin,name+".dll");
            return File.Exists(file)?Assembly.LoadFrom(file):null;
        };
        try {
            if(args.Length>4 && args[4]=="field-scan")
            {
                Scenarios.FieldScanTests53();
                Console.WriteLine("PASS field patrols, sight range, approach, friendly battles, sieges, raids and army attachment.");
            }
            else if(args.Length>4 && args[4]=="field-retreat")
            {
                Scenarios.CheckWithdrawal54();
                Console.WriteLine("PASS withdrawal checks in isolated campaign.");
            }
            else Scenarios.TestWithDetachedAgents(args[1],args[2]);
            return 0;
        }
        catch(Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
internal sealed class MemoryStore:IDataStore
{
    public bool IsSaving {get;set;}
    public bool IsLoading {get{return !IsSaving;}}
    public Dictionary<string,object> Values=new Dictionary<string,object>();
    public bool SyncData<T>(string key,ref T value)
    {
        if(IsSaving) {Values.Add(key,value);return true;}
        if(!Values.ContainsKey(key)) return false;
        value=(T)Values[key];return true;
    }
}
internal static partial class Scenarios
{
    static int checks;
    static void Check(bool ok,string msg)
    {
        checks++;
        if(!ok) throw new Exception("FAILED "+msg);
    }
    static string Clean(string value) {return value.Substring(value.IndexOf('}')+1);}
    static string[] Pool(XmlElement c,string tag)
    {
        return c==null?new string[0]:c.SelectNodes(tag+"/name").Cast<XmlElement>()
            .Select(x=>Clean(x.GetAttribute("name"))).Where(s=>s.Length>0&&s.Length<=3&&s.All(ch=>ch>=0x3400&&ch<=0x9fff)).ToArray();
    }
    static List<UnitKind> ReadKinds(string folder)
    {
        var cultures=new XmlDocument();
        cultures.Load(Path.Combine(folder,"sg_spcultures.xml"));
        var kinds=new List<UnitKind>();
        foreach(string file in Directory.GetFiles(Path.Combine(folder,"sg_spnpccharacters"),"lz201_troops_*.xml").OrderBy(s=>s))
        {
            var doc=new XmlDocument();doc.Load(file);
            foreach(XmlElement unit in doc.SelectNodes("//NPCCharacter"))
            {
                string id=unit.GetAttribute("id"),region=unit.GetAttribute("culture").Replace("Culture.","");
                var c=(XmlElement)cultures.SelectSingleNode("//Culture[@id='"+region+"']");
                string group=unit.GetAttribute("default_group");
                bool woman=unit.GetAttribute("is_female")=="true";
                int level;Int32.TryParse(unit.GetAttribute("level"),out level);
                kinds.Add(new UnitKind{Id=id,Label=Clean(unit.GetAttribute("name")),Culture=region,
                    Surnames=Pool(c,"clan_names"),Given=Pool(c,woman?"female_names":"male_names"),Female=woman,
                    Ranged=group=="Ranged"||group=="HorseArcher",Mounted=group=="Cavalry"||group=="HorseArcher",Tier=level/5});
            }
        }
        return kinds;
    }
    static Book ViaSave(Book b)
    {
        var field=typeof(MusterBehavior).GetField("book",BindingFlags.NonPublic|BindingFlags.Instance);
        var a=new MusterBehavior();
        var store=new MemoryStore {IsSaving=true};
        field.SetValue(a,b);
        a.SyncData(store);
        Check(store.Values.Values.All(x=>x is int || (x is string && ((string)x).Length<=Storage.Size)),"save primitives");
        var other=new MusterBehavior();
        store.IsSaving=false;
        other.SyncData(store);
        var c=(Book)field.GetValue(other);
        Check(c.Initialized==b.Initialized && c.Seed==b.Seed && c.All.Count==b.All.Count,"book");
        Check(Report.Render(b,"同名","今日",41,true)==Report.Render(c,"同名","今日",41,true),"all visible fields survive save");
        Check(c.All.Select(p=>p.Kind).SequenceEqual(b.All.Select(p=>p.Kind)) && c.Names.SetEquals(b.Names)
            && c.UsedStories.SetEquals(b.UsedStories),"indices");
        return c;
    }
    static InquiryData item;
    internal static void Run(string folder,string sample)
    {
        new MusterBehavior().SyncData(new MemoryStore());
        CheckCommand40();CheckMentor40();CheckHerald40();CheckPrizes52();CheckRewards40();CheckGear40();
        CheckCourierStorage53();CheckSortie53();CheckRelief53();CheckCourier53();CheckLookouts53();CheckIntel53();
        CheckFieldStorage54();CheckFieldActions54();CheckOrders54();
        CheckLevyLedger55();CheckLevyParty55();CheckLevyPurchase55();CheckLevyStorage55();CheckWarGrade55();
        CheckOfficerLine55();CheckUpgradeTree55(folder);
        CheckCommandPlan41();CheckParadeGear41();CheckPick41();CheckDossierLinks41();CheckRetreat41();CheckEquip41();CheckArmoryVisual41();CheckKitDrag41();
        CheckCommand42();CheckRosterFilters42();CheckHints42();CheckGenerals42();CheckDuty42();CheckPersonalDuty42();
        CheckLocalities43(folder);CheckMorale43();CheckAttributes43();CheckDrill50();
        CheckDeputy51();CheckDuties51();CheckReunion51();CheckCareer51();CheckWarMerit51();
        var kinds=ReadKinds(folder);
        Check(kinds.Count>350,"native troop templates");
        var a=kinds.First(k=>k.Label=="幽州募兵");
        var b=kinds.First(k=>k.Label=="幽州戈手");
        var c=kinds.First(k=>k.Label=="幽州披甲戈手");
        var h=kinds.First(k=>k.Label=="白马义从");
        var d=kinds.First(k=>k.Label=="佩剑舞姬");
        var g=kinds.First(k=>k.Label=="汉中弓手");
        var x=kinds.First(k=>k.Label=="西凉铁骑");
        Check(d.Female && h.Mounted && g.Ranged && a.Surnames.Length>0 && d.Given.Length>0,"culture");
        var book=new Book(18836);
        var r=new Roll { Day=0,Date="建安六年正月初二" };
        r.Get(a).Count=12;r.Get(a).Wounded=2;
        book.Reconcile(r);
        Check(book.All.Count==12&&book.All.All(p=>p.Source.Contains("初次")),"old save");
        Check(book.All.Select(p=>p.Name).Distinct().Count()==12 && book.UsedStories.Count==12,"personal");
        Check(book.All.Select(p=>p.Bio.Split('。')[0]).Distinct().Count()==12,"diverse openings");
        string first=book.All[2].Name,story=book.All[2].Bio;
        r=new Roll{Day=9,Date="建安六年正月十一"};
        r.Get(a).Count=7;r.Get(a).Wounded=1;r.Get(b).Count=3;r.Get(c).Count=2;
        r.Change(b,c,2);r.Change(a,b,5);
        r.Get(h).Count=4;r.Get(d).Count=3;
        for(int i=0;i<3;i++)r.Get(h).Received.Add("投奔公孙瓒 · 本部兵马 · 蓟附近");
        r.Get(h).Received.Add("领取属兵 · 第16阶军职赏兵 · 蓟");
        r.Get(d).Received.Add("战后解救入伍 · 新野附近");
        r.Get(d).Received.Add("军司马分配 · 中军大营 · 许昌");
        r.Get(d).Received.Add("将军调拨 · 许昌");
        r.Get(g).Count=7;r.Get(g).Captives=2;
        for(int i=0;i<7;i++) r.Get(g).UnitSignals.Add("应募于汉中");
        book.Reconcile(r);
        Check(book.All.Count==26 && book.All[2].Name==first && book.All[2].Bio==story &&
            book.All[2].Kind==c.Id && book.All[2].History.Count==3,"chain");
        Check(book.Members(g.Id).Count(p=>p.Source=="应募于汉中")==5 &&
            book.Members(g.Id).Count(p=>p.Source=="收编降俘")==2,"recruit details");
        Check(!book.All[0].Wounded&&book.All[1].Wounded&&book.All[0].History.Last().Contains("伤愈"),"recover");
        book=ViaSave(book);
        r=new Roll{Day=23,Date="建安六年正月廿五"};
        r.Get(a).Count=5;r.Get(a).Deaths=2;r.Get(a).PlaceOfLoss="野战";
        r.Get(b).Count=3;r.Get(c).Count=2;r.Get(h).Count=4;r.Get(h).Wounded=1;
        r.Get(d).Count=3;r.Get(g).Count=5;r.Get(g).Desertions=1;r.Get(g).Wounded=2;
        r.Get(x).Count=6;
        r.Get(x).Arrivals.Add(Intake.HireLabel("村庄招募","青石村","武威","张顺"));
        r.Get(x).Arrivals.Add(Intake.HireLabel("城镇招募","武威","","韩成"));
        for(int i=0;i<2;i++)r.Get(x).CaptiveSources.Add("俘虏收编 · 武威附近");
        r.Get(x).Captives=2;
        r.Get(x).Received.Add("新军大营调入 · 武威");
        r.Get(x).Received.Add("部队调入 · 马超军 · 武威");
        book.Reconcile(r);
        Check(book.All.Count(p=>p.Exit=="阵亡")==2&&book.All.Count(p=>p.Exit=="逃亡")==1&&
            book.All.Count(p=>p.Exit=="离队")==1&&book.All.Count(p=>p.Wounded)==3,"losses");
        Check(book.All.Where(p=>!p.Active).All(p=>p.Days(200)==23-p.JoinedDay),"days");
        r=new Roll{Day=29,Date="建安六年二月初一"};
        r.Get(a).Count=5;r.Get(b).Count=3;r.Get(c).Count=2;r.Get(h).Count=4;r.Get(h).Wounded=1;
        r.Get(d).Count=3;r.Get(g).Count=5;r.Get(g).Wounded=2;r.Get(x).Count=6;
        book.Reconcile(r);book=ViaSave(book);book.Reconcile(r);
        Check(book.All.Count==32&&book.Names.Count==32 && book.Active.Values.Sum(l=>l.Count)==28,"stable");
        Check(!Report.Render(book,"</script>\n\"","",41,true).Contains("</script>\\u000a"),"safe");
        InformationManager.IsAnyInquiryActiveInternal=()=>false;
        InformationManager.OnShowInquiry+=(inquiry,pause,focus)=>item=inquiry;
        CheckLastBlow(a);
        Upgrade(a,b,h,g,ViaSave(book),sample);
        r.Get(a).Arrivals.Add("应募于蓟");book.Reconcile(r);
        Check(book.All.Count==33&&book.Members(a.Id).Count==5&&book.All.Count(p=>p.Exit=="离队")==2&&
              book.All.Last().Active&&book.All.Last().Source=="应募于蓟","same-kind replacement");
        book.Reconcile(new Roll{Day=40,Date="次日"});
        Check(book.Active.Count==0&&book.All.Count(p=>p.Exit=="阵亡")==2,"empty party");
        var stress=new Book(207);var mass=new Roll{Day=1,Date="首日"};
        foreach(var k in kinds) { mass.Get(k).Count+=12;mass.Get(k).Wounded++; }
        stress.Reconcile(mass);
        int size=stress.All.Count;
        Check(size==kinds.Count*12 && size==stress.Names.Count && stress.All.All(p=>p.Bio.Length>20),"bulk");
        var packed=Storage.Pack(stress);
        Check(packed.Length>1,"split");
        stress=ViaSave(stress);stress.Reconcile(mass);
        Check(stress.All.Count==size&&stress.All.Count(p=>p.Wounded)==kinds.Count,"bulk stable");
        CheckContexts();
        CheckBindings();
        CheckLifetime();
        CheckChronicle();
        CheckUnifiedKills(a);
        CheckSquad();
        CheckWeb();
        CheckDesk(a,b);
        CheckColumnHooks();
        CheckColumnBattles();
        CheckColumnService(a,b);
        CheckMarch(a,b);
        CheckPrisonWatch();
        CheckGarrisonLinks(a,b);
        CheckPostBatches(a,b);
        CheckSelectAll29(a,b);
        CheckFriendJumps29();
        CheckElite();
        CheckFeatures26(a);
        CheckCompanion261(a);
        CheckRecall262(a,b);
        CheckRecallTransfer263();
        CheckLayout262();
        CheckSources(folder,a,b);
        CheckCart();
        CheckTavern264(a);
        CheckRoadRuntime(folder,a);
        CheckOrigins264(a,b);
        CheckFontSpacing();
        CheckComrades27(a,b);
        CheckCorps27(a,b);
        CheckCorpsExclusive29(a);
        CheckCampNavigate29();
        HistoryClassChecks29();
        CheckAnnals27(a);
        CheckArchive27(a,b);
        CheckHooks();
        CheckMusterKey();
        CheckNames(folder,h,a);
        CheckRoster(stress);
        CheckCommission(h,folder,kinds);
        Console.WriteLine("PASS {0} checks; {1} troop templates; {2} people; {3} save chunks; commission inquiry; demo 32",checks,kinds.Count,size,packed.Length);
    }
}
