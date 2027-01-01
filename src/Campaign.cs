using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Settlements;

[assembly: AssemblyTitle("YiGuMuster")]
[assembly: AssemblyVersion("5.5.0.0")]

namespace YiGuMuster
{
    public sealed class SubModule : MBSubModuleBase
    {
        private MusterBehavior current;
        private const string PatchId="yigu.muster.ledger";
        private HarmonyLib.Harmony hooks;
        protected override void OnGameStart(Game game, IGameStarter starter)
        {
            base.OnGameStart(game,starter);
            var campaign=starter as CampaignGameStarter;
            if(campaign==null || !(game.GameType is Campaign)) return;
            current=new MusterBehavior();
            campaign.AddBehavior(current);
            try
            {
                if(hooks!=null) return;
                hooks=new HarmonyLib.Harmony(PatchId);
                current.PostsReady=TransferHooks.Install(hooks);
                current.AutoReady=CombatHooks.Install(hooks);
                CompanionEncyclopedia.Install(hooks);
                RecruitCart.Install(hooks);
                current.IncidentsReady=IncidentIntake.Install(hooks);
                current.TavernReady=Tavern.Install(hooks);
                current.ColumnEventsReady=ColumnEvents.Install(hooks);
                current.DisbandReady=MusterBehavior.InstallDisbandWatch(hooks);
                Sortie53.Install(hooks);
                Withdrawal54.Install(hooks);
                LevyPurchase55.Install(hooks);
            }
            catch(Exception e) { Debug.Print("[YiGuMuster] Initialization: "+e); }
        }
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            if(current==null) return;
            try { CombatHooks.Attach(mission); }
            catch(Exception e) { Debug.Print("[YiGuMuster] Mission: "+e); }
            try { RollCall.Attach(mission,current); }
            catch(Exception e) { Debug.Print("[YiGuMuster] Labels: "+e); }
        }
        public override void OnGameEnd(Game game)
        {
            if(current!=null) current.Close();
            current=null;
            if(hooks!=null)
            {
                try { hooks.UnpatchAll(PatchId); hooks=null; }
                catch(Exception e) { Debug.Print("[YiGuMuster] Unpatch: "+e); }
            }
            base.OnGameEnd(game);
        }
        protected override void OnApplicationTick(float dt)
        {
            if(current!=null) current.Frame(dt);
        }
    }

    public sealed partial class MusterBehavior : CampaignBehaviorBase
    {
        private Book book=new Book(Guid.NewGuid().GetHashCode());
        private Roll roll=new Roll();
        private readonly Dictionary<string,UnitKind> units=new Dictionary<string,UnitKind>();
        private readonly Dictionary<string,string[]> pools=new Dictionary<string,string[]>();
        private bool live, failed, warned, welcome;
        internal bool PostsReady, AutoReady, IncidentsReady, TavernReady;
        private volatile bool dirty=true;
        private TroopRoster previous;
        private int version=-1;
        private float delay;
        private MapEvent currentBattle;
        private BattleLedger ledger;
        private Transfer pendingTransfer;
        internal static MusterBehavior Live { get; private set; }
        private string[] preserved=new string[0];
        private readonly CommissionPrompt commission=new CommissionPrompt();
        private RosterWindow window;
        internal static int Today { get { return (int)CampaignTime.Now.ToDays; } }
        internal static string Date { get { return CampaignTime.Now.ToString(); } }

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this,Start);
            CampaignEvents.OnPartySizeChangedEvent.AddNonSerializedListener(this,Marked);
            CampaignEvents.OnTroopRecruitedEvent.AddNonSerializedListener(this,Recruited);
            CampaignEvents.OnMainPartyPrisonerRecruitedEvent.AddNonSerializedListener(this,Captives);
            CampaignEvents.OnUnitRecruitedEvent.AddNonSerializedListener(this,UnitRecruited);
            CampaignEvents.PlayerUpgradedTroopsEvent.AddNonSerializedListener(this,Promoted);
            CampaignEvents.OnTroopsDesertedEvent.AddNonSerializedListener(this,Deserted);
            CampaignEvents.OnPlayerBattleEndEvent.AddNonSerializedListener(this,BattleOver);
            CampaignEvents.MapEventEnded.AddNonSerializedListener(this,BattleOver);
            CampaignEvents.OnBeforeSaveEvent.AddNonSerializedListener(this,BeforeSave);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this,CheckPosts);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this,DailyColumns);
            CampaignEvents.OnPartyLeaderChangedEvent.AddNonSerializedListener(this,ColumnLeaderChanged);
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this,ProcessRecalls);
            RegisterCareers();
            RegisterBattles();
            RegisterGarrisonWatch();
            RegisterAnnals();
            RegisterCourier53();
            RegisterField54();
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this,Hour55);
            CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this,Arrived55);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this,ObserveAnnals);
            CampaignEvents.KingdomCreatedEvent.AddNonSerializedListener(this,RecognizeFounders);
        }
        internal static void Message(string text, Color color)
        {
            InformationManager.DisplayMessage(new InformationMessage("【士兵名册】"+FontText.Visible(text),color));
        }
        private void Warn(Exception e)
        {
            if(warned) return;
            warned=true;
            Debug.Print("[YiGuMuster] "+e);
            Message("名册出现异常，记录可能不全。"+e.GetType().Name,Colors.Yellow);
        }
        private void Start(CampaignGameStarter starter)
        {
            live=true;
            if(failed) return;
            Live=this;
            book.Mail53.Posts=WatchPosts53;
            StartField54();
            book.Mail53.Marshal55=this;
            book.Mail53.Clock53=()=>(int)RecallHour();
            book.Mail53.CanDirect53=()=>Able53 && !Hero.MainHero.IsPrisoner;
            book.Mail53.Alert=book.Mail53.Letters.Any(x=>book.Mail53.Pending54(x) && !x.Read);
            reports.Reset(book);
            InformationManager.DisplayMessageInternal-=NoteArrivals;
            InformationManager.DisplayMessageInternal+=NoteArrivals;
            StartCareers();
            StartAnnals();
            RememberGuards();
            ResumeBattles();
            try { ParadeDialog.Register(starter); }
            catch(Exception e) { Debug.Print("[YiGuMuster] Parade conversation: "+e); }
            try
            {
                if(MobileParty.MainParty!=null && MobileParty.MainParty.MapEvent==null) Capture(true);
            }
            catch(Exception e) { Warn(e); }
        }
        internal void Close()
        {
            InformationManager.DisplayMessageInternal-=NoteArrivals;
            if(window!=null){window.Dispose();window=null;}
            live=false;
            if(ReferenceEquals(Live,this)) Live=null;
            ledger=null; currentBattle=null;  pendingTransfer=null;
            commission.Close();
        }
        internal static bool Regular(CharacterObject t)
        {
            return t!=null && !t.IsHero && !String.IsNullOrEmpty(t.StringId);
        }
        private static string[] Pool(IEnumerable<TextObject> table)
        {
            var names=new List<string>();
            if(table!=null)
                foreach(var x in table)
                {
                    if(x==null) continue;
                    string s=x.ToString().Trim();
                    if(s.Length>=1 && s.Length<=3 && s.All(ch=>ch>=0x3400 && ch<=0x9fff)) names.Add(s);
                }
            return names.ToArray();
        }
        internal UnitKind Kind(CharacterObject troop)
        {
            string key=troop.StringId;
            UnitKind k;
            var culture=troop.Culture;
            string region=culture==null?"":culture.StringId??"";
            if(units.TryGetValue(key,out k))
            {
                if(key.StartsWith("tk_",StringComparison.Ordinal)) k.Label=troop.Name.ToString();
                return k;
            }
            string[] family=null,given=null;
            if(culture!=null)
            {
                string gender=region+(troop.IsFemale?"/F":"/M");
                if(!pools.TryGetValue(region,out family)) pools[region]=family=Pool(culture.ClanNameList);
                if(!pools.TryGetValue(gender,out given))
                    pools[gender]=given=Pool(troop.IsFemale?culture.FemaleNameList:culture.MaleNameList);
            }
            k=new UnitKind { Id=key, Label=troop.Name==null?key:troop.Name.ToString(), Culture=region,
                Female=troop.IsFemale, Tier=troop.Tier, Ranged=troop.IsRanged, Mounted=troop.IsMounted,
                Surnames=family, Given=given };
            units.Add(key,k);
            return k;
        }
        private void Marked(PartyBase party)
        {
            // This event can fire during an unfinished split or an upgrade. No
            // access to roster contents until the transaction has been committed.
            if(live && party==PartyBase.MainParty) dirty=true;
        }
        private void UnitRecruited(CharacterObject troop,int count)
        {
            // RecruitmentVM raises this once per hire. Prisoners also raise it,
            // so Group.Hired merges overlapping notifications for each stack.
            if(!live || failed || !Regular(troop) || count<=0) return;
            try
            {
                var where=Settlement.CurrentSettlement;
                string contact=count==1 ? RecruitCart.Take(troop) : "";
                string place=Intake.Recruit(where,contact,troop);
                Group g=roll.Get(Kind(troop));
                if(!String.IsNullOrEmpty(contact))g.NamedHires.Add(place);
                for(int i=0;i<count;i++) g.UnitSignals.Add(place);
                dirty=true;
            }
            catch(Exception e) { Warn(e); }
        }
        private void Recruited(Hero who,Settlement where,Hero source,CharacterObject troop,int count)
        {
            if(!live || failed || who!=Hero.MainHero || !Regular(troop) || count<=0) return;
            try
            {
                Group g=roll.Get(Kind(troop));
                string place=Intake.Recruit(where,source==null ? "" : Intake.Text(source.Name),troop);
                for(int i=0;i<count;i++) g.Arrivals.Add(place);
                dirty=true;
            }
            catch(Exception e) { Warn(e); }
        }
        private void Captives(FlattenedTroopRoster hired)
        {
            if(!live || failed || hired==null) return;
            try
            {
                string source=Intake.At("俘虏收编",Intake.Location());
                foreach(var x in hired) if(Regular(x.Troop))
                {
                    var g=roll.Get(Kind(x.Troop));
                    g.Captives++;
                    g.CaptiveSources.Add(source);
                }
                dirty=true;
            }
            catch(Exception e) { Warn(e); }
        }
        private void Promoted(CharacterObject from,CharacterObject to,int n)
        {
            if(!live || failed || !Regular(from) || !Regular(to) || n<=0) return;
            try { roll.Change(Kind(from),Kind(to),n); dirty=true; }
            catch(Exception e) { Warn(e); }
        }
        private void Losses(TroopRoster roster,string location,bool killed)
        {
            if(roster==null) return;
            for(int i=0;i<roster.Count;i++)
            {
                var t=roster.GetCharacterAtIndex(i);
                if(!Regular(t)) continue;
                var g=roll.Get(Kind(t));
                if(killed) { g.Deaths+=roster.GetElementNumber(i); g.PlaceOfLoss=location; }
                else g.Desertions+=roster.GetElementNumber(i);
            }
            dirty=true;
        }
        private void Deserted(MobileParty party,TroopRoster losses)
        {
            if(!live || failed || party!=MobileParty.MainParty) return;
            try { Losses(losses,"",false); }
            catch(Exception e) { Warn(e); }
        }
        private void Capture(bool force)
        {
            MobileParty p=MobileParty.MainParty;
            if(p==null || failed) return;
            var roster=p.MemberRoster;
            if(roster==null || (!force && !dirty && roster==previous && version==roster.VersionNo)) return;
            if(currentBattle!=null && p.MapEvent==null)Settle(currentBattle,false);
            dirty=false;
            foreach(var group in roll.Groups.Values) { group.Count=0; group.Wounded=0; }
            for(int i=0;i<roster.Count;i++)
            {
                CharacterObject unit=roster.GetCharacterAtIndex(i);
                if(unit!=null && unit.IsHero && roster.GetElementNumber(i)>0)RememberMain42(unit.HeroObject,p);
                if(!Regular(unit) || roster.GetElementNumber(i)<=0) continue;
                Group g=roll.Get(Kind(unit));
                g.Count+=roster.GetElementNumber(i);
                g.Wounded+=roster.GetElementWoundedNumber(i);
            }
            roll.Day=Today;
            roll.Date=Date;
            ReconcileWithRescues(roll,pendingTransfer);
            if(book.Marching.Count!=0)book.AuditMarches(roll.Date);
            pendingTransfer=null;
            roll=new Roll();
            previous=roster;
            version=roster.VersionNo;
        }
        private void BeforeSave()
        {
            if(failed)return;
            bool captured=false;
            if(live)try
            {
                if(MobileParty.MainParty!=null && MobileParty.MainParty.MapEvent==null)
                { Capture(true); CheckPosts(); RefreshCareers(); ObserveAnnals(); captured=true; }
            }
            catch(Exception e) { Warn(e); }
            // A closed term, death or commission can already be in the book
            // when a map event prevents scanning the party. Never serialize
            // its old seat: the next load would reject the entire hall.
            // Use only completed reports and the recorded roster here.
            if(book.Lock40 || (!captured && book.Commands40.Count==0))return;
            string stamp=null;
            if(live)try{stamp=Date;}
            catch(Exception e){Debug.Print("[YiGuMuster] Save date: "+e.Message);}
            book.Audit40(String.IsNullOrEmpty(stamp)?"日期未记":stamp);
        }
        private bool badMarchOrders,badPostings,badOfficers,badFieldRecords,badVictims;
        public override void SyncData(IDataStore data)
        {
            const string prefix="yg_muster_1_";
            if(data.IsLoading)
            {
                int count=0;
                if(!data.SyncData(prefix+"count",ref count) || count==0)
                {book.Load40(data,false);failed=book.Lock40;return;}
                if(count<0 || count>65536) { failed=true;book.Load40(data,true);return; }
                preserved=new string[count];
                for(int i=0;i<count;i++)
                {
                    data.SyncData(prefix+i,ref preserved[i]);
                    if(preserved[i]==null) preserved[i]="";
                }
                try { book=Storage.Unpack(preserved); }
                catch(Exception e) { failed=true; Debug.Print("[YiGuMuster] Load: "+e); }
                if(!failed)
                {
                    try {MarchStorage.Load(data,book);}
                    catch(Exception e){badMarchOrders=true;Debug.Print("[YiGuMuster] Dispatch load: "+e);}
                    try {PostBatchStorage.Load(data,book);}
                    catch(Exception e)
                    {
                        badPostings=true;Debug.Print("[YiGuMuster] Posting load: "+e);
                        book.RecoverPostingCounter();
                    }
                    try {OfficerStorage.Load(data,book);}
                    catch(Exception e){badOfficers=true;Debug.Print("[YiGuMuster] Officer load: "+e);}
                    try {VictimStorage.Load(data,book);}
                    catch(Exception e){badVictims=true;Debug.Print("[YiGuMuster] Victim load: "+e);}
                    try {FieldStorage.Load(data,book);}
                    catch(Exception e){badFieldRecords=true;Debug.Print("[YiGuMuster] Field load: "+e);}
                    LoadGenerals42(data);
                    try {CampaignStorage43.Load(data,book);}
                    catch(Exception e){Debug.Print("[YiGuMuster] Campaign records: "+e.Message);
                        Message("战役题名与舆图资料不完整，请保留原存档。",Colors.Yellow);}
                }
                book.Load40(data,failed);
                if(!failed && !book.Lock40)SilverStorage43.Load(data,book);
                if(!failed && !book.Lock40)CourierStorage53.Load(data,book);
                if(!failed && !book.Lock40)FieldStorage54.Load(data,book);
                if(!failed && !book.Lock40)LevyStorage55.Load(data,book);
                return;
            }
            if(data.IsSaving)
            {
                BeforeSave();
                bool stored=false;
                if(!failed)
                {
                    try { preserved=Storage.Pack(book);stored=true; }
                    catch(Exception e)
                    {
                        Debug.Print("[YiGuMuster] Pack: "+e);
                        Message("本次名册保存失败，只保留上次成功保存的记录。",Colors.Red);
                    }
                }
                var parts=preserved;
                int count=parts.Length;
                stored=data.SyncData(prefix+"count",ref count) && stored;
                for(int i=0;i<count;i++)stored=data.SyncData(prefix+i,ref parts[i]) && stored;
                if(!book.Save40(data,stored))
                    Message("军籍资料异常，请保留旧档，勿覆盖。请读取上次完整存档。",Colors.Red);
                if(stored)
                {
                    try{MarchStorage.Save(data,MarchStorage.Pack(book));}
                    catch(Exception ex)
                    {
                        Debug.Print("[YiGuMuster] Dispatch save: "+ex);
                        Message("分队调令保存异常，请另存新档并检查调令。士兵仍在原部队。",Colors.Yellow);
                    }
                    try{PostBatchStorage.Save(data,PostBatchStorage.Pack(book));}
                    catch(Exception ex)
                    {
                        Debug.Print("[YiGuMuster] Posting save: "+ex);
                        Message("调防批次保存异常，请另存新档。驻军军籍和已有调令仍单独保存。",Colors.Yellow);
                    }
                    try{OfficerStorage.Save(data,book);}
                    catch(Exception ex)
                    {
                        Debug.Print("[YiGuMuster] Officer save: "+ex);
                        Message("军报的敌将明细保存异常，个人战历仍保留记录。请另存新档。",Colors.Yellow);
                    }
                    try{VictimStorage.Save(data,book);}
                    catch(Exception ex)
                    {
                        Debug.Print("[YiGuMuster] Victim save: "+ex);
                        Message("个人击杀明细保存异常，击杀总数仍保留。请另存新档。",Colors.Yellow);
                    }
                    try{FieldStorage.Save(data,book);}
                    catch(Exception ex)
                    {
                        Debug.Print("[YiGuMuster] Field save: "+ex);
                        Message("军报的交战双方资料保存异常，请另存新档。",Colors.Yellow);
                    }
                    SaveGenerals42(data);
                    if(!book.Lock40)SilverStorage43.Save(data,book);
                    if(!book.Lock40)CourierStorage53.Save(data,book);
                    if(!book.Lock40)FieldStorage54.Save(data,book);
                    if(!book.Lock40)LevyStorage55.Save(data,book);
                    try {CampaignStorage43.Save(data,book);}
                    catch(Exception e){Debug.Print("[YiGuMuster] Campaign records: "+e.Message);
                        Message("战役题名与舆图资料未保存，请另存新档。",Colors.Yellow);}
                }
            }
        }

        internal static bool MusterKeyPressed()
        {
            // A single press on the campaign map. Never consume combat bindings.
            bool f8=Input.IsKeyPressed(InputKey.F8);
            if(!f8 && !Input.IsKeyPressed(InputKey.O))return false;
            if(Input.IsKeyDown(InputKey.LeftAlt) || Input.IsKeyDown(InputKey.RightAlt))return false;
            bool shift=Input.IsKeyDown(InputKey.LeftShift)||Input.IsKeyDown(InputKey.RightShift);
            bool ctrl=Input.IsKeyDown(InputKey.LeftControl)||Input.IsKeyDown(InputKey.RightControl);
            return !shift && (f8 || !ctrl);
        }

        // SaveTick needs MapState.OnTick, which our modal pause suppresses.
        // Run even when MapSave owns the input focus and the map is idle.
        internal bool YieldForSave(SaveHandler handler)
        {
            if(handler==null || !handler.IsSaving) return false;
            if(window!=null)
            {
                var interrupted=window.AutoReport;
                window.Dispose();
                window=null;
                reports.Defer(interrupted);
            }
            delay=.5f;
            return true;
        }

        internal void Frame(float dt)
        {
            if(!live) return;
            try
            {
                var campaign=Campaign.Current;
                if(campaign!=null && YieldForSave(campaign.SaveHandler)) return;
                bool key=Mission.Current==null && MusterKeyPressed();
                if(window!=null)
                {
                    if(!window.Tick(key))
                    {
                        Person nominee=window.Nominee;
                        window.Dispose();window=null;
                        if(nominee!=null)commission.Show(book,nominee);
                    }
                    return;
                }
                delay-=dt;
                bool next=commission.Pending;
                if(!key && !next && delay>0f) return;
                delay=.5f;
                if(Game.Current==null || Campaign.Current==null || Mission.Current!=null ||
                   Game.Current.GameStateManager==null || MobileParty.MainParty==null) return;
                var map=Game.Current.GameStateManager.ActiveState as MapState;
                if(map==null || map.MapConversationActive || MobileParty.MainParty.MapEvent!=null) return;
                if(key)
                {
                    var focus=TaleWorlds.ScreenSystem.ScreenManager.FocusedLayer;
                    if(!Object.ReferenceEquals(map.Handler,TaleWorlds.ScreenSystem.ScreenManager.TopScreen) ||
                       Game.Current.GameStateManager.ActiveStateDisabledByUser ||
                       (focus!=null && focus.IsFocusedOnInput())) key=false;
                }
                if(failed)
                {
                    if(key || !welcome) Message("旧名册读取失败，已暂停造册并保留原始数据。",Colors.Red);
                    welcome=true;
                    return;
                }
                Capture(key);
                FlushWounds();
                if(key) {CheckPosts();RefreshCareers();ObserveAnnals();}
                if(InformationManager.IsAnyInquiryActive()) return;
                var focusLayer=TaleWorlds.ScreenSystem.ScreenManager.FocusedLayer;
                bool autoReady=!key && !next && !map.AtMenu && !map.MapConversationActive &&
                    Object.ReferenceEquals(map.Handler,TaleWorlds.ScreenSystem.ScreenManager.TopScreen) &&
                    !Game.Current.GameStateManager.ActiveStateDisabledByUser &&
                    (focusLayer==null || !focusLayer.IsFocusedOnInput());
                WarReport dispatch=reports.Poll(book,autoReady);
                if(autoReady && dispatch==null && book.Mail53.Alert && welcome)
                {
                    book.Mail53.Alert=false;
                    if(book.Mail53.Unread!=0)
                        Message("有新军书，未读 "+book.Mail53.Unread+" 封。按 O 查阅信匣。",Colors.Cyan);
                }
                if(!welcome)
                {
                    if(book.Mail53.Locked)Message("军书未能读入，守军自行决断。请保留旧档。",Colors.Yellow);
                    if(book.Lock40)Message("军籍存疑，已暂停任免和交接。请保留本档并读取上次完整存档。",Colors.Red);
                    if(!ColumnEventsReady)Message("分队晋升记录未完全启用，请检查游戏版本。",Colors.Yellow);
                    if(!DisbandReady)Message("分队解散后并入驻军的记录未启用，请检查游戏版本。",Colors.Yellow);
                    if(badMarchOrders)Message("分队调令读取失败，未执行调遣。军籍保留，请核对后重新下令。",Colors.Yellow);
                    if(badPostings)Message("调防批次读取失败，原驻军列入未分批。军籍和调令另行保留。",Colors.Yellow);
                    if(badOfficers)Message("军报的敌将明细未能读入，仍可查看个人战历。",Colors.Yellow);
                    if(badVictims)Message("部分击杀明细未能读入，军籍与击杀总数仍保留。请另存新档。",Colors.Yellow);
                    if(badFieldRecords)Message("军报的交战双方资料未能读入，军籍与战绩仍可查看。",Colors.Yellow);
                    Message("大地图按字母 O 或 F8 查看军中名册。",Colors.Cyan);
                    if(!IncidentsReady || !TavernReady)
                        Message((!IncidentsReady && !TavernReady?"行路事件和酒馆":!IncidentsReady?"行路事件":"酒馆")+
                            "的招兵记录未完全启用，请核对游戏及 Harmony 版本。",Colors.Yellow);
                    if(!PostsReady || !AutoReady)
                        Message("未接入"+(!PostsReady && !AutoReady?"驻军调动和自动战斗":!PostsReady?"驻军调动":"自动战斗")+
                            "，相关记录可能不完整。请核对游戏及 Harmony 版本。",Colors.Yellow);
                    welcome=true;
                }
                if(next) commission.Step();
                else if(key || dispatch!=null)
                {
                    if(dispatch!=null){CheckPosts();RefreshCareers();ObserveAnnals();}
                    string leader=Hero.MainHero.Name.ToString();
                    if(YieldForSave(Campaign.Current.SaveHandler))
                    {
                        reports.Defer(dispatch);
                        return;
                    }
                    book.Audit40(Date);
                    window=RosterWindow.Open(map,book,Today,Date,leader,dispatch);
                    if(window==null)
                    {
                        string result=dispatch==null?"":dispatch.Title+" · 阵亡 "+dispatch.Dead+" · 负伤 "+dispatch.Wounded+"。";
                        Message(result+"名册界面打开失败，请检查模组界面文件及加载顺序。",Colors.Yellow);
                    }
                }
            }
            catch(Exception e) { Warn(e); }
        }
    }
}
