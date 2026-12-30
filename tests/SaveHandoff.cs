using System;
using System.Reflection;
using System.Runtime.Serialization;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using YiGuMuster;

internal static partial class Scenarios
{
    // Real detached Bannerlord save queue and pause requests. Never start IO.
    private static void CheckSaveHandoff(Book book,WarReport report)
    {
        const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
        var owner=new MusterBehavior();
        var queue=(DispatchQueue)typeof(MusterBehavior).GetField("reports",fields).GetValue(owner);
        var windowField=typeof(MusterBehavior).GetField("window",fields);
        var manager=new GameStateManager(null,0);
        var saver=new SaveHandler();
        queue.Reset(book);
        queue.Defer(report);
        saver.QuickSaveCurrentGame();
        Check(owner.YieldForSave(saver) && !manager.ActiveStateDisabledByUser,"queued save blocks opening");
        Check(queue.Poll(book,false)==null,"blocked map retains deferred report");
        var idle=new SaveHandler();
        Check(!owner.YieldForSave(idle) && queue.Poll(book,true)==report,"pending dispatch survives save");
        foreach(bool automatic in new[]{true,false})
        {
            var view=(RosterWindow)FormatterServices.GetUninitializedObject(typeof(RosterWindow));
            typeof(RosterWindow).GetField("manager",fields).SetValue(view,manager);
            typeof(RosterWindow).GetField("paused",fields).SetValue(view,true);
            if(automatic) typeof(RosterWindow).GetProperty("AutoReport",fields).SetValue(view,report,null);
            windowField.SetValue(owner,view);
            manager.RegisterActiveStateDisableRequest(view);
            Check(!owner.YieldForSave(idle) && manager.ActiveStateDisabledByUser,"normal roster keeps pause");
            Check(owner.YieldForSave(saver) && !manager.ActiveStateDisabledByUser &&
                  windowField.GetValue(owner)==null,"release modal before input even without focus");
            Check(owner.YieldForSave(saver) && saver.IsSaving,"repeated frame does not consume save");
            Check(!owner.YieldForSave(idle) && queue.Poll(book,true)==(automatic?report:null)
                  && queue.Poll(book,true)==null,"retry only automatic report, once");
        }
        queue.Defer(report);
        queue.Reset(book);
        Check(queue.Poll(book,true)==null,"load clears interrupted dispatch");
        Console.WriteLine("PASS save handoff: queued, interrupted, repeated, manual, reload");
    }
}
