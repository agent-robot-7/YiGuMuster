using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace YiGuMuster
{
    internal static class Report
    {
        private static string Quote(string value)
        {
            var result=new StringBuilder("\"");
            foreach(char c in value??"")
            {
                if(c=='"' || c=='\\') result.Append('\\').Append(c);
                else if(c<32 || c=='<' || c=='>' || c=='&' || c=='\u2028' || c=='\u2029' || Char.IsSurrogate(c))
                    result.Append("\\u").Append(((int)c).ToString("x4"));
                else result.Append(c);
            }
            return result.Append('"').ToString();
        }
        // Compact rows keep the self-contained report small even across long campaigns.
        private static void EliteRows(StringBuilder json,List<EliteKill> entries)
        {
            json.Append('[');
            for(int i=0;i<entries.Count;i++)
            {
                var kill=entries[i];
                if(i>0)json.Append(',');
                json.Append('[').Append(Quote(kill.Id)).Append(',').Append(Quote(kill.Name))
                    .Append(',').Append(kill.Tier).Append(',').Append(kill.Kills)
                    .Append(',').Append(kill.Estimated).Append(']');
            }
            json.Append(']');
        }
        internal static string Render(Book book,string name,string date,int day,bool sample)
        {
            string template;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("YiGuMuster.Report.html"))
            using(var reader=new StreamReader(stream,Encoding.UTF8)) template=reader.ReadToEnd();
            var json=new StringBuilder();
            json.Append("{\"title\":").Append(Quote(name)).Append(",\"date\":").Append(Quote(date))
                .Append(",\"sample\":").Append(sample?"true":"false").Append(",\"people\":[");
            bool first=true;
            foreach(Person p in book.All)
            {
                if(!first) json.Append(',');
                first=false;
                json.Append("{\"id\":").Append(p.No).Append(",\"name\":").Append(Quote(p.Name))
                    .Append(",\"origin\":").Append(Quote(p.Origin)).Append(",\"bio\":").Append(Quote(p.Bio))
                    .Append(",\"unit\":").Append(Quote(p.Unit)).Append(",\"state\":").Append(Quote(p.State))
                    .Append(",\"column\":").Append(Quote(p.ColumnName)).Append(",\"captor\":").Append(Quote(p.CaptorName))
                    .Append(",\"companion\":").Append(Quote(p.CompanionStatus)).Append(",\"service\":").Append(Quote(p.Service))
                    .Append(",\"battles\":").Append(p.Battles)
                    .Append(",\"favorite\":").Append(p.Favorite?"true":"false")
                    .Append(",\"squad\":").Append(p.Squad?"true":"false")
                    .Append(",\"founder\":").Append(p.Founder?"true":"false")
                    .Append(",\"memo\":").Append(Quote(p.Memo))
                    .Append(",\"honors\":").Append(Quote(p.Honors))
                    .Append(",\"customTitle\":").Append(Quote(p.CustomTitle))
                    .Append(",\"joinedDay\":").Append(p.JoinedDay)
                    .Append(",\"peak\":").Append(p.Peak)
                    .Append(",\"combat\":").Append(p.CombatCount)
                    .Append(",\"defenses\":").Append(p.Defenses)
                    .Append(",\"wounds\":").Append(p.Wounds)
                    .Append(",\"streak\":").Append(p.Streak)
                    .Append(",\"before\":").Append(p.Career==null?0:p.Career.Before)
                    .Append(",\"auto\":").Append(p.Career==null?0:p.Career.Auto)
                    .Append(",\"stationed\":").Append(p.Stationed?"true":"false").Append(",\"wounded\":").Append(p.Wounded?"true":"false")
                    .Append(",\"post\":").Append(Quote(p.Post)).Append(",\"postName\":").Append(Quote(p.PostName))
                    .Append(",\"kills\":").Append(p.Kills).Append(",\"estimatedKills\":").Append(p.EstimatedKills)
                    .Append(",\"totalKills\":").Append((long)p.Kills+p.EstimatedKills)
                    .Append(",\"days\":").Append(p.Days(day)).Append(",\"source\":").Append(Quote(p.Source))
                    .Append(",\"start\":").Append(Quote(p.Initial)).Append(",\"joined\":").Append(Quote(p.Joined))
                    .Append(",\"elites\":");
                EliteRows(json,p.Elites);
                json.Append(",\"history\":[");
                for(int i=0;i<p.History.Count;i++)
                {
                    if(i!=0) json.Append(',');
                    json.Append(Quote(KillText.Clean(p.History[i])));
                }
                json.Append("]}");
            }
            json.Append("],\"reports\":[");
            first=true;
            foreach(var battle in book.Reports)
            {
                if(!first) json.Append(',');
                first=false;
                json.Append("{\"date\":").Append(Quote(battle.Date))
                    .Append(",\"title\":").Append(Quote((battle.BattleName43.Length>0?battle.Grade43+" · "+battle.BattleName43+" · ":"")+battle.Title))
                    .Append(",\"day\":").Append(battle.Day)
                    .Append(",\"year\":").Append(battle.Year)
                    .Append(",\"own\":").Append(battle.Own?"true":"false")
                    .Append(",\"dead\":").Append(battle.Dead)
                    .Append(",\"wounded\":").Append(battle.Wounded)
                    .Append(",\"eliteKnown\":").Append(battle.EliteKnown?"true":"false")
                    .Append(",\"rows\":[");
                // Thousands of soldiers can appear in a campaign. Use compact
                // tuples and one status bit field rather than repeated keys.
                bool next=false;
                foreach(var row in battle.Rows)
                {
                    if(next)json.Append(',');
                    next=true;
                    int flags=(row.Fought?1:0)|(row.Dead?2:0)|(row.Wounded?4:0)|(row.First?8:0)|
                        (row.Recommended?16:0)|(row.Inferred?32:0)|(row.Away?64:0);
                    json.Append('[').Append(row.No).Append(',').Append(Quote(row.Unit)).Append(',')
                        .Append(row.Kills).Append(',').Append(row.Estimated).Append(',').Append(flags);
                    bool hasOthers=row.OtherVictims!=null && row.OtherVictims.Count>0;
                    if(row.Elites.Count>0)
                    {
                        json.Append(',');
                        EliteRows(json,row.Elites);
                    }
                    else if(row.Officers.Length!=0 || hasOthers)json.Append(",null");
                    if(row.Officers.Length!=0)
                    {
                        json.Append(",[").Append(String.Join(",",Array.ConvertAll(row.Officers,Quote))).Append(']');
                    }
                    else if(hasOthers)json.Append(",null");
                    if(hasOthers)
                    {
                        json.Append(',');
                        EliteRows(json,row.OtherVictims);
                    }
                    json.Append(']');
                }
                json.Append("]}");
            }
            return template.Replace("__MUSTER_DATA__",json.Append("]}").ToString());
        }
        internal static string Write(Book book,string name,string date,int day)
        {
            string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Mount and Blade II Bannerlord","YiGuMuster");
            Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"士兵名册-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+".html");
            string html=Render(book,name,date,day,false);
            using(var stream=File.Open(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(stream,new UTF8Encoding(false))) writer.Write(html);
            return path;
        }
    }
}
