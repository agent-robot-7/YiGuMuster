using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        private static int MartyrDay(Person p)
        {
            return p.Exit==Commission.Granted && p.Career!=null?p.Career.End:p.LeftDay;
        }

        // A commissioning date is not a death date. Read the named event
        // written by Book.Reconcile or Career.Died, never a later epitaph.
        private static string DeathNote(Person p,out string date)
        {
            const string divider=" · ";
            date="";
            for(int i=p.History.Count-1;i>=0;i--)
            {
                var line=p.History[i];
                int split=line.IndexOf(divider,StringComparison.Ordinal);
                if(split<=0)continue;
                if(line.IndexOf(" · 阵亡",StringComparison.Ordinal)!=split)continue;
                string fact=line.Substring(split+divider.Length);
                if(fact=="阵亡"){date=line.Substring(0,split);return "";}
                if(!fact.StartsWith("阵亡 · ",StringComparison.Ordinal))continue;
                date=line.Substring(0,split);
                string tail=fact.Substring("阵亡 · ".Length);
                int suffix=tail.LastIndexOf(divider,StringComparison.Ordinal);
                return suffix>0?tail.Substring(0,suffix):"";
            }
            return "";
        }

        private static string MemorialDate(Person p)
        {
            string date;
            DeathNote(p,out date);
            return date.Length>0?date:"日期未录";
        }

        private static bool MemorialFind(string s,string q)
        {
            return s!=null && s.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;
        }

        internal List<Person> Fallen(string search)
        {
            string q=(search??"").Trim();
            int serial=0;
            bool single=q.StartsWith("#") && Int32.TryParse(q.Substring(1),out serial);
            if(single)
                return serial>0 && serial<=All.Count && IsMartyr(All[serial-1])?
                    new List<Person>{All[serial-1]}:new List<Person>();
            var journal=new HashSet<int>();
            if(q.Length>0)
                foreach(var r in Reports)
                    if(MemorialFind(r.Title,q) || MemorialFind(r.Date,q))
                        foreach(var row in r.Rows)if(row.Dead || row.Fought)journal.Add(row.No);
            return All.Where(x=>IsMartyr(x) && (q.Length==0 || journal.Contains(x.No) ||
                MemorialFind(x.Name,q) || MemorialFind(x.Number,q) || MemorialFind(x.Origin,q) ||
                MemorialFind(x.Bio,q) || MemorialFind(x.Source,q) || MemorialFind(x.Memo,q) ||
                MemorialFind(x.Unit,q) || MemorialFind(x.Initial,q) || MemorialFind(x.Honors,q) ||
                MemorialFind(x.DisplayTitle,q) || MemorialFind(x.State,q) || MemorialFind(x.Joined,q) ||
                x.History.Any(h=>MemorialFind(KillText.Clean(h),q)) || x.Elites.Any(e=>MemorialFind(e.Name,q))))
                .OrderByDescending(MartyrDay).ThenBy(x=>x.No).ToList();
        }

        internal List<string> ShrinePages(string search)
        {
            var people=Fallen(search);
            if(people.Count==0)
                return new List<string>{String.IsNullOrWhiteSpace(search)?
                    "英烈祠\n\n尚无人阵亡。\n愿诸君出征，皆能归来。":
                    "英烈祠\n\n未查到相符的英名。\n清空搜索可查看全部英烈。"};
            var sheet=new ComradeSheet();
            sheet.Line(String.IsNullOrWhiteSpace(search)?"英名录  ·  按阵亡日倒序":"英名录  ·  "+search);
            sheet.Line("阵亡 "+people.Count+" 人  其中同伴 "+people.Count(x=>x.Exit==Commission.Granted)+" 人");
            sheet.Line("累计斩敌 "+people.Sum(x=>(long)x.TotalKills)+" 人");
            sheet.Line("其中高阶 "+people.Sum(x=>x.EliteTotal)+" 人");
            sheet.Line("");
            sheet.Line("愿名字留在军中，功业长记。");
            sheet.Line("");
            foreach(var p in people)
            {
                string title=p.DisplayTitle;
                sheet.Item("英名录（续）",
                    p.Number+"  "+p.Name+(title.Length==0?"":"  「"+title+"」"),
                    MemorialDate(p)+"  "+(p.Exit==Commission.Granted?"同伴":p.Unit));
            }
            return sheet.Finish();
        }

        internal List<string> MemorialPages(Person p)
        {
            if(!ListedComrade(p) || !IsMartyr(p))return new List<string>{"此人没有阵亡记录。"};
            var sheet=new ComradeSheet();
            int day=MartyrDay(p);
            WarReport last=null,death=null;
            WarRow fatality=null,lastRow=null;
            // Report order reflects resolution order, including separate battles on
            // the same day. A latest engagement alone cannot establish a death site.
            for(int i=Reports.Count-1;i>=0;i--)
            {
                var report=Reports[i];
                if(day>=0 && report.Day>day)continue;
                var row=ComradeRow(report,p.No);
                if(row==null)continue;
                if(last==null && row.Fought){last=report;lastRow=row;}
                if(death==null && row.Dead && day>=0 && report.Day==day){death=report;fatality=row;}
                if(last!=null && death!=null)break;
            }
            string date;
            string place=DeathNote(p,out date);
            if(date.Length==0 && death!=null)date=death.Date;
            string role=p.Exit==Commission.Granted?"册封同伴":p.Unit;
            sheet.Line(p.Name+"  ·  军籍 "+p.Number);
            sheet.Line(role+(p.DisplayTitle.Length==0?"":"  「"+p.DisplayTitle+"」"));
            sheet.Line(p.Joined+" 入册");
            sheet.Line((String.IsNullOrEmpty(date)?"日期未录":date)+" 阵亡");
            if(day>=p.JoinedDay)sheet.Line("在册 "+p.Days(day)+" 日  负伤 "+p.Wounds+" 次");
            sheet.Line("参战 "+p.CombatCount+" 场  守城 "+p.Defenses+" 场");
            sheet.Line("累计斩敌 "+p.TotalKills+" 人");
            sheet.Line("其中高阶 "+p.EliteTotal+" 人");
            sheet.Line("");
            if(fatality!=null)
            {
                sheet.Line(fatality.Inferred?"阵亡战报  ·  按兵种伤亡推定":"阵亡战报");
                sheet.Line(death.Title.Length==0?"战地未录":death.Title);
            }
            else if(place.Length!=0)
            {
                sheet.Line("阵亡记录  ·  据个人履历");
                sheet.Line(place);
            }
            else sheet.Line("未能核对阵亡地点。");
            string slayer=LastBlow.Of(p);
            if(slayer.Length>0)sheet.Line("致命一击  "+slayer);

            sheet.Next();
            sheet.Line("生平  ·  "+p.Name);
            sheet.Line("初录为 "+p.Initial);
            sheet.Line("入伍来源  "+(String.IsNullOrEmpty(p.Source)?"未记录":p.Source));
            if(p.Exit==Commission.Granted && p.Career!=null)
                sheet.Line("册封前 "+p.BeforeTotal+" 杀  册封后 "+(p.TotalKills-p.BeforeTotal)+" 杀");
            if(!String.IsNullOrEmpty(p.Honors))sheet.Line("功勋  "+p.Honors);
            if(!String.IsNullOrWhiteSpace(p.Memo))sheet.Item("生平（续）","","留字  "+p.Memo);
            if(!String.IsNullOrWhiteSpace(p.Bio))sheet.Item("生平（续）","","小传",p.Bio);

            sheet.Next();
            sheet.Line("最后参战  ·  "+p.Name);
            if(last!=null)
            {
                sheet.Line(last.Date+"  "+lastRow.Unit);
                sheet.Line(last.Title);
                sheet.Line(ComradeResult(p,lastRow));
            }
            else
            {
                string earlier=p.History.LastOrDefault(h=>{
                    int div=h.IndexOf(" · ",StringComparison.Ordinal);
                    return div>0 && h.IndexOf(" · 参战 · ",StringComparison.Ordinal)==div;
                });
                if(earlier==null)sheet.Line("无可核对的参战记录。");
                else {sheet.Line("据个人履历");sheet.Line(KillText.Clean(earlier));}
            }
            if(last!=null && last!=death)sheet.Line("本场无个人阵亡标记。");
            var friends=Comrades(p);
            if(friends.Count>0)
            {
                sheet.Line("");
                sheet.Line("同袍  ·  按同场参战次数");
                foreach(var f in friends.Take(4))sheet.Item("同袍（续）",ComradeLabel(f));
            }
            return sheet.Finish();
        }
    }
}
