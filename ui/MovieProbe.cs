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
        public int Width{get{return 2048;}} public int Height{get{return 1024;}}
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
        var caption=Visible(button).OfType<TextWidget>().First(x=>x.Text==label);
        var manager=ui.EventManager;
        var find=manager.GetType().GetMethod("GetWidgetAtPositionForEvent",BindingFlags.NonPublic|BindingFlags.Instance);
        foreach(string name in new[]{"MousePressed","MouseReleased"})
        {
            var evt=Enum.Parse(find.GetParameters()[0].ParameterType,name);
            var point=caption.GlobalPosition+caption.Size*.5f;
            var hit=(Widget)find.Invoke(manager,new object[]{evt,point});
            Expect(hit==button,label+" "+name+" at "+point+" routed to "+
                (hit==null?"nothing":hit.GetType().Name+" "+hit.GlobalPosition+" "+hit.Size));
        }
    }
    static void Click(Widget root,string label)
    {
        var buttons=Visible(root).OfType<ButtonWidget>().Where(b=>!b.IsDisabled && Visible(b).OfType<TextWidget>().Any(t=>t.Text==label)).ToArray();
        if(buttons.Length!=1)throw new InvalidOperationException("Button "+label+" count "+buttons.Length);
        typeof(ButtonWidget).GetMethod("HandleClick",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(buttons[0],null);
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
        click("军府");Expect(vm.HallBrowse && vm.HallSubject==officer.Name && shows("军职与编伍") && shows("军府首页"),"open hall on current soldier");
        click("军职与编伍");Expect(vm.HallTitle=="部曲军职" && shows("编伍"),"open command page");
        click("拜师授艺");click("择师");
        Expect(vm.HallNext && shows("刘安"),"teacher candidates");
        click("下一页");Expect(vm.HallPrev && !vm.HallNext,"second page of teachers");
        click("上一页");click("刘安");
        Expect(vm.HallRows.Count==7 && shows("弓术") && shows("带兵"),"all seven disciplines");
        click("骑战");Expect(vm.HallAsk && shows("立下师约") && shows("确认"),"review training contract");
        click("取消");Expect(vm.HallBrowse && !book.IsPupil40(officer,friend),"mentor cancellation");
        click("点验兵甲");Expect(vm.HallRows.Count>0 && shows(vm.HallTitle),"inspect personal equipment");
        click("下一页");Expect(vm.HallPrev && shows("护手") && shows("披风"),"personal armor slots");
        click("上一页");Expect(vm.HallNext && shows("兵器一"),"personal weapon slots");
        click("论功行赏");Expect(vm.HallRows.Count>0 && shows(vm.HallTitle),"inspect rewards");
        click("赐予称号");Expect(vm.HallEdit && vm.HallAnswer=="白马先锋" && shows("确认"),"show title confirmation");
        click("确认");Expect(vm.HallBrowse && officer.CustomTitle=="白马先锋","confirm without a duplicate change");
        click("军府首页");click("返回名册");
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
            foreach(string label in new[]{"查军报","军府","累计击杀","入伍记","收藏","荣誉与晋升","册封为同伴","展开","更早",vm.OwnCampLabel})
                CheckPointer(ui,root,label);
            click("军府");Expect(vm.HallBrowse && vm.HallSubject==friend.Name,"regular enters hall");
            click("返回名册");Expect(vm.BatchPicking==batch && vm.Card.Person==friend,"hall keeps selection");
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
        click("排序 · 军籍");Expect(vm.SortRoster && shows("单场最高") && shows("高阶击杀"),"sort menu");
        click("击败敌将");Expect(vm.Card.Person==officer && shows("击败 2 次"),"officer sort");
        click("排序 · 击败敌将");
        click("单场最高");Expect(vm.SortClosed && shows("排序 · 单场最高"),"pick any sort");
        click("排序 · 单场最高");click("军籍");Expect(vm.SortClosed && shows("排序 · 军籍"),"restore military order");
        click("类别");click("弓箭手");Expect(vm.GroupRole&&vm.GroupFiltered&&shows("弩骑兵")&&vm.Groups.Count==10,"nine branches");
        click("阶数");click("6 阶");Expect(vm.GroupRank&&vm.GroupFiltered,"rank");
        click("文化");click("幽州");Expect(vm.GroupCulture&&vm.GroupFiltered,"culture");
        click("批量选兵");click("全选");
        Expect(shows("已全选")&&book.All.Count(p=>p.Squad)==12,"select twelve across two pages");
        click("下页");Expect(vm.Soldiers.Count==4&&vm.Soldiers.All(x=>x.SelectedTroop),"last page selected");
        click("上页");click("结束选兵");click("名称");Expect(vm.GroupName&&!vm.GroupFiltered,"return to names");
        click("已收藏");Expect(!officer.Favorite && shows("收藏"),"remove favorite");
        Expect(vm.Card.HistoryRows.Count==5 && shows("生平小传") && shows("展开"),"five records and biography");
        Func<string,float> textY=s=>Visible(root).OfType<TextWidget>().First(t=>t.Text==s).GlobalPosition.Y;
        float normalTop=textY("建营");
        click("展开");Expect(vm.Card.HistoryRows.Count==8 && shows("收起") && !shows("生平小传"),"expanded service history");
        Expect(Math.Abs(normalTop-textY("建营")-180*ui.Scale)<2 && textY("建营")>textY("在册天数"),"expanded rows use biography space");
        Expect(textY("随军")<textY("荣誉与晋升")-35*ui.Scale,"eighth row clear of footer");
        click("更早");Expect(vm.Card.CanNewer && vm.Card.HistoryRows.Count==1,"expanded history last page");
        click("较近");click("收起");Expect(vm.Card.HistoryRows.Count==5 && shows("生平小传"),"restore biography");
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
        click("论功行赏");Expect(vm.HallBrowse && shows("本场论功行赏"),"open hall from report");
        click("返回名册");Expect(vm.Brief && !vm.HallOpen && shows("对阵 曹操"),"return to battle from hall");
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
        var peer=vm.Stripes.First(r=>r.HasFriend1);
        Expect(peer.Friend1=="刘安","linked comrade");
        var nameButton=Visible(root).OfType<ButtonWidget>().Single(b=>Visible(b).OfType<TextWidget>().Any(t=>t.Text==peer.Friend1)&&b.SuggestedWidth==111);
        typeof(ButtonWidget).GetMethod("HandleClick",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(nameButton,null);
        tick();Expect(vm.ShowCard&&vm.Card.Person==friend&&shows("返回同袍录"),"open comrade identity by name");
        click("返回同袍录");Expect(vm.AtFriends&&vm.Card.Person==officer,"original archive restored");
        click("军籍");Expect(vm.Card.Person==friend,"shortcut to comrade record");
        click("返回同袍录");
        click("英烈祠");Expect(vm.AtShrine,"shrine");click("部曲");Expect(vm.AtCamp,"camp");
        click("主角编年史");Expect(vm.AtAnnals,"annals");
        click("返回名册");Expect(vm.NormalView && shows("白马先锋"),"exit archive");
        Expect(vm.HasOwnCamp && shows("建营"),"company link and tagged history");
        click(vm.OwnCampLabel);Expect(vm.AtCamp,"open own company");
        click("现役成员");Expect(vm.CanFriendBack && vm.ListHeader.Contains("12 人") && shows("建营"),"browse active members");
        click("返回部曲");Expect(vm.AtCamp,"return to company");
        click("返回名册");vm.ReadHour=()=>700;vm.PlanRecall=p=>RecallPlan.Route(150,700);
        click("驻军 11");click("批次");click("洛阳 · 9 人");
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
        click("点名调遣");click("全选");click("调遣 1 人");
        Expect(vm.MarchTargets && shows("选择接收部队"),"pick field destination");
        click("主队");Expect(vm.MarchReview && shows("确认下令"),"review actual march rows");
        click("确认下令");Expect(book.Marching.Count==1 && shows("查看调令"),"issue named order");
        click("查看调令");click("撤销此令");Expect(book.Marching.Count==0 && shows("调回主队"),"cancel and restore");
        click("别部军报");Expect(vm.AwayReports && vm.Brief && vm.Groups.Count==1 && shows("胜利"),"remote report filter");
        click("全部军报");Expect(!vm.AwayReports && vm.Brief && vm.Groups.Count==2,"restore all reports");
        Console.WriteLine("PASS GauntletMovie troop tabs, all pages, comrade links, company navigation, history tags, record, honors, report, trends, 4 archives.");
        movie.Release();vm.OnFinalize();
        if(atlas.IsLoaded)atlas.Unload();
    }
}
