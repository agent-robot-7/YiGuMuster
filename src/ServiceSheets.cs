using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        internal List<LedgerLeaf> FellowSheets(Person p,List<ComradeEntry> mates)
        {
            var pages=new List<LedgerLeaf>();
            var cohort=ComradeCohort(p);
            int losses=mates.Count(e=>IsMartyr(e.Person));
            int peak=mates.Count==0?0:mates[0].Count;
            string title=p.Name+" · 同袍录";
            string sub=p.Unit+"    军籍 "+p.Number+"    "+ComradeStatus(p);
            var overview=new LedgerLeaf(title,sub,"同袍去向",cohort.Count==0?"未留完整入伍记录，无法核对同日入伍者。":"另有同日入伍名录，可从右侧查阅。");
            overview.Stat("共战同袍",mates.Count);overview.Stat("最多共战",peak+" 场");
            overview.Stat("仍在麾下",mates.Count(e=>ServingComrade(e.Person)));overview.Stat("同袍阵亡",losses);
            var details=new List<string>();
            string[] groups={"随军","驻守各地","阵亡","其余同袍"};
            var people=new List<Person>[]{new List<Person>(),new List<Person>(),new List<Person>(),new List<Person>()};
            foreach(var mate in mates)
            {
                var v=mate.Person;
                people[IsMartyr(v)?2:v.Stationed?1:v.Active?0:3].Add(v);
            }
            for(int i=0;i<groups.Length;i++)
            {
                var list=people[i];if(list.Count==0)continue;
                string names=String.Join("、",list.Take(4).Select(x=>x.Name))+(list.Count>4?" 等":"");
                overview.Row(groups[i],names,list.Count+" 人",list.Count/(float)mates.Count,
                    friends:list.Take(4).ToArray());
                details.Add(groups[i]+"    "+list.Count+" 人\n"+String.Join("、",list.Select(x=>x.Name)));
            }
            if(mates.Count==0)overview.Row("战历","尚未与同袍一同出战");
            if(people.Count(x=>x.Count>0)<4 && cohort.Count>0)
                overview.Row("同日入伍",p.Joined,cohort.Count+" 人",-1,p.Source+"    含本人",
                    cohortLeaf:1+(mates.Count+3)/4);
            if(people.Count(x=>x.Count>0)<3 && mates.Count>0)
            {
                var first=mates[0];
                overview.Row("最常共战",first.Person.Name+(mates.Count(x=>x.Count==peak)>1?" 等":""),
                    first.Count+" 场",-1,"初战    "+first.First.Date+"    "+first.First.Title,first.Person);
            }
            overview.Detail(String.Join("\n\n",details));pages.Add(overview);
            for(int i=0;i<mates.Count;i+=4)
            {
                var t=new LedgerLeaf(title,sub,i==0?"共战最多":"同袍名次  ·  "+(i+1)+" 至 "+Math.Min(mates.Count,i+4),
                    cohort.Count>0?"同日同源入伍者另列于同袍名次之后。":"未留完整入伍记录，无法核对同日入伍者。");
                t.Stat("共战同袍",mates.Count);t.Stat("至多共战",peak+" 场");
                t.Stat("仍在麾下",mates.Count(e=>ServingComrade(e.Person)));t.Stat("同袍阵亡",losses);
                var full=new List<string>();
                foreach(var e in mates.Skip(i).Take(4))
                {
                    t.Row(e.Person.Name,e.Person.Unit+"    "+e.Status,e.Count+" 场",e.Count/(float)peak,
                        "军籍 "+e.Person.Number+"    最后共战    "+e.Last.Date,e.Person);
                    full.Add(ComradeLabel(e)+"\n初次共战   "+e.First.Date+"    "+e.First.Title+"\n最后共战   "+e.Last.Date+"    "+e.Last.Title);
                }
                if(mates.Count==0)t.Row("战历","尚未与同袍一同出战");
                t.Detail(String.Join("\n\n",full));
                pages.Add(t);
            }
            int serving=cohort.Count(ServingComrade),dead=cohort.Count(IsMartyr);
            for(int i=0;i<cohort.Count;i+=4)
            {
                var t=new LedgerLeaf(p.Name+" · 同日入伍",p.Joined+"    "+p.Initial,"同日同源   ·   含本人",
                    "同日、同地、同一兵种登记，可能分属不同批次。");
                t.Stat("入伍",cohort.Count);t.Stat("仍在麾下",serving);t.Stat("阵亡",dead);
                t.Stat("其余",cohort.Count(x=>!IsMartyr(x)&&!ServingComrade(x)));
                var full=new List<string>{p.Initial+"    "+p.Source};
                foreach(var x in cohort.Skip(i).Take(4))
                {
                    t.Row(x.Name,x.Unit+"    "+(x==p?"本人":ComradeStatus(x)),x.Number,target:x);
                    full.Add(x.Number+"   "+x.Name+"   "+x.Unit+"   "+ComradeStatus(x));
                }
                t.Detail(String.Join("\n\n",full));pages.Add(t);
            }
            return pages;
        }
        internal List<LedgerLeaf> PairSheets(Person p,Person other)
        {
            var pages=new List<LedgerLeaf>();
            string title=p.Name+" 与 "+other.Name;
            string sub="军籍 "+p.Number+" 与 "+other.Number+"    由近及远";
            for(int i=Reports.Count-1;i>=0;i--)
            {
                var r=Reports[i];
                var a=ComradeRow(r,p.No);if(a==null || !a.Fought)continue;
                var b=ComradeRow(r,other.No);if(b==null || !b.Fought)continue;
                var t=new LedgerLeaf(title,sub,r.Title,"本卷记录两人在此役的战功。");
                t.Stat("合计斩敌",a.TotalKills+(long)b.TotalKills);
                t.Stat("其中高阶",r.EliteKnown?a.Elites.Concat(b.Elites).Sum(e=>(long)e.TotalKills).ToString():"未录");
                t.Stat("负伤",(a.Wounded?1:0)+(b.Wounded?1:0));
                t.Stat("阵亡",(a.Dead?1:0)+(b.Dead?1:0));
                t.Row("战期",r.Date,"军报 "+(i+1));
                long peak=Math.Max(a.TotalKills,b.TotalKills);
                AddFighter(t,p,a,peak);
                AddFighter(t,other,b,peak);
                t.Detail(r.Date+"    "+r.Title+"\n\n"+ComradeResult(p,a)+"\n\n"+ComradeResult(other,b));
                pages.Add(t);
            }
            if(pages.Count==0)pages.Add(new LedgerLeaf(title,sub,"未查到共战军报"));
            return pages;
        }
        private static void AddFighter(LedgerLeaf page,Person p,WarRow row,long peak)
        {
            string state=(row.Inferred?"推定":"")+(row.Dead?"阵亡":row.Wounded?"负伤":"");
            page.Row(p.Name,(row.Away?"别部":"参战")+"    "+state,row.TotalKills+" 杀",
                peak>0?row.TotalKills/(float)peak:-1,row.Unit??"",p);
        }
        internal List<LedgerLeaf> ChronicleSheets(string owner,string search,string[] filters,out int[] totals)
        {
            var pages=new List<LedgerLeaf>();
            string[] terms=(search??"").Split(new[]{' ','　'},StringSplitOptions.RemoveEmptyEntries);
            var entries=GatherAnnals().Reverse().OrderByDescending(e=>e.Day).ToList();
            totals=new int[filters.Length];totals[0]=entries.Count;
            for(int i=1;i<filters.Length;i++)
                totals[i]=entries.Count(t=>t.Text.Contains(filters[i]) || t.Date.Contains(filters[i]));
            var matches=entries.Where(e=>terms.All(s=>e.Text.IndexOf(s,StringComparison.OrdinalIgnoreCase)>=0 ||
                e.Date.IndexOf(s,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
            for(int i=0;i<Math.Max(1,matches.Count);i+=5)
            {
                var t=new LedgerLeaf(owner+" · 编年史",matches.Count+" 件纪事     "+(terms.Length==0?"全部事迹":String.Join("  ",terms)),
                    matches.Count==0?"尚无相符的事迹":matches[i].Date+" 起","按年月倒序    ·    详文可查看本卷完整记载");
                var full=new List<string>();
                foreach(var e in matches.Skip(i).Take(5))
                {
                    string when=String.IsNullOrWhiteSpace(e.Date)?"日期未详":e.Date;
                    int div=e.Text.IndexOf(" · ",StringComparison.Ordinal);
                    string badge=div>0 && div<=5?e.Text.Substring(0,div):"纪事";
                    string content=div>0 && div<=5?e.Text.Substring(div+3):e.Text;
                    int more=content.IndexOf('　');
                    if(more<0 && content.Length>22)more=content.LastIndexOf(' ',21);
                    if(more<=0 && content.Length>22)
                        more=Char.IsHighSurrogate(content[21])?21:22;
                    t.Row(when,more>0?content.Substring(0,more):content,badge,-1,more>0?content.Substring(more).Trim():"");
                    full.Add(when+"\n"+e.Text);
                }
                t.Detail(String.Join("\n\n",full));pages.Add(t);
            }
            return pages;
        }
    }
}
