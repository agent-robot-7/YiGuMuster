using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using YiGuMuster;

internal static partial class Scenarios
{
    private static MobileParty FieldColumn54(string id,int seed)
    {
        var p=BattleObject<MobileParty>();
        var body=BattleObject<PartyBase>();
        BattleSet(p,"<Party>k__BackingField",body);
        BattleSet(body,"<MobileParty>k__BackingField",p);
        BattleSet(p,"<StringId>k__BackingField",id);
        BattleSet(body,"<RandomValue>k__BackingField",seed);
        BattleSet(p,"<Ai>k__BackingField",BattleObject<MobilePartyAi>());
        return p;
    }
    private static void CheckFieldActions54()
    {
        string note;
        Check(!FieldActions54.Send(null,out note) && FieldActions54.Status(null,out note)==2 &&
            !FieldActions54.Cancel(null) && FieldActions54.BattleId(null)=="","orders without source cannot move anyone");
        var start=new CampaignVec2(new Vec2(16,5),true);
        var danger=new CampaignVec2(new Vec2(18,5),true);
        var away=new CampaignVec2(new Vec2(12,5),true);
        Check(FieldActions54.Away(start,danger,away) && !FieldActions54.Away(start,danger,start) &&
            !FieldActions54.Away(start,danger,new CampaignVec2(away.ToVec2(),false)) &&
            !FieldActions54.Away(start,danger,new CampaignVec2(new Vec2(28,5),true)),
            "retreat avoids water, standing still and crossing directly through the enemy");

        var current=AccessTools.Field(typeof(Campaign),"<Current>k__BackingField");
        var ticks=AccessTools.Field(typeof(CampaignTime),"TimeTicksPerHour");
        var prior=current.GetValue(null);var oldTicks=ticks.GetValue(null);
        try
        {
            var campaign=BattleObject<Campaign>();
            var main=FieldColumn54("main",101);
            var p=FieldColumn54("captain",102);
            var target=FieldColumn54("enemy",103);
            var replacement=FieldColumn54("enemy",104);
            BattleSet(campaign,"<MainParty>k__BackingField",main);
            current.SetValue(null,campaign);
            ticks.SetValue(null,3600000L);
            var fight=BattleObject<MapEvent>();
            var def=BattleObject<MapEventSide>();var atk=BattleObject<MapEventSide>();
            BattleSet(fight,"_sides",new[]{def,atk});
            BattleSet(fight,"_mapEventType",MapEvent.BattleTypes.FieldBattle);
            BattleSet(fight,"_mapEventStartTime",CampaignTime.Hours(20));
            BattleSet(def,"<LeaderParty>k__BackingField",p.Party);
            BattleSet(atk,"<LeaderParty>k__BackingField",target.Party);
            BattleSet(atk,"_mapEvent",fight);
            BattleSet(target.Party,"_mapEventSide",atk);
            string battle=FieldActions54.BattleId(target);
            Check(battle!="" && battle.Length<=1024 && battle==FieldActions54.BattleId(target),
                "stable source battle identity");
            BattleSet(fight,"_mapEventStartTime",CampaignTime.Hours(21));
            Check(battle!=FieldActions54.BattleId(target),"the same armies meeting again is a different battle");
            var village=BattleObject<Settlement>();
            BattleSet(village,"Village",BattleObject<Village>());
            BattleSet(village,"<StringId>k__BackingField","villageA");
            BattleSet(fight,"<MapEventSettlement>k__BackingField",village);
            BattleSet(fight,"_mapEventType",MapEvent.BattleTypes.Raid);
            string raid=FieldActions54.BattleId(target);
            BattleSet(village,"<StringId>k__BackingField","villageB");
            Check(raid!="" && raid!=FieldActions54.BattleId(target),"rescue orders cannot follow raiders to another village");
            BattleSet(target.Party,"_mapEventSide",null);
            Check(FieldActions54.BattleId(target)=="","no obsolete battle after separation");

            var site=BattleObject<Settlement>();
            BattleSet(site,"<GatePosition>k__BackingField",away);
            BattleSet(site,"<StringId>k__BackingField","gate");
            BattleSet(site,"<Party>k__BackingField",BattleObject<PartyBase>());
            BattleSet(site.Party,"<Settlement>k__BackingField",site);
            var issue=AccessTools.Method(typeof(FieldActions54),"Issue");
            var release=AccessTools.Method(typeof(FieldActions54),"Release");
            var origin=p.Position;
            for(int action=1;action<=6;action++)
            {
                string goal=action==1?"p/103/enemy":action==2?"x/12/5":action==4?"m/101/main":action==5?"s/gate":
                    action==6?raid:battle;
                var o=new March54{Action=action,Target="103/enemy",Destination=goal};
                var args=new object[]{p,o,action==4?main:target,action==5?site:null,away};
                Check((bool)issue.Invoke(null,args) && FieldActions54.Matches(p,o) &&
                    !(bool)issue.Invoke(null,args),"native order set once "+action);
                if(action==2)Check(p.DefaultBehavior==AiBehavior.GoToPoint && p.TargetPosition==away,"native escape point");
                else if(action==4)Check(p.DefaultBehavior==AiBehavior.EscortParty && p.TargetParty==main,"native rally");
                else if(action==5)Check(p.DefaultBehavior==AiBehavior.GoToSettlement && p.TargetSettlement==site &&
                    !p.IsTargetingPort,"friendly land gate");
                else Check(p.DefaultBehavior==AiBehavior.EngageParty && p.TargetParty==target,"only named enemy approached");
                Check((bool)release.Invoke(null,new object[]{p,o}) && p.DefaultBehavior==AiBehavior.Hold &&
                    p.Ai.RethinkAtNextHourlyTick && !(bool)release.Invoke(null,new object[]{p,o}),
                    "release one exact objective and return control to AI "+action);
            }
            var avoid=new March54{Action=2,Destination="s/gate"};
            Check((bool)issue.Invoke(null,new object[]{p,avoid,target,site,away}),"retreat via a friendly gate");
            p.SetMoveGoToPoint(start,MobileParty.NavigationType.Default);
            Check(!(bool)release.Invoke(null,new object[]{p,avoid}) && p.TargetPosition==start,
                "leave a replacement route untouched");
            var chase=new March54{Action=1,Target="103/enemy",Destination="p/103/enemy"};
            p.SetMoveEngageParty(replacement,MobileParty.NavigationType.Default);
            Check(!(bool)release.Invoke(null,new object[]{p,chase}) && p.TargetParty==replacement,
                "party ID reuse cannot withdraw a different engagement");
            Check(!p.Ai.IsDisabled && !p.Ai.DoNotMakeNewDecisions && p.Position==origin &&
                main.TargetParty==null && main.TargetSettlement==null && main.Army==null,
                "no AI lock, teleport, player movement or army");
        }
        finally{current.SetValue(null,prior);ticks.SetValue(null,oldTicks);}
    }
}
