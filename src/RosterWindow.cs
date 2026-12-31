using System;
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
        private readonly ScreenBase host;
        private readonly GameStateManager manager;
        private readonly MapState map;
        private GauntletLayer layer;
        private GauntletMovieIdentifier movie;
        private RosterVM model;
        private bool paused,closeRequested,disposed;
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
        internal bool Tick(bool toggle)
        {
            try
            {
                if(disposed || Game.Current==null || Game.Current.GameStateManager!=manager ||
                   ScreenManager.TopScreen!=host || manager.ActiveState!=map ||
                   Mission.Current!=null || map.MapConversationActive || !host.HasLayer(layer))return false;
                if(closeRequested){Nominee=model.Nominee;return false;}
                if(ScreenManager.FocusedLayer!=layer || InformationManager.IsAnyInquiryActive())return true;
                var input=layer.Input;
                if(input.IsHotKeyReleased("Exit"))return model.DismissDetail();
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
