using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        internal void Letters51(WarReport battle,Leader50 from)
        {
            Push50(()=>{
                if(from!=null)DutySide51(from,"部属荐书","择贤而举","据同阵实绩与现有编制推举");
                else
                {
                    var h=new ReportHeading(battle);BattleFlank50=true;
                    Flank50("屯长举荐",h.Foe==""?h.Action:h.Foe,h.ShortFight,battle.Date,"","荐");
                    Explanation50=h.Result;Aside50="每屯呈一封荐书\n授职后记入传承谱";
                }
                Tabs50("举荐部属");Head50=from==null?"屯长举荐":"举荐部属";
                Subhead50="优先举荐能补空职的同阵将士，点阅荐书后自行裁定。";
                Foot50="只列当时确属麾下、如今仍在本部的人选。往年军报无统带明细时不追荐。";
                EmptyHint50="暂无可荐人选。需长官与部属实际同阵，有战功或领兵经历，且现可任职。";
                var used=new HashSet<int>();
                var boards=new Dictionary<CorpsUnit,Command40>();
                var leaders=from==null?battle.Commanders50.Where(a=>a.Post>=0 && a.Post%4==2 && !a.Dead)
                    .Select(a=>book.Leaders50[a.Id]).Distinct().ToArray():new[]{from};
                foreach(var sponsor in leaders)
                {
                    var current=CurrentJob50(sponsor);
                    if(!current.HasValue)continue;
                    var camp=current.Value.Key;int post=current.Value.Value;
                    if(book.Rank51(camp,post,sponsor)<2)continue;
                    Command40 board;
                    if(!boards.TryGetValue(camp,out board))boards.Add(camp,board=book.Preview42(camp));
                    if(board==null)continue;
                    var reports=battle==null?book.Reports.AsEnumerable().Reverse():new[]{battle};
                    var evidence=new Dictionary<int,WarRow>();
                    foreach(var r in reports)
                    {
                        var detail=r.Commanders50.FirstOrDefault(x=>x.Id==sponsor.Id && x.Post==post && x.Camp==book.Corps.IndexOf(camp));
                        if(detail==null || detail.Served51==null)continue;
                        var nos=new HashSet<int>(detail.Served51);
                        foreach(var row in r.Rows.Where(x=>nos.Contains(x.No) && Book.Actual50(x) && !x.Dead))
                        {
                            WarRow saved;
                            if(!evidence.TryGetValue(row.No,out saved) || row.Officers.Length>saved.Officers.Length ||
                                row.Officers.Length==saved.Officers.Length && row.TotalKills>saved.TotalKills)evidence[row.No]=row;
                        }
                    }
                    Person best=null;int key=-1;long high=0;string reason="";
                    foreach(var row in evidence.Values.OrderBy(x=>x.No))
                    {
                        var p=book.All[row.No-1];
                        if(used.Contains(p.No) || p.Wounded || !Book.Regular40(p) || !book.Assigned40(board,p) ||
                            post>=0 && !board.Holds(post,p.No) || book.IsDeputy51(p))continue;
                        int next=board.Posts.Where(x=>x.Value.Chief==p.No).Select(x=>x.Key%4+1).DefaultIfEmpty(0).Max();
                        if(next>=(post<0?4:post%4) || next==0 && row.TotalKills==0 && row.Officers.Length==0)continue;
                        int target=Command40.Key(board.Seats[p.No].Slot,next);
                        if(book.CanAppoint42(board,target,p)!=null)continue;
                        long score=(board.Posts[target].Chief==0?1000000:0)+row.Officers.Length*1000L+row.TotalKills*20L+
                            (next>0?10:0)+Math.Min(9,Shared51(sponsor,p.No));
                        if(score<=high)continue;
                        best=p;key=target;high=score;
                        reason=row.Officers.Length>0?"破将 "+row.Officers[0]:row.TotalKills>0?"一战斩敌 "+row.TotalKills+" 人":"统带部属";
                    }
                    if(best==null)continue;
                    used.Add(best.No);
                    string patron=book.OfficerName50(sponsor);
                    Entry50(patron+"荐"+best.Name,reason+"   同阵 "+Shared51(sponsor,best.No)+" 战",
                        Book.Job50(key)+(board.Posts[key].Chief==0?" · 空缺":" · 比选"),"阅荐书",
                        ()=>Letter51(sponsor,board,key,best,reason),best);
                }
            });
        }
        private void Letter51(Leader50 sponsor,Command40 board,int key,Person p,string reason)
        {
            Push50(()=>{
                string name=book.OfficerName50(sponsor);
                int old=board.Posts[key].Chief;
                Flank50("军中荐书",p.Name,p.Unit+" · "+p.Number,"拟任 "+Book.Job50(key),art.Portrait(p.Kind,p.No),Initial41(p.Name));
                Measures50(book.Ratings50(book.Officer50(p),p));
                Aside50="参战 "+p.CombatCount+" 场    累计 "+p.TotalKills+" 杀\n同阵 "+Shared51(sponsor,p.No)+" 战";
                Head50=name+"荐"+p.Name;Tabs50("荐书");
                Subhead50="我与"+p.Name+"并肩作战 "+Shared51(sponsor,p.No)+" 场，见其"+reason+"，愿荐为"+Book.Job50(key)+"。";
                Entry50("拟授军职",board.Camp.Name+" · "+Book.Job50(key),old==0?"现职空缺":"将接替"+book.All[old-1].Name,mark:"令");
                Entry50("举荐人",name,"领兵 "+sponsor.Led+" 战","领兵录",
                    ()=>OfficerPage50(sponsor,sponsor.No>0?book.All[sponsor.No-1]:null,1),mark:"荐");
                Foot50="确认授职才会记入军籍。暂不考虑时保留荐书。";
                Actions50("授予军职",()=>Nominate50(board,key,p,name+"举荐",sponsor),"查看军籍",()=>OpenCard50(p),"暂不考虑",()=>Pop50());
            });
        }
    }
}
