// Managed exercise of the shipped XML with Gauntlet's actual widget factory.
// No display, native renderer, game state or OS keyboard needed.
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using TaleWorlds.Library;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.Data;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.GauntletUI.PrefabSystem;
using TaleWorlds.TwoDimension;
using TaleWorlds.InputSystem;
using YiGuMuster;

internal class MovieProbe
{
    static int width,height;
    sealed class DummyAtlas:ITwoDimensionResourceContext,ITexture
    {
        public int Width{get{return 2048;}} public int Height{get{return 2048;}}
        public bool IsValid{get{return true;}}
        public string Name {get;set;}
        public bool IsLoaded(){return true;}
        public void Release(){}
        public Texture LoadTexture(ResourceDepot depot,string name)
        {
            Expect(Path.GetFileName(name)==FolioArt.Category+"_1","sheet path");
            Name=name;return new Texture(this);
        }
    }
    sealed class VirtualDevice:RealProxy
    {
        VirtualDevice(Type t):base(t){}
        internal static T New<T>(){return (T)new VirtualDevice(typeof(T)).GetTransparentProxy();}
        public override IMessage Invoke(IMessage message)
        {
            var call=(IMethodCallMessage)message;
            var func=(MethodInfo)call.MethodBase;
            Type t=func.ReturnType;
            object result=t==typeof(void)||!t.IsValueType?null:Activator.CreateInstance(t);
            switch(func.Name)
            {
                case "get_Width":result=(float)width;break;
                case "get_ReferenceWidth":result=1920f;break;
                case "get_Height":result=(float)height;break;
                case "get_ReferenceHeight":result=1080f;break;
                case "get_ApplicationTime":result=1f;break;
                case "get_IsValid":case "IsLoaded":result=true;break;
            }
            return new ReturnMessage(result,call.Args,call.ArgCount,call.LogicalCallContext,call);
        }
    }
    static int Main(string[] args)
    {
        string bin=Path.Combine(args[0],"bin","Win64_Shipping_Client");
        AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{
            string file=new AssemblyName(e.Name).Name+".dll";
            foreach(var path in new[]{bin,Path.Combine(args[0],"Modules","Native","bin","Win64_Shipping_Client"),args[2]})
                if(File.Exists(Path.Combine(path,file)))return Assembly.LoadFrom(Path.Combine(path,file));
            return null;
        };
        try{width=Int32.Parse(args[3]);height=Int32.Parse(args[4]);Run(args[0],args[1],bin);return 0;}
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
    static IEnumerable<Widget> Visible(Widget parent)
    {
        if(!parent.IsVisible)yield break;
        yield return parent;
        foreach(var child in parent.Children)foreach(var nested in Visible(child))yield return nested;
    }
    static void Expect(bool result,string action)
    {
        if(!result)throw new InvalidDataException("Movie check: "+action);
    }
    // A HandleClick call alone can succeed through a full-size transparent
    // sibling. Resolve both pointer events at the actual caption first.
    static void CheckPointer(UIContext ui,Widget root,string label)
    {
        var button=Visible(root).OfType<ButtonWidget>().Single(b=>!b.IsDisabled &&
            (label!="收藏" || b.GlobalPosition.X>root.GlobalPosition.X+root.Size.X*.55f) &&
            Visible(b).OfType<TextWidget>().Any(t=>t.Text==label));
        CheckButton(ui,button,label);
    }
    static void CheckButton(UIContext ui,ButtonWidget button,string label)
    {
        var caption=Visible(button).OfType<TextWidget>().First(x=>x.Text==label);
        foreach(string name in new[]{"MousePressed","MouseReleased"})
        {
            var point=caption.GlobalPosition+caption.Size*.5f;
            var hit=PointerTarget(ui,caption,name);
            Expect(hit==button,label+" "+name+" at "+point+" routed to "+
                (hit==null?"nothing":hit.GetType().Name+" "+hit.GlobalPosition+" "+hit.Size));
        }
    }
    static Widget PointerTarget(UIContext ui,Widget caption,string action)
    {
        var manager=ui.EventManager;
        var find=manager.GetType().GetMethod("GetWidgetAtPositionForEvent",BindingFlags.NonPublic|BindingFlags.Instance);
        var evt=Enum.Parse(find.GetParameters()[0].ParameterType,action);
        return (Widget)find.Invoke(manager,new object[]{evt,caption.GlobalPosition+caption.Size*.5f});
    }
    // On the appointment page the same caption occurs in several rows.
    // Resolve fresh widgets after each redraw and target a visible position,
    // not the first binding with this command or a stale item in the VM.
    static ButtonWidget DutyButton(Widget root,string label,int index=0)
    {
        var choices=Visible(root).OfType<ButtonWidget>().Where(b=>!b.IsDisabled &&
            Visible(b).OfType<TextWidget>().Any(t=>t.Text==label))
            .OrderBy(b=>b.GlobalPosition.Y).ThenBy(b=>b.GlobalPosition.X).ToArray();
        Expect(index<choices.Length,"appointment button "+label+" #"+(index+1)+" of "+choices.Length);
        return choices[index];
    }
    static void PressDuty(UIContext ui,Widget root,Action tick,string label,int index=0)
    {
        var button=DutyButton(root,label,index);
        CheckButton(ui,button,label);
        InvokeClick(button);
        tick();
    }
    static string Appoint(UIContext ui,Widget root,Action tick,RosterVM vm,string action)
    {
        // A name must not accidentally appoint the soldier. Only the explicit
        // action on the right may execute that row's order.
        var rows=vm.DutyPeople.Where(x=>x.Count==action).ToArray();
        Expect(rows.Length>=2,"two distinct choices for "+action);
        for(int i=0;i<rows.Length;i++)CheckButton(ui,DutyButton(root,action,i),action);
        var chosen=rows[1];
        var button=DutyButton(root,action,1);
        var name=Visible(root).OfType<TextWidget>().Where(t=>t.Text==chosen.Title)
            .OrderByDescending(t=>t.GlobalPosition.X).First();
        Expect(name.GlobalPosition.X+name.Size.X<=button.GlobalPosition.X+1 &&
            Math.Abs(name.GlobalPosition.Y+name.Size.Y*.5f-button.GlobalPosition.Y-button.Size.Y*.5f)<button.Size.Y,
            "name aligned with second "+action+" button");
        Expect(PointerTarget(ui,name,"MousePressed")!=button && PointerTarget(ui,name,"MouseReleased")!=button,
            "reading a name cannot issue an order");
        PressDuty(ui,root,tick,action,1);
        Expect(vm.Order50,"uncommitted appointment");
        PressDuty(ui,root,tick,vm.File51?"授任伍长":"骑术");
        Expect(vm.DutyOpen && !vm.DutyPlan && vm.DutyIncumbent==chosen.Title,"appointed the selected row: "+chosen.Title);
        return chosen.Title;
    }
    static void CheckAppointments(UIContext ui,Widget root,Action tick,RosterVM vm,Book book,Person friend)
    {
        Action<string> press=label=>PressDuty(ui,root,tick,label);
        var camp=book.CorpsOf(friend);
        press("武将");Expect(vm.GeneralOpen42 && vm.GeneralRows42.Count==2 && !vm.MainShown41,"party directory");
        press("关羽");Expect(vm.GeneralName42=="关羽" && vm.GeneralHasCard42,"hero details");
        press("返回名册");Expect(vm.MainShown41,"return from directory");
        press("部曲");press("军职任免");
        Expect(vm.DutyPosts.Count==5 && !book.Commands40.ContainsKey(camp),"all ranks before any commitment");
        var hintButton=DutyButton(root,"伍长");
        Expect(hintButton.GetChild(hintButton.ChildCount-1).GetType().Name=="HintWidget","rank owns a hover hint");
        string advice=null;
        Action<Type,object[]> show42=(t,a)=>{if(t==typeof(string))advice=(string)a[0];};
        Action hide42=()=>{advice=null;};
        InformationManager.OnShowTooltip+=show42;
        InformationManager.OnHideTooltip+=hide42;
        try
        {
            foreach(var button in new[]{hintButton,DutyButton(root,"第1伍")})
            {
                var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
                typeof(Widget).GetMethod("OnHoverBegin",flags).Invoke(button,null);
                Expect(advice!=null && advice.Contains("满 5 人"),"actual rank hover enters through the bound hint");
                typeof(Widget).GetMethod("OnHoverEnd",flags).Invoke(button,null);
                Expect(advice==null,"leaving the rank dismisses the tooltip");
            }
        }
        finally{InformationManager.OnShowTooltip-=show42;InformationManager.OnHideTooltip-=hide42;}
        press("伍长");press("第1伍");press("任命");
        Expect(vm.File51 && !book.Commands40.ContainsKey(camp),"review before a direct file appointment");
        press("返回任免");Expect(!vm.Desk50 && !book.Commands40.ContainsKey(camp),"cancel a file order resets offer");
        press("任命");press("授任伍长");
        Expect(book.Commands40[camp].Posts.Values.Count(x=>x.Chief!=0)==1,"direct appointment without auto button");
        press("撤销");Expect(!book.Commands40.ContainsKey(camp),"restore pristine camp");
        press("分伍");Expect(vm.DutyTeams42 && vm.DutyPeople.Count==5,"five in first file");
        press("对调");Expect(vm.PickOpen && !vm.PickCanAccept,"choose transfer by dossier");
        press("取消");press("第3伍");press("调入");
        Expect(vm.PickOpen && !vm.PickCanAccept,"partial file opens transfer picker");
        press("取消");press("返回任免");press("自动补任");
        Expect(vm.DutyPlan && !book.Commands40.ContainsKey(camp),"no seats committed before approval");
        press("确认补任");press("弓术");
        var c=book.Commands40[camp];
        Expect(vm.DutyOpen && !vm.DutyPlan && c.Seats.Count==12 && c.Posts.Count==3 &&
            c.Posts.Values.All(p=>p.Chief!=0),"twelve soldiers yield two squads and one section");
        press("什长");
        Expect(vm.DutyPosts.Count==1 && vm.DutyPosts[0].Count=="什长" && vm.DutyPostName=="第1什 · 什长","section filter");
        press("伍长");
        Expect(vm.DutyPosts.Count==2 && vm.DutyPosts.All(p=>p.Count=="伍长"),"squad filter");
        press("第2伍");
        var candidate41=vm.DutyPeople[0].Person;
        press(vm.DutyPeople[0].Title);
        Expect(vm.PickOpen && vm.PickCanAccept && vm.PickCard.Person==candidate41,"inspect a candidate with full card");
        press("取消");
        int key=Command40.Key(5,0),prior=c.Posts[key].Chief;
        Expect(vm.DutyPostName=="第2伍 · 伍长" && vm.DutyIncumbent==book.All[prior-1].Name,"second squad incumbent");
        press("阶数");
        Expect(vm.PickOpen && vm.PickRank && !vm.PickCanAccept && vm.PickRows.All(x=>x.Person.No!=prior),
            "choose the replacement by tier without including the current incumbent");
        press("原序");press("军籍");Expect(vm.PickSortLabel=="军籍" && !vm.PickOrderOpen,"choose picker metric");
        press("排序");Expect(vm.PickUp,"reverse picker sort");
        press("类别");Expect(vm.PickRole,"switch to role");
        press("弓箭手");press("文化");Expect(vm.PickCulture,"switch to culture");
        press("幽州");Expect(vm.PickFiltered42 && vm.PickFilters42.Contains("类别") && vm.PickFilters42.Contains("文化"),"two dimensions");
        press(vm.PickFilters42);Expect(!vm.PickFiltered42,"clear conditions");
        press("名称");Expect(vm.PickName,"switch to unit name");
        press("取消");Expect(vm.DutyOpen && c.Posts[key].Chief==prior,"cancel leaves the incumbent unchanged");
        string chosen=Appoint(ui,root,tick,vm,"改任");
        Expect(c.Posts[key].Chief!=prior && book.All[c.Posts[key].Chief-1].Name==chosen,"reassign this squad only");
        press("撤销");
        Expect(c.Posts[key].Chief==prior && vm.DutyIncumbent==book.All[prior-1].Name,"undo reassignment");
        press("卸任");
        Expect(c.Posts[key].Chief==0 && vm.DutyIncumbent=="待任","vacate the selected squad");
        press("撤销");Expect(c.Posts[key].Chief==prior,"undo removal");
        press("将领");
        Expect(vm.DutyPosts.Count==2 && vm.DutyPosts.Any(x=>x.Title=="主将") && vm.DutyPosts.Any(x=>x.Title=="副将"),
            "show the two general posts");
        press("主将");
        Expect(vm.DutyPostName=="主将" && vm.DutyIncumbent=="待任","commander vacancy");
        press("册封同伴");Expect(vm.DutyRaised && vm.DutyNoApplicants,"filter promoted officers");
        press("全部人选");Expect(vm.DutyEvery && vm.DutyPeople.Count==2,"all generals restored");
        string general=Appoint(ui,root,tick,vm,"任命");
        Expect(camp.ChiefName==general && camp.DeputyName=="","appoint the selected general");
        press("撤销");Expect(camp.ChiefName=="" && camp.ChiefId=="","undo general appointment");
        press("全部");Expect(vm.DutyPosts.Any(x=>x.Count=="伍长") && vm.DutyPosts.Any(x=>x.Count=="什长"),"show all ranks");
        press("只看空缺");
        Expect(vm.DutyVacancies && vm.DutyPosts.Count==2 && vm.DutyPosts.All(p=>p.Subtitle=="待任"),"incumbents hidden under vacancy filter");
        press("返回部曲");Expect(!vm.DutyOpen && vm.AtCamp,"leave appointment page");
        press("返回名册");Expect(vm.ShowCard && vm.Card.Person==friend,"appointment page retained the selected soldier");

        // A separate garrison lets us exercise the alternative confirmation
        // without resetting any posts or discarding pending recall orders.
        var guard=book.All.Where(p=>p.Stationed).Take(5).ToArray();
        press("部曲");press("新建部曲");
        Expect(vm.PickMulti && !vm.PickCanAccept && vm.PickNext,"choose founders without preselecting a party");
        foreach(var p in guard)
        {
            vm.PickSearch="#"+p.Number;tick();
            Expect(vm.PickRows.Single().Person==p,"garrison candidate by number");
            vm.PickRows[0].ExecuteChoose();tick();
        }
        press("核对名单");
        Expect(vm.Drafting && vm.ArchiveText.Contains("新建部曲  5 人") && book.Corps.Count==1,"review founders before naming");
        vm.ArchiveDraft="洛阳卫";tick();press("确认建营");
        var other=book.CorpsOf(guard[0]);
        Expect(other!=null && book.CorpsMembers(other).SequenceEqual(guard),"founders assigned to new garrison camp");
        press("军职任免");Expect(vm.DutyCamp=="洛阳卫","current camp takes priority over the underlying soldier");
        press("自动补任");press("仅补员");
        Expect(!vm.DutyPlan && book.Commands40[other].Seats.Count==5 && book.Commands40[other].Posts.Single().Value.Chief==0 &&
            c.Posts.Values.All(p=>p.Chief!=0) && book.Orders().Count()==11,"organize only leaves a vacancy and preserves the other camp and orders");
        press("返回部曲");Expect(vm.AtCamp && vm.ArchiveTitle.Contains("洛阳卫"),"return to garrison company");
        press("返回名册");

        // The single-choice panel and the three-course panel share a data
        // source. Check pointer routing after rebuilding each course row.
        int start=book.All.Count;
        for(int i=1;i<=88;i++)
            book.Register(new Person{No=start+i,Name="袁"+i,Unit="弓手",Kind="offer",Joined="建安三年",
                Initial="弓手",Bio="兵",Origin="中原",Source="应募"});
        Expect(book.EnlistCorps(camp,"初九",book.All.Skip(start))==null,"reinforce to one hundred");
        book.Arrange40(camp,book.Pending40(camp),"初九");
        c=book.Commands40[camp];
        book.Appoint40(c,3,friend,0,"初九");book.ObservePosts50("初九");
        Expect(c.Posts[3].Chief==friend.No,"hundred command attached to selected soldier");
        var leader=book.Officer50(friend);
        int initial=leader.Spec;
        vm.SearchText="#"+friend.Number;tick();
        Expect(vm.ShowCard && vm.Card.Person==friend,"open new commander's service record");
        press("领兵与传习");press("定专精");
        Expect(vm.Senior51 && vm.Fields51.Count==3 && vm.Commands51.Count==3,"three courses open together");
        press("骑术");press("侦察");press("管理");press("返回上页");
        Expect(!vm.Order50 && leader.Spec==initial && leader.Field51==-1 && leader.Command51==-1,
            "cancel discards all three draft selections");
        press("定专精");press("双手");press("工程");press("战术");
        Expect(vm.FirstFour50[1].Active && vm.Fields51[2].Active && vm.Commands51[0].Active &&
            leader.Spec==initial && leader.Field51==-1 && leader.Command51==-1,"highlighted choices await confirmation");
        press("确定专精");
        Expect(!vm.Order50 && leader.Spec==1 && leader.Field51==2 && leader.Command51==0,
            "confirmed courses replace the draft together");
        press("返回军籍");
    }
    static void Click(Widget root,string label)
    {
        var buttons=Visible(root).OfType<ButtonWidget>().Where(b=>!b.IsDisabled && Visible(b).OfType<TextWidget>().Any(t=>t.Text==label)).ToArray();
        if(buttons.Length!=1)throw new InvalidOperationException("Button "+label+" count "+buttons.Length);
        InvokeClick(buttons[0]);
    }
    static void InvokeClick(ButtonWidget button)
    {
        typeof(ButtonWidget).GetMethod("HandleClick",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(button,null);
    }
    static void Run(string game,string module,string bin)
    {
        var depot=new ResourceDepot();
        depot.AddLocation(game+"\\","GUI\\GauntletUI\\");
        foreach(var path in new[]{game+"\\Modules\\Native",game+"\\Modules\\SandBox",game+"\\Modules\\YiGuThreeKingdoms",module})
            depot.AddLocation(path+"\\","GUI\\");
        depot.CollectResources();
        var sprites=new SpriteData("SpriteData");
        sprites.Load(depot);
        var atlas=sprites.SpriteCategories[FolioArt.Category];
        if(width!=1024){
            atlas.Load(new DummyAtlas(),depot);
            Expect(atlas.IsLoaded && sprites.GetSprite("ygm28_choice").Texture.IsValid,"atlas resolution");
        }
        var fonts=new FontFactory(depot);
        fonts.LoadAllFonts(sprites);fonts.OnLanguageChange("简体中文");
        var brushes=new BrushFactory(depot,"Brushes",sprites,fonts);
        brushes.Initialize();
        var devices=new TwoDimensionContext(VirtualDevice.New<ITwoDimensionPlatform>(),VirtualDevice.New<ITwoDimensionResourceContext>(),depot);
        var names=new List<string>{"TaleWorlds.GauntletUI.dll","TaleWorlds.GauntletUI.ExtraWidgets.dll","TaleWorlds.MountAndBlade.GauntletUI.Widgets.dll"};
        foreach(var name in names)Assembly.LoadFrom(Path.Combine(bin,name));
        WidgetInfo.Refresh();
        TaleWorlds.GauntletUI.GamepadNavigation.GauntletGamepadNavigationManager.Initialize();
        var ui=new UIContext(devices,VirtualDevice.New<IInputContext>(),sprites,fonts,brushes);
        ui.Initialize();
        var factory=new WidgetFactory(depot,"Prefabs");
        factory.PrefabExtensionContext.AddExtension(new PrefabDatabindingExtension());
        factory.Initialize(names);
        var book=new Book(812);
        var roll=new Roll{Day=1,Date="建安三年二月初六"};
        roll.Get(new UnitKind{Id="offer",Label="弓手"}).Count=12;
        book.Reconcile(roll);
        var officer=book.All.Last();
        officer.Name="曹且";officer.Kills=41;officer.EstimatedKills=2;officer.CustomTitle="白马先锋";officer.Favorite=true;
        officer.OfficerVictory=true;
        officer.Note("建安三年二月初一","随军 · 洛阳");
        officer.Note("建安三年二月初二","参战 · 野战进攻 · 胜利");
        officer.Note("建安三年二月初三","负伤 · 野战");
        officer.Note("建安三年二月初六","伤愈 · 返回主队");
        officer.Note("建安三年二月初七","参战 · 虎牢关 · 守城战 · 胜利");
        officer.Note("建安三年二月初八","升为精锐");
        officer.Note("建安三年二月初九","获誉 · 初露锋芒");
        var report=new WarReport{Own=true,Day=2,Date="建安三年二月初七",Title="虎牢关 · 守城战 · 对阵曹操 · 胜利",EliteKnown=true};
        report.East43=1767;report.North43=1307;
        var row=new WarRow{No=officer.No,Unit=officer.Unit,Fought=true,Kills=11,Estimated=2,Officers=new[]{"张辽","徐晃"}};
        row.Elites.Add(new EliteKill{Id="tiger",Name="虎豹骑",Tier=7,Kills=2,Estimated=1});
        report.Rows.Add(row);book.Reports.Add(report);
        var friend=book.All.First();
        friend.Name="刘安";
        for(int n=1;n<=9;n++)friend.Note("建安三年二月"+n+"日","随军 · 洛阳");
        report.Rows.Add(new WarRow{No=friend.No,Unit=friend.Unit,Fought=true});
        Expect(book.CreateCorps("同甘营","建安三年二月初一",book.All)==null,"prepare company");
        UnitFacet.Provider=_=>new UnitFacet{Category="弓箭手",Tier=6,CultureId="you",CultureName="幽州"};
        var posting=new PostBatch{Id=6,Count=9,Date="建安三年二月下旬",From="主队"};
        for(int i=13;i<=23;i++)
            book.Register(new Person{No=i,Name="林"+i,Unit="弓手",Kind="offer",Post="luoyang",PostName="洛阳",PostOwner="own",Posting=i<=21?posting:null,Joined="建安三年",Initial="弓手",Bio="兵",Origin="中原",Source="应募"});
        book.Register(new Person{No=24,Name="陈原",Unit="弓手",Kind="offer",ColumnId="zhao",ColumnName="赵云所部",
            ColumnLeader="leader",Joined="建安三年",Initial="弓手",Bio="兵",Origin="中原",Source="应募"});
        var columnReport=new WarReport{Own=false,Day=1,Date="建安三年二月初六",Title="赵云所部 · 宛城 · 野战进攻 · 胜利 · 自动战斗"};
        columnReport.Rows.Add(new WarRow{No=24,Unit="弓手",Fought=true,Away=true});
        book.Reports.Insert(0,columnReport);
        var vm=new RosterVM(book,10,"建安三年三月初二","陈昭",x=>{},(k,n)=>"");
        vm.PlainArt=!atlas.IsLoaded;
        var movie=GauntletMovie.Load(ui,factory,"YiGuMusterRoster",vm,true,false);
        if(movie==null || !movie.IsLoaded)throw new InvalidOperationException("not loaded");
        movie.Update();ui.Update(.016f);ui.LateUpdate(.016f);
        var root=movie.RootWidget.FindChild("RosterSheet",true);
        Expect(root!=null && root.GlobalPosition.X>=0 && root.GlobalPosition.Y>=0 &&
            root.GlobalPosition.X+root.Size.X<=width+.1f && root.GlobalPosition.Y+root.Size.Y<=height+.1f,"frame bounds");
        Console.WriteLine("Gauntlet "+width+"x"+height+" at "+root.GlobalPosition+", book "+root.Size+", scale "+ui.Scale);
        Action tick=()=>{movie.Update();ui.Update(.016f);ui.LateUpdate(.016f);};
        Func<string,bool> shows=s=>Visible(root).OfType<TextWidget>().Any(t=>t.Text==s);
        // The dossier may also display a button named 击败敌将 behind the menu.
        Action<string> click=name=>{ Click(vm.SortOpen?root.FindChild("YgmSortChoices",true):root,name);tick(); };
        var soldiers=root.FindChild("YgmSoldiers",true);
        Expect(soldiers!=null && soldiers.ChildCount==8 && shows("43") && shows("白马先锋"),"initial character");
        var titles=Visible(root).OfType<TextWidget>().ToList();
        Expect(titles.First(t=>t.Text=="士兵名册").Brush.Font.Name=="AlimamaDaoLiTi-Regular","display font");
        Expect(titles.First(t=>t.Text=="曹且").Brush.Font.Name=="simkai","body font");
        Expect(Visible(root).Where(t=>t.GetType().Name=="ImageIdentifierWidget").Count()==0,"no accidental portrait requests for empty IDs");
        Expect(Math.Abs(soldiers.GetChild(7).GlobalPosition.Y-soldiers.GetChild(0).GlobalPosition.Y-525*ui.Scale)<2,"eight rows correctly arranged");
        vm.OfficerSource=()=>new Dictionary<string,string>{{"demo1","赵云"},{"demo2","关羽"}};
        Action<string> duty=label=>PressDuty(ui,root,tick,label);
        duty("信匣");duty("沙盘演令");duty("沿途军情");duty("看军情");
        Expect(vm.Leaf53 && shows("所见敌军") && shows("目击距今"),"intel metrics");
        duty("临阵传令");duty("支援友军");
        Expect(vm.Leaf53 && vm.CommandLabel54=="查看现令" && book.Mail53.Field.Orders.Count==0,"relief order in isolated drill");
        duty("查看现令");duty("撤回军令");
        Expect(vm.Leaf53 && vm.CommandLabel54=="临阵传令","cancel command and return to original report");
        duty("盯防一日");Expect(vm.Return53.Contains("尚余") && book.Mail53.Scouts.Count==0,"drill watches a column without touching the world");
        duty("停止盯防");duty("返回信匣");duty("分队军令");duty("战况");duty("设法撤离");
        Expect(vm.Return53.Contains("已令") && book.Mail53.Field.Orders.Count==0,"withdraw only inside exercise");
        duty("返回上页");duty("待回");duty("回令");
        Expect(vm.Leaf53 && shows("坚守城池") && shows("准其出战") && shows("调部驰援"),"letter reply toolbar");
        duty("坚守城池");duty("调部驰援");duty("黄忠所部");duty("发令");
        Expect(vm.Leaf53 && vm.Aside50.Contains("驰援中") && book.Mail53.Orders.Count==0,"dispatch drill isolates troops");
        duty("返回信匣");duty("返回上页");duty("返回军籍");
        Expect(vm.Under50,"courier closes at original soldier");
        Console.WriteLine("PASS sealed orders, reading, reply, relief and return");
        Action<Person> pickOne=p=>{
            Expect(vm.PickOpen && !vm.PickMulti && !vm.PickCanAccept,"pick one soldier without silently choosing the open card");
            vm.PickSearch="#"+p.Number;tick();
            Expect(vm.PickRows.Single().Person==p,"one candidate by military id");
            duty(p.Name);
            Expect(vm.PickCanAccept && vm.PickCard.Person==p,"review selected candidate");
            duty(vm.PickAcceptLabel);
        };
        vm.PlaceSource43=()=>new List<Locality43>{
            Locality43.Create("pass_test","河南尹-虎牢关",false,true,1767,1307),
            Locality43.Create("city_test","河南尹-洛阳",true,false,1728,1282)};
        duty("征战图");Expect(vm.AtlasOpen43 && vm.AtlasRows43.Count==1 && shows("查阅军报"),"open atlas");
        var world=root.FindChild("World43",true);
        var pin43=Visible(world).OfType<TextWidget>().Single(x=>x.Text=="1");
        var expectedPin=vm.AtlasRows43[0];
        Expect(Math.Abs((pin43.GlobalPosition.X-world.GlobalPosition.X)/ui.Scale-expectedPin.PinX43)<2 &&
            Math.Abs((pin43.GlobalPosition.Y-world.GlobalPosition.Y)/ui.Scale-expectedPin.PinY43)<2,"project pin onto actual map");
        duty("查地名");duty("关隘");duty("河南尹-虎牢关");
        Expect(vm.Finder43 && shows("虎牢关") && vm.MapDetail43 && shows("4 倍"),"find gate and zoom");
        duty("放大");duty("缩小");duty("返回战历");Expect(vm.MapWide43 && shows("查阅军报"),"restore route zoom");
        duty("查阅军报");Expect(vm.Brief && shows("返回征战图"),"report with trail");
        duty("普通战役 · 改定");duty("重大战役");Expect(vm.DraftMajor43 && vm.NameDraft43=="虎牢关之战","propose the site's name");
        duty("关键战役");duty("载入军报");Expect(vm.Cinnabar43 && shows("虎牢关之战"),"change rank");
        duty("关键战役 · 改定");duty("普通战役");vm.NameDraft43="";tick();duty("载入军报");
        duty("返回征战图");duty("返回军籍");
        vm.RewardPurse40=()=>new Purse40{Balance=()=>2100};
        duty("封赏");duty("赏赐军资");duty("300 钱");Expect(vm.SilverMedium43,"set medium grant");
        duty("取消");duty("返回军籍");vm.RewardPurse40=Purse40.Player;
        vm.AttributeSource43=(source,person)=>new AttributeSnapshot43{
            Tier=6,Level=31,Limit=100,Skills=Enumerable.Range(0,18).Select(i=>i*25).ToArray()
        };
        foreach(string shortcut in new[]{"个人属性","封赏"})
        {
            duty(shortcut);
            Expect(!vm.PickOpen && vm.HallBrowse && vm.HallSubject==officer.Name,"direct from dossier "+shortcut);
            if(shortcut=="个人属性"){
                Expect(vm.AttributesOpen43 && shows("骑术") && shows("单手") && shows("兵种生命上限"),"attributes UI");
                tick();
                var icons=Visible(root).Where(x=>x.GetType().Name=="SkillIconVisualWidget").ToArray();
                string[] skills="onehanded twohanded polearm bow crossbow throwing riding athletics crafting scouting tactics roguery charm leadership trade steward medicine engineering".Split(' ');
                Expect(icons.Length==skills.Length,"native skill icon count");
                for(int i=0;i<icons.Length;i++){
                    var icon=icons[i];
                    string key=@"SPGeneral\Skills\gui_skills_icon_"+skills[i];
                    Expect(icon.Sprite!=null && icon.Sprite==sprites.GetSprite(key),"native skill artwork "+key);
                    var value=Visible(icon.ParentWidget).OfType<TextWidget>().Single(x=>x.Text==(i*25).ToString());
                    Expect(icon.Size.X>0 && icon.GlobalPosition.X+icon.Size.X<=value.GlobalPosition.X &&
                        icon.GlobalPosition.Y<value.GlobalPosition.Y+value.Size.Y && icon.GlobalPosition.Y+icon.Size.Y>value.GlobalPosition.Y,
                        "skill value beside icon "+key);
                }
                Console.WriteLine("PASS 18 native skill sprites matched 18 adjacent values");
            }
            if(shortcut=="封赏"){
                duty("授予军职");Expect(!vm.PickOpen && vm.HallSubject==officer.Name && shows("第1伍 · 伍长"),"choose an office not a new person");
                duty("返回上页");duty("赐予装备");Expect(vm.KitOpen41 && vm.HallSubject==officer.Name,"issue to the current soldier");
                duty("返回上页");Expect(vm.HallTitle.Contains("封赏"),"back to the soldier's rewards");
            }
            duty("返回军籍");
            Expect(vm.ShowCard && vm.Card.Person==officer && !vm.HallOpen,"same soldier");
        }
        duty("军械簿");Expect(vm.IsArmory42 && shows("点名赐装"),"global gear ledger");duty("返回名册");
        duty("设置");Expect(shows("重要军情"),"settings");duty("返回名册");
        duty("部曲");
        int lines=book.All.Sum(p=>p.History.Count);
        duty("军职任免");Expect(vm.DutyOpen && !vm.DutyPlan && shows("自动补任"),"open appointment page");
        duty("自动补任");
        Expect(vm.DutyPlan && book.Commands40.Count==0 && book.All.Sum(p=>p.History.Count)==lines,"no posts or soldier notes during preview");
        CheckButton(ui,DutyButton(root,"确认补任"),"确认补任");
        CheckButton(ui,DutyButton(root,"仅补员"),"仅补员");
        duty("取消");
        Expect(vm.DutyOpen && !vm.DutyPlan && book.Commands40.Count==0 && book.All.Sum(p=>p.History.Count)==lines,"cancel organization without appointing");
        duty("返回部曲");duty("返回名册");Expect(!vm.DutyOpen && !vm.HallOpen && vm.Card.Person==officer,"return from duty preview");
        duty("领兵与传习");
        Expect(vm.Desk50 && vm.Head50=="军中所学","training page");
        duty("历任长官");Expect(vm.Head50=="历任长官","chain of command");
        duty("返回军籍");Expect(vm.ShowCard && !vm.Desk50,"training back");
        duty("军功");Expect(vm.Desk50 && shows("逐战记功"),"personal merit accessible");
        duty("全军排行");Expect(vm.Head50=="全军军功榜","merit roll by mouse");
        duty("记功章程");Expect(vm.Head50=="记功章程","merit rules by mouse");
        duty("返回军籍");Expect(vm.ShowCard && !vm.Desk50,"return from merit");
        duty("部曲");duty("营旗与传承");duty("亲赐营号");
        Expect(vm.Ask50 && vm.Write50,"custom company name");
        duty("取消");duty("整军");Expect(vm.Head50=="整军出阵","livery and signals");
        duty("返回营册");duty("返回名册");
        duty("封赏");duty("赐予装备");Expect(vm.KitOpen41 && vm.HallSubject==officer.Name,"inspect personal equipment");
        Expect(vm.KitOpen41 && shows("护手") && shows("披风") && shows("兵器一"),"all personal slots visible");
        duty("换人");Expect(vm.PickOpen && shows("查看兵甲") && !shows("部队背包"),"kit hidden during change of subject");
        duty("取消");Expect(vm.KitOpen41 && shows("部队背包"),"cancel does not lose place");
        duty("换人");pickOne(friend);
        Expect(vm.KitOpen41 && vm.HallSubject==friend.Name && shows(vm.KitTitle),"change to another recipient");
        duty("换人");pickOne(officer);
        duty("披风");Expect(vm.KitSearch=="披风" && vm.KitDefense,"shoulder filter");
        duty("全部");Expect(vm.KitAll && vm.KitSearch=="","clear armor filters");
         var items41=(List<KeyValuePair<Arm40,int>>)typeof(RosterVM).GetField("kitStock",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(vm);
        var names41=new[]{"大汉围巾","玄色兜鍪","两当铠","精制环首刀","步弓","雕翎箭","坚固的精铁护臂","牛皮战靴","虎纹重甲"};
        int[] slots41={9,5,6,0,0,0,8,7,6};
        for(int i=0;i<names41.Length;i++)
            items41.Add(new KeyValuePair<Arm40,int>(new Arm40{Item="example"+i,Name=names41[i],Slot=slots41[i]},1+i%3));
        typeof(RosterVM).GetMethod("BagRows41",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(vm,null);tick();
        duty("大汉围巾");Expect(vm.KitReady && shows("试穿"),"one click tries on a cape");
        duty("取消");Expect(!vm.KitReady,"cancel preview");
        vm.TrackKit41(1150,275,true,true,false);vm.TrackKit41(330,345,false,true,false);tick();
        Expect(vm.KitDragging && !vm.KitReady,"holding an item");
        vm.TrackKit41(100,351,false,false,true);tick();
        Expect(vm.KitReady && shows("确认赐装") && vm.KitBody41[1].Status=="试穿","drop into cape slot");
        CheckPointer(ui,root,"确认赐装");
        duty("取消");duty("兵器");duty("精制环首刀");duty("兵器四");
        Expect(vm.KitReady && vm.KitWeapons41[3].Status=="试穿","stage weapon in fourth slot");
        duty("返回军籍");Expect(!vm.KitOpen41 && !vm.HallOpen,"return discards preview");
        duty("封赏");Expect(vm.HallRows.Count>0 && shows(vm.HallTitle),"inspect rewards");
        click("赐予称号");Expect(vm.HallEdit && vm.HallAnswer=="白马先锋" && shows("确认"),"show title confirmation");
        click("确认");Expect(vm.HallBrowse && officer.CustomTitle=="白马先锋","confirm without a duplicate change");
        click("返回军籍");
        Expect(!vm.HallOpen && vm.Card.Person==officer && shows("白马先锋"),"hall preserves roster selection");
        click("下页");Expect(soldiers.ChildCount==4 && !shows("白马先锋"),"next page");
        click("上页");Expect(shows("已收藏"),"return page");
        click("1 / 2");Expect(vm.JumpOpen && shows("后十页") && shows("前往"),"open jump selector");
        vm.JumpInput="３";tick();click("前往");Expect(vm.JumpOpen && shows(vm.JumpHint),"invalid page remains editable");
        click("末页");Expect(vm.SortClosed && vm.HavePrevious && soldiers.ChildCount==4,"jump to last page");
        click("2 / 2");click("首页");Expect(vm.Card.Person==officer,"jump to first page");
        CheckPointer(ui,root,"查军报");CheckPointer(ui,root,"展开");CheckPointer(ui,root,"更早");
        click("下页");click("刘安");
        Expect(vm.Card.Person==friend && vm.NoOfficerRecord && vm.ShowCard,"regular without an officer kill");
        foreach(bool batch in new[]{true,false})
        {
            if(batch)
            {
                click("批量选兵");vm.Soldiers[0].ExecuteChoose();tick();click("刘安");
                Expect(friend.Squad && book.All.Count(p=>p.Squad)==2,"two regulars selected");
            }
            foreach(string label in new[]{"查军报","封赏","累计击杀","入伍记","收藏","荣誉与晋升","册封为同伴","展开","更早",vm.OwnCampLabel})
                CheckPointer(ui,root,label);
            click("封赏");Expect(vm.HallBrowse && vm.HallSubject==friend.Name,"regular enters hall");
            click("返回军籍");Expect(vm.BatchPicking==batch && vm.Card.Person==friend,"hall keeps selection");
            click("展开");CheckPointer(ui,root,"查军报");CheckPointer(ui,root,"收起");
            if(!batch)click("收起");
            click("查军报");
            Expect(vm.Brief && vm.SearchText=="#"+friend.Number && vm.ServiceBattles.Count==1,"ordinary soldier dispatch");
            CheckPointer(ui,root,"返回个人军籍");click("返回个人军籍");
            Expect(vm.ShowCard && vm.Card.Person==friend && vm.BatchPicking==batch && vm.HavePrevious &&
                vm.Card.ShowLife!=batch && friend.Squad && book.All.Count(p=>p.Squad)==2,
                "return to same regular on second page, including selection mode");
            if(batch){click("收起");click("结束选兵");}
        }
        click("上页");Expect(vm.Card.Person==officer,"restore officer after regular");
        click("查军报");Expect(vm.Brief && vm.SearchText=="#"+officer.Number && shows("返回个人军籍"),"individual dispatches");
        Expect(vm.PersonalReportList && shows("当时兵种"),"individual battle stats");
        click("建安三年二月初七");Expect(vm.Brief && vm.ServiceBattles.Single().Active,"select personal battle by date");
        click("返回个人军籍");Expect(vm.ShowCard && vm.Card.Person==officer && vm.SearchText=="","personal link return");
        click("累计击杀");Expect(vm.KillTypes && shows("虎豹骑") && shows("共 43 杀") && shows("兵种未详"),"personal victim types");
        click("虎豹骑");Expect(vm.KillFights && shows("共 3 杀") && shows("虎牢关 · 守城战"),"victim battles");
        click("返回汇总");Expect(vm.KillTypes && shows("虎豹骑"),"return to victim types");
        click("查看军籍");Expect(vm.ShowCard,"back to soldier");
        int first41=vm.Soldiers[0].Person.No;
        click("排序");Expect(vm.Ascending41 && !vm.SortOpen && vm.Soldiers[0].Person.No<first41,"ascending by military number");
        click("排序");Expect(vm.Descending41 && vm.Soldiers[0].Person.No==first41,"restore newest first");
        click("军籍");Expect(vm.SortRoster && shows("单场最高") && shows("高阶击杀"),"sort menu");
        PressDuty(ui,root.FindChild("YgmSortChoices",true),tick,"军功");Expect(vm.SortMetric41=="军功" && !vm.Desk50,"last entry sorts by merit");
        duty("军功");Expect(vm.SortRoster,"reopen merit sort");
        click("击败敌将");Expect(vm.Card.Person==officer && shows("击败 2 次"),"officer sort");
        duty("击败敌将");
        click("单场最高");Expect(vm.SortClosed && shows("单场最高"),"pick any sort");
        click("单场最高");click("军籍");Expect(vm.SortClosed && shows("军籍"),"restore military order");
        click("类别");click("弓箭手");Expect(vm.GroupRole&&vm.GroupFiltered&&shows("弩骑兵")&&vm.Groups.Count==10,"nine branches");
        click("阶数");click("6 阶");Expect(vm.GroupRank&&vm.GroupFiltered,"rank");
        click("文化");click("幽州");Expect(vm.GroupCulture&&vm.GroupFiltered,"culture");
        click("批量选兵");click("全选");
        Expect(shows("已全选")&&book.All.Count(p=>p.Squad)==12,"select twelve across two pages");
        click("下页");Expect(vm.Soldiers.Count==4&&vm.Soldiers.All(x=>x.SelectedTroop),"last page selected");
        click("上页");click("结束选兵");click("名称");Expect(vm.RosterFiltered42 && vm.RosterFilters42.Contains("文化"),"keep combined filters");click("看全部");Expect(vm.GroupName&&!vm.GroupFiltered,"return to names");
        click("已收藏");Expect(!officer.Favorite && shows("收藏"),"remove favorite");
        Expect(vm.Card.HistoryRows.Count==5 && shows("行伍纪略") && shows("展开"),"five records and biography");
        Func<string,float> textY=s=>Visible(root).OfType<TextWidget>().First(t=>t.Text==s).GlobalPosition.Y;
        float normalTop=textY("建营");
        click("展开");Expect(vm.Card.HistoryRows.Count==8 && shows("收起") && !shows("行伍纪略"),"expanded service history");
        Expect(Math.Abs(normalTop-textY("建营")-180*ui.Scale)<2 && textY("建营")>textY("在册天数"),"expanded rows use biography space");
        Expect(textY("随军")<textY("荣誉与晋升")-35*ui.Scale,"eighth row clear of footer");
        click("更早");Expect(vm.Card.CanNewer && vm.Card.HistoryRows.Count==1,"expanded history last page");
        click("较近");click("收起");Expect(vm.Card.HistoryRows.Count==5 && shows("行伍纪略"),"restore biography");
        Expect(Math.Abs(normalTop-textY("建营"))<2 && !shows("随军"),"restored row placement");
        click("更早");Expect(vm.Card.CanNewer && shows(vm.Card.HistoryPage),"earlier history");
        click("较近");Expect(!vm.Card.CanNewer,"newer history");
        click("赐号");
        var edit=Visible(root).OfType<EditableTextWidget>().Single(t=>t.Brush.Font.Name=="simkai" && t.SuggestedWidth>500);
        Expect(shows("4 / 8 字") && Math.Abs(edit.Size.Y-68*ui.Scale)<2,"compact title editor");
        vm.EditText="白马";tick();
        Expect(shows("2 / 8 字"),"title edit count");
        click("取消");Expect(shows("白马先锋"),"preserve title");
        click("备注");Expect(Math.Abs(edit.Size.Y-132*ui.Scale)<2 && shows(vm.EditCount),"larger memo editor");
        click("取消");
        click("荣誉与晋升");Expect(vm.HonorsFront && shows("老兵荣誉") && shows("折将先锋") && !shows("赐号"),"honors");
        click("累计击杀");click("返回荣誉");Expect(vm.HonorsFront,"return to honors");
        click("下一页");Expect(vm.BookText && !shows("老兵荣誉"),"routes");
        click("查看军籍");Expect(vm.ShowCard,"return");
        click("军报");Expect(vm.Brief && shows("13") && shows("胜利") && shows("虎豹骑×3"),"battle");
        click("重大");Expect(vm.MajorWar55,"major report filter");
        click("关键");Expect(vm.KeyWar55,"key report filter");
        click("全部");Expect(vm.AnyWar55 && vm.Brief,"restore report summary");
        click("论功行赏");
        Expect(vm.PickOpen && vm.PickRows.Count==2 && vm.PickRows[0].Person==officer &&
            vm.PickInfo.Contains("13 杀") && vm.PickInfo.Contains("破将 2"),"battle honors use this battle's results");
        pickOne(officer);Expect(vm.HallTitle.Contains("封赏") && shows("赐予称号"),"review a battle participant");
        click("返回军报");Expect(vm.Brief && !vm.HallOpen && shows("对阵 曹操"),"return to battle from hall");
        click("斩敌");Expect(vm.Brief && shows("筛选 · 斩敌"),"open scoring soldiers");
        click("本场首功");Expect(vm.Brief && shows("筛选 · 首功") && vm.Soldiers.Count==1,"open tied leaders");
        click("筛选 · 首功");click("全部");click("军报摘要");
        Expect(shows("对阵 曹操") && shows("虎牢关 · 守城战"),"foe and battlefield");
        click("战况详表");Expect(vm.Situation && shows("当场在册战绩"),"field details");
        click("返回军报");click("兵种战绩");Expect(vm.UnitSheet && shows("战时兵种"),"units");
        click("返回军报");click("交锋记录");Expect(vm.EncounterSheet && shows("交战地点与日期"),"encounters");
        click("返回军报");Expect(vm.Brief,"back to report");
        click("击败敌将 2");Expect(vm.OfficerPage && shows("张辽") && shows("徐晃"),"officer report");
        click("返回军报");Expect(vm.Brief,"officer report back");
        click("筛选 · 全部");Expect(vm.SortReport && shows("击败敌将"),"report filter menu");
        click("击败敌将");Expect(vm.SortClosed && shows("筛选 · 击败敌将") && vm.Card.Person==officer,"filter officer feats directly");
        click("筛选 · 击败敌将");click("全部");click("军报摘要");Expect(vm.Brief,"return all soldiers");
        click("阵亡名单");Expect(vm.Brief && vm.IsEmpty && shows("全部将士"),"empty battle losses");
        click("全部将士");Expect(vm.Brief && !vm.IsEmpty && shows("阵亡名单"),"restore participants");
        click("高阶明细");Expect(vm.EnemyTable && shows("虎豹骑"),"elite ledger");
        click("下一页");Expect(shows("立功者") && shows("曹且"),"personal credits");
        click("返回军报");
        click("统计");Expect(vm.Stats && shows("历年伤亡"),"yearly summary");
        click("战绩曲线");Expect(vm.GraphOpen && shows("逐战 · 击杀战果"),"trend");
        click("伤亡");Expect(vm.ChartThree && shows("负伤"),"two series");
        click("返回统计");click("在队 12");
        click("同袍录");Expect(vm.AtFriends,"friends");
        duty("换人查看");pickOne(friend);
        Expect(vm.AtFriends && vm.ArchiveLabel.Contains(friend.Name) && vm.Card.Person==officer,
            "change the comrade archive without changing the roster");
        duty("换人查看");pickOne(officer);
        var peer=vm.Stripes.First(r=>r.HasFriend1);
        Expect(peer.Friend1=="刘安","linked comrade");
        var nameButton=Visible(root).OfType<ButtonWidget>().Single(b=>Visible(b).OfType<TextWidget>().Any(t=>t.Text==peer.Friend1)&&b.SuggestedWidth==111);
        InvokeClick(nameButton);
        tick();Expect(vm.ShowCard&&vm.Card.Person==friend&&shows("返回同袍录"),"open comrade identity by name");
        click("返回同袍录");Expect(vm.AtFriends&&vm.Card.Person==officer,"original archive restored");
        click("军籍");Expect(vm.Card.Person==friend,"shortcut to comrade record");
        click("返回同袍录");
        click("英烈祠");Expect(vm.AtShrine,"shrine");click("部曲");Expect(vm.AtCamp,"camp");
        click("主角编年史");Expect(vm.AtAnnals,"annals");
        click("返回名册");Expect(vm.NormalView && shows("白马先锋"),"exit archive");
        Expect(vm.HasOwnCamp && shows("建营"),"company link and tagged history");
        click(vm.OwnCampLabel);Expect(vm.AtCamp,"open own company");
        CheckPointer(ui,root,"军职任免");CheckPointer(ui,root,"募兵令");
        click("募兵令");Expect(vm.Desk50 && shows("暂缓发令"),"no campaign, no levy");click("返回营册");
        click("现役成员");Expect(vm.CanFriendBack && vm.ListHeader.Contains("12 人") && shows("建营"),"browse active members");
        click("返回部曲");Expect(vm.AtCamp,"return to company");
        click("返回名册");vm.ReadHour=()=>700;vm.PlanRecall=p=>RecallPlan.Route(150,700);
        click("驻军 11");
        var anchor=vm.Card.Person;
        var called=anchor;
        duty("调回部队");Expect(!vm.PickOpen,"garrison uses current card");
        Expect(vm.OrderPanel && vm.CalledNumber.Contains(called.Number) && vm.Card.Person==anchor,
            "single garrison recall reviews the correct soldier");
        click("取消");Expect(!book.Orders().Any(),"no garrison order on cancel");
        click("批次");click("洛阳 · 9 人");
        Expect(vm.GroupPosting && vm.CanRecallHere && shows("整批调回") && vm.HaveNext,"garrison posting across pages");
        click("整批调回");Expect(vm.PostingPreview && shows("调回第6批") && vm.CallReady=="9 人","posting preview");
        click("取消");Expect(!book.Orders().Any() && vm.CanRecallHere,"posting cancel");
        click("驻地");click("全选");Expect(vm.CanCallGroup && shows("调回 11 人"),"garrison select all");
        click("调回 11 人");Expect(vm.RecallSheet&&shows("预计 2 天后归队")&&shows("确认下令"),"preview bulk recall");
        click("取消");Expect(!book.Orders().Any(),"cancel bulk recall");
        click("调回 11 人");click("确认下令");Expect(book.Orders().Count()==11&&shows("调令 11"),"issue bulk orders");
        click("分队 1");Expect(vm.ColumnTabs && vm.GroupColumn && shows("陈原") && !shows("编入自选"),"open assigned soldiers");
        click("阶数");Expect(vm.GroupRank && vm.ColumnTabs,"independent party grouping");
        click("主将");Expect(vm.GroupColumn && vm.Groups.Count==2 && shows("赵云所部"),"group by captain");
        vm.PlanMarch=people=>{
            var plan=new MarchPlan{To=March.Main,Name="主队",Hour=700};
            plan.People.AddRange(people);plan.Travel["c/zhao"]=48;plan.Capacity(12,40,0);
            return new List<MarchPlan>{plan};
        };
        duty("单人调遣");Expect(!vm.PickOpen,"dispatch uses current card");
        Expect(vm.MarchTargets && shows("选择接收部队"),"single dispatch starts with a soldier");
        click("返回名册");
        duty("调回主队");Expect(!vm.PickOpen,"recall uses current card");
        Expect(vm.MarchReview && vm.MarchRows.Single().Person==book.All[23],"direct detached recall review");
        click("重选部队");click("返回名册");Expect(!book.Marching.Any(),"cancel detached recall");
        click("点名调遣");click("全选");click("调遣 1 人");
        Expect(vm.MarchTargets && shows("选择接收部队"),"pick field destination");
        click("主队");Expect(vm.MarchReview && shows("确认下令"),"review actual march rows");
        click("确认下令");Expect(book.Marching.Count==1 && shows("查看调令"),"issue named order");
        click("查看调令");click("撤销此令");Expect(book.Marching.Count==0 && shows("调回主队"),"cancel and restore");
        click("别部军报");Expect(vm.AwayReports && vm.Brief && vm.Groups.Count==1 && shows("胜利"),"remote report filter");
        click("全部军报");Expect(!vm.AwayReports && vm.Brief && vm.Groups.Count==2,"restore all reports");
        // Keep the real appointment notes out of the history pagination fixture.
        click("在队 12");click("下页");click("刘安");
        CheckAppointments(ui,root,tick,vm,book,friend);
        Console.WriteLine("PASS GauntletMovie troop tabs, all pages, comrade links, company navigation, history tags, record, honors, report, trends, 4 archives, appointments, three-course confirmation and undo.");
        movie.Release();vm.OnFinalize();
        if(atlas.IsLoaded)atlas.Unload();
    }
}
