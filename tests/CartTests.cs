using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    private static RecruitVolunteerTroopVM CartItem(CharacterObject troop,string name)
    {
        var item=BattleObject<RecruitVolunteerTroopVM>();
        item.Character=troop;
        if(name!=null)
        {
            var hero=BattleObject<Hero>();
            BattleSet(hero,"_name",new TextObject(name));
            item.Owner=BattleObject<RecruitVolunteerVM>();
            BattleSet(item.Owner,"<OwnerHero>k__BackingField",hero);
        }
        return item;
    }

    private static void CheckCart()
    {
        const string id="yigu.muster.test.cart";
        var h=new HarmonyLib.Harmony(id);
        var target=AccessTools.Method(typeof(RecruitmentVM),"OnDone");
        var begin=AccessTools.Method(typeof(RecruitCart),"Begin");
        var end=AccessTools.Method(typeof(RecruitCart),"End");
        var a=BattleObject<CharacterObject>();
        var b=BattleObject<CharacterObject>();
        var vm=BattleObject<RecruitmentVM>();
        var items=new MBBindingList<RecruitVolunteerTroopVM>{
            CartItem(a,"张甲"),CartItem(a,"吴乙"),CartItem(b,null),CartItem(b,"秦丁")
        };
        BattleSet(vm,"_troopsInCart",items);
        var args=new object[]{vm};
        try
        {
            RecruitCart.Install(h);
            var patches=HarmonyLib.Harmony.GetPatchInfo(target);
            Check(patches!=null && patches.Prefixes.Any(p=>p.owner==id) &&
                  patches.Finalizers.Any(p=>p.owner==id),"recruitment hook and cleanup installed");
            Check(RecruitCart.Take(a)=="","outside recruitment");
            begin.Invoke(null,args);
            Check(RecruitCart.Take(a)=="张甲" && RecruitCart.Take(a)=="吴乙","same troop from two notables");
            Check(RecruitCart.Take(b)=="" && RecruitCart.Take(b)=="秦丁","missing notable keeps event order");
            Check(RecruitCart.Take(b)=="","cart exhausted");
            begin.Invoke(null,args);
            Check(RecruitCart.Take(b)=="" && RecruitCart.Take(a)=="","unexpected event invalidates cart");
            begin.Invoke(null,args);
            end.Invoke(null,null);
            Check(RecruitCart.Take(a)=="","no names leak from uncommitted cart");
            items.Clear();
            begin.Invoke(null,args);
            Check(RecruitCart.Take(a)=="","empty cart");
        }
        finally { end.Invoke(null,null); h.UnpatchAll(id); }
        Check(!HarmonyLib.Harmony.HasAnyPatches(id),"recruitment hook removed");
    }
}
