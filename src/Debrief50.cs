using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        public void ExecuteMerits50()
        {
            if(!Under50 || !CanStart42 || !Brief || currentReport==null || book.Lock40)return;
            var report=currentReport;
            Push50(()=>Debrief50(report),report.Commanders50.Any(x=>x.Dead)?1:0);
        }
        private void Debrief50(WarReport r)
        {
            BattleFlank50=true;
            var h=new ReportHeading(r);
            int deaths=r.Commanders50.Count(x=>x.Dead);
            int gains=r.Commanders50.Sum(x=>x.Points);
            Flank50("战后点将",h.Foe==""?h.Action:"对阵"+h.Foe,h.ShortFight,r.Date,"","令");
            Explanation50=h.Result;
            Aside50="领军 "+r.Commanders50.Count+" 人    殉职 "+deaths+" 人\n传习 "+gains+" 点    授旗 "+r.Standards50.Count+" 面";
            int tab=Tabs50("举荐","殉职","领兵与传习","授旗");
            Actions50("重聚故部",()=>Reunion51(r,null),"屯长举荐",()=>Letters51(r,null),"本场军功",()=>BattleRoll51(r));
            if(tab==0)
            {
                Head50="战后举荐";Subhead50="按本场表现举荐，结合现有编制择职。核准后才会任命。";
                Recommend50(r);
                EmptyHint50="暂无适任人选。将立功军士编入部曲，满伍后可授职。";
                Foot50="每职推一人，优先补缺。可随时在部曲中另行点将。";
            }
            if(tab==1)
            {
                Head50="殉职将校";Subhead50="点姓名可看生平、最后一战、继任人选与身后事。";
                EmptyHint50="本场未录军官殉职。";
                foreach(var a in r.Commanders50.Where(x=>x.Dead))
                {
                    var l=book.Leaders50[a.Id];
                    if(l.No==0)
                    {
                        Entry50(l.Name,book.Corps[a.Camp].Name+" · "+Book.Job50(a.Post)+"    领兵 "+l.Led+" 战",
                            "本场 "+l.LastKills+" 杀","身后事",()=>OfficerPage50(l,null,4),mark:"将",image:LeaderImage50(l,null,""));
                        continue;
                    }
                    var p=book.All[l.No-1];var row=r.Rows.FirstOrDefault(x=>x.No==l.No);
                    Entry50(p.Name,book.Corps[a.Camp].Name+" · "+Book.Job50(a.Post)+"    历 "+p.CombatCount+" 战",
                        "本场 "+(row==null?0:row.TotalKills)+" 杀","身后事",()=>OfficerPage50(l,p,4),p);
                }
            }
            if(tab==2)
            {
                Head50="领兵与传习";Subhead50="所部战果不含本人。兼任只记最广一职，训练点数不重复计算。";
                foreach(var a in r.Commanders50.OrderByDescending(x=>x.Points).ThenByDescending(x=>x.Kills))
                {
                    var l=book.Leaders50[a.Id];
                    var p=l.No>0?book.All[l.No-1]:null;
                    Entry50(book.OfficerName50(l),Book.Job50(a.Post)+" · "+a.Men+" 人出阵    斩敌 "+a.Kills+"    阵亡 "+a.Loss,
                        a.Progress51!=""?a.Progress51:a.Points==0?"":"传习 +"+a.Points,"旧部",()=>OfficerPage50(l,p,1),p,"将",LeaderImage50(l,p,""));
                }
                EmptyHint50="未录同阵统带。升级前的军报不追记训练所得。";
            }
            if(tab==3)
            {
                Head50="本场授旗";Subhead50="授旗时的番号随军报保留。";
                foreach(string line in r.Standards50)
                {
                    string[] f=line.Split(new[]{" · "},StringSplitOptions.None);
                    Entry50(f.Last(),f[0]+"   "+r.Date,"战功授旗",mark:"功");
                }
                EmptyHint50="本场未授新旗。";
            }
        }
        private void Recommend50(WarReport r)
        {
            var stats=r.Commanders50.GroupBy(x=>x.Id).ToDictionary(x=>x.Key,x=>x.First());
            var offers=new Dictionary<CorpsUnit,Command40>();
            var proposed=new HashSet<Tuple<CorpsUnit,int>>();
            var eligible=r.Rows.Where(x=>Book.Actual50(x) && !x.Dead && x.No>0 && x.No<=book.All.Count)
                .Select(row=>{
                    After50 a;stats.TryGetValue("s"+row.No,out a);
                    return new{Row=row,Command=a,Points=20L*row.Officers.Length+row.TotalKills*2L+
                        (a==null?0:a.Kills+(a.Loss==0 && a.Men>=4?3:0))};
                }).Where(x=>x.Points>0).OrderByDescending(x=>x.Points).ThenBy(x=>x.Row.No);
            foreach(var merit in eligible)
            {
                var row=merit.Row;var p=book.All[row.No-1];var u=book.CorpsOf(p);
                if(!Book.Regular40(p) || p.Wounded || u==null)continue;
                Command40 view;
                if(!offers.TryGetValue(u,out view))offers.Add(u,view=book.Preview42(u));
                if(view==null || !book.Assigned40(view,p))continue;
                int rank=view.Posts.Where(x=>x.Value.Chief==p.No).Select(x=>x.Key%4).DefaultIfEmpty(-1).Max();
                if(rank>=3)continue;
                int next=rank+1;
                var key=view.Posts.Keys.Where(k=>k%4==next && !proposed.Contains(Tuple.Create(u,k)) &&
                    book.CanAppoint42(view,k,p)==null).OrderBy(k=>view.Posts[k].Chief==0?0:1)
                    .ThenBy(k=>view.Holds(k,p.No)?0:1).ThenBy(k=>k).DefaultIfEmpty(-1).First();
                if(key<0)continue;
                proposed.Add(Tuple.Create(u,key));
                string reason=row.Officers.Length>0?"击败"+Clip(row.Officers[0],7):
                    merit.Command!=null && merit.Command.Kills>0?"率部斩敌 "+merit.Command.Kills:
                    row.TotalKills>0?"亲斩 "+row.TotalKills+" 人":"所部无损";
                string job=rank<0?"军士":Command40.Rank[rank];
                Entry50(p.Name,job+" · "+reason+"    "+u.Name,Book.Job50(key),view.Posts[key].Chief==0?"授职":"比选",
                    ()=>Nominate50(view,key,p,reason),p);
                if(proposed.Count>=12)break;
            }
        }
        private void Nominate50(Command40 board,int key,Person p,string why,Leader50 sponsor=null)
        {
            var u=board.Camp;int expected=board.Posts[key].Chief;
            string move;
            string error=book.PersonalMove42(board,key,p,out move);
            if(error!=null){Build50(error);return;}
            string note=why+"。"+(expected==0?"此职空缺。":"将接替"+book.All[expected-1].Name+"。")+
                (move==""?"":"跨伍任职，"+move+"。");
            ChooseStat50(u.Name+" · "+Book.Job50(key),p.Name,p,"",book.At50(u,key),note,choice=>{
                if(sponsor!=null && (p.Wounded || !Book.Regular40(p) || (sponsor.Death>=0?
                    sponsor.Heir51!=p.No || !Heirs51(book.Preview42(u),key,sponsor).Contains(p):
                    !book.Appointments50(u).Any(k=>book.At50(u,k)==sponsor && book.Rank51(u,k,sponsor)>=2 && (k<0 || board.Holds(k,p.No))))))
                {Build50("举荐所凭的任职或军籍已变，请重新核对。");return;}
                Func<bool> undo;
                var result=book.Appoint42(board,key,p,expected,date,out undo);
                if(undo!=null)
                {
                    book.Install50(u,key,book.Officer50(p,true),choice,date,undo);
                    if(sponsor!=null)book.Attach51(sponsor,p,date,Book.Job50(key));
                    hallDirty=true;
                    if(DutyOpen){undo41=null;AfterAction41(result);}
                    if(sponsor!=null && sponsor.Death<0){Pop50(result);return;}
                }
                Build50(result);
            },level:Book.Level50(key));
        }
        private void Memorial50(Leader50 l,Person p)
        {
            if(l.Death<0 || l.Death>=book.Reports.Count || l.LastCamp<0)return;
            var r=book.Reports[l.Death];var h=new ReportHeading(r);
            var u=book.Corps[l.LastCamp];
            var row=p==null?null:r.Rows.FirstOrDefault(x=>x.No==p.No);
            Head50=u.Name+" · "+Book.Job50(l.LastPost);
            Subhead50=p==null?"领兵 "+l.Led+" 场    亲斩 "+l.PersonalKills+" 人    所部斩敌 "+l.Kills+" 人":"在册 "+p.Days(r.Day)+" 日    参战 "+p.CombatCount+" 场    斩敌 "+p.TotalKills+" 人";
            Entry50("最后一战",h.ShortFight+" · "+r.Date,p==null?"斩敌 "+l.LastKills+" 人":row==null?"":("斩敌 "+row.TotalKills+" 人"),"军报",()=>ReadFights50(r),mark:"殁");
            if(row!=null && row.Officers.Length>0)Entry50("破将",row.OfficerLine,"",mark:"功");
            var by=p==null?l.Killer:LastBlow.Of(p);
            if(by!="")Entry50("致命一击",by,l.Followers.Values.Any(b=>b.Avenged)?"旧部已雪恨":"",mark:"殁");
            var heir=book.Posts50.FirstOrDefault(x=>x.Former==l.Id && x.Camp==l.LastCamp && x.Post==l.LastPost && x.Since>l.Death);
            if(heir!=null)
            {
                var next=book.Leaders50[heir.Id];
                Entry50("继任",heir.Name+" · "+heir.Date,Book.Job50(heir.Post),"领兵录",
                    ()=>OfficerPage50(next,next.No==0?null:book.All[next.No-1],1),mark:"令");
            }
            else if(l.LastPost>=0)
            {
                var board=book.Preview42(u);
                if(board!=null && board.Posts.ContainsKey(l.LastPost) && board.Posts[l.LastPost].Chief==0)
                {
                    var list=book.Successors50(l,board,l.LastPost);
                    int named=Will51(board,l);
                    foreach(var soldier in list.Where(x=>x.No!=named).Take(3))
                    {
                        Attachment50 bond;l.Followers.TryGetValue(soldier.No,out bond);
                        string why=bond==null?"同部将士":"曾随故将同阵 "+bond.Shared+" 战";
                        Entry50(soldier.Name,why+" · 斩敌 "+soldier.TotalKills+" 人","荐"+Book.Job50(l.LastPost),"继任",
                            ()=>Nominate50(board,l.LastPost,soldier,why),soldier);
                    }
                }
            }
            if(p==null)
            {
                string elevated=l.LastPost==-1?"追授大将军":"追授主将";
                if(l.PosthumousRank)Entry50("身后荣典",elevated,"已授",mark:"勋");
                if(l.PosthumousHonor)Entry50("身后荣典","忠烈可风","已授",mark:"勋");
                Action<bool> bestow=ranked=>Question50(ranked?"追授军职":"追授荣誉",
                    "为故将"+l.Name+(ranked?elevated:"追授「忠烈可风」")+"，记入营史，不占现役军职。",s=>{
                        if(book.Lock40 || l.LastCamp<0 || l.Death<0 || l.No!=0)return;
                        if(ranked)l.PosthumousRank=true;else l.PosthumousHonor=true;
                        Build50("荣典已记入营史。");
                    });
                Actions50("追授军职",l.PosthumousRank?null:(Action)(()=>bestow(true)),
                    "追授荣誉",l.PosthumousHonor?null:(Action)(()=>bestow(false)));
                Foot50=heir==null?"在部曲的军职任免中选将继任。追授只记入本营史册。":"接任将校与旧部的经历仍可追溯。";
                return;
            }
            foreach(var title in p.Extra40.Where(x=>x.StartsWith("追授",StringComparison.Ordinal) || x=="忠烈可风"))
                Entry50("身后荣典",title,"已授",mark:"勋");
            string[] ranks={"什长","屯长","队率","副将","主将","大将军"};
            string rank="追授"+ranks[Book.Level50(l.LastPost)];
            Action<bool> honour=promote=>Question50(promote?"追授军职":"追授荣誉",
                "为故将"+p.Name+(promote?rank:"追授「忠烈可风」")+"，记入生平，不占现役军职。",
                s=>Build50(book.RememberFallen50(p,promote,date)??"荣典已记入军籍。"));
            int count=book.Gear40.Count(x=>x.Owner==p.No);
            Actions50("追授军职",p.Extra40.Contains(rank)?null:(Action)(()=>honour(true)),
                "追授荣誉",p.Extra40.Contains("忠烈可风")?null:(Action)(()=>honour(false)),
                "遗物 "+count+" 件",count==0?null:(Action)(()=>Relics50(p)));
            Foot50="继任优先举荐曾一同出阵的部属。遗物可交给在队旧部或继任者。";
        }
        private void Relics50(Person p)
        {
            CloseRoll50();
            if(GeneralOpen42)ExecuteGeneralBack42();
            if(ArchiveOpen)CloseArchive27();
            if(HallOpen)Leave40();
            if(!StartHall41(p))return;
            activity42=Action42.Gear;SubjectImage42=art.Portrait(p.Kind,p.No);ShowArmory40(p);
        }
    }
}
