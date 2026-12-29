using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckAnnals27(UnitKind a)
    {
        var b=new Book(38429);
        Check(b.AnnalPages("").Single().Contains("尚无"),"empty annals");
        b.Reconcile(Stock(a,1));
        var person=b.All.Single();
        b.Active.Remove(person.Kind);person.Exit=Commission.Granted;person.LeftDay=9;
        Commission.NoteCommission(person,"二月初九");
        b.Reports.Add(new WarReport{Own=false,Title="别部守城",Day=4,Date="二月初四"});
        b.Reports.Add(new WarReport{Own=true,Title="旧寨 · 夜战",Day=5,Date="二月初五"});
        b.Reports.Add(new WarReport{Own=true,Title="陈留 · 攻城战 · 胜利",Day=7,Date="二月初七",Wounded=2});
        b.Reports.Add(new WarReport{Own=true,Title="邺城 · 自动战斗",Day=8,Date="二月初八"});
        b.AnnalBattle(0,true,"never","远方将");
        b.AnnalBattle(2,true,"hero_1","张辽");
        b.AnnalBattle(2,false,null,null);
        b.AnnalBattle(3,false,"hero_1","张辽");
        Check(b.AnnalPages("别部").Single().Contains("未找到") &&
              b.AnnalPages("旧军报").Single().Contains("旧寨") &&
              !b.AnnalPages("旧军报").Single().Contains("亲历"),"old reports are not eyewitness accounts");
        Check(b.AnnalPages("亲历 张辽").Single().Contains("陈留") &&
              b.AnnalPages("初胜").Single().Contains("负伤 2") &&
              !b.AnnalPages("初胜").Single().Contains("自动战斗"),"observed field and first win, distinct from simulation");
        Check(b.AnnalPages("册封").Single().Contains(person.Name) &&
              b.AnnalPages("册封").Single().Contains("二月初九"),"commission from existing service history");
        b.AnnalValue("kingdom","势力","未属势力",5,"初五");
        b.AnnalValue("kingdom","势力","蜀",8,"初八");
        b.AnnalValue("kingdom","势力",null,10,"初十");
        b.AnnalValue("kingdom","势力","蜀",11,"十一");
        b.AnnalValue("wife","婚姻","",8,"初八");
        b.AnnalValue("wife","婚姻","陈氏",9,"初九");
        Check(b.AnnalPages("势力 蜀").Single().Contains("初八") && !b.AnnalPages("势力").Single().Contains("十一") &&
            b.AnnalPages("婚姻").Single().Contains("陈氏"),"identity changes and unavailable observations");
        b.AnnalGroup("f/","城池",new Dictionary<string,string>{{"old","南阳"}},8,"初八");
        b.AnnalGroup("f/","城池",new Dictionary<string,string>{{"new","成都"}},9,"初九");
        b.AnnalGroup("c/","同伴",new Dictionary<string,string>(),8,"初八");
        b.AnnalGroup("c/","同伴",new Dictionary<string,string>{{"officer","典韦"},{"reward","重复记录"}},9,"初九",k=>k=="reward");
        Check(b.AnnalPages("城池").Single().Contains("不再领有南阳") &&
              b.AnnalPages("城池").Single().Contains("家族领有成都") &&
              b.AnnalPages("同伴").Single().Contains("典韦") && !b.AnnalPages("重复记录").Single().Contains("初九"),
              "real changes only, promoted officer not duplicated");
        b.NoteAnnalOnce("o/1",20,"廿日","结义 · 与庞德结为手足");
        b.NoteAnnal(19,"十九","长篇 "+new string('甲',560)+"末句");
        var pages=b.AnnalPages("");
        Check(pages.All(x=>x.Split('\n').Length<=13 && x.Split('\n').All(line=>line.Length<=23)) &&
              pages.First().Contains("廿日") && String.Join("",pages).Contains("末句"),"annal paging, order, complete text");
        var restored=Storage.Unpack(Storage.Pack(b));
        restored.NoteAnnalOnce("o/1",21,"廿一","结义 · 重复");
        restored.AnnalGroup("f/","城池",new Dictionary<string,string>{{"new","成都"}},21,"廿一");
        restored.AnnalValue("kingdom","势力","蜀",22,"廿二");
        Check(restored.AnnalPages("").SequenceEqual(pages),"annal round trip and snapshot deduplication");
        restored.Reports.Add(new WarReport{Own=true,Title="再次交手",Day=25,Date="廿五"});
        restored.AnnalBattle(4,true,"hero_1","张辽");
        Check(!restored.AnnalPages("初胜").Single().Contains("再次交手"),"first win survives reload");

        var owner=new MusterBehavior();
        var events=new Book(85);
        BattleSet(owner,"book",events);
        BattleSet(owner,"live",true);
        BattleSet(owner,"annalReady",true);
        for(int i=0;i<3;i++)
        {
            var battle=BattleObject<MapEvent>();
            var report=new WarReport{Own=true,Title="现场"+i,Date="当日",Day=i};
            events.Reports.Add(report);
            if(i!=1)owner.AnnalDeployed(battle);
            owner.RecordAnnalBattle(battle,report,i!=2);
        }
        Check(events.AnnalPages("亲历").Single().Contains("现场0") &&
            !events.AnnalPages("亲历").Single().Contains("现场1") &&
            !events.AnnalPages("亲历").Single().Contains("现场2"),"player deployment plus live battle required");

        // Check this build's real YiGu tenure shape without opening a save or creating any hero.
        string path=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(Campaign).Assembly.Location),
            "..","..","Modules","YiGuThreeKingdoms","bin","Win64_Shipping_Client","Yigu.ThreeKingdoms.dll"));
        var assembly=Assembly.LoadFrom(path);
        const string prefix="YiGu.ThreeKingdoms.Modules.";
        var kind=assembly.GetType(prefix+"LZ201OfficialSystem.OfficeKind",true);
        var tenure=FormatterServices.GetUninitializedObject(assembly.GetType(prefix+"LZ201OfficialSystem.UnifiedOfficeTenure",true));
        BattleSet(tenure,"Category",Convert.ToInt32(Enum.Parse(kind,"Military")));
        BattleSet(tenure,"SeatId","test27");
        BattleSet(tenure,"TitleAtGrant","校尉");
        BattleSet(tenure,"TermId","test-27-term");
        BattleSet(tenure,"HistoricalReference",true);
        AnnalYiGu.RecordOffice(b,tenure,51,"首日");
        Check(b.AnnalPages("校尉").Single().Contains("未找到"),"reference office omitted");
        BattleSet(tenure,"HistoricalReference",false);
        AnnalYiGu.RecordOffice(b,tenure,51,"首日");
        BattleSet(tenure,"Ended",true);
        AnnalYiGu.RecordOffice(b,tenure,52,"翌日");
        Check(b.AnnalPages("军职").Single().Contains("校尉") && b.AnnalPages("军职").Single().Contains("离任") &&
            b.AnnalPages("军职").Single().Contains("原日未详") && !b.AnnalPages("入仕").Single().Contains("翌日"),
            "actual YiGu appointment and end without fabricated date or duplicate");
        var camp=assembly.GetType(prefix+"OfficialPositionSystem.CampaignBehaviors.PlayerInCampCampaignBehavior",true);
        var oath=assembly.GetType(prefix+"TaoYuanOath.CampaignBehaviors.TKOathBehavior",true);
        var get=oath.GetMethod("GetOath",new[]{typeof(Hero)});
        Check(camp.GetMethod("HasPlayerCompletedEnrollParty",Type.EmptyTypes)!=null && camp.GetProperty("BelongingPartyLeader")!=null &&
            get!=null && get.ReturnType.GetProperty("Brotherhoods")!=null && get.ReturnType.GetProperty("OathDate")!=null,
            "actual YiGu oath and service accessors");
        Console.WriteLine("PASS annals, old reports, career, first win, family, search, paging and YiGu tenure.");
    }
}
