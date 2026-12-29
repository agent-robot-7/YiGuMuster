using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.MountAndBlade;

namespace YiGuMuster
{
    // Snapshot the attacker while both agents still belong to this mission.
    // Only the final, confirmed loss will append text to the campaign book.
    internal static class LastBlow
    {
        private const string Marker="致命一击 · ";

        internal static string Identify(CharacterObject origin,CharacterObject actor)
        {
            var unit=origin??actor;
            if(unit==null)return null;
            var hero=unit.HeroObject??(actor==null?null:actor.HeroObject);
            if(hero!=null)
            {
                var name=Intake.Text(hero.Name);
                return name.Length==0?null:"武将 "+name;
            }
            var elite=EliteKill.Identify(unit);
            if(elite==null)return null;
            return elite.Name+"（"+elite.Tier+" 阶）";
        }

        internal static string Read(MapEvent battle,Agent victim,Agent attacker)
        {
            try
            {
                if(battle==null || victim==null || attacker==null || victim==attacker ||
                    !attacker.IsHuman || attacker.IsMount || attacker.Origin==null || victim.Origin==null)return null;
                var from=attacker.Origin.BattleCombatant as PartyBase;
                var to=victim.Origin.BattleCombatant as PartyBase;
                if(from==null || to==null || from.MapEvent!=battle || to.MapEvent!=battle ||
                    !CombatHooks.Opposed(from.Side,to.Side) || attacker.Team==null ||
                    victim.Team==null || !attacker.Team.IsEnemyOf(victim.Team))return null;
                return Identify(attacker.Origin.Troop as CharacterObject,attacker.Character as CharacterObject);
            }
            catch(Exception e)
            {
                // Missing optional evidence must never suppress the loss itself.
                TaleWorlds.Library.Debug.Print("[YiGuMuster] Last blow: "+e);
                return null;
            }
        }

        // One note per service record. The existing history format round-trips
        // through 2.8.0 and its date/place parser ignores this separate entry.
        internal static string Of(Person p)
        {
            if(!Book.IsMartyr(p))return "";
            for(int i=p.History.Count-1;i>=0;i--)
            {
                var line=p.History[i];
                int at=line.IndexOf(" · ",StringComparison.Ordinal);
                if(at>0 && line.IndexOf(" · "+Marker,StringComparison.Ordinal)==at)
                    return line.Substring(at+3+Marker.Length);
            }
            return "";
        }
        internal static void Write(Person p,string date,string attacker)
        {
            if(Book.IsMartyr(p) && !String.IsNullOrWhiteSpace(attacker) && Of(p).Length==0)
                p.Note(date,Marker+attacker);
        }
        internal static string InReport(Person p,WarReport report,WarRow row)
        {
            if(report==null || row==null || !row.Dead || row.Inferred || !Book.IsMartyr(p) ||
                row.No!=p.No || report.Day!=(p.Career==null?p.LeftDay:p.Career.End))return "";
            return Of(p);
        }
    }
}
