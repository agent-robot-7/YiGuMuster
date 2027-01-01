using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.MountAndBlade.ViewModelCollection;
using TaleWorlds.ScreenSystem;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        internal PrizeBook52 Prizes52(MapEvent battle)
        {
            Fight f;
            return battle!=null && fights.TryGetValue(battle,out f) && !f.Done?f.Witness.Orders52:null;
        }
    }

    // No separate HUD. The two native inquiries are opened on separate ticks.
    // Only live characters in this mission qualify. A displayed name is never an identity.
    internal sealed class FieldOrders52
    {
        internal sealed class Target
        {
            internal string Id,Name;
            internal CharacterObject Unit;
        }
        private readonly PrizeBook52 book;
        private readonly Herald40 herald;
        private readonly MapEvent battle;
        private readonly PartyBase main;
        private int epoch,releaseTicks;
        private Action pending;
        private bool stopped;
        internal FieldOrders52(PrizeBook52 orders,Herald40 announcer,MapEvent encounter,PartyBase party)
        {book=orders;herald=announcer;battle=encounter;main=party;}
        internal void Stop()
        {
            stopped=true;epoch++;pending=null;
            if(book!=null)book.ClearOrders();
        }
        internal static bool Shortcut(bool m,bool ctrl,bool shift,bool alt)
        {return m && !ctrl && !shift && !alt;}
        private static bool Pressed()
        {
            return Input.IsKeyPressed(InputKey.M) && Shortcut(true,
                Input.IsKeyDown(InputKey.LeftControl)||Input.IsKeyDown(InputKey.RightControl),
                Input.IsKeyDown(InputKey.LeftShift)||Input.IsKeyDown(InputKey.RightShift),
                Input.IsKeyDown(InputKey.LeftAlt)||Input.IsKeyDown(InputKey.RightAlt));
        }
        private bool CanOrder(Mission m)
        {
            if(stopped || book==null || m==null || Mission.Current!=m || GameNetwork.IsMultiplayerOrReplay ||
                m.Mode!=MissionMode.Battle || m.CombatType!=Mission.MissionCombatType.Combat ||
                m.IsMissionEnding || m.MissionEnded || m.MissionIsEnding || m.IsTeleportingAgents ||
                main==null || main!=PartyBase.MainParty || main.MapEvent!=battle || battle==null || battle.IsFinalized ||
                !m.IsFieldBattle && !m.IsSiegeBattle && !m.IsSallyOutBattle || battle.IsHideoutBattle ||
                m.IsNavalBattle || m.IsNavalRaidBattle || m.DoesMissionRequireCivilianEquipment ||
                InformationManager.IsAnyInquiryActive() || MBCommon.IsPaused)return false;
            var player=m.MainAgent;
            if(player==null || !player.IsActive() || !player.IsPlayerControlled || m.PlayerTeam==null ||
                player.Team!=m.PlayerTeam || player.Character!=CharacterObject.PlayerCharacter)return false;
            var host=ScreenManager.TopScreen as MissionScreen;
            var focus=ScreenManager.FocusedLayer;
            return host!=null && host.Mission==m && host.IsActive && !host.IsFocusLost && !host.IsPhotoModeEnabled &&
                !host.IsConversationActive && !host.IsRadialMenuActive && !host.IsDeploymentActive && !host.IsPaused &&
                !((IMissionScreen)host).GetDisplayDialog() && (focus==null || !focus.IsFocusedOnInput()) &&
                Game.Current!=null && Game.Current.GameStateManager!=null && !Game.Current.GameStateManager.ActiveStateDisabledByUser;
        }
        internal static string Key(CharacterObject origin,CharacterObject actor)
        {
            var h=(origin==null?null:origin.HeroObject)??(actor==null?null:actor.HeroObject);
            return h==null || String.IsNullOrWhiteSpace(h.StringId)?null:HeroBinding.Key(h)??"id@"+h.StringId;
        }
        private IEnumerable<Target> Enemies(Mission m)
        {
            var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach(var a in m.Agents)
            {
                if(a==null || !a.IsHuman || !a.IsHero || !a.IsActive() || a.Health<=0 || a.Origin==null ||
                    a.Team==null || !m.PlayerTeam.IsEnemyOf(a.Team))continue;
                var party=a.Origin.BattleCombatant as PartyBase;
                if(party==null || party.MapEvent!=battle || !CombatHooks.Opposed(main.Side,party.Side))continue;
                var origin=a.Origin.Troop as CharacterObject;var actor=a.Character as CharacterObject;
                string key=Key(origin,actor),name=CombatHooks.OfficerName(origin,actor);
                if(key==null || key.Length>512 || name==null || name.Length>256 || book.Closed(key) || !seen.Add(key))continue;
                yield return new Target{Id=key,Name=name,Unit=origin!=null && origin.IsHero?origin:actor};
            }
        }
        internal void Tick(Mission m)
        {
            if(stopped || book==null || pending==null && !Pressed())return;
            Advance(CanOrder(m),()=>Enemies(m),Commander);
        }
        private static string Commander()
        {
            var hero=Hero.MainHero;
            return hero==null?"主公":Intake.Text(hero.Name);
        }
        internal void Advance(bool available,Func<IEnumerable<Target>> enemies,Func<string> commander)
        {
            if(stopped || book==null)return;
            // An inquiry can yield focus one or two frames after its confirm callback.
            if(!available)
            {
                if(pending!=null && ++releaseTicks<=3)return;
                pending=null;releaseTicks=0;epoch++;return;
            }
            releaseTicks=0;
            var task=pending;pending=null;
            if(task!=null){task();return;}
            int revision=++epoch;
            var rows=new List<InquiryElement>();
            foreach(var t in enemies().OrderByDescending(x=>book.Current(x.Id)!=null).ThenBy(x=>x.Name))
            {
                var order=book.Current(t.Id);
                var hero=t.Unit==null?null:t.Unit.HeroObject;
                string party=hero==null || hero.Clan==null?"":Intake.Text(hero.Clan.Name);
                string title=Clean(t.Name)+(String.IsNullOrEmpty(party)?"":"  ·  "+Clean(party))+
                    (order==null?"":"  ·  已悬 "+order.Total+" 功");
                CharacterImageIdentifier picture=null;
                try{if(t.Unit!=null)picture=new CharacterImageIdentifier(CharacterCode.CreateFrom(t.Unit));}catch(Exception){}
                rows.Add(new InquiryElement(t.Id,title,picture,true,order==null?"选择此将，拟定军功":"更改军功，或输入 0 撤令"));
            }
            if(rows.Count==0){MusterBehavior.Message("眼下没有已出阵、尚可交锋的敌将。",Colors.Yellow);return;}
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                "悬赏敌将","选一名已出阵的敌将。麾下在册将士击败此人，即按军令记功。",rows,true,1,1,
                "拟定军功","取消",answers=>{
                    if(stopped || revision!=epoch || answers==null || answers.Count!=1 || answers[0]==null)return;
                    string id=answers[0].Identifier as string;
                    if(id==null || !rows.Any(x=>String.Equals(x.Identifier as string,id,StringComparison.Ordinal)))return;
                    int next=++epoch;pending=()=>Amount(enemies,commander,id,next);
                },ignored=>{if(epoch==revision)epoch++;},"",true),true,false);
        }
        private static string Clean(string name)
        {
            string s=(name??"").Replace("<","").Replace(">","").Replace("{","").Replace("}","").Trim();
            return s.Length<=16?s:s.Substring(0,15)+"…";
        }
        internal static Tuple<bool,string> Validate(string text,bool edit)
        {
            int n;bool valid=Prize52.Read(text,out n) || edit && Revoke(text);
            return Tuple.Create(valid,valid?"":"请输入 50 至 9999 的整数"+(edit?"，撤令请输入 0":""));
        }
        private static bool Revoke(string s){return s!=null && (s.Trim()=="0" || s.Trim()=="０");}
        private void Amount(Func<IEnumerable<Target>> enemies,Func<string> commander,string key,int revision)
        {
            var target=enemies().FirstOrDefault(x=>x.Id==key);
            if(target==null){MusterBehavior.Message("敌将已离阵，未下军令。",Colors.Yellow);return;}
            var old=book.Current(key);
            var name=Clean(target.Name);
            InformationManager.ShowTextInquiry(new TextInquiryData("悬赏 · "+name,
                "输入 50 至 9999 的军功总额，含破将基础 50 功。"+(old==null?"":"输入 0 可撤令。"),
                true,true,"下令","取消",input=>{
                    if(stopped || revision!=epoch || !Validate(input,old!=null).Item1)return;
                    epoch++;pending=()=>{
                        var now=enemies().FirstOrDefault(x=>x.Id==key);
                        if(now==null || old!=book.Current(key)){MusterBehavior.Message("军情有变，未改军令。",Colors.Yellow);return;}
                        if(old!=null && Revoke(input))
                        {
                            if(book.Cancel(key))herald.Command52(key,"撤回对"+name+"的悬赏。");
                            return;
                        }
                        int n;
                        if(!Prize52.Read(input,out n) || old!=null && n==old.Total || !book.Order(key,now.Name,n))return;
                        string caller=Clean(commander());
                        herald.Command52(key,caller+"传令：拿下"+name+"者，记 "+n+" 军功！");
                    };
                },()=>{if(epoch==revision)epoch++;},false,s=>Validate(s,old!=null),"",old==null?"":old.Total.ToString()),true,false);
        }
    }
}
