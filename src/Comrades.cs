using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal sealed class ComradeEntry
    {
        internal Person Person;
        internal int Count;
        internal WarReport First,Last;
        internal string Status {get{return Book.ComradeStatus(Person);}}
    }

    // Read-only projections over the original reports. No relationship graph
    // is stored. Compute only the requested service number's neighbors.
    internal sealed partial class Book
    {
        internal static bool IsMartyr(Person p)
        {
            return p!=null && (p.Exit=="阵亡" || (p.Exit==Commission.Granted && p.Career!=null &&
                p.Career.End>=0 && p.Career.Fate=="阵亡"));
        }

        internal static string ComradeStatus(Person p)
        {
            if(p==null)return "军籍未明";
            if(IsMartyr(p))return p.Exit==Commission.Granted?"同伴阵亡":"阵亡";
            if(p.Exit==Commission.Granted)return "同伴 · "+p.CompanionStatus;
            if(p.Detached)return p.ColumnName;
            if(p.Stationed)return p.PostName.Length==0?"驻军":p.PostName+"驻军";
            return p.State;
        }

        private bool ListedComrade(Person p)
        {
            return p!=null && p.No>=1 && p.No<=All.Count && All[p.No-1]==p;
        }
        private static bool ServingComrade(Person p)
        {
            return p.Active || p.Stationed || p.Detached || (p.Exit==Commission.Granted &&
                p.Career!=null && p.Career.End<0 && p.Career.Family);
        }

        private static WarRow ComradeRow(WarReport report,int no)
        {
            // Runtime ledgers and saved reports have at most one row per service number.
            foreach(var r in report.Rows)if(r.No==no)return r;
            return null;
        }

        internal List<ComradeEntry> Comrades(Person p)
        {
            var found=new Dictionary<int,ComradeEntry>();
            if(!ListedComrade(p))return new List<ComradeEntry>();
            foreach(var report in Reports)
            {
                var subject=ComradeRow(report,p.No);
                // Fought is independent of the loss flag. Inferred identifies
                // a casualty from roster reconciliation, not a deployment.
                if(subject==null || !subject.Fought)continue;
                foreach(var row in report.Rows)
                {
                    if(!row.Fought || row.No==p.No || row.No<1 || row.No>All.Count)continue;
                    ComradeEntry pair;
                    if(!found.TryGetValue(row.No,out pair))
                    {
                        pair=new ComradeEntry {Person=All[row.No-1],First=report};
                        found.Add(row.No,pair);
                    }
                    if(pair.Last==report)continue;
                    pair.Last=report;
                    pair.Count++;
                }
            }
            return found.Values.OrderByDescending(e=>e.Count).ThenBy(e=>e.Person.No).ToList();
        }

        // The original receipt did not carry a globally unique purchase ID.
        // Same day and same source can include two visits to one location.
        internal List<Person> ComradeCohort(Person p)
        {
            if(!ListedComrade(p) || p.JoinedDay<0 || String.IsNullOrWhiteSpace(p.Source) ||
               p.Source.Contains("未记录") || p.Source.Contains("初次造册") ||
               p.Source.Contains("来源不明") || p.Source=="未知" || p.Source=="编入主队" ||
               p.Source=="应募入伍" || p.Source=="造册时已在队")return new List<Person>();
            return All.Where(q=>q.JoinedDay==p.JoinedDay && q.Source==p.Source &&
                                q.Initial==p.Initial).ToList();
        }

        private static string ComradeLabel(ComradeEntry e)
        {
            return e.Person.Number+"  "+e.Person.Name+"  "+e.Count+" 场  "+e.Status;
        }

        internal List<string> ComradePages(Person p)
        {
            return ComradePages(p,Comrades(p));
        }
        internal List<string> ComradePages(Person p,List<ComradeEntry> friends)
        {
            var sheet=new ComradeSheet();
            if(!ListedComrade(p))return new List<string>{"请先选择一份军籍。"};
            var cohort=ComradeCohort(p);
            sheet.Line(p.Number+"  "+p.Name+"  "+ComradeStatus(p));
            sheet.Line("同场参战 "+friends.Count+" 人  阵亡 "+friends.Count(x=>IsMartyr(x.Person))+" 人");
            sheet.Line("只计双方都有参战记录的场次。");
            sheet.Line("");
            if(friends.Count>0)
            {
                sheet.Line("共战最多");
                foreach(var e in friends.Take(3))sheet.Line(ComradeLabel(e));
            }
            else sheet.Line("暂无共同参战的军报。");
            sheet.Line("");
            sheet.Line("同日同源入册  ·  含本人");
            if(cohort.Count==0)sheet.Line("原始来源不详，无法核对同行者。");
            else
            {
                sheet.Line("共 "+cohort.Count+" 人  仍在麾下 "+cohort.Count(ServingComrade)+" 人");
                sheet.Line("阵亡 "+cohort.Count(IsMartyr)+" 人  其余 "+cohort.Count(q=>!IsMartyr(q)&&!ServingComrade(q))+" 人");
            }
            if(friends.Count>0)
            {
                sheet.Next();
                sheet.Line("共战名次  ·  共 "+friends.Count+" 人");
                sheet.Line("含别部同场，未必同队。");
                foreach(var e in friends)sheet.Item("共战名次（续）",ComradeLabel(e));
            }
            if(cohort.Count>0)
            {
                sheet.Next();
                sheet.Line("同日同源  ·  "+p.Joined);
                sheet.Line("初录为 "+p.Initial+"  "+p.Source);
                sheet.Line("同日同源同兵种，未必同次招募。");
                sheet.Line("");
                foreach(var q in cohort)
                    sheet.Item("同日同源（续）",q.Number+"  "+q.Name+"  "+ComradeStatus(q)+(q==p?"  本人":""));
            }
            return sheet.Finish();
        }

        internal List<string> ComradeHistory(Person p,Person other)
        {
            var sheet=new ComradeSheet();
            if(!ListedComrade(p) || !ListedComrade(other) || p==other)
                return new List<string>{"请选择两位不同的在册将士。"};
            string heading=p.Name+" 与 "+other.Name+"  ·  同场参战";
            sheet.Line(heading);
            sheet.Line("军籍 "+p.Number+" 与 "+other.Number+"  由近及远");
            int count=0;
            for(int i=Reports.Count-1;i>=0;i--)
            {
                var report=Reports[i];
                var a=ComradeRow(report,p.No);
                if(a==null || !a.Fought)continue;
                var b=ComradeRow(report,other.No);
                if(b==null || !b.Fought)continue;
                count++;
                sheet.Item(heading,"",report.Date+"  军报 "+(i+1),report.Title,
                    ComradeResult(p,a),ComradeResult(other,b));
            }
            if(count==0)sheet.Line("暂无共同参战的军报。");
            return sheet.Finish();
        }
        private static string ComradeResult(Person p,WarRow row)
        {
            string status=row.Dead?"阵亡":row.Wounded?"负伤":"";
            return p.Name+"  "+(row.Away?"别部  ":"")+row.TotalKills+" 杀"+
                (status.Length==0?"":"  "+(row.Inferred?"推定":"")+status);
        }
    }

    // Existing detail panels have room for 13 lines of 23 wide characters.
    // Keep a short row or battle together when it would straddle a page.
    internal sealed class ComradeSheet
    {
        private const int Lines=13,Width=23;
        private readonly List<string> pages=new List<string>(),lines=new List<string>();
        private static IEnumerable<string> Wrap(string text)
        {
            text=(text??"").Replace('\n',' ').Replace('\r',' ').Replace('\t',' ').Trim();
            if(text.Length==0){yield return "";yield break;}
            for(int at=0;at<text.Length;)
            {
                int count=Math.Min(Width,text.Length-at);
                if(count==Width && Char.IsHighSurrogate(text[at+count-1]))count--;
                yield return text.Substring(at,count).Trim();
                at+=count;
            }
        }
        private void Add(string line)
        {
            if(lines.Count>=Lines)Next();
            if(line.Length!=0 || lines.Count>0)lines.Add(line);
        }
        internal void Line(string text){foreach(var line in Wrap(text))Add(line);}
        internal void Item(string heading,params string[] text)
        {
            var item=text.SelectMany(Wrap).ToList();
            if(lines.Count+item.Count>Lines && lines.Count>0)
            {
                Next();Line(heading);
            }
            foreach(var line in item)Add(line);
        }
        internal void Next()
        {
            if(lines.Count!=0)pages.Add(String.Join("\n",lines).TrimEnd());
            lines.Clear();
        }
        internal List<string> Finish(){Next();return pages;}
    }
}
