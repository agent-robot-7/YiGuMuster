using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment;
using Debug = TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    // RecruitmentVM.OnDone emits OnUnitRecruited once per item in cart order.
    // Only annotate that event. A cart by itself never adds a soldier.
    internal static class RecruitCart
    {
        [ThreadStatic] private static Queue<Tuple<CharacterObject,string>> current;

        internal static void Install(HarmonyLib.Harmony h)
        {
            try
            {
                var done=AccessTools.Method(typeof(RecruitmentVM),"OnDone",Type.EmptyTypes);
                if(done==null || done.ReturnType!=typeof(void) || done.IsStatic)
                    throw new MissingMethodException("RecruitmentVM.OnDone");
                h.Patch(done,prefix:new HarmonyMethod(typeof(RecruitCart),"Begin"),
                             finalizer:new HarmonyMethod(typeof(RecruitCart),"End"));
            }
            catch(Exception e) { Debug.Print("[YiGuMuster] Recruiter names unavailable: "+e); }
        }

        private static void Begin(RecruitmentVM __instance)
        {
            current=null;
            try
            {
                var cart=__instance.TroopsInCart;
                if(cart==null || cart.Count==0) return;
                var pending=new Queue<Tuple<CharacterObject,string>>(cart.Count);
                foreach(var item in cart)
                {
                    if(item==null || item.Character==null) return;
                    var owner=item.Owner==null ? null : item.Owner.OwnerHero;
                    var name=owner==null ? null : owner.Name;
                    pending.Enqueue(Tuple.Create(item.Character,
                        name==null ? "" : name.ToString().Replace('\r',' ').Replace('\n',' ').Trim()));
                }
                current=pending;
            }
            catch(Exception e) { Debug.Print("[YiGuMuster] Read recruitment cart: "+e); }
        }

        internal static string Take(CharacterObject troop)
        {
            var queue=current;
            if(queue==null || queue.Count==0) return "";
            var next=queue.Dequeue();
            // Do not search ahead. Two notables can offer the same troop.
            if(!ReferenceEquals(next.Item1,troop)) { current=null; return ""; }
            if(queue.Count==0) current=null;
            return next.Item2;
        }

        // Also runs on insufficient funds, skipped originals and exceptions.
        private static void End() { current=null; }
    }
}
