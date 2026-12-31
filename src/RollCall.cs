using System;
using System.Collections.Generic;
using System.Reflection;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.MissionViews;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;
using Keys=TaleWorlds.InputSystem.Input;
using MissionType=TaleWorlds.MountAndBlade.Mission;

namespace YiGuMuster
{
    internal sealed class RollCall:MissionView
    {
        internal const string ParadeType="YiGu.ThreeKingdoms.Modules.LZ201Encamp.Parade.EncampParadeLogic";
        private readonly MusterBehavior owner;
        private readonly Func<Agent,bool> isSoldier;
        private readonly bool parade;
        private readonly Dictionary<Agent,Tag> entries=new Dictionary<Agent,Tag>();
        private readonly List<Tag> near=new List<Tag>();
        private readonly LabelBox[] layout=new LabelBox[LabelRules.MaxBattle];
        private LabelCanvas canvas;
        private bool assigned,disabled;
        private float untilScan;
        private int today;
        private const int RayBudget=22;
        private sealed class Tag
        {
            internal Agent Body;
            internal Person Person;
            internal string Duty="";
            internal float Distance2,Order;
            internal bool Shown,Clear;
            internal static int Compare(Tag a,Tag b)
            {
                int cmp=a.Order.CompareTo(b.Order);
                return cmp==0?a.Person.No.CompareTo(b.Person.No):cmp;
            }
        }
        private RollCall(MusterBehavior behavior,Func<Agent,bool> check)
        {
            owner=behavior;
            isSoldier=check;
            parade=check!=null;
        }
        internal static void Attach(MissionType mission,MusterBehavior owner)
        {
            if(mission==null || owner==null || owner!=MusterBehavior.Live ||
               mission.GetMissionBehavior<RollCall>()!=null || GameNetwork.IsMultiplayerOrReplay) return;
            Func<Agent,bool> check=null;
            foreach(var behavior in mission.MissionBehaviors)
            {
                if(behavior==null || behavior.GetType().FullName!=ParadeType) continue;
                var method=behavior.GetType().GetMethod("IsSoldier",BindingFlags.Instance|BindingFlags.NonPublic|
                    BindingFlags.Public,null,new[]{typeof(Agent)},null);
                if(method==null || method.ReturnType!=typeof(bool))
                    throw new MissingMethodException(ParadeType,"IsSoldier");
                check=(Func<Agent,bool>)Delegate.CreateDelegate(typeof(Func<Agent,bool>),behavior,method);
                break;
            }
            if(check==null && !CombatHooks.IsRecorded(mission)) return;
            var state=MissionState.Current;
            var screen=state==null?null:state.Handler as MissionScreen;
            if(screen==null) screen=ScreenManager.TopScreen as MissionScreen;
            if(screen==null || screen.Mission!=mission) return;

            // 1.4.8 registers starting views before OnMissionBehaviorInitialize.
            // Register this late view once. OnMissionLoadingFinished will call
            // OnMissionScreenInitialize for it along with all other views.
            var view=new RollCall(owner,check);
            mission.AddMissionBehavior(view);
            screen.RegisterView(view);
        }

        internal static void InBattle(MissionType mission,Agent agent,Person p)
        {
            var view=mission.GetMissionBehavior<RollCall>();
            if(view!=null && !view.parade && p!=null && agent!=null && !view.disabled)
            {
                var tag=new Tag{Body=agent,Person=p};
                view.entries[agent]=tag;
                // Cache the rank once, outside the camera's projection loop.
                try{tag.Duty=view.owner.HeraldBook40.Duty40(p);}
                catch(Exception e){Debug.Print("[YiGuMuster] Field rank: "+e.Message);}
            }
        }
        internal static Person Lookup(Agent agent)
        {
            var current=MissionType.Current;
            if(current==null || agent==null) return null;
            var view=current.GetMissionBehavior<RollCall>();
            if(view==null || !view.parade || view.owner!=MusterBehavior.Live) return null;
            if(!view.assigned) view.AssignParade();
            Tag tag;
            return view.entries.TryGetValue(agent,out tag)?tag.Person:null;
        }
        private void AssignParade()
        {
            if(!parade || assigned || owner!=MusterBehavior.Live || Mission==null ||
                MissionType.Current!=Mission || Mission.MissionEnded || Mission.IsMissionEnding)return;
            // Yigu fills _soldiers after SpawnAgent returns. Wait for its
            // AfterStart batch before looking up troop types and assigning IDs.
            var bodies=new List<Agent>();
            foreach(Agent a in Mission.Agents)
                if(a!=null && a.IsHuman && !a.IsHero && a!=Mission.MainAgent && isSoldier(a))
                    bodies.Add(a);
            if(bodies.Count==0) return;
            var book=owner.ParadeBook();
            if(book==null) return;
            var roll=new ParadeRoll(book);
            bodies.Sort((a,b)=>a.Index.CompareTo(b.Index));
            foreach(var a in bodies)
            {
                var unit=a.Character as TaleWorlds.CampaignSystem.CharacterObject;
                if(!MusterBehavior.Regular(unit)) continue;
                var p=roll.Next(unit.StringId);
                if(p!=null) entries[a]=new Tag{Body=a,Person=p};
            }
            today=MusterBehavior.Today;
            // Expose the finished mapping before the engine refreshes visuals.
            // A conversation lookup in a refresh callback must not assign twice.
            assigned=true;
            if(book.Lock40 || (book.Gear40.Count==0 && (!book.Uniform50 || book.Banners50.Count==0)))return;
            var gear=new ParadeGear41(book);
            foreach(var a in bodies)
            {
                Tag tag;
                if(!entries.TryGetValue(a,out tag))continue;
                try
                {
                    if(a.Mission!=Mission || !a.IsActive() || a.Character==null)continue;
                    var kit=gear.Take(tag.Person,a.Character.StringId);
                    // Never invoke the combat path (health and battle bonuses).
                    bool coloured=false;
                    try{coloured=Livery50.Prepare(book,a,tag.Person);}
                    catch(Exception ex){Debug.Print("[YiGuMuster] Parade colours: "+ex.Message);}
                    if(kit==null){if(coloured)Stock40.Refresh41(a,a.SpawnEquipment);continue;}
                    var desired=Stock40.Prepare41(a,kit,true);
                    if(desired!=null || coloured)Stock40.Refresh41(a,desired??a.SpawnEquipment);
                    Debug.Print("[YiGuMuster] Parade kit #"+tag.Person.Number+" "+tag.Person.Name+
                        " agent="+a.Index+" "+String.Join(", ",kit.ConvertAll(g=>CombatGear41.Trace(a.SpawnEquipment,g))));
                }
                catch(Exception e){Debug.Print("[YiGuMuster] Parade gear #"+tag.Person.No+": "+e);}
            }
        }
        public override void OnMissionScreenInitialize()
        {
            base.OnMissionScreenInitialize();
            if(parade && owner==MusterBehavior.Live)
            {
                try { AssignParade(); }
                catch(Exception e) { Debug.Print("[YiGuMuster] Parade setup: "+e); }
            }
        }
        private bool ShouldDisplay()
        {
            if(owner!=MusterBehavior.Live || MissionScreen==null || Mission==null ||
               MissionType.Current!=Mission || Mission.MissionEnded || Mission.IsMissionEnding ||
               MissionScreen.IsPhotoModeEnabled || MissionScreen.IsConversationActive ||
               MissionScreen.IsFocusLost || MissionScreen.IsRadialMenuActive ||
               ScreenManager.TopScreen!=MissionScreen || IsViewSuspended) return false;
            var mode=Mission.Mode;
            bool battle=(mode==MissionMode.Battle || mode==MissionMode.Stealth) &&
                Mission.CombatType==MissionType.MissionCombatType.Combat;
            bool blocked=mode==MissionMode.Conversation || mode==MissionMode.Barter ||
                mode==MissionMode.CutScene || InformationManager.IsAnyInquiryActive();
            return LabelRules.Show(parade,!parade &&
                (Keys.IsKeyDown(InputKey.LeftAlt)||Keys.IsKeyDown(InputKey.RightAlt)),battle,blocked);
        }
        public override void OnMissionScreenTick(float dt)
        {
            base.OnMissionScreenTick(dt);
            if(disabled) return;
            try
            {
                if(!ShouldDisplay()) { Hide();return; }
                var main=Mission.MainAgent;
                var camera=MissionScreen.CustomCamera??MissionScreen.CombatCamera;
                if(main==null || !main.IsActive() || camera==null) {Hide();return;}
                untilScan-=dt;
                var resolution=MBWindowManager.GetScreenResolution();
                if(resolution.x<=0 || resolution.y<=0) {Hide();return;}
                if(untilScan<=0)
                {
                    if(parade && !assigned) AssignParade();
                    Scan(camera,main.Position,resolution);
                    untilScan=.10f;
                }
                if(near.Count==0) {if(canvas!=null) canvas.HideFrom(0);return;}
                if(canvas==null) canvas=new LabelCanvas(MissionScreen);
                Draw(camera,resolution);
            }
            catch(Exception e)
            {
                disabled=true;
                Debug.Print("[YiGuMuster] Name overlay disabled for this mission: "+e);
                RemoveLayer();
            }
        }
        private static bool Project(Camera camera,Agent a,Vec2 resolution,out Vec3 eye,out float x,out float y)
        {
            eye=a.GetEyeGlobalPosition();
            var above=eye;above.z+=.37f;
            float w=0;x=0;y=0;
            MBWindowManager.WorldToScreen(camera,above,ref x,ref y,ref w);
            return LabelRules.InFront(x,y,w,resolution.x,resolution.y);
        }
        private void Scan(Camera camera,Vec3 player,Vec2 screen)
        {
            near.Clear();
            // A tight line of troops can put two helmets close together.
            // Give the actual interaction target priority over its neighbours.
            Agent focus=null;
            if(parade)
            {
                var controller=Mission.GetMissionBehavior<MissionMainAgentController>();
                if(controller!=null && controller.InteractionComponent!=null)
                    focus=controller.InteractionComponent.CurrentFocusedObject as Agent;
            }
            foreach(var item in entries)
            {
                var t=item.Value;
                Agent a=t.Body;
                if(!a.IsActive() || a.IsFadingOut()) continue;
                float d2=player.DistanceSquared(a.Position);
                if(!LabelRules.InRange(parade,d2)) continue;
                float x,y;Vec3 eye;
                if(!Project(camera,a,screen,out eye,out x,out y)) continue;
                t.Distance2=d2;
                t.Order=LabelRules.Priority(x,y,screen.x,screen.y,d2,t.Shown,a==focus);
                t.Clear=false;
                t.Shown=false;
                near.Add(t);
            }
            near.Sort(Tag.Compare);
            if(near.Count>RayBudget) near.RemoveRange(RayBudget,near.Count-RayBudget);
            Vec3 origin=camera.Position;
            foreach(var t in near)
            {
                Vec3 eye=t.Body.GetEyeGlobalPosition();
                float dist;
                t.Clear=!Mission.Scene.RayCastForClosestEntityOrTerrainFixedPhysics(origin,eye,out dist)
                    || dist+.22f>=origin.Distance(eye);
            }
        }
        private void Draw(Camera camera,Vec2 screen)
        {
            float scale=canvas.Scale;
            if(!(scale>0)) {canvas.HideFrom(0);return;}
            int count=0;
            bool detailed=false;
            foreach(var t in near)
            {
                if(!t.Clear || !t.Body.IsActive()) continue;
                float x,y; Vec3 eye;
                if(!Project(camera,t.Body,screen,out eye,out x,out y)) continue;
                LabelBox box;
                bool expand=parade && !detailed && t.Distance2<=LabelRules.DetailRadius*LabelRules.DetailRadius;
                int chars=t.Person.Name.Length+t.Duty.Length;
                if(!LabelRules.Place(x,y,screen.x,screen.y,scale,parade,expand,chars,layout,count,out box)
                   && (!expand || !LabelRules.Place(x,y,screen.x,screen.y,scale,parade,false,chars,layout,count,out box)))
                    continue;
                layout[count]=box;
                detailed|=box.Expanded;
                t.Shown=true;
                canvas.Draw(count++,t.Person,box,today,parade?(int?)null:owner.LiveKills(t.Person),t.Duty);
                if(count>=(parade?LabelRules.MaxParade:LabelRules.MaxBattle)) break;
            }
            canvas.HideFrom(count);
        }
        public override void OnAgentDeleted(Agent agent)
        {
            Tag t;
            if(agent!=null && entries.TryGetValue(agent,out t))
            {
                near.Remove(t);
                entries.Remove(agent);
            }
            base.OnAgentDeleted(agent);
        }
        private void Hide()
        {
            if(canvas!=null) canvas.HideFrom(0);
            untilScan=0;
        }
        private void RemoveLayer()
        {
            if(canvas==null) return;
            try { canvas.Dispose(); }
            catch(Exception e) { Debug.Print("[YiGuMuster] Removing name layer: "+e); }
            canvas=null;
        }
        public override void OnConversationBegin() { Hide();base.OnConversationBegin(); }
        protected override void OnSuspendView() { Hide();base.OnSuspendView(); }
        public override void OnPhotoModeActivated() { Hide();base.OnPhotoModeActivated(); }
        public override void OnMissionScreenDeactivate() { Hide();base.OnMissionScreenDeactivate(); }
        public override void OnMissionScreenFinalize()
        {
            RemoveLayer();near.Clear();entries.Clear();
            base.OnMissionScreenFinalize();
        }
    }
}
