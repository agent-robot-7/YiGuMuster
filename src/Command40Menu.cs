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
            Page40("军职与战功","当场军官与部属均需出战。兼任只计所率最大一部，部属斩敌不含军官本人。",()=>{
                CommandScore40 s;
                if(p!=null && book.CommandScores40.TryGetValue(p.No,out s))
                    Row40(p.Name,CommandLine40(s),()=>Visit40(p),"军籍");
                Row40("将才初显","首次率部出战");
                Row40("以身作则","军官与所率部属均有斩获，累计三战");
                Row40("爱兵如子","本人及参战部属无人阵亡，累计十战");
                Row40("一军之胆","累计领兵三十战");
                Row40("任免","不设战功门槛，推荐依次看伤情、参战、击杀和资历。");
                Row40("代理","正职养伤时，同队健卒代理，伤愈交还。");
                Row40("继任","阵亡、调离本营或册封后留缺，由你确认继任者。");
                Row40("授徒","伍长二人，什长三人，屯长与队率五人，同伴八人。");
                Row40("同队相助","伍长、什长、屯长和队率分别助同队部属一、二、三、三点生命上限。");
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
            Page40(c.Camp.Name+" · "+unit,"点姓名查军籍。自选队仅加入主队士兵，调遣前核对去向、人数和行程。",()=>{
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
                if(ready)Row40("整部调遣","共 "+members.Count+" 人，点此选择接收部队。",()=>{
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
