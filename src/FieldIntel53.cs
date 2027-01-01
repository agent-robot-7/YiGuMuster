using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal sealed class Finding53
    {
        internal string Id="",From="",Area="",Subject="",Body="",Party="",Battle="";
        internal int Own,Size,Kind,Rank;
    }

    internal sealed partial class Courier53
    {
        internal Func<int> Clock53;
        internal Func<bool> CanDirect53;
        internal bool MayDirect53 {get{return !Locked && (CanDirect53==null || CanDirect53());}}
        internal int Now53 {get{return Clock53==null?(Letters.Count==0?0:Letters.Max(l=>l.Hour)):Clock53();}}
        internal Sighting53 Trace53(Letter53 l)
        {
            Sighting53 s;
            return l!=null && l.Kind==0 && l.Trail!="" && Scouts.TryGetValue(l.Trail,out s) ? s:null;
        }
        internal bool Follow53(Letter53 l,bool follow)
        {
            var s=Trace53(l);int hour=Now53;
            if(!MayDirect53 || s==null || !Letters.Contains(l) || (s.Focus>hour)==follow ||
                follow && (l.Hour!=s.Hour || hour-l.Hour>=24 || hour<l.Hour))return false;
            s.Focus=follow?hour+24:0;
            return true;
        }
        // A dispatch records only the facts available at that hour. Never update an old
        // letter with fresh positions, even if another officer reports the same column.
        internal void ObserveIntel(int hour,string date,IEnumerable<Finding53> findings)
        {
            if(Locked || hour<0)return;
            foreach(var key in Scouts.Where(x=>x.Value.Focus<=hour && hour-x.Value.Seen>=168)
                .Select(x=>x.Key).ToArray())Scouts.Remove(key);
            var best=findings.Where(x=>x!=null && !String.IsNullOrWhiteSpace(x.Id) && x.Kind>=1 && x.Kind<=12 &&
                    x.Rank>=1 && x.Rank<=3 && x.Size>=0 && x.Own>=0)
                .OrderByDescending(x=>x.Rank).ThenByDescending(x=>x.Size).ThenBy(x=>x.From,StringComparer.Ordinal)
                .GroupBy(x=>x.Id,StringComparer.Ordinal).Select(g=>g.First());
            int ordinary=0,urgentCount=0;
            int room=6-Letters.Count(x=>x.Kind==0 && x.Policy<3 && x.Reply=="" && hour-x.Hour<24);
            foreach(var f in best)
            {
                Sighting53 s;
                bool known=Scouts.TryGetValue(f.Id,out s);
                bool focus=known && s.Focus>hour;
                if(known)
                {
                    int elapsed=hour-s.Hour,gap=hour-s.Seen;
                    if(elapsed<0 || gap<0)continue;
                    s.Seen=hour;
                    bool moved=s.Area!=f.Area,changed=s.Kind!=f.Kind;
                    bool strength=Math.Abs(s.Size-f.Size)>=Math.Max(20,s.Size/4);
                    bool urgent=f.Rank==3 && (s.Rank<3 || elapsed>=6 && (changed || moved && gap>=6));
                    bool repeat=elapsed>=(focus?6:12) && (moved || changed || strength || gap>=24 || focus);
                    if(elapsed==0 || !(urgent || repeat))continue;
                }
                if(!focus && f.Rank<3)
                {
                    if(Quiet53 || ordinary>=2 || room<=0)continue;
                    ordinary++;room--;
                }
                if(!focus && f.Rank==3 && ++urgentCount>4)continue;
                if(!known)
                {
                    if(Scouts.Count>=8192)continue;
                    Scouts.Add(f.Id,s=new Sighting53{Id=f.Id});
                }
                var letter=Write(new FortOrder53{Id="scout/"+f.Id,Name=f.Area,Policy=f.Rank},
                    new Watch53{Date=date,Hour=hour,Commander=f.From,Own=f.Own,Foes=f.Size},
                    0,f.Subject,f.Body);
                letter.Trail=f.Id;
                if(!Field.Locked && f.Party!="")
                    Field.Sources[letter.Number]=new Source54{Number=letter.Number,Party=f.Party,Trail=f.Id,Kind=f.Kind,Battle=f.Battle};
                if(focus)letter.Reply="盯防续报";
                s.Hour=s.Seen=hour;s.From=f.From;s.Area=f.Area;s.Kind=f.Kind;
                s.Size=f.Size;s.Rank=f.Rank;s.Summary=f.Subject;
            }
        }
    }

    public sealed partial class MusterBehavior
    {
        private void ScoutTick53()
        {
            if(!Able53)return;
            try
            {
                int now=(int)RecallHour();
                if(now>=0 && now%3==0)
                {
                    var threats=new List<Finding53>();
                    book.Mail53.ObserveIntel(now,Date,FieldScan53.Scan(book,threats));
                    Avoid54(now,threats);
                }
            }
            catch(Exception e){MailError53(e);}
        }
    }
}
