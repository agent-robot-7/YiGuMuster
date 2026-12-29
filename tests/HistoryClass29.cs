using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void HistoryClassChecks29()
    {
        var row=new RosterChoiceVM("","",false,null);
        Action<string,string,int> expect=(raw,tag,mode)=>{
            row.TagHistory(raw);
            var flags=new[]{row.HistoryBattle,row.HistoryOrigin,row.HistoryCamp,row.HistoryFate,row.HistoryOther};
            Check(flags.Count(x=>x)==1 && flags[mode] && row.HistoryTag==tag && tag.Length==2,
                  "history row "+raw+" -> "+row.HistoryTag);
        };
        expect("建安六年 冬 十二月 中旬 · 参战 · 南阳郡一马县附近 · 野战进攻 · 对阵一世修","参战",0);
        expect("初八 · 随驻军 · 宛城 · 驻防负伤","随军",0);
        expect("随军 · 守城战 · 对阵袁绍","随军",0);
        expect("第 12 日 · 战功 · 击杀 8","战功",0);
        foreach(var source in new[]{"初次造册时已在队（来源未记录）","编入主队（来源未记录）","军需官领兵",
                    "第14阶军职赏兵","领取属兵","投奔赵云 · 本部兵马","村庄招募 · 新野","酒馆招募 · 邺",
                    "俘虏收编","收编降俘","战后解救入伍","从邺驻军调入","随机事件《阵亡将士》",
                    "当时的选择  参战","本次入伍  乡勇 × 2"})
            expect("建安元年 · "+source+" · 乡勇","入伍",1);
        expect("建安七年\n应募入伍 · 平原","入伍",1);
        expect("参与组建同甘营 · 开营元老","建营",2);
        expect("建安六年 · 编入同甘营","调防",2);
        expect("从同甘营调入白马营","调防",2);
        expect("从虎牢关调回主队 · 白马义从","调令",2);
        expect("奉调从邺归队 · 白马义从 · 负伤","调令",2);
        expect("撤销调令 · 留守邺","调令",2);
        expect("卸任 · 副将","职务",2);
        expect("晋升 · 义勇 → 枪兵","晋升",2);
        expect("册封为同伴 · 枪兵","册封",2);
        expect("建安六年 · 致命一击 · 武将 颜良","阵亡",3);
        expect("阵亡 · 易京","阵亡",3);
        expect("廿一 · 同伴负伤","负伤",3);
        expect("登记负伤","负伤",3);
        expect("建安三年 · 宛城 · 驻防负伤","负伤",3);
        expect("宛城 · 驻防伤愈","伤愈",3);
        expect("被俘 · 洛阳","被俘",3);
        expect("重获自由","获释",3);
        expect("赐号 · 驻防负伤","赐号",4);
        expect("备注 · 阵亡 · 假战场","纪事",4);
        expect(null,"纪事",4);

        var p=BindingSoldier(9);
        p.Exit="";
        p.Note("建安元年","酒馆招募 · 襄阳");
        p.Note("建安三年","参战 · "+new string('山',260)+" · 攻城战 · 击杀 16");
        var original=p.History.ToArray();
        var card=new SoldierCardVM(p,"",8);
        Check(card.HistoryRows.Count==5 && card.HistoryRows.All(x=>x.HistoryBattle) && card.CanOlder,"long record first page");
        var first=card.HistoryRows.Select(x=>x.HistoryLine).ToArray();
        card.ExecuteOlder();
        Check(card.HistoryRows.Count>=2 && card.HistoryRows.Take(card.HistoryRows.Count-1).All(x=>x.HistoryBattle) &&
              card.HistoryRows.Last().HistoryOrigin && !card.CanOlder,
              "continuation stays tied to its own history event");
        var combined=String.Concat(first.Concat(card.HistoryRows.Select(x=>x.HistoryLine)));
        Check(combined.Count(c=>c=='山')==260 && combined.Contains("击杀 16") && combined.Contains("襄阳"),
              "all continuation text survives the fifth row boundary");
        card.ExecuteNewer();
        Check(first.SequenceEqual(card.HistoryRows.Select(x=>x.HistoryLine)),"return to original five continuations");
        Check(original.SequenceEqual(p.History),"presentation leaves source history intact");

        foreach(int count in new[]{0,1,4,5,6,10,11})
        {
            var soldier=BindingSoldier(10);
            soldier.Exit="";
            for(int i=1;i<=count;i++)soldier.Note("建安三年","参战 · 战地"+i);
            var log=new SoldierCardVM(soldier,"",8);
            int pages=Math.Max(1,(count+4)/5);
            string[] expected=count==0?new[]{"尚无履历"}:
                Enumerable.Range(1,count).Reverse().Select(i=>"战地"+i).ToArray();
            for(int page=0;page<pages;page++)
            {
                Check(log.HistoryPage==(page+1)+" / "+pages && log.CanOlder==(page+1<pages) && log.CanNewer==(page>0),
                      "history page bounds "+count+"/"+page);
                Check(log.HistoryRows.Select(x=>x.HistoryLine).SequenceEqual(expected.Skip(page*5).Take(5)),
                      "five newest first with no gaps or stale rows "+count+"/"+page);
                log.ExecuteOlder();
            }
            for(int page=pages-1;page>=0;page--)
            {
                Check(log.HistoryRows.Select(x=>x.HistoryLine).SequenceEqual(expected.Skip(page*5).Take(5)),
                      "reverse paging returns the same records "+count+"/"+page);
                log.ExecuteNewer();
            }
            Check(!log.CanNewer && log.HistoryPage=="1 / "+pages,"first page clamp "+count);
        }
    }
}
