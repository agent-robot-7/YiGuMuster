using System;
using System.Collections.Generic;

namespace YiGuMuster
{
    public sealed partial class SoldierCardVM
    {
        internal Action OpenOrigin;
        public void ExecuteOrigin(){if(OpenOrigin!=null)OpenOrigin();}
    }

    public sealed partial class RosterVM
    {
        private void ShowOrigin()
        {
            if(!ShowCard)return;
            var p=Card.Person;
            OpenDetail(15,p.Name+" · 入伍记","募",OriginPages(p));
            Tip("入伍时的原始记录随军籍保留。");
        }

        internal static IEnumerable<string> OriginPages(Person p)
        {
            string source=String.IsNullOrWhiteSpace(p.Source)?"来源未记录":p.Source;
            string header="军籍 "+p.Number+"    初录为 "+p.Initial+"\n"+p.Joined+"  入册\n\n"+source;
            string marker=" · "+IncidentStory.Marker;
            // The event account always follows the original enrolment record.
            // Never infer one from a later battle, a free-form note, or the troop type.
            string entry=p.History.Count>=2?p.History[1]:"";
            int offset=entry.StartsWith(p.Joined+marker,StringComparison.Ordinal)?p.Joined.Length+marker.Length:0;
            string text=header+"\n\n";
            if(offset!=0)text+=entry.Substring(offset);
            else if(source.Contains("来源未记录") || source=="未记录")
                text+="造册时没有留下更详细的来源。";
            if(!String.IsNullOrWhiteSpace(p.Bio) && !text.Contains(p.Bio))text+="\n\n生平小传\n"+p.Bio;
            // Gauntlet's detail area fits at least 14 lines of 22 Chinese characters.
            int rows=0;
            string page="";
            foreach(string block in text.Replace("\r","").Split('\n'))
            {
                int at=0;
                do
                {
                    int n=Math.Min(22,block.Length-at);
                    if(n>0 && Char.IsHighSurrogate(block[at+n-1]) && at+n<block.Length)n--;
                    if(rows==14){yield return page.TrimEnd();page="";rows=0;}
                    if(rows!=0 || n>0)
                    {
                        if(rows>0)page+="\n";
                        page+=block.Substring(at,n);
                        rows++;
                    }
                    at+=n;
                }while(at<block.Length);
            }
            if(page.Length!=0)yield return page.TrimEnd();
        }
    }
}
