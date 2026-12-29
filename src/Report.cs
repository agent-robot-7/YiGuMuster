using System;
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
                    .Append(",\"companion\":").Append(Quote(p.CompanionStatus)).Append(",\"service\":").Append(Quote(p.Service))
                    .Append(",\"battles\":").Append(p.Battles)
                    .Append(",\"before\":").Append(p.Career==null?0:p.Career.Before)
                    .Append(",\"auto\":").Append(p.Career==null?0:p.Career.Auto)
                    .Append(",\"stationed\":").Append(p.Stationed?"true":"false").Append(",\"wounded\":").Append(p.Wounded?"true":"false")
                    .Append(",\"post\":").Append(Quote(p.Post)).Append(",\"postName\":").Append(Quote(p.PostName))
                    .Append(",\"kills\":").Append(p.Kills).Append(",\"estimatedKills\":").Append(p.EstimatedKills)
                    .Append(",\"totalKills\":").Append((long)p.Kills+p.EstimatedKills)
                    .Append(",\"days\":").Append(p.Days(day)).Append(",\"source\":").Append(Quote(p.Source))
                    .Append(",\"start\":").Append(Quote(p.Initial)).Append(",\"joined\":").Append(Quote(p.Joined))
                    .Append(",\"history\":[");
                for(int i=0;i<p.History.Count;i++)
                {
                    if(i!=0) json.Append(',');
                    json.Append(Quote(p.History[i]));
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
