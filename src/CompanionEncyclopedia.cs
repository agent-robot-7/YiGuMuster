using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        internal Person ArchivedHero(Hero hero)
        {
            return live && !failed && tracking?heroes.Find(hero):null;
        }
    }

    // Append a current summary to the view only. The original biography in
    // Hero.EncyclopediaText is an identity key when upgrading legacy saves.
    internal static class CompanionEncyclopedia
    {
        internal static bool Install(Harmony hooks)
        {
            try
            {
                var type=typeof(EncyclopediaHeroPageVM);
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                var method=type.GetMethod("UpdateInformationText",flags,null,Type.EmptyTypes,null);
                var hero=type.GetField("_hero",flags);
                if(method==null || method.ReturnType!=typeof(void) || hero==null || hero.FieldType!=typeof(Hero))return false;
                hooks.Patch(method,postfix:new HarmonyMethod(typeof(CompanionEncyclopedia),"ShowHistory"));
                return true;
            }
            catch(Exception e){Log(e);return false;}
        }
        private static void Log(Exception e)
        {
            TaleWorlds.Library.Debug.Print("[YiGuMuster] Encyclopedia: "+e);
        }
        private static void ShowHistory(EncyclopediaHeroPageVM __instance,Hero ____hero)
        {
            try
            {
                var owner=MusterBehavior.Live;
                if(owner==null || ____hero==null || __instance.IsInformationHidden)return;
                var p=owner.ArchivedHero(____hero);
                if(p==null || p.Exit!=Commission.Granted)return;
                var original=KillText.CleanBio(__instance.InformationText??"");
                var heading="【同伴战历 · 军籍 "+p.Number+"】";
                if(original.Contains(heading))return;
                string title=p.CustomTitle;
                if(!String.IsNullOrEmpty(title) && RosterVM.AllowedText(title))heading+="  赐号「"+title+"」";
                string honors=p.Honors;
                __instance.InformationText=FontText.Visible(original+(original.Length==0?"":"\n\n")+heading+
                    "\n老兵荣誉    "+(honors.Length==0?"暂无":honors)+
                    "\n累计击杀 "+p.TotalKills+" 人，高阶斩杀 "+
                    p.EliteTotal+" 人。"+
                    "\n实际参战 "+p.CombatCount+" 场，守城 "+p.Defenses+" 场，负伤 "+p.Wounds+" 次，单场最高 "+p.Peak+" 杀。");
            }
            catch(Exception e){Log(e);}
        }
    }
}
