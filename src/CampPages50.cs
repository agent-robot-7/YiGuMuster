using System;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private void OpenBanner50(CorpsUnit u)
        {
            if(u!=null && book.Corps.Contains(u))Push50(()=>BannerPage50(u));
        }
        private void ReadFights50(WarReport r)
        {
            if(r==null || !book.Reports.Contains(r))return;
            CloseRoll50();
            if(GeneralOpen42)ExecuteGeneralBack42();
            if(ArchiveOpen)CloseArchive27();
            if(HallOpen)Leave40();
            if(currentReport!=r || !Brief)OpenReport(r);
        }
        private void BannerPage50(CorpsUnit u)
        {
            int index=book.Corps.IndexOf(u);
            if(index<0)return;
            var b=book.Colours50(u);
            var members=book.CorpsMembers(u,true);
            CampFlank50=true;
            var fallen=members.Where(p=>Book.IsMartyr(p) && u.Last[p.No].Until<0).ToList();
            var generals=book.Leaders50.Values.Where(x=>x.No==0 && x.Death>=0 && x.LastCamp==index)
                .OrderByDescending(x=>x.Death).ToList();
            Flank50("部曲传承",u.Name,"建营  ·  "+u.Date,b.Title==""?"尚未题旗":"「"+b.Title+"」","",Initial41(u.Name));
            Explanation50="历 "+b.Battles+" 战    "+b.Victories+" 捷";
            Aside50="全营斩敌 "+b.Kills+" 人    破将 "+b.Heroes+" 次\n历代 "+members.Count+" 人    阵亡 "+(fallen.Count+generals.Count)+" 人";
            int tab=Tabs50("勋旗","历任","开营元老","阵亡录","名战","整军");
            Foot50="番号可改，战功与荣誉随营传承。";
            if(tab==0)
            {
                Head50="营中勋旗  ·  "+b.Honors.Count+" 面";
                Subhead50="战功记在旗上。选一面悬于营前，也可亲笔题号。";
                EmptyHint50="军旗尚未题字。首捷得旗，也可在下方亲赐。";
                foreach(var honor in b.Honors.AsEnumerable().Reverse())
                {
                    var c=honor;
                    bool hanging=b.Title==c.Title;
                    Entry50(c.Title,c.Reason,c.Date,hanging?"正悬":"悬旗",hanging?null:(Action)(()=>{
                        if(!book.Corps.Contains(u) || !b.Honors.Contains(c))return;
                        b.Chosen=c.Title;Build50("已悬「"+c.Title+"」。");
                        if(ArchiveOpen)FillArchiveBanner50(u);
                    }),mark:c.Custom?"赐":Initial41(c.Title));
                    entries50.Last().Pennant50=true;entries50.Last().Hanging50=hanging;
                }
                Actions50("亲赐营号",()=>Question50("赐号","为"+u.Name+"题写营号。限八字，独立于个人称号。",s=>{
                    string error=book.Bestow50(u,s,date);
                    if(error==null && ArchiveOpen)FillArchiveBanner50(u);
                    leaf50.Page=0;leaf50.Search="";Build50(error??("已赐「"+s+"」，悬于营前。"));
                },true),"授旗条件",()=>Rules50(u),"整军出阵",()=>{leaf50.Tab=5;leaf50.Page=0;leaf50.Search="";Build50();});
            }
            else if(tab==1)
            {
                Head50="历任将校";
                Subhead50="初次载入旧档时只收录在任者，此后每次任命均记在册。";
                var terms=book.Posts50.Where(x=>x.Camp==index).Reverse().ToList();
                foreach(var term in terms)
                {
                    var x=term;var l=book.Leaders50[x.Id];var p=l.No==0?null:book.All[l.No-1];
                    bool active=l.Death<0 && book.At50(u,x.Post)==l && terms.First(s=>s.Post==x.Post)==x;
                    string prev=x.Former==""?"":" · 接替"+book.OfficerName50(book.Leaders50[x.Former]);
                    Entry50(x.Name,Book.Job50(x.Post)+" · "+x.Date+prev,active?"在任":l.Death>=0?"殉职":"曾任","领兵录",
                        ()=>OfficerPage50(l,p,l.Death>=0?4:1),p,"将",LeaderImage50(l,p,""));
                }
                EmptyHint50="本营尚未点将。可在军职任免中授职。";
                if(AtCamp && camp27==u)Actions50("军职任免",()=>{CloseRoll50();OpenCampDuty();});
            }
            else if(tab==2 || tab==3)
            {
                bool founders=tab==2;
                Head50=founders?"开营元老":"在营阵亡";
                Subhead50=founders?"初建此营时一同入册的将士。":"记在本营服役期间殉阵的将士。";
                if(!founders)foreach(var general in generals)
                {
                    var l=general;
                    Entry50(l.Name,Book.Job50(l.LastPost)+" · "+book.Reports[l.Death].Date,"殉职","身后事",
                        ()=>OfficerPage50(l,null,4),mark:"将",image:LeaderImage50(l,null,""));
                }
                var people=founders?u.Terms.Take(u.Founders).Select(x=>book.All[x.No-1]):fallen.OrderByDescending(p=>p.LeftDay);
                foreach(var p in people)
                {
                    var l=book.Officer50(p);bool last=l!=null && l.Death>=0;
                    Entry50(p.Name,p.Number+"   "+p.Unit+"   参战 "+p.CombatCount+" 场",
                        book.CorpsOf(p)==u?"留营":Book.IsMartyr(p)?"阵亡":p.Exit==""?"调离":p.State,
                        last?"身后事":"军籍",()=>{if(last)OfficerPage50(l,p,4);else OpenCard50(p);},p);
                }
                EmptyHint50=founders?"未存初建时军籍。":"尚无阵亡将士。";
            }
            else if(tab==4)
            {
                Head50="名战留旗";
                Subhead50="依本营斩敌与破将战功排列，点一场回看军报。";
                var actions=book.Reports.Select((r,n)=>new{Report=r,Index=n,Rows=r.Rows.Where(x=>Book.Actual50(x) &&
                    Book.Serving50(u,x.No,n)).ToList()}).Where(z=>z.Rows.Count>0)
                    .Select(z=>new{z.Report,z.Index,z.Rows,Kills=z.Rows.Sum(x=>(long)x.TotalKills),Heroes=z.Rows.Sum(x=>x.Officers.Length)})
                    .OrderByDescending(z=>z.Kills+z.Heroes*10L).ThenByDescending(z=>z.Index);
                foreach(var a in actions)
                {
                    var r=a.Report;var h=new ReportHeading(r);
                    string title=!String.IsNullOrEmpty(r.BattleName43)?r.BattleName43:h.Foe.Length>0?"对阵"+h.Foe:h.Action;
                    Entry50(title,h.ShortFight+" · "+r.Date,"斩敌 "+a.Kills+"   破将 "+a.Heroes,"军报",()=>ReadFights50(r),
                        mark:h.Verdict==""?"战":h.Verdict);
                }
            }
            else FieldOrders50(u,b);
        }
        private void FillArchiveBanner50(CorpsUnit u)
        {
            if(AtCamp && camp27==u && CanBrowseArchive){refreshRoster=true;RestoreCamp27();}
        }
        private void Rules50(CorpsUnit u)
        {
            Push50(()=>{
                var b=book.Colours50(u);
                Flank50("授旗典则",u.Name,"全营战功","已获 "+b.Honors.Count(x=>!x.Custom)+" / "+Book.BannersList50.Length+" 面","","旗");
                Head50="战功授旗";Subhead50="全营只计有将士实际参战的军报，随军候阵不计。";
                Explanation50="胜迹常存";Aside50="攻城 "+b.Sacked+" 捷    守城 "+b.Defended+" 捷\n当前连胜 "+b.Streak+" 场";
                Tabs50("战功授旗");
                for(int i=0;i<Book.BannersList50.Length;i++)
                {
                    string title=Book.BannersList50[i];
                    var c=b.Honors.FirstOrDefault(x=>x.Title==title);
                    string[] values={b.Victories+" 胜",b.Battles+" 战",b.Streak+" 连捷",b.Sacked+" 捷",b.Defended+" 捷",
                        b.Heroes+" 次",b.Rebuild==0?"未触发":"待补至 "+b.Rebuild+" 人",b.Kills+" 人","待立国"};
                    Entry50(title,Book.BannerRules50[i],c==null?values[i]:"已授",c!=null && c.Battle>=0?"军报":"",
                        c!=null && c.Battle>=0?(Action)(()=>ReadFights50(book.Reports[c.Battle])):null,mark:c==null?"待":"功");
                }
                Foot50="亲赐营号不占战功授旗的名额。";
            });
        }
        private void FieldOrders50(CorpsUnit u,Banner50 b)
        {
            Head50="整军出阵";
            Subhead50="选全营或一支小队。陆战部署后按 Shift+B，各占一个空队。";
            Foot50="可选三部。原版数字键下令，精细编组可再调整。Ctrl+B 仍集合自选队。";
            var active=book.Outfits50().ToArray();
            Aside50="衣色  ·  "+(b.CloakName==""?"各依旧制":b.CloakName)+"\n已立阵令 "+active.Length+" / 3";
            AddOrder50(u,-1);
            Command40 c;
            if(book.Commands40.TryGetValue(u,out c))
                foreach(int key in c.Posts.Keys.OrderByDescending(k=>k%4).ThenBy(k=>k))AddOrder50(u,key);
            Actions50("制式衣色",()=>SelectLivery50(u),"已立阵令",()=>AllOrders50(u));
        }
        private void AddOrder50(CorpsUnit u,int k)
        {
            var members=book.Signalled50(u,k);
            var chief=book.At50(u,k);
            string lead=chief==null?"未任将":book.OfficerName50(chief);
            string label=k<0?u.Name+"全营":Command40.Label(k);
            bool chosen=book.Signals50(u,k);
            Entry50(label,"统带 "+lead+"    在役 "+members.Count+" 人",members.Count(x=>x.Active && !x.Wounded)+" 人可出阵",
                chosen?"撤阵令":"立阵令",()=>Build50(book.ToggleSignal50(u,k)),mark:chosen?"令":k<0?"营":Command40.Kind[k%4]);
        }
        private void AllOrders50(CorpsUnit u)
        {
            Push50(()=>{
                CampFlank50=true;Flank50("出阵次序","全军阵令","陆战 · Shift+B","各占一队","","令");
                Tabs50("已立阵令");Head50="全军阵令";Subhead50="军士出场后再按一次可补入援军。";
                Explanation50="独立指挥";Aside50="仅用无人空队\n先选第五至第八队";
                foreach(var x in book.Outfits50())AddOrder50(x.Key,x.Value);
                EmptyHint50="暂无已立阵令。";
            });
        }
        private void SelectLivery50(CorpsUnit u)
        {
            Push50(()=>{
                var b=book.Colours50(u);
                CampFlank50=true;Flank50("制式军装",u.Name,"阅兵与战阵",b.CloakName==""?"各依旧制":b.CloakName,"","衣");
                Tabs50("制式衣色");Head50="定一营衣色";Subhead50="仅随营更换可染布料的颜色，原甲、兵器与个人赐装不动。";
                Explanation50=book.Uniform50?"下次出阵生效":"设置中已停用";
                Aside50="铁甲、皮革与固色布料\n仍依原貌";
                for(int i=0;i<Livery50.Names.Length;i++)
                {
                    int n=i;
                    Entry50(Livery50.Names[n],n==0?"随各兵种原有衣色":"可染布料与滚边",b.Cloak==n.ToString() || (n==0 && b.Cloak=="")?"现用":"",
                        "选用",()=>{b.Cloak=n.ToString();b.CloakName=Livery50.Names[n];Pop50("已定为"+b.CloakName+"。");},mark:"衣");
                    entries50.Last().Dye50=n;
                }
                Foot50="不从背包取物，不生成新装备。";
            });
        }
    }
}
