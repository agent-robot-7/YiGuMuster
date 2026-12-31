using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterChoiceVM
    {
        [DataSourceProperty] public float VillageX43 {get;internal set;}
        [DataSourceProperty] public float VillageY43 {get;internal set;}
        [DataSourceProperty] public bool Fort43 {get;internal set;}
        [DataSourceProperty] public bool Pass43 {get;internal set;}
        [DataSourceProperty] public bool City43 {get;internal set;}
        [DataSourceProperty] public bool VillageText43 {get;internal set;}
    }

    public sealed partial class RosterVM
    {
        private readonly MBBindingList<RosterChoiceVM> labels43=new MBBindingList<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> matches43=new MBBindingList<RosterChoiceVM>();
        internal Func<List<Locality43>> PlaceSource43=Locality43.Read;
        private List<Locality43> catalog43,results43;
        private Locality43 landmark43;
        private string placeText43="";
        private const int PlaceCount43=8;
        private int placeFilter43,placePage43;
        private int magnify43,savedZoom43;
        private float savedCenterX43,savedCenterY43;
        private float centerX43=435,centerY43=480;
        private float factor43 {get{return 1<<magnify43;}}
        [DataSourceProperty] public bool Finder43 {get;private set;}
        [DataSourceProperty] public bool Travel43 {get{return !Finder43;}}
        [DataSourceProperty] public string FocusPlace43 {get{return landmark43==null?"":landmark43.Name;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> PlaceLabels43 {get{return labels43;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> PlaceMatches43 {get{return matches43;}}
        [DataSourceProperty] public bool AllPlaces43 {get{return placeFilter43==0;}}
        [DataSourceProperty] public bool CityList43 {get{return placeFilter43==1;}}
        [DataSourceProperty] public bool FortList43 {get{return placeFilter43==2;}}
        [DataSourceProperty] public bool PassList43 {get{return placeFilter43==3;}}
        [DataSourceProperty] public bool PlacePrev43 {get{return placePage43>0;}}
        [DataSourceProperty] public bool PlaceNext43 {get{return results43!=null && (placePage43+1)*PlaceCount43<results43.Count;}}
        [DataSourceProperty] public bool NoMatches43 {get{return Finder43 && matches43.Count==0;}}
        [DataSourceProperty] public string PlaceRange43 {get{return !Finder43 || results43==null?"":"共 "+results43.Count+" 处    "+(results43.Count==0?0:placePage43+1)+" / "+((results43.Count+PlaceCount43-1)/PlaceCount43);}}
        [DataSourceProperty] public string PlaceText43
        {
            get{return placeText43;}
            set
            {
                if(value==placeText43 || !Finder43)return;
                placeText43=value??"";
                OnPropertyChangedWithValue(placeText43,"PlaceText43");FindPlaces43(placeFilter43);
                if(results43.Count==1)ShowPlace43(results43[0]);
            }
        }
        [DataSourceProperty] public bool MapWide43 {get{return magnify43==0;}}
        [DataSourceProperty] public bool MapDetail43 {get{return magnify43>0;}}
        [DataSourceProperty] public bool MapZoom43 {get{return magnify43<3;}}
        [DataSourceProperty] public string Zoom43 {get{return factor43+" 倍";}}
        [DataSourceProperty] public float MapWidth43 {get{return 870*factor43;}}
        [DataSourceProperty] public float MapHeight43 {get{return 960*factor43;}}
        [DataSourceProperty] public float MapX43 {get{return Math.Max(870-MapWidth43,Math.Min(0,435-centerX43*factor43));}}
        [DataSourceProperty] public float MapY43 {get{return Math.Max(960-MapHeight43,Math.Min(0,480-centerY43*factor43));}}
        private Location43 ViewPoint43(Location43 pos)
        {
            if(pos==null)return null;
            float x=pos.X*factor43+MapX43,y=pos.Y*factor43+MapY43;
            if(x<5 || y<5 || x>865 || y>955)return null;
            return new Location43{X=x,Y=y,Approx=pos.Approx};
        }
        private void InitPlaces43()
        {
            catalog43=PlaceSource43();landmark43=null;results43=null;
            placePage43=placeFilter43=magnify43=0;
            placeText43="";Finder43=false;Notify("Finder43","Travel43","PlaceText43","FocusPlace43");
        }
        public void ExecuteFinder43()
        {
            if(!AtlasOpen43)return;
            Finder43=!Finder43;
            Notify("Finder43","Travel43");
            if(Finder43)
            {
                savedCenterX43=centerX43;savedCenterY43=centerY43;savedZoom43=magnify43;
                FindPlaces43(placeFilter43);PaintPlaces43();
            }
            else
            {
                landmark43=null;centerX43=savedCenterX43;centerY43=savedCenterY43;magnify43=savedZoom43;
                RenderAtlas43();
            }
        }
        public void ExecutePlaceClear43(){PlaceText43="";}
        public void ExecutePlaceAll43(){FindPlaces43(0);}
        public void ExecutePlaceCity43(){FindPlaces43(1);}
        public void ExecutePlaceFort43(){FindPlaces43(2);}
        public void ExecutePlacePass43(){FindPlaces43(3);}
        public void ExecutePlacePrev43(){if(PlacePrev43){placePage43--;PlacePage43();}}
        public void ExecutePlaceNext43(){if(PlaceNext43){placePage43++;PlacePage43();}}
        private void FindPlaces43(int kind)
        {
            if(!Finder43 || !AtlasOpen43)return;
            placeFilter43=kind;placePage43=0;
            results43=catalog43.Where(s=>(kind==0 || kind==s.Kind) && s.Matches(placeText43.Trim())).ToList();
            Notify("AllPlaces43","CityList43","FortList43","PassList43");
            PlacePage43();
        }
        private void PlacePage43()
        {
            matches43.Clear();
            foreach(var item in results43.Skip(placePage43*PlaceCount43).Take(PlaceCount43))
            {
                var place=item;
                matches43.Add(new RosterChoiceVM(place.Id,Clip(place.Name,19),place==landmark43,row=>{
                    if(Finder43 && matches43.Contains(row))ShowPlace43(place);
                },place.Kind==3?"关隘":place.Kind==1?"城镇":"城堡"));
            }
            Notify("PlaceRange43","PlacePrev43","PlaceNext43","NoMatches43");
        }
        private void ShowPlace43(Locality43 place)
        {
            landmark43=place;
            foreach(var row in matches43)row.Active=row.Key==place.Id;
            centerX43=place.X;centerY43=place.Y;magnify43=Math.Max(2,magnify43);
            Notify("FocusPlace43");RenderAtlas43();
        }
        private void Recenter43()
        {
            var at=landmark43!=null?landmark43.Position:HasStop43?sites43[stops43[focus43].Report]:null;
            centerX43=at==null?435:at.X;centerY43=at==null?480:at.Y;
        }
        public void ExecuteZoomIn43(){ZoomMap43(1,-1,-1);}
        public void ExecuteZoomOut43(){ZoomMap43(-1,-1,-1);}
        public void ExecuteZoomReset43(){magnify43=0;RenderAtlas43();}
        internal void ZoomMap43(int delta,float x,float y)
        {
            if(!AtlasOpen43 || magnify43+delta>3 || magnify43+delta<0)return;
            if(x>=0 && y>=0)
            {
                float old=factor43,newFactor=1<<(magnify43+delta);
                centerX43=(x-MapX43)/old+(435-x)/newFactor;
                centerY43=(y-MapY43)/old+(480-y)/newFactor;
            }
            else Recenter43();
            magnify43+=delta;
            RenderAtlas43();
        }
        internal void Pan43(float dx,float dy)
        {
            if(!MapDetail43 || !AtlasOpen43)return;
            centerX43=Math.Max(435/factor43,Math.Min(870-435/factor43,(435-MapX43-dx)/factor43));
            centerY43=Math.Max(480/factor43,Math.Min(960-480/factor43,(480-MapY43-dy)/factor43));
            RenderAtlas43();
        }
        private void PaintPlaces43()
        {
            Notify("MapX43","MapY43","MapWidth43","MapHeight43","MapDetail43","MapWide43","MapZoom43","Zoom43");
            labels43.Clear();
            if(!MapDetail43)return;
            var used=new List<Location43>();
            foreach(var place in catalog43.OrderBy(p=>p==landmark43?0:p.Kind==1?1:p.Kind==3?2:3))
            {
                var spot=ViewPoint43(place.Position);
                if(spot==null)continue;
                float x=Math.Max(2,Math.Min(698,spot.X-85)),y=spot.Y>48?spot.Y-43:spot.Y+8;
                bool show=place==landmark43;
                int gap=place.Short.Length>4?166:128;
                for(int trial=0;trial<2 && !show;trial++)
                {
                    float top=trial==0?spot.Y-43:spot.Y+8;
                    if(top<1 || top>924 || used.Any(p=>Math.Abs(p.X-x)<gap && Math.Abs(p.Y-top)<36))continue;
                    if(!Finder43 && atlasRows43.Any(p=>p.Plotted43 &&
                        Math.Abs(p.PinX43+p.Step43+21-x-85)<91 && Math.Abs(p.PinY43+21-top-17)<39))continue;
                    y=top;show=true;
                }
                if(show)used.Add(new Location43{X=x,Y=y});
                int i=labels43.Count;
                var choice=new RosterChoiceVM(place.Id,Clip(place.Short,8),place==landmark43,null)
                {
                    DotX43=spot.X-5-i,DotY43=spot.Y-5,VillageX43=x-i,VillageY43=y,
                    VillageText43=show,Fort43=place.Kind==2,City43=place.Kind==1,Pass43=place.Kind==3
                };
                labels43.Add(choice);
            }
        }
    }
}
