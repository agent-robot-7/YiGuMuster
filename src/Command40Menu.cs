using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private void ShowCommand40(Person p)
        {
            Page40("部曲军职","五人为伍，十人为什，五十人为屯，百人为队。满编设职，减员保留番号。",()=>{
                book.AuditCommand40(date);
                var own=book.CorpsOf(p);
                if(p!=null)
                {
                    CommandScore40 score;
                    if(book.CommandScores40.TryGetValue(p.No,out score))
                        Row40(p.Name+"领兵录",CommandLine40(score),()=>CommandHonors40(p),book.Duty40(p));
                }
                if(own!=null)CommandCampRows40(own,p);
                else Row40("前往部曲",p==null?"先在主队选兵，点部曲建营。":"入营后才能编伍。可用自选队立营或补入现有部曲。",
                    ()=>{Leave40();BeginArchive(3,p);},"建营");
                Row40("军职与战功","代理、继任、带兵战绩与授勋条件",()=>CommandHonors40(p));
                foreach(var camp in book.Corps.Where(x=>x!=own))
                {
                    var u=camp;
                    Command40 c;
                    string note=book.Commands40.TryGetValue(u,out c)?
                        "已编 "+c.Seats.Count+" 人 · 空缺 "+c.Posts.Count(x=>x.Value.Chief==0)+" 职":"尚未编伍";
                    Row40(u.Name,note,()=>Page40(u.Name+"军职","核对编制、任命军官或调遣所部。",()=>CommandCampRows40(u,null)),"查看");
                }
            });
        }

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
        private void CommandCampRows40(CorpsUnit u,Person focus)
        {
            Command40 c;
            book.Commands40.TryGetValue(u,out c);
            var list=book.Pending40(u);
            if(list.Count>0)
                Row40(c==null?"编伍":"补入新兵",u.Name+" · "+list.Count+" 人待编，先看名单再确认。",()=>PlanSeats40(u),"预览");
            if(c==null || c.Seats.Count==0)
            {
                if(list.Count==0)Row40("暂无普通士兵","请先在部曲中补入在队、驻军或分队士兵。");
                return;
            }
            if(focus!=null && book.Assigned40(c,focus))
            {
                int slot=c.Seats[focus.No].Slot;
                var file=Command40.Label(Command40.Key(slot,0));
                Row40(focus.Name+"任免",u.Name+" · "+file+" · "+focus.Unit,()=>ChooseRank40(c,focus),book.Duty40(focus));
            }
            int vacancies=c.Posts.Count(x=>x.Value.Chief==0);
            if(vacancies>0)Row40("举荐补缺",vacancies+" 处空缺，先看人选，确认后才任命。",()=>Nominate40(c),"待任");
            Row40("所部名册",u.Name+" · "+c.Seats.Count+" 人，按番号查看与调遣。",()=>ShowSubunits40(c),"编制");
            Row40("逐人任免","按姓名或军籍号寻找本营将士。",()=>ShowCandidates40(c,-1),"点名");
            foreach(var pair in c.Posts.OrderBy(x=>x.Value.Chief!=0).ThenByDescending(x=>x.Key%4).ThenBy(x=>x.Key))
            {
                int key=pair.Key;
                Row40(OfficeName40(key),OfficeInfo40(pair.Value),()=>ShowSection40(c,key),pair.Value.Chief==0?"待补":"查看");
            }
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
        private void PlanSeats40(CorpsUnit u)
        {
            Page40("编伍名册","按现驻队伍和兵种编排。先补空位，再续编新伍。册封同伴不占兵额。",()=>{
                var pending=book.Pending40(u);
                if(pending.Count==0){Row40("编伍已齐","返回上页任命军官或查看所部。");return;}
                Row40("确认编伍",u.Name+" · 待编 "+pending.Count+" 人",()=>Confirm40("确认编伍",
                    "编入 "+pending.Count+" 名普通士兵。保留现有番号、军职与调令，不调动实际部队。",
                    ()=>Refresh40(book.Arrange40(u,pending,date))),"编入");
                int slot=0;Command40 c;book.Commands40.TryGetValue(u,out c);
                foreach(var p in pending)
                {
                    while(c!=null && c.BySlot.ContainsKey(slot))slot++;
                    Row40(p.Name,"军籍 "+p.Number+" · "+p.Unit+" · "+March.Origin(p),null,Command40.Label(Command40.Key(slot,0)));
                    slot++;
                }
            });
        }
        private void Nominate40(Command40 c)
        {
            Page40("举荐补缺","优先推荐未任职的健康将士，已有军职不变。点单个人选可另择他人。",()=>{
                var list=book.Nominations40(c);
                if(list.Count==0){Row40("暂无可举荐者","空缺已补齐，或所部无人康健。");return;}
                Row40("一并任命","共 "+list.Count+" 职，包含本页以外的人选。",()=>Confirm40("确认任命",
                    "按名单补任 "+list.Count+" 职，原军官留任。",()=>Refresh40(book.FillPosts40(c,list,date))),"确认");
                foreach(var pair in list)
                {
                    int key=pair.Key;var p=pair.Value;
                    Row40(OfficeName40(key),p.Name+" · "+p.CombatCount+" 战 · "+p.TotalKills+" 杀",
                        ()=>ShowCandidates40(c,key),"改选");
                }
            });
        }
        private void ShowSubunits40(Command40 c)
        {
            Page40("所部名册","点番号看成员、调遣整部或加入战斗自选队。未满五人的新伍须补员后任命。",()=>{
                var keys=c.Seats.Values.Select(x=>Command40.Key(x.Slot,0)).Concat(c.Posts.Keys)
                    .Distinct().OrderByDescending(k=>k%4).ThenBy(k=>k);
                foreach(int value in keys)
                {
                    int key=value;Command40.Office o;
                    Row40(Command40.Label(key),c.Posts.TryGetValue(key,out o)?OfficeInfo40(o):"尚未满员",
                        ()=>ShowSection40(c,key),book.Group40(c,key).Count()+" 人");
                }
            });
        }
        private void ShowSection40(Command40 c,int key)
        {
            string unit=Command40.Label(key);
            Page40(c.Camp.Name+" · "+unit,"点姓名查军籍。自选队仅加入主队士兵，调遣前核对去向、人数和行程。",()=>{
                var members=book.Group40(c,key).ToList();
                Command40.Office o;
                if(c.Posts.TryGetValue(key,out o))
                    Row40(OfficeName40(key),OfficeInfo40(o),()=>ShowCandidates40(c,key),"任免");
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
        private void ChooseRank40(Command40 c,Person p)
        {
            Page40(p.Name+"任免","军职只在本人所辖编制内任命，可兼任。再次选择本人现任军职可卸任。",()=>{
                if(!book.Assigned40(c,p)){Row40("已离开编制","请返回本营重新选人。");return;}
                int slot=c.Seats[p.No].Slot;
                for(int i=0;i<4;i++)
                {
                    int key=Command40.Key(slot,i);Command40.Office o;
                    if(!c.Posts.TryGetValue(key,out o))continue;
                    Row40(OfficeName40(key),OfficeInfo40(o),()=>ConfirmRank40(c,key,p),o.Chief==p.No?"卸任":"任命");
                }
                Row40("查看本伍","本伍初次满五人方可设伍长。",()=>ShowSection40(c,Command40.Key(slot,0)),"名册");
                Row40("查看军籍",p.Name+" · "+p.Unit+" · "+StateOf(p),()=>Visit40(p),"跳转");
            });
        }
        private void ShowCandidates40(Command40 c,int key)
        {
            Page40(key<0?"逐人任免":OfficeName40(key),"人选按伤情、参战、击杀、资历排序。点击现任军官可卸任。",()=>{
                var people=key<0?c.Seats.Keys.Select(no=>book.All[no-1]).Where(p=>book.Assigned40(c,p)):book.Group40(c,key);
                foreach(var member in Book.Recommend40(people))
                {
                    var p=member;
                    string info=p.Number+" · "+p.Unit+" · "+p.CombatCount+" 战 · "+p.TotalKills+" 杀"+(p.Wounded?" · 负伤":"");
                    if(key<0)Row40(p.Name,info,()=>ChooseRank40(c,p),book.Duty40(p));
                    else Row40(p.Name,info,()=>ConfirmRank40(c,key,p),c.Posts[key].Chief==p.No?"现任":"任命");
                }
            });
        }
        private void ConfirmRank40(Command40 c,int key,Person p)
        {
            Command40.Office o;
            if(!c.Posts.TryGetValue(key,out o)){Refresh40("军职有变，请重新核对。");return;}
            int prior=o.Chief;
            bool off=prior==p.No;
            string info=off?"卸任后留缺，等待指定继任者。":OfficeName40(key)+(prior==0?"":" · 接替"+book.All[prior-1].Name)+
                (p.Wounded?" · 伤愈前由健卒暂代。":" · 不更换兵种或赐号。");
            Confirm40((off?"卸任":"任命")+p.Name,info,
                ()=>Refresh40(book.Appoint40(c,key,off?null:p,prior,date)));
        }
    }
}
