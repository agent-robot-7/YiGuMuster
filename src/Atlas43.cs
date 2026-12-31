using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace YiGuMuster
{
    internal sealed class Location43
    {
        internal float X,Y;
        internal bool Approx;
        internal static Location43 Project(float east,float north,bool approx)
        {
            float x=(east-1000)*.6f,y=(1850-north)*.6f;
            if(!WarReport.ValidLocation43(east,north) || x<4 || y<4 || x>866 || y>956)return null;
            return new Location43{X=x,Y=y,Approx=approx};
        }
        internal static Dictionary<string,Location43> Settlements()
        {
            var found=new Dictionary<string,Location43>();
            try
            {
                if(Campaign.Current!=null && Settlement.All!=null)
                    foreach(var s in Settlement.All)
                    try
                    {
                        if(s==null || s.Name==null || (!s.IsFortification && !s.IsVillage))continue;
                        string name=s.Name.ToString().Trim();
                        if(name=="" || name.EndsWith("…"))continue;
                        var pos=s.Position.ToVec2();
                        found[name]=found.ContainsKey(name)?null:Project(pos.X,pos.Y,true);
                    }
                    catch(Exception e){Debug.Print("[YiGuMuster] Historical site skipped: "+e.Message);}
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Historical sites: "+e.Message);found.Clear();}
            return found;
        }
        internal static Location43 Locate(WarReport r,Dictionary<string,Location43> gazetteer)
        {
            if(r.Located43)return Project(r.East43,r.North43,false);
            string name=new ReportHeading(r).Site.Trim();
            Location43 site;
            if(gazetteer.TryGetValue(name,out site))return site;
            if(name.EndsWith("附近",StringComparison.Ordinal) && gazetteer.TryGetValue(name.Substring(0,name.Length-2),out site))return site;
            return null;
        }
    }
    public sealed partial class RosterChoiceVM
    {
        internal Location43 Position43;
        internal int Step43;
        [DataSourceProperty] public bool Plotted43 {get{return Position43!=null;}}
        [DataSourceProperty] public bool JadePin43 {get{return !Key43 && !Major43;}}
        [DataSourceProperty] public bool Approximate43 {get{return Plotted43 && Position43.Approx;}}
        [DataSourceProperty] public float DotX43 {get;internal set;}
        [DataSourceProperty] public float DotY43 {get;internal set;}
        [DataSourceProperty] public float PinX43 {get;internal set;}
        [DataSourceProperty] public float PinY43 {get;internal set;}
        [DataSourceProperty] public float Stem43 {get;internal set;}
        [DataSourceProperty] public float Bearing43 {get;internal set;}
        [DataSourceProperty] public float Road43 {get;internal set;}
        [DataSourceProperty] public float Direction43 {get;internal set;}
        [DataSourceProperty] public bool Arrow43 {get{return Road43>20;}}
        [DataSourceProperty] public float ArrowX43 {get;internal set;}
        [DataSourceProperty] public float ArrowY43 {get;internal set;}
        [DataSourceProperty] public float WingA43 {get{return Direction43+150;}}
        [DataSourceProperty] public float WingB43 {get{return Direction43-150;}}
        [DataSourceProperty] public string RouteDay43 {get;internal set;}
        [DataSourceProperty] public string RouteStat43 {get;internal set;}
        // List cells advance by one design pixel. Child offsets cancel that
        // stride, so every path uses the very same map coordinate system.
        internal void Draw43(int cell,RosterChoiceVM previous,IList<RosterChoiceVM> pins)
        {
            if(!Plotted43)return;
            var at=Position43;
            DotX43=at.X-cell; DotY43=at.Y;
            if(previous!=null && previous.Plotted43)
            {
                float dx=previous.Position43.X-at.X,dy=previous.Position43.Y-at.Y;
                Road43=(float)Math.Sqrt(dx*dx+dy*dy);
                Direction43=(float)(Math.Atan2(dy,dx)*180/Math.PI);
                // Draw the segment backwards from this stop. The two wings
                // point back toward the preceding stop, not the next one.
                ArrowX43=DotX43+dx*.42f;ArrowY43=DotY43+dy*.42f;
                Direction43=Direction43+180;
            }
            for(int radius=37;radius<=530;radius+=43)
                for(int i=0;i<16;i++)
                {
                    double theta=(-.25+(i%2==0?i:-i-1)/16.0)*Math.PI;
                    float x=(float)Math.Round(at.X+radius*Math.Cos(theta)),y=(float)Math.Round(at.Y+radius*Math.Sin(theta));
                    if(x<24 || x>846 || y<24 || y>936)continue;
                    if(pins.Any(p=>Math.Abs(x-(p.PinX43+p.Step43+21))<46 && Math.Abs(y-p.PinY43-21)<46))continue;
                    PinX43=x-21-cell;PinY43=y-21;
                    float u=x-at.X,v=y-at.Y;
                    Stem43=(float)Math.Sqrt(u*u+v*v);
                    Bearing43=(float)(Math.Atan2(v,u)*180/Math.PI);
                    return;
                }
        }
        [DataSourceProperty] public float Reverse43 {get{return Direction43-180;}}
    }

    public sealed partial class RosterVM
    {
        private readonly MBBindingList<RosterChoiceVM> atlasRows43=new MBBindingList<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> atlasCloud43=new MBBindingList<RosterChoiceVM>();
        private List<ServiceEntry43> journey43;
        private List<ServiceEntry43> stops43;
        private readonly Dictionary<WarReport,Location43> sites43=new Dictionary<WarReport,Location43>();
        internal Func<Dictionary<string,Location43>> Gazetteer43=Location43.Settlements;
        private int focus43,filter43,start43;
        private static int FirstStep43(int index){return index<=0?0:(index-1)/(RouteSize43-1)*(RouteSize43-1);}
        private const int RouteSize43=7;
        [DataSourceProperty] public bool AtlasOpen43 {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> AtlasRows43 {get{return atlasRows43;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> AtlasCloud43 {get{return atlasCloud43;}}
        [DataSourceProperty] public bool ShowFought43 {get{return filter43==0;}}
        [DataSourceProperty] public bool ShowNoted43 {get{return filter43==1;}}
        [DataSourceProperty] public bool ShowKey43 {get{return filter43==2;}}
        [DataSourceProperty] public bool ShowMarches43 {get{return filter43==3;}}
        [DataSourceProperty] public bool AtlasEmpty43 {get{return AtlasOpen43 && stops43.Count==0;}}
        [DataSourceProperty] public bool HasStop43 {get{return AtlasOpen43 && stops43.Count>0;}}
        [DataSourceProperty] public bool AtlasPrev43 {get{return HasStop43 && start43>0;}}
        [DataSourceProperty] public bool AtlasNext43 {get{return HasStop43 && start43+RouteSize43<stops43.Count;}}
        [DataSourceProperty] public bool AtlasEarlier43 {get{return HasStop43 && focus43>0;}}
        [DataSourceProperty] public bool AtlasLater43 {get{return HasStop43 && focus43+1<stops43.Count;}}
        [DataSourceProperty] public string RouteRange43 {get{return HasStop43?(start43+1)+" 至 "+Math.Min(stops43.Count,start43+RouteSize43)+"  /  "+stops43.Count:"";}}
        [DataSourceProperty] public string Traveller43 {get{return AtlasOpen43?Clip(Card.Person.Name,8)+" · 征战图":"";}}
        [DataSourceProperty] public string RouteTotals43 {get;private set;}
        [DataSourceProperty] public string RouteCaption43 {get;private set;}
        [DataSourceProperty] public string RouteDetail43 {get;private set;}
        [DataSourceProperty] public string RouteCredit43 {get;private set;}
        [DataSourceProperty] public string RouteEmpty43 {get{return filter43==3?"尚无军报":filter43==2?"尚未参与关键战役":filter43==1?"尚未参与重大或关键战役":"尚无亲临战阵的军报";}}
        public void ExecuteAtlas43(){OpenAtlas43(0,null);}
        private void OpenAtlas43(int filter,WarReport target)
        {
            if(!ShowCard || !MainShown41 || !SortClosed)return;
            InitPlaces43();
            journey43=ServiceEntry43.Read(book,Card.Person,true);
            var gaz=journey43.Any(x=>!x.Report.Located43)?Gazetteer43():new Dictionary<string,Location43>();
            sites43.Clear();
            foreach(var f in journey43)sites43[f.Report]=Location43.Locate(f.Report,gaz);
            var fought=journey43.Where(f=>f.Row.Fought).ToArray();
            RouteTotals43="参战 "+fought.Length+"   ·   重大 "+fought.Count(x=>x.Report.Rank43==1)+"   ·   关键 "+fought.Count(x=>x.Report.Rank43==2);
            AtlasOpen43=true;
            FilterAtlas43(filter,target);
            Notify("AtlasOpen43","MainShown41","Traveller43","RouteTotals43");
        }
        public void ExecuteAtlasBack43()
        {
            AtlasOpen43=false;atlasRows43.Clear();atlasCloud43.Clear();sites43.Clear();
            labels43.Clear();matches43.Clear();Finder43=false;
            journey43=stops43=null;Notify("AtlasOpen43","MainShown41");
        }
        public void ExecuteAtlasReport43()
        {
            if(!HasStop43)return;
            var target=stops43[focus43].Report;
            int at=start43,level=magnify43;float cx=centerX43,cy=centerY43;
            ExecuteAtlasBack43();FollowReport(target);
            var link=reportTrail.Last();
            link.Atlas43=target;link.AtlasFilter43=filter43;
            link.AtlasStart43=at;link.Zoom43=level;link.X43=cx;link.Y43=cy;
            Notify("ReportBackLabel");
        }
        private void FilterAtlas43(int mode,WarReport focus)
        {
            if(!AtlasOpen43)return;
            filter43=mode;
            stops43=journey43.Where(x=>mode==3 || (x.Row.Fought && x.Report.Rank43>=mode)).ToList();
            focus43=stops43.FindIndex(x=>x.Report==focus);
            if(focus43<0)focus43=Math.Max(0,stops43.Count-1);
            start43=FirstStep43(focus43);
            Recenter43();
            Notify("ShowFought43","ShowNoted43","ShowKey43","ShowMarches43","RouteEmpty43");
            RenderAtlas43();
        }
        private void DrawCloud43()
        {
            // Older fronts stay visible as a light wash. Bin only the background
            // dots, never the individual entries or the route on the active page.
            atlasCloud43.Clear();
            var used=new HashSet<int>();
            foreach(var f in stops43)
            {
                var site=ViewPoint43(sites43[f.Report]);if(site==null)continue;
                int k=(int)(site.X/32)+32*(int)(site.Y/32);
                if(!used.Add(k))continue;
                atlasCloud43.Add(new RosterChoiceVM("","",false,null){DotX43=site.X-atlasCloud43.Count-3,DotY43=site.Y-3});
            }
        }
        private void ChangeAtlas43(int mode){FilterAtlas43(mode,HasStop43?stops43[focus43].Report:null);}
        public void ExecuteAtlasFought43(){ChangeAtlas43(0);}
        public void ExecuteAtlasNoted43(){ChangeAtlas43(1);}
        public void ExecuteAtlasKey43(){ChangeAtlas43(2);}
        public void ExecuteAtlasMarches43(){ChangeAtlas43(3);}
        public void ExecuteAtlasPrev43(){if(AtlasPrev43){start43-=RouteSize43-1;focus43=start43+RouteSize43-2;Recenter43();RenderAtlas43();}}
        public void ExecuteAtlasNext43(){if(AtlasNext43){start43+=RouteSize43-1;focus43=start43+1;Recenter43();RenderAtlas43();}}
        public void ExecuteAtlasEarlier43(){if(AtlasEarlier43)ChooseStop43(focus43-1);}
        public void ExecuteAtlasLater43(){if(AtlasLater43)ChooseStop43(focus43+1);}
        private void ChooseStop43(int index)
        {
            if(!AtlasOpen43 || index<0 || index>=stops43.Count)return;
            focus43=index;
            if(MapDetail43 && ViewPoint43(sites43[stops43[index].Report])==null)
            {Recenter43();start43=FirstStep43(index);RenderAtlas43();return;}
            if(index<start43 || index>=start43+RouteSize43)
            {start43=FirstStep43(index);RenderAtlas43();return;}
            foreach(var r in atlasRows43)r.Active=r.Step43==index-start43;
            UpdateStop43();
        }
        internal void PickPin43(float x,float y)
        {
            if(!AtlasOpen43)return;
            foreach(var r in atlasRows43)
                if(r.Plotted43 && Math.Abs(x-r.PinX43-r.Step43-21)<=21 && Math.Abs(y-r.PinY43-21)<=21)
                {ChooseStop43(start43+r.Step43);return;}
        }
        private void RenderAtlas43()
        {
            atlasRows43.Clear();
            var placed=new List<RosterChoiceVM>();
            RosterChoiceVM previous=null;
            for(int i=start43;i<Math.Min(start43+RouteSize43,stops43.Count);i++)
            {
                var f=stops43[i];var r=f.Report;var h=new ReportHeading(r);
                int step=i-start43;
                string name=r.BattleName43.Length>0?r.BattleName43:h.ShortFight;
                var row=new RosterChoiceVM(i.ToString(),Clip(name,14),i==focus43,
                    x=>{if(atlasRows43.Contains(x))ChooseStop43(start43+x.Step43);},
                    Clip(h.Foe.Length>0?"对阵 "+h.Foe:h.Action,10),"",(step+1).ToString(),
                    f.Row.Dead?"阵亡":!f.Row.Fought?"随军":h.Result,
                    f.Row.TotalKills+" 杀")
                {
                    Step43=step,Position43=ViewPoint43(sites43[r]),BattleLabel=h,
                    RouteDay43=Clip(r.Date.Replace(" ",""),14),
                    RouteStat43=r.Rank43==2?"关键":r.Rank43==1?"重大":"普通"
                };
                row.Draw43(step,previous,placed);
                if(row.Plotted43)placed.Add(row);
                previous=row;atlasRows43.Add(row);
            }
            DrawCloud43();PaintPlaces43();
            Notify("AtlasRows43","AtlasCloud43","RouteRange43","AtlasPrev43","AtlasNext43","HasStop43","AtlasEmpty43");
            UpdateStop43();
        }
        private void UpdateStop43()
        {
            RouteCaption43=RouteDetail43=RouteCredit43="";
            if(HasStop43)
            {
                var f=stops43[focus43];var r=f.Report;var s=f.Row;
                var h=new ReportHeading(r);var at=sites43[r];
                RouteCaption43=r.Grade43+"  ·  "+(r.BattleName43.Length==0?Clip(h.Fight,16):r.BattleName43);
                RouteDetail43=Clip(r.BattleName43.Length==0?(h.Foe.Length==0?r.Date:"对阵 "+h.Foe+" · "+h.Result):h.Fight,20)+"   ·   "+(at==null?(r.Located43?"图外":"方位未详"):at.Approx?"约址":"战场实址");
                RouteCredit43=Clip(s.Unit,10)+(s.Fought?"  ·  斩敌 "+s.TotalKills:"  ·  随军")+
                    (s.Officers.Length>0?"  ·  击败 "+Clip(s.Officers.First(),6):s.Dead?"  ·  阵亡":s.Wounded?"  ·  负伤":"");
            }
            Notify("AtlasEarlier43","AtlasLater43","RouteCaption43","RouteDetail43","RouteCredit43");
        }
    }
}
