using System;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckRescuedColumn(UnitKind troop,UnitKind other)
    {
        // The original stack lost one man, sent two (one injured), then
        // received one of the same kind from the post-battle loot screen.
        var book=new Book(164);
        book.Reconcile(Stock(troop,4));
        var final=Stock(troop,2);
        var g=final.Get(troop);
        var fallen=book.All[3];
        g.Deaths=1;g.Fallen.Add(fallen);
        g.Injured.Add(book.All[2]);
        g.Received.Add("战后解救");
        var formed=Stock(troop,10,4);
        formed.Get(other).Count=9;
        var change=new Transfer{Column=true,Id="relief",Owner="rescued",Name="关平所部",After=formed,
            Before=TransferHooks.CreationBaseline(Stock(troop,2,1),Stock(troop,3,1),Stock(troop,1),formed)};
        book.ReconcileRescues(final,new[]{change,change});
        Check(Sound(book) && book.All.Count==5 && fallen.Exit=="阵亡" && book.Active[troop.Id].Count==2 &&
            book.All[4].Active && book.All[4].Source=="战后解救" &&
            book.Columns["relief"].Count==2 && book.All[2].Detached && book.All[2].Wounded,
            "rescue after battle settles named death first, keeps new hires in main and excludes spawn template");
        Check(g.Count==2 && g.Wounded==0 && g.UnitSignals.Count==0,"rescue restores native counts");
        book=ViaSave(book);
        book.Reconcile(Stock(troop,2));
        Check(Sound(book) && book.All.Count==5 && book.Columns["relief"].Count==2,
            "rescue after load never repeats battle settlement");

        var limited=new Book(165);
        limited.Reconcile(Stock(troop,3));
        var left=Stock(troop,1);
        left.Get(troop).Deaths=1;
        var extra=new Transfer{Column=true,Id="extra",Owner="second",Name="马超所部",
            Before=new Roll(),After=Stock(troop,9)};
        limited.ReconcileRescues(left,new[]{change,extra});
        Check(Sound(limited) && limited.All.Count==3 && limited.All.Count(p=>p.Detached)==1 &&
            limited.All.Count(p=>p.Exit=="阵亡")==1 && limited.Active[troop.Id].Count==1,
            "two rescues share a single verified survivor surplus");
        var none=new Book(166);
        none.Reconcile(Stock(troop,2));
        none.ReconcileRescues(Stock(troop,2),new[]{extra});
        Check(none.Columns.Count==0 && none.All.Count==2 && Sound(none),"no surplus cannot generate a rescue recruit");

        var owner=new MusterBehavior();
        BattleSet(owner,"live",true);
        BattleSet(owner,"book",none);
        var disbanded=BattleObject<MobileParty>();
        disbanded.StringId="relief";
        owner.QueueRescue(disbanded,change);
        var reconcile=AccessTools.Method(typeof(MusterBehavior),"ReconcileWithRescues");
        reconcile.Invoke(owner,new object[]{Stock(troop,1),null});
        reconcile.Invoke(owner,new object[]{Stock(troop,1),null});
        Check(Sound(none) && none.Active[troop.Id].Count==1 && none.Columns.Count==0 && none.All.Count==2,
            "disbanded destination drops queued handoff and cannot resurrect stale identities");
    }

    private static void CheckColumnHooks()
    {
        var troop=new UnitKind{Id="test_cavalry",Label="西凉重骑"};
        var other=new UnitKind{Id="test_lancer",Label="长枪兵"};
        CheckRescuedColumn(troop,other);
        var offered=Stock(troop,4,1);
        var from=Stock(troop,12,3);
        var remaining=Stock(troop,8,2);
        var formed=Stock(troop,11,4);
        formed.Get(other).Count=9;
        var before=TransferHooks.CreationBaseline(offered,from,remaining,formed);
        Check(before!=null && before.Get(troop).Count==7 && before.Get(troop).Wounded==3 &&
            before.Get(other).Count==9,"new clan party excludes initial recruits, including same-kind stacks");
        Check(formed.Get(troop).Count==11 && offered.Get(troop).Count==4 && from.Get(troop).Count==12,
            "new clan party comparison is read only");
        Check(TransferHooks.CreationBaseline(offered,from,from,formed)==null &&
            TransferHooks.CreationBaseline(new Roll(),from,remaining,formed)==null &&
            TransferHooks.CreationBaseline(offered,from,remaining,new Roll())==null,
            "no transfer for rollback, empty choice or no destination");
        before=TransferHooks.CreationBaseline(offered,from,Stock(troop,10,3),formed);
        Check(before.Get(troop).Count==9 && before.Get(troop).Wounded==4,"only two healthy departures reached the new party");
        before=TransferHooks.CreationBaseline(offered,from,remaining,Stock(troop,1,1));
        Check(before.Get(troop).Count==0 && before.Get(troop).Wounded==0,"destination limits the transfer");

        const string id="yigu.muster.test.clan.handoff";
        var h=new Harmony(id);
        try
        {
            Check(TransferHooks.Install(h),"install roster handoff callbacks");
            var type=typeof(Helpers.PartyScreenHelper);
            var create=AccessTools.Method(type,"OpenScreenAsCreateClanPartyForHeroPartyScreenClosed");
            var open=AccessTools.Method(type,"OpenScreenAsManageTroopsAndPrisoners");
            var rescued=type.Assembly.GetType(
                "TaleWorlds.CampaignSystem.CampaignBehaviors.CompanionRolesCampaignBehavior",true);
            var rescue=AccessTools.DeclaredMethod(rescued,"PartyScreenClosed");
            var relief=Harmony.GetPatchInfo(rescue);
            Check(relief!=null && relief.Prefixes.Count(p=>p.owner==id)==1 &&
                relief.Postfixes.Count(p=>p.owner==id)==1,"native rescued companion callback installed");
            var newParty=Harmony.GetPatchInfo(create);
            var oldParty=Harmony.GetPatchInfo(open);
            Check(newParty!=null && newParty.Prefixes.Count(p=>p.owner==id)==1 &&
                newParty.Postfixes.Count(p=>p.owner==id)==1 && oldParty!=null &&
                oldParty.Prefixes.Count(p=>p.owner==id)==1,"native create/transfer callbacks installed");
            // The real callback must skip all roster and game access on cancel.
            create.Invoke(null,new object[]{null,null,null,null,null,null,true});
            rescue.Invoke(System.Runtime.Serialization.FormatterServices.GetUninitializedObject(rescued),
                new object[]{null,null,null,null,null,null,true});
            // Check the normal DoneLogic path when the last soldiers return
            // and the destination will be disbanded immediately after closing.
            var mobile=BattleObject<MobileParty>();
            mobile.StringId="detached_test";
            var party=BattleObject<PartyBase>();
            BattleSet(mobile,"<Party>k__BackingField",party);
            BattleSet(party,"<MemberRoster>k__BackingField",TroopRoster.CreateDummyTroopRoster());
            var owner=new MusterBehavior();
            var live=AccessTools.Property(typeof(MusterBehavior),"Live");
            var previous=live.GetValue(null,null);
            var state=Activator.CreateInstance(AccessTools.Inner(typeof(TransferHooks),"Pending"),true);
            var transfer=new Transfer{Column=true,Id=mobile.StringId,Name="赵云所部",Owner="hero",Before=from};
            BattleSet(state,"Owner",owner);
            BattleSet(state,"ColumnTarget",mobile);
            BattleSet(state,"Change",transfer);
            h.Patch(AccessTools.Method(typeof(MusterBehavior),"AcceptTransfer"),
                prefix:new HarmonyMethod(typeof(Scenarios),"CountOnly"));
            var post=AccessTools.Method(typeof(TransferHooks),"Postfix");
            commits=0;
            try
            {
                live.SetValue(null,owner,null);
                post.Invoke(null,new object[]{false,state});
                Check(commits==0 && transfer.After==null,"rejected column exchange is inert");
                post.Invoke(null,new object[]{true,state});
                Check(commits==1 && transfer.After!=null && transfer.After.Groups.Count==0,
                    "last soldiers withdrawn from existing detachment");
            }
            finally {live.SetValue(null,previous,null);}
        }
        finally {h.UnpatchAll(id);}
        Check(!Harmony.HasAnyPatches(id),"remove column handoff callbacks");
        Console.WriteLine("PASS clan party creation, rescue, cancellation, existing-party baseline and roster bounds.");
    }
}
