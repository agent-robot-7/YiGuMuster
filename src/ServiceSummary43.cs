using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    internal sealed class ServiceEntry43
    {
        internal WarReport Report;
        internal WarRow Row;
        internal int Index;
        internal static List<ServiceEntry43> Read(Book book,Person p,bool reserve)
        {
            var list=new List<ServiceEntry43>();
            if(book==null || p==null)return list;
            for(int i=0;i<book.Reports.Count;i++)
            {
                var report=book.Reports[i];
                foreach(var r in report.Rows)if(r.No==p.No)
                {
                    if(reserve || r.Fought)list.Add(new ServiceEntry43{Report=report,Row=r,Index=i});
                    break;
                }
            }
            return list;
        }
        internal static string Record(Person p,Book book)
        {
            var fought=Read(book,p,false);
            var notable=fought.Where(f=>f.Report.Rank43>0).OrderByDescending(f=>f.Report.Rank43)
                .ThenByDescending(f=>f.Index).ToList();
            string campaign="";
            if(notable.Count>0)
            {
                var names=notable.Select(f=>f.Report.BattleName43).Distinct().Take(2).ToArray();
                string lead=String.Join("、",names);
                campaign="亲历"+lead+(notable.Count>names.Length?"等"+notable.Count+"场大战":"")+"。";
            }
            else if(fought.Count>0)
            {
                var first=new ReportHeading(fought[0].Report);
                var place=WarReport.Place43(first.Site);
                if(place.Length>0)campaign="曾在"+RosterVM.Clip(place,9)+(first.Foe.Length==0?"出战":"迎战"+RosterVM.Clip(first.Foe,6))+"。";
            }
            string office="",promotion="";
            for(int i=p.History.Count-1;i>=0;i--)
            {
                string line=p.History[i];
                int at=line.IndexOf(" · ",StringComparison.Ordinal);
                if(at<0 || line.IndexOf('\n')>=0)continue;
                string body=line.Substring(at+3);
                if(!body.StartsWith("任职 · ") && !body.StartsWith("任命 · ") && !body.StartsWith("晋升 · "))continue;
                var parts=body.Split(new[]{" · "},StringSplitOptions.None);
                if(parts.Length<2)continue;
                if(parts[0]=="晋升")
                {
                    var pair=parts[1].Split(new[]{" → "},StringSplitOptions.None);
                    if(promotion=="" && pair.Length==2)
                        promotion="由"+RosterVM.Clip(pair[0],7)+"升为"+RosterVM.Clip(pair[1],7)+"。";
                }
                else if(office=="" && parts.Length>=3)
                {
                    var rank=parts[0]=="任命"?parts[2]:parts.Length>=4?parts[3]:"";
                    if(rank.Length==0)continue;
                    var verb=parts.Contains("择优补缺")?"经军中推举，补任":parts.Contains("主公亲点")?"蒙主公亲点，出任":"曾任";
                    office=verb+RosterVM.Clip(parts[1],6)+RosterVM.Clip(rank,4)+"。";
                }
                if(office!="" && promotion!="")break;
            }
            string granted=p.Exit==Commission.Granted?(p.BeforeTotal>0?"斩敌"+p.BeforeTotal+"人后受封为同伴。":"受封为同伴。"):"";
            var officers=fought.SelectMany(f=>f.Row.Officers).ToList();
            string feat=officers.Count>0?"击败敌将"+RosterVM.Clip(officers[0],6)+(officers.Count>1?"等共"+officers.Count+"人次":"")+"。":
                p.Peak>=3?"一战斩敌"+p.Peak+"人。":p.EliteTotal>0?"斩敌军精锐"+p.EliteTotal+"人。":
                p.TotalKills>0?"累斩"+p.TotalKills+"人。":p.Defenses>0?"守城"+p.Defenses+"次。":
                p.CombatCount>0?"前后出战"+p.CombatCount+"场。":"";
            if(campaign.Length+office.Length+feat.Length+granted.Length+promotion.Length>79 && notable.Count>1)
                campaign="亲历"+notable[0].Report.BattleName43+"等"+notable.Count+"场大战。";
            if(campaign.Length+office.Length+feat.Length+granted.Length+promotion.Length>79)
            {
                if(granted!="")granted="受封为同伴。";
                if(promotion!="")promotion="升为"+RosterVM.Clip(p.Unit,8)+"。";
            }
            string summary="";
            foreach(string line in new[]{campaign,feat,office,granted,promotion})
                if(summary.Length+line.Length<=79)summary+=line;
            if(summary.Length==0)summary=p.Battles>0?"随军出征"+p.Battles+"次，尚无临阵战功。":
                p.Active?"初入行伍，尚未出征。":"军籍中未载战功。";
            return FontText.Visible(summary);
        }
    }
    public sealed partial class SoldierCardVM
    {
        internal Action OpenAtlas43;
        public void ExecuteAtlas43(){if(OpenAtlas43!=null)OpenAtlas43();}
        [DataSourceProperty] public string Summary43 {get;private set;}
        [DataSourceProperty] public int SummarySize43 {get{return String.IsNullOrEmpty(Summary43)||Summary43.Length<=70?22:20;}}
    }
}
