using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using Debug = TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    internal static partial class TransferHooks
    {
        // The ordinary clan exchange edits both native rosters in place. The
        // creation screen edits copies, then creates a party only on close.
        private static void InstallColumnHooks(Harmony h)
        {
            var signature=new[]{typeof(PartyBase),typeof(TroopRoster),typeof(TroopRoster),
                typeof(PartyBase),typeof(TroopRoster),typeof(TroopRoster),typeof(bool)};
            try
            {
                var create=AccessTools.Method(typeof(Helpers.PartyScreenHelper),
                    "OpenScreenAsCreateClanPartyForHeroPartyScreenClosed",signature);
                if(create==null || !create.IsStatic || create.ReturnType!=typeof(void))
                    throw new MissingMethodException("Create clan party callback");
                h.Patch(create,new HarmonyMethod(typeof(TransferHooks),"BeforeCreate"),
                    new HarmonyMethod(typeof(TransferHooks),"AfterCreate"));
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Install clan party creation hook: "+e);}
            try
            {
                var type=typeof(Campaign).Assembly.GetType(
                    "TaleWorlds.CampaignSystem.CampaignBehaviors.CompanionRolesCampaignBehavior",true);
                var rescue=AccessTools.DeclaredMethod(type,"PartyScreenClosed",signature);
                if(rescue==null || rescue.IsStatic || rescue.ReturnType!=typeof(void))
                    throw new MissingMethodException("Rescued companion party callback");
                h.Patch(rescue,new HarmonyMethod(typeof(TransferHooks),"BeforeRescue"),
                    new HarmonyMethod(typeof(TransferHooks),"AfterCreate"));
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Install rescued companion hook: "+e);}
            try
            {
                var manage=AccessTools.Method(typeof(Helpers.PartyScreenHelper),
                    "OpenScreenAsManageTroopsAndPrisoners",new[]{typeof(MobileParty),typeof(PartyScreenClosedDelegate)});
                if(manage==null || !manage.IsStatic)throw new MissingMethodException("Manage clan party");
                h.Patch(manage,new HarmonyMethod(typeof(TransferHooks),"BeforeManage"));
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Install clan party baseline hook: "+e);}
        }

        // Flush recruits who just joined before the player starts editing
        // live rosters. This does not move any soldiers or issue any orders.
        private static void BeforeManage(MobileParty __0)
        {
            try
            {
                var owner=MusterBehavior.Live;
                string id,name,leader;
                if(owner!=null && __0!=null && owner.TryColumn(__0,out id,out name,out leader))
                    owner.ParadeBook();
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Read clan party baseline: "+e);}
        }

        private static Pending ReadColumn(MusterBehavior owner,PartyScreenLogic logic,
            PartyScreenData initial,PartyBase main)
        {
            var left=logic.LeftOwnerParty;
            var data=logic.CurrentData;
            if(left==null || left==main || !left.IsMobile || logic.RightOwnerParty!=main ||
                initial.LeftMemberRoster==null || !ReferenceEquals(data.RightMemberRoster,main.MemberRoster) ||
                !ReferenceEquals(data.LeftMemberRoster,left.MemberRoster))return null;
            var party=left.MobileParty;
            string id,name,leader;
            if(party==null || party.IsGarrison || !owner.TryColumn(party,out id,out name,out leader))return null;
            var change=new Transfer{Column=true,Id=id,Name=name,Owner=leader,
                Before=Snapshot(owner,initial.LeftMemberRoster)};
            return new Pending{Owner=owner,ColumnTarget=party,Change=change};
        }

        private static void CommitColumn(Pending state)
        {
            var target=state.ColumnTarget;
            if(target.MemberRoster==null || target.StringId!=state.Change.Id)return;
            state.Change.After=Snapshot(state.Owner,target.MemberRoster);
            state.Owner.AcceptTransfer(state.Change);
        }

        private sealed class Creation
        {
            internal MusterBehavior Owner;
            internal Hero Leader;
            internal PartyBase Main;
            internal Roll Offered,MainBefore;
            internal bool Rescue;
        }

        // __1 is the submitted troop basket, __3 is the main party, and __6
        // is isCanceled. Prisoners and generic dummy-roster screens are ignored.
        private static void BeforeCreate(TroopRoster __1,PartyBase __3,bool __6,out Creation __state)
        {
            ReadCreation(__1,__3,__6,false,out __state);
        }
        private static void BeforeRescue(TroopRoster __1,PartyBase __3,bool __6,out Creation __state)
        {
            ReadCreation(__1,__3,__6,true,out __state);
        }
        private static void ReadCreation(TroopRoster basket,PartyBase main,bool canceled,bool rescue,out Creation state)
        {
            state=null;
            try
            {
                var owner=MusterBehavior.Live;
                if(canceled || owner==null || basket==null || main==null || main!=PartyBase.MainParty)return;
                Hero leader=null;
                for(int i=0;i<basket.Count;i++)
                {
                    var unit=basket.GetCharacterAtIndex(i);
                    if(unit==null || !unit.IsHero || basket.GetElementNumber(i)<=0)continue;
                    if(leader!=null)return;
                    leader=unit.HeroObject;
                }
                if(leader==null || leader==Hero.MainHero)return;
                // A rescued leader is released by the native callback itself.
                // The main battle can still be open, so do not reconcile it here.
                if(!rescue && leader.PartyBelongedTo!=MobileParty.MainParty)return;
                var offered=Snapshot(owner,basket);
                if(offered.Groups.Count==0 || (!rescue && owner.ParadeBook()==null))return;
                state=new Creation{Owner=owner,Leader=leader,Main=main,Rescue=rescue,
                    Offered=offered,MainBefore=Snapshot(owner,main.MemberRoster)};
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Read new clan detachment: "+e);}
        }

        private static void AfterCreate(Creation __state)
        {
            if(__state==null || !ReferenceEquals(__state.Owner,MusterBehavior.Live))return;
            try
            {
                var owner=__state.Owner;
                var party=__state.Leader.PartyBelongedTo;
                string id,name,leader;
                if(__state.Main!=PartyBase.MainParty || party==null || party.LeaderHero!=__state.Leader ||
                    !owner.TryColumn(party,out id,out name,out leader))return;
                var after=Snapshot(owner,party.MemberRoster);
                var before=CreationBaseline(__state.Offered,__state.MainBefore,
                    Snapshot(owner,__state.Main.MemberRoster),after);
                if(before==null)return;
                var change=new Transfer{Column=true,Id=id,Name=name,Owner=leader,Before=before,After=after};
                if(__state.Rescue)owner.QueueRescue(party,change);
                else owner.AcceptTransfer(change);
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Commit new clan detachment: "+e);}
        }

        // Some spawn templates already supply soldiers. Subtract only the
        // actual handoff from the final force, separately for healthy/wounded.
        internal static Roll CreationBaseline(Roll offered,Roll mainBefore,Roll mainAfter,Roll after)
        {
            var baseline=new Roll();
            bool transferred=false;
            foreach(var pair in after.Groups)
            {
                string key=pair.Key;
                Group selected,from,to;
                int hurt=0,healthy=0;
                if(offered.Groups.TryGetValue(key,out selected) && mainBefore.Groups.TryGetValue(key,out from))
                {
                    mainAfter.Groups.TryGetValue(key,out to);
                    int injuredLost=from.Wounded-(to==null?0:to.Wounded);
                    int healthyLost=from.Count-(to==null?0:to.Count)-injuredLost;
                    hurt=Math.Max(0,Math.Min(Math.Min(injuredLost,selected.Wounded),pair.Value.Wounded));
                    healthy=Math.Max(0,Math.Min(Math.Min(healthyLost,selected.Count-selected.Wounded),
                        pair.Value.Count-pair.Value.Wounded));
                }
                if(hurt+healthy>0)transferred=true;
                var g=baseline.Get(pair.Value.Kind);
                g.Count=pair.Value.Count-hurt-healthy;
                g.Wounded=pair.Value.Wounded-hurt;
            }
            return transferred?baseline:null;
        }
    }
}
