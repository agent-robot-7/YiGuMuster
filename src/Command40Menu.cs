using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private static string CommandLine40(CommandScore40 s)
        {
            return "领兵 "+s.Battles+" 战 · 部属斩敌 "+s.Kills+" · 阵亡 "+s.Loss;
        }
        private void CommandHonors40(Person p)
        {
            var formation=roster41;
            Page40("领兵录",DutyCamp,()=>{
                if(formation==null)return;
                var entries=formation.Seats.Keys.Where(book.CommandScores40.ContainsKey)
                    .Select(no=>book.All[no-1]).OrderByDescending(x=>x==p)
                    .ThenByDescending(x=>book.CommandScores40[x.No].Battles).ThenBy(x=>x.No).ToList();
                if(entries.Count==0){Row40("尚无领兵战绩","");return;}
                foreach(var soldier in entries)
                {
                    var s=book.CommandScores40[soldier.No];
                    string badge=s.Battles>=30?"一军之胆":s.Safe>=10?"爱兵如子":s.Front>=3?"以身作则":"将才初显";
                    Row40(soldier.Name+"  "+soldier.Number,CommandLine40(s),()=>Visit40(soldier),badge);
                }
            });
        }
        private static string OfficeName40(int key)
        {
            return Command40.Label(key)+" · "+Command40.Rank[key%4];
        }
        private string OfficeInfo40(Command40.Office o)
        {
            if(o.Chief==0)return o.Former==0?"尚未任命":"前任 "+book.All[o.Former-1].Name+" · 待择继任";
            var p=book.All[o.Chief-1];
            return p.Name+(o.Acting>0?" 养伤 · "+book.All[o.Acting-1].Name+" 代理":
                p.Wounded?" 养伤 · 暂无代理":" · "+March.Origin(p));
        }
        private void ShowSection40(Command40 c,int key)
        {
            string unit=Command40.Label(key);
            Page40(c.Camp.Name+" · "+unit,"",()=>{
                var members=book.Group40(c,key).ToList();
                Command40.Office o;
                if(c.Posts.TryGetValue(key,out o))
                    Row40(OfficeName40(key),OfficeInfo40(o),ExecuteHallBack,"任免");
                int count=members.Count(x=>x.Active);
                if(count>0)Row40("加入自选队","主队 "+count+" 人 · 保留原自选队，伤员康复后方可集合。",
                    ()=>Confirm40("加入自选队","把"+unit+"的主队士兵加入自选队。战斗中按 Ctrl+B 集合。",()=>{
                        int added=0;
                        foreach(var p in book.Group40(c,key).Where(x=>x.Active && !x.Squad)){p.Squad=true;added++;}
                        Notify("TeamLabel","SquadLabel","IsChosen","CanSelectAll","SelectAllLabel");
                        Refresh40("自选队新增 "+added+" 人。");
                    }),"增选");
                bool ready=members.Count>0 && members.All(Available31);
                if(ready)Row40("整部调遣","共 "+members.Count+" 人",()=>{
                    var current=book.Group40(c,key).ToList();
                    if(!current.SequenceEqual(members) || !current.All(Available31)){Refresh40("人选有变，请重新核对。");return;}
                    Leave40();StartMarch(current,false);
                },"调遣");
                else Row40("暂缓调遣","请先处理已有调令。",()=>{Leave40();ExecuteOrders();},"调令");
                foreach(var member in members)
                {
                    var p=member;string duty=book.Duty40(p);
                    Row40(p.Name,p.Number+" · "+p.Unit+" · "+StateOf(p),()=>Visit40(p),duty==""?"军籍":duty);
                }
            });
        }
    }
}
