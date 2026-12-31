using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void Grouping29(Dictionary<string,object> views)
    {
        var book=new Book(29015);
        var roll=new Roll {Day=2,Date="建安九年八月初六"};
        var records=new Dictionary<string,UnitFacet>();
        Action<string,string,string,int,string,int> add=(id,kind,role,tier,culture,number)=>{
            roll.Get(new UnitKind{Id=id,Label=kind}).Count=number;
            records.Add(id,new UnitFacet{Category=role,Tier=tier,CultureId=culture,CultureName=culture});
        };
        add("xiliang","西凉铁骑","长杆骑兵",6,"雍凉",11);
        add("hubao","虎豹骑","长杆骑兵",7,"兖州",7);
        add("yong","幽州义勇","单手步兵",2,"幽州",4);
        add("baima","白马义从","弓骑兵",7,"幽州",9);
        add("qing","青州弓手","弓箭手",4,"青州",5);
        add("a","汉材官","单手步兵",3,"兖州",4);
        add("b","汉材官","单手步兵",3,"幽州",3);
        book.Reconcile(roll);
        foreach(var p in book.All)
        {
            p.Kills=(p.No*13)%19;
            if(p.No%7==0)p.CustomTitle="破阵先锋";
            if(p.No%5==0)p.Memo="南营";
        }
        var last=book.All.Last(p=>p.Kind=="hubao");
        last.CustomTitle="虎牢卫士";last.Name="张衡";last.Favorite=true;
        var first=book.All.First(p=>p.Kind=="xiliang");
        var old=UnitFacet.Provider;
        int accessed=0;
        UnitFacet.Provider=id=>{accessed++;return records.ContainsKey(id)?records[id]:null;};
        try
        {
            var vm=new RosterVM(book,305,"建安十年六月十二","陈昭",_=>{},(id,no)=>"");
            Check(vm.GroupName && vm.Groups.Count==8&&vm.Groups.Count(x=>x.Title.StartsWith("汉材官"))==2,"same troop name never merges different templates");
            vm.Groups.Single(x=>x.Key=="a").ExecuteChoose();
            Check(vm.Soldiers.Count==4&&vm.Soldiers.All(x=>x.Person.Kind=="a"),"ID-based name group");
            vm.ExecuteAll();vm.ExecuteGroupRole();
            Check(vm.GroupRole&&vm.Groups.Count==10&&!vm.GroupPaged&&vm.Groups.Skip(1).Select(x=>x.Title).SequenceEqual(YiGuTroops.Branches.Names),"all nine training types");
            vm.Groups.Single(x=>x.Title=="长杆骑兵").ExecuteChoose();
            Check(vm.ListHeader.Contains("18 人")&&vm.Soldiers.All(x=>x.Person.Kind=="xiliang"||x.Person.Kind=="hubao"),"role combines matching troops");
            vm.ExecuteBatch();
            views["by-role"]=CaptureDesk(vm);
            vm.ExecuteSelectAll();views["select-all"]=CaptureDesk(vm);
            Check(vm.SelectAllLabel=="已全选" && book.All.Count(p=>p.Squad)==18&&book.All.All(p=>p.Squad==(p.Kind=="xiliang"||p.Kind=="hubao")),
                "select all includes 18 across three pages and no other roles");
            vm.ExecuteBatch();
            vm.ExecuteAll();vm.ExecuteGroupRank();vm.Groups.Single(g=>g.Title=="7 阶").ExecuteChoose();
            views["by-rank"]=CaptureDesk(vm);
            Check(vm.Groups[1].Title=="7 阶"&&vm.ListHeader.Contains("16 人"),"highest rank first");
            vm.SearchText="西凉铁骑";
            Check(vm.IsEmpty&&vm.GroupFiltered&&vm.ListHeader.Contains("0 人")&&vm.Groups.Any(x=>x.Active&&x.Title=="7 阶"),"empty search does not leak a different tier");
            vm.ExecuteClear();Check(vm.ListHeader.Contains("16 人"),"clear search within group");
            vm.ExecuteAll();vm.ExecuteGroupCulture();vm.Groups.Single(x=>x.Title=="幽州").ExecuteChoose();
            views["by-culture"]=CaptureDesk(vm);
            Check(vm.ListHeader.Contains("16 人")&&vm.Groups.Count==5,"culture scope");
            vm.SearchText="南营";vm.ExecuteBatch();vm.ExecuteSelectAll();
            Check(book.All.All(p=>p.Squad==(p.Kind=="xiliang"||p.Kind=="hubao"||records[p.Kind].CultureId=="幽州"&&p.Memo=="南营")),
                "culture plus search constrains cross-page selection");
            vm.ExecuteBatch();vm.ExecuteClear();vm.ExecuteAll();
            Check(vm.GroupCulture&&!vm.GroupFiltered&&vm.ListHeader.Contains("43 人")&&accessed==7,"complete roster, cached by template");
            vm.ExecuteGroupName();
            views["by-name"]=CaptureDesk(vm);
            vm.OnFinalize();
            var sample=book.All.Last(x=>x.Kind=="xiliang");
            sample.Name="陈畯";sample.Kills=7;sample.Battles=10;
            sample.Source="酒馆招募 · 武威";
            sample.History.Clear();sample.Wounds=1;
            sample.Note(roll.Date,"酒馆招募 · 武威 · 西凉铁骑");
            sample.Note("建安九年八月下旬","随军 · 阳关附近 · 追击马贼");
            sample.Note("建安九年九月初五","参战 · 武威附近 · 野战防守 · 胜利");
            sample.Note("建安九年十月初三","参战 · 长安 · 攻城战 · 胜利");
            sample.Note("建安九年十月廿一","负伤 · 潼关守城战");
            sample.Note("建安九年十一月初四","伤愈 · 返回主队");
            sample.Note("建安九年十一月中旬","参战 · 宛城附近 · 野战进攻 · 击杀 2");
            sample.Note("建安九年 冬 十二月 中旬","参战 · 博望附近 · 野战进攻 · 对阵陈镇 · 胜利");
            var recruits=book.All.Where(x=>x.Kind=="xiliang"||x.Kind=="hubao"||x.Kind=="qing"||x.Kind=="baima").ToList();
            Check(book.CreateCorps("同甘营","建安九年 冬 十二月 中旬",recruits)==null,"organize example company");
            vm=new RosterVM(book,305,"建安十年六月十二","陈昭",_=>{},(id,no)=>"");
            vm.SearchText="#"+sample.Number;
            Check(vm.HasOwnCamp&&vm.Card.Person==sample,"open profile with active camp");
            vm.ExecuteOwnCamp();
            views["camp-home"]=CaptureDesk(vm);
            Command27(vm,"现役成员");
            Check(vm.Card.Person==sample&&vm.GroupName&&vm.Groups.Count==5,"four types in camp and selected profile");
            views["camp-roster"]=CaptureDesk(vm);
            vm.Groups.Single(g=>g.Key=="xiliang").ExecuteChoose();
            Check(vm.Card.Person==sample&&vm.Card.HistoryRows.Count==5,"filtered member detail");
            views["history-tags"]=CaptureDesk(vm);
            Check(vm.Card.HistoryRows[1].HistoryBattle && !vm.Card.HistoryRows[1].HistoryLine.StartsWith("参战") &&
                  vm.Card.HistoryRows[1].HistoryLine.Contains("胜利") && vm.Card.HistoryRows[4].HistoryFate,
                  "distinct service labels without repeating the battle heading");
            var card=vm.Card;
            card.ExecuteToggleHistory();
            Check(!card.ShowLife && card.HistoryRows.Count==8 && card.CanOlder && card.HistoryPage=="1 / 2","expand service history");
            views["history-expanded"]=CaptureDesk(vm);
            card.ExecuteOlder();
            Check(card.HistoryRows.Count==1 && card.HistoryRows[0].HistoryOrigin,"expanded last page");
            card.ExecuteToggleHistory();
            Check(card.ShowLife && card.HistoryRows.Count==4 && card.HistoryRows.Last().HistoryOrigin,"collapse with last record visible");
            card.ExecuteToggleHistory();
            Check(!card.ShowLife && card.HistoryRows.Count==1,"restore previous expanded location");
            card.ExecuteNewer();card.ExecuteToggleHistory();
            Check(card.HistoryRows.Count==5 && !card.CanNewer && card.HistoryRows[0].HistoryCamp,"return to first ledger page");
            vm.OnFinalize();
            var unit=book.CorpsOf(sample);
            string serial="#"+sample.Number;
            Check(book.NameCorps(unit,serial+"营")==null,"numbered camp name");
            vm=new RosterVM(book,305,"建安十年六月十二","陈昭",_=>{},(id,no)=>"");
            vm.SearchText=serial;
            Check(vm.Soldiers.Count==1 && vm.Card.Person==sample,"exact ID overrides matching unit names for select all");
            vm.SearchText="部曲 "+serial;
            Check(vm.ListHeader.Contains("32 人"),"explicit camp search still works");
            Check(book.NameCorps(unit,"同甘营")==null,"restore example name");
            vm.OnFinalize();
            last.Post="city1";last.PostName="许昌";first.Post="city2";first.PostName="武威";
            vm=new RosterVM(book,305,"建安十年六月十二","陈昭",_=>{},(id,no)=>"");
            vm.Sections[1].ExecuteChoose();
            Check(vm.StationTabs&&vm.GroupPost&&vm.Groups.Count==3,"garrison default is still settlement");
            vm.ExecuteGroupRole();Check(vm.GroupRole&&vm.Groups.Count==10,"switch garrison to native role");
            vm.ExecuteGroupPost();Check(vm.Groups.Any(x=>x.Title=="许昌"),"restore garrison location");
            vm.Sections[0].ExecuteChoose();Check(vm.GroupName&&vm.TroopTabs,"garrison grouping does not change party filter");
            vm.ExecuteReports();vm.ExecuteGroupRole();
            Check(vm.ReportTabs&&!vm.TroopTabs&&!vm.StationTabs&&vm.GroupName,"battle list keeps distinct controls");
            vm.OnFinalize();
            records["a"].CultureName="卡拉德";
            records["b"].CultureId="neutral_culture";
            records["b"].CultureName="中立";
            vm=new RosterVM(book,305,"今日","陈昭",_=>{},(id,no)=>"");
            vm.ExecuteGroupCulture();
            vm.Groups.Single(g=>g.Title=="其他").ExecuteChoose();
            Check(vm.Soldiers.Count==7 && vm.Groups.Last().Title=="其他" && !vm.Groups.Any(g=>g.Title.Contains("卡拉德")),"merge neutral ID and localized fallback");
            vm.OnFinalize();
            records["a"].CultureId=records["a"].CultureName="兖州";
            records["b"].CultureId=records["b"].CultureName="幽州";
            records.Remove("yong");
            records["b"].Tier=0;
            vm=new RosterVM(book,305,"今日","陈昭",_=>{},(id,no)=>"");
            vm.ExecuteGroupRank();
            Check(vm.Groups.Last().Title=="阶数未详"&&vm.Groups.Any(g=>g.Title=="0 阶"),"unresolved tier distinct from tier zero");
            vm.ExecuteGroupCulture();vm.Groups.Single(g=>g.Title=="其他").ExecuteChoose();
            Check(vm.Soldiers.Count==4&&vm.Soldiers.All(x=>x.Person.Kind=="yong"),"missing metadata never drops soldiers");
            vm.OnFinalize();
        }
        finally {UnitFacet.Provider=old;}
    }
}
