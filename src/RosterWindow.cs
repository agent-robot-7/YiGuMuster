using System;
using System.Reflection;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace YiGuMuster
{
    internal sealed class RosterWindow
    {
        const string MovieName="YiGuMusterRoster";
        // In this engine build the focused layer survives Alt+Tab. The window
        // flag changes even when ScreenManager.FocusedLayer stays the same.
        private static readonly FieldInfo WindowFocus41=typeof(ScreenManager).GetField("_isWindowFocused",
            BindingFlags.Static|BindingFlags.NonPublic);
        private readonly ScreenBase host;
        private readonly GameStateManager manager;
        private readonly MapState map;
        private GauntletLayer layer;
        private GauntletMovieIdentifier movie;
        private RosterVM model;
        private bool atlasHeld43;
        private float downX43,downY43;
        private bool paused,closeRequested,disposed,waitKitUp41;
        internal WarReport AutoReport {get;private set;}
        internal Person Nominee {get;private set;}
        private RosterWindow(MapState state)
        {
            map=state;host=ScreenManager.TopScreen;manager=Game.Current.GameStateManager;
        }
        internal static RosterWindow Open(MapState state,Book book,int day,string date,string name,WarReport dispatch=null)
        {
            var view=new RosterWindow(state);
            try
            {
                if(view.host==null || !Object.ReferenceEquals(view.host,state.Handler) ||
                   view.manager.ActiveStateDisabledByUser) return null;
                if(!UIResourceManager.WidgetFactory.IsCustomType(MovieName)) return null;
                view.model=new RosterVM(book,day,date,name,view.Request,RosterArt.Render);
                view.model.PlainArt=!FolioArt.Load();
                if(dispatch!=null)
                {
                    view.model.OpenReport(dispatch);
                    view.AutoReport=dispatch;
                }
                view.layer=new GauntletLayer(MovieName,4450,false){IsFocusLayer=true};
                var layer=view.layer;
                layer.Input.RegisterHotKeyCategory(HotKeyManager.GetCategory("GenericPanelGameKeyCategory"));
                view.host.AddLayer(layer);
                view.movie=layer.LoadMovie(MovieName,view.model);
                if(view.movie==null || view.movie.Movie==null || !view.movie.Movie.IsLoaded ||
                   view.movie.Movie.RootWidget==null) throw new InvalidOperationException("No roster widget.");
                layer.InputRestrictions.SetInputRestrictions();
                view.manager.RegisterActiveStateDisableRequest(view);
                view.paused=true;
                ScreenManager.TrySetFocus(layer);
                ScreenManager.FocusGained+=view.CancelDrag41;
                return view;
            }
            catch(Exception e)
            {
                Debug.Print("[YiGuMuster] Roster window: "+e);
                view.Dispose();
                return null;
            }
        }
        private void Request(bool unused)
        {
            closeRequested=true;
        }
        private void CancelDrag41()
        {
            if(model==null)return;
            if(model.KitOpen41)waitKitUp41=true;
            model.CancelKitDrag41();
        }
        private static bool HasWindowFocus41()
        {
            try{return WindowFocus41==null || (bool)WindowFocus41.GetValue(null);}
            catch{return false;}
        }
        internal bool Tick(bool toggle)
        {
            try
            {
                if(disposed || Game.Current==null || Game.Current.GameStateManager!=manager ||
                   ScreenManager.TopScreen!=host || manager.ActiveState!=map ||
                   Mission.Current!=null || map.MapConversationActive || !host.HasLayer(layer))return false;
                if(closeRequested){Nominee=model.Nominee;return false;}
                if(ScreenManager.FocusedLayer!=layer || InformationManager.IsAnyInquiryActive())
                {CancelDrag41();return true;}
                var input=layer.Input;
                if(input.IsHotKeyReleased("Exit")){CancelDrag41();return model.DismissDetail();}
                if(model.Desk50)
                {
                    float scroll=input.GetDeltaMouseScroll();
                    if(scroll>0 || input.IsKeyPressed(InputKey.PageUp))model.ExecuteBackward50();
                    else if(scroll<0 || input.IsKeyPressed(InputKey.PageDown))model.ExecuteForward50();
                    return true;
                }
                if(model.BattleEdit43)
                {
                    // Enter may confirm an IME candidate. Only the seal commits a new title.
                    return true;
                }
                if(model.AtlasOpen43)
                {
                    var paper=movie.Movie.RootWidget.FindChild("RosterSheet",true);
                    if(paper==null || paper.Size.X<=0 || paper.Size.Y<=0 || !HasWindowFocus41()){atlasHeld43=false;return true;}
                    var cursor=layer.UIContext.EventManager.MousePosition;
                    float u=(cursor.X-paper.GlobalPosition.X)*RosterVM.WindowWidth/paper.Size.X-18;
                    float v=(cursor.Y-paper.GlobalPosition.Y)*RosterVM.WindowHeight/paper.Size.Y-18;
                    bool over=u>=0 && u<=870 && v>=0 && v<=960;
                    if(input.IsKeyPressed(InputKey.LeftMouseButton))
                    {atlasHeld43=over;downX43=u;downY43=v;}
                    if(atlasHeld43 && input.IsKeyReleased(InputKey.LeftMouseButton))
                    {
                        atlasHeld43=false;
                        if(Math.Abs(u-downX43)+Math.Abs(v-downY43)>8)model.Pan43(u-downX43,v-downY43);
                        else if(!model.Finder43)model.PickPin43(u,v);
                    }
                    float turn=input.GetDeltaMouseScroll();
                    if(over && turn!=0)model.ZoomMap43(turn>0?1:-1,u,v);
                    else if(model.Finder43)
                    {
                        if(turn>0 || input.IsKeyPressed(InputKey.PageUp))model.ExecutePlacePrev43();
                        else if(turn<0 || input.IsKeyPressed(InputKey.PageDown))model.ExecutePlaceNext43();
                    }
                    else if(turn>0 || input.IsKeyPressed(InputKey.PageUp))model.ExecuteAtlasPrev43();
                    else if(turn<0 || input.IsKeyPressed(InputKey.PageDown))model.ExecuteAtlasNext43();
                    else if(input.IsKeyPressed(InputKey.Left))model.ExecuteAtlasEarlier43();
                    else if(input.IsKeyPressed(InputKey.Right))model.ExecuteAtlasLater43();
                    return true;
                }
                atlasHeld43=false;
                if(model.GeneralOpen42 && !model.PickOpen)
                {
                    float turn=input.GetDeltaMouseScroll();
                    if(turn>0 || input.IsKeyPressed(InputKey.PageUp))model.ExecuteGeneralPrev42();
                    else if(turn<0 || input.IsKeyPressed(InputKey.PageDown))model.ExecuteGeneralNext42();
                    return true;
                }
                if(model.KitOpen41)
                {
                    bool pressed=input.IsKeyPressed(InputKey.LeftMouseButton);
                    bool held=input.IsKeyDown(InputKey.LeftMouseButton);
                    // Regaining focus may reset the input context's key history.
                    // Ignore a held button until it comes up once.
                    if(waitKitUp41)
                    {
                        if(pressed || held)return true;
                        waitKitUp41=false;
                    }
                    if(input.IsKeyPressed(InputKey.RightMouseButton) || input.IsKeyDown(InputKey.Escape))
                    {CancelDrag41();return true;}
                    float scroll=input.GetDeltaMouseScroll();
                    bool prev=scroll>0 || input.IsKeyPressed(InputKey.PageUp);
                    if(prev || scroll<0 || input.IsKeyPressed(InputKey.PageDown))
                    {
                        if(pressed || held || model.KitPointer41)CancelDrag41();
                        if(prev)model.ExecuteKitPrev();else model.ExecuteKitNext();
                        return true;
                    }
                    if(!pressed && !model.KitPointer41)return true;
                    if(!HasWindowFocus41()){CancelDrag41();return true;}
                    var panel=movie.Movie==null || movie.Movie.RootWidget==null?null:movie.Movie.RootWidget.FindChild("RosterSheet",true);
                    if(panel==null || panel.Size.X<=0 || panel.Size.Y<=0){CancelDrag41();return true;}
                    var mouse=layer.UIContext.EventManager.MousePosition;
                    var pos=panel.GlobalPosition;
                    model.TrackKit41((mouse.X-pos.X)*RosterVM.WindowWidth/panel.Size.X,
                        (mouse.Y-pos.Y)*RosterVM.WindowHeight/panel.Size.Y,
                        pressed,held,input.IsKeyReleased(InputKey.LeftMouseButton));
                    return true;
                }
                if(model.PickOrderOpen)return true;
                if(model.PickOpen || model.DutyOpen)
                {
                    float delta=input.GetDeltaMouseScroll();
                    bool down=delta<0 || input.IsKeyPressed(InputKey.PageDown);
                    if(!down && delta<=0 && !input.IsKeyPressed(InputKey.PageUp))return true;
                    var panel=movie.Movie==null || movie.Movie.RootWidget==null?null:movie.Movie.RootWidget.FindChild("RosterSheet",true);
                    float x=panel==null || panel.Size.X<=0?780:(layer.UIContext.EventManager.MousePosition.X-panel.GlobalPosition.X)*RosterVM.WindowWidth/panel.Size.X;
                    if(model.PickOpen)
                    {
                        if(x<387){if(down)model.ExecutePickGroupNext();else model.ExecutePickGroupPrev();}
                        else if(x>1066 && model.PickHasCard){if(down)model.PickCard.ExecuteOlder();else model.PickCard.ExecuteNewer();}
                        else if(down)model.ExecutePickNext();else model.ExecutePickPrev();
                    }
                    else if(!model.DutyPlan && x<650){if(down)model.ExecuteDutyLeftNext();else model.ExecuteDutyLeftPrev();}
                    else if(down)model.ExecuteDutyRightNext();else model.ExecuteDutyRightPrev();
                    return true;
                }
                if(model.HallOpen)
                {
                    if(model.HallBrowse)
                    {
                        float scroll=input.GetDeltaMouseScroll();
                        if(scroll>0 || input.IsKeyPressed(InputKey.PageUp))model.ExecuteHallPrior();
                        else if(scroll<0 || input.IsKeyPressed(InputKey.PageDown))model.ExecuteHallLater();
                    }
                    return true;
                }
                if(model.JumpOpen)
                {
                    if(input.IsKeyPressed(InputKey.Enter) || input.IsKeyPressed(InputKey.NumpadEnter))model.ExecuteJumpGo();
                    return true;
                }
                if(toggle && !layer.IsFocusedOnInput())return false;
                if(model.SortOpen)return true;
                if(model.Editing && !model.ArchiveOpen)return true;
                float wheel=input.GetDeltaMouseScroll();
                if(model.GraphOpen)
                {
                    if(wheel>0 || input.IsKeyPressed(InputKey.PageUp))model.ExecuteEarlier();
                    else if(wheel<0 || input.IsKeyPressed(InputKey.PageDown))model.ExecuteLater();
                    return true;
                }
                if(wheel!=0f && movie.Movie!=null && movie.Movie.RootWidget!=null)
                {
                    var sheet=movie.Movie.RootWidget.FindChild("RosterSheet",true);
                    if(sheet!=null && sheet.Size.X>0 && sheet.Size.Y>0)
                    {
                        var mouse=layer.UIContext.EventManager.MousePosition;
                        var pos=sheet.GlobalPosition;
                        model.Scroll((mouse.X-pos.X)*RosterVM.WindowWidth/sheet.Size.X,(mouse.Y-pos.Y)*RosterVM.WindowHeight/sheet.Size.Y,wheel<0);
                    }
                }
                if(model.ArchiveOpen)
                {
                    if(!layer.IsFocusedOnInput())
                    {
                        if(input.IsKeyPressed(InputKey.PageDown))model.ExecuteLeafNext();
                        if(input.IsKeyPressed(InputKey.PageUp))model.ExecuteLeafPrev();
                    }
                    return true;
                }
                if(!layer.IsFocusedOnInput())
                {
                    if(input.IsKeyPressed(InputKey.PageDown)) model.ExecuteNext();
                    else if(input.IsKeyPressed(InputKey.PageUp)) model.ExecutePrevious();
                    else if(input.IsKeyPressed(InputKey.Down)) model.Move(1);
                    else if(input.IsKeyPressed(InputKey.Up)) model.Move(-1);
                }
                return true;
            }
            catch(Exception e)
            {
                Debug.Print("[YiGuMuster] Window tick: "+e);
                return false;
            }
        }
        private static void Release(Action release)
        {
            try {release();} catch(Exception e){ Debug.Print("[YiGuMuster] Window cleanup: "+e); }
        }
        internal void Dispose()
        {
            if(disposed) return;
            disposed=true;
            Release(()=>ScreenManager.FocusGained-=CancelDrag41);
            Release(CancelDrag41);
            if(paused)Release(()=>manager.UnregisterActiveStateDisableRequest(this));
            if(layer!=null)
            {
                Release(()=>layer.InputRestrictions.ResetInputRestrictions());
                Release(()=>{layer.IsFocusLayer=false;ScreenManager.TryLoseFocus(layer);});
                if(movie!=null)Release(()=>layer.ReleaseMovie(movie));
                Release(()=>{if(host.HasLayer(layer))host.RemoveLayer(layer);});
            }
            if(model!=null)Release(model.OnFinalize);
        }
    }
}
