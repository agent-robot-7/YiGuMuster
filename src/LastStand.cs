using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // A read-only projection. The original history remains available to the
    // memorial, search, export and old versions of the save reader.
    internal sealed class LastStand
    {
        const string Sep=" · ";
        internal readonly HashSet<int> Indices=new HashSet<int>();
        internal string Heading,Details;

        internal static LastStand Find(Person p,Book book)
        {
            if(!Book.IsMartyr(p))return null;
            int day=p.Career==null?p.LeftDay:p.Career.End;
            int death=-1;
            string date="",place="",unit=p.Career==null?p.Unit:"同伴";
            for(int i=p.History.Count-1;i>=0;i--)
            {
                string note=p.History[i];
                int split=note.IndexOf(Sep,StringComparison.Ordinal);
                if(split<=0)continue;
                string action=note.Substring(split+Sep.Length);
                if(action!="阵亡" && !action.StartsWith("阵亡"+Sep,StringComparison.Ordinal))continue;
                date=note.Substring(0,split);
                if(action!="阵亡")
                {
                    place=action.Substring(2+Sep.Length);
                    if(place==p.Unit)place="";
                    else if(place.EndsWith(Sep+p.Unit,StringComparison.Ordinal))
                        place=place.Substring(0,place.Length-Sep.Length-p.Unit.Length);
                }
                death=i;
                break;
            }
            if(death<0)return null;
            WarRow row=null;
            if(book!=null && day>=0)
            {
                for(int i=book.Reports.Count-1;i>=0;i--)
                {
                    var report=book.Reports[i];
                    if(report.Day!=day)continue;
                    var hit=report.Rows.FirstOrDefault(r=>r.No==p.No && r.Dead);
                    if(hit==null)continue;
                    // Some earlier records used a short form such as 虎牢关守城战.
                    // Accept it only with the same death day and personal casualty row.
                    bool column=report.Own && place.EndsWith("所部"+Sep+report.Title,StringComparison.Ordinal);
                    if(!column && place.Length>0 && report.Title!=place && !report.Title.StartsWith(place+Sep,StringComparison.Ordinal) &&
                        String.Concat(report.Title.Split(new[]{Sep},StringSplitOptions.None).Take(2))!=place)continue;
                    row=hit;
                    if(!column && report.Title.Length>0)place=report.Title;
                    if(p.Career==null && !String.IsNullOrEmpty(row.Unit))unit=row.Unit;
                    break;
                }
            }
            if(place.Length==0)return null;
            var result=new LastStand();
            result.Indices.Add(death);
            string prefix=date+Sep,slayer="",merit="";
            bool foundBattle=false;
            // Companion deaths can arrive before the closing battle event.
            // Match only a complete heading, never another battle on this date.
            for(int i=p.History.Count-1;i>=0;i--)
            {
                string raw=p.History[i];
                if(!raw.StartsWith(prefix,StringComparison.Ordinal))continue;
                string text=KillText.Clean(raw).Substring(prefix.Length);
                if(text.StartsWith("致命一击"+Sep,StringComparison.Ordinal))
                {
                    slayer=text.Substring(4+Sep.Length);
                    result.Indices.Add(i);
                    continue;
                }
                if(foundBattle)continue;
                int cut=text.IndexOf(Sep,StringComparison.Ordinal);
                if(cut<0)continue;
                string head=text.Substring(0,cut);
                if(head!="参战" && head!="随军" && head!="随驻军")continue;
                var body=text.Substring(cut+Sep.Length);
                if(body!=place && !body.StartsWith(place+Sep,StringComparison.Ordinal))continue;
                var suffix=body.Substring(place.Length);
                if(suffix.Length>0 && !new[]{"击杀 ","高阶斩杀 ","击败敌将 ","获誉 "}.Any(k=>suffix.StartsWith(Sep+k,StringComparison.Ordinal)))continue;
                foundBattle=true;
                merit=suffix.TrimStart(' ','·');
                result.Indices.Add(i);
            }
            var details=new List<string>{unit};
            if(row!=null)
            {
                if(row.TotalKills>0)details.Add("斩敌 "+row.TotalKills+" 人");
                if(row.Officers.Length>0)details.Add(row.OfficerLine);
                else
                {
                    // The base history also survives a save by a pre-3.2.1 build.
                    var legacy=merit.Split(new[]{Sep},StringSplitOptions.None)
                        .FirstOrDefault(x=>x.StartsWith("击败敌将 ",StringComparison.Ordinal));
                    if(legacy!=null)details.Add(legacy);
                }
                string elite=EliteKill.Summary(row.Elites);
                if(elite.Length>0)details.Add(elite.Replace(Sep+"高阶斩杀 ",""));
                if(row.First && row.TotalKills>0)details.Add("初立战功");
                int award=merit.IndexOf("获誉 ",StringComparison.Ordinal);
                if(award>=0)details.Add(merit.Substring(award));
            }
            else if(merit.Length>0)details.Add(merit);
            if(slayer.Length>0)details.Add("殁于"+slayer);
            result.Heading=date.Replace(" ","")+"  "+place.Replace(Sep,"·");
            result.Details=String.Join(Sep,details.Where(x=>!String.IsNullOrEmpty(x)));
            return result;
        }
    }

    public sealed partial class SoldierCardVM
    {
        private int lastStandIndex=-1;
        private void AddLastStand(LastStand entry)
        {
            lastStandIndex=entries.Count;
            // Two full-width lines share one red tag. Keep exceptional overflow
            // (multiple elite types or honours) in the next slot without replaying the battle.
            string heading=FontText.Visible(entry.Heading);
            string detail=FontText.Visible(entry.Details);
            string overflow="";
            if(Span(heading)>57)
            {
                int cut=LineEnd(heading);
                overflow=detail;
                detail=heading.Substring(cut).Trim();
                heading=heading.Substring(0,cut);
            }
            if(Span(detail)>57)
            {
                int cut=LineEnd(detail);
                int sep=detail.LastIndexOf(" · ",cut,StringComparison.Ordinal);
                if(sep>0 && Span(detail.Substring(0,sep))>=24)cut=sep;
                overflow=(detail.Substring(cut).TrimStart(' ','·')+"  "+overflow).Trim();
                detail=detail.Substring(0,cut);
            }
            entries.Add(heading+"\n"+detail);
            historyRoots.Add("阵亡");
            while(overflow.Length>0)
            {
                int end=LineEnd(overflow);
                entries.Add(overflow.Substring(0,end));
                historyRoots.Add("战功");
                overflow=overflow.Substring(end).TrimStart(' ','·');
            }
        }
        private static int LineEnd(string text)
        {
            int end=0,width=0;
            while(end<text.Length && (width+=text[end]<128?1:2)<=56)end++;
            return end>0 && Char.IsHighSurrogate(text[end-1])?end-1:end;
        }
    }
}
