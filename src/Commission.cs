using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Snapshot of one troop stack. A last healthy soldier can also be the
    // last member of a stack, in which case the engine deletes that row.
    internal sealed class SoldierStack
    {
        private readonly TroopRoster roster;
        private readonly CharacterObject troop;
        private readonly int index,count,wounded,xp;
        internal SoldierStack(TroopRoster current,CharacterObject unit)
        {
            roster=current;troop=unit;
            index=roster.FindIndexOfTroop(troop);
            if(index<0) return;
            count=roster.GetElementNumber(index);
            wounded=roster.GetElementWoundedNumber(index);
            xp=roster.GetElementXp(index);
        }
        internal bool Agrees(List<Person> people)
        {
            return count>wounded && people.Count==count && people.Count(p=>p.Wounded)==wounded && At(0);
        }
        internal bool At(int change)
        {
            int i=roster.FindIndexOfTroop(troop);
            if(i<0)return count+change==0 && wounded==0;
            return roster.GetElementNumber(i)==count+change && roster.GetElementWoundedNumber(i)==wounded &&
                roster.GetElementXp(i)==xp;
        }
        internal void RemoveOne()
        {
            if(count<=wounded || !At(0)) throw new InvalidOperationException("Troop roster changed.");
            roster.AddToCountsAtIndex(roster.FindIndexOfTroop(troop),-1,0,0,true);
            if(!At(-1))throw new InvalidOperationException("Unexpected troop count or XP.");
        }
        internal bool Restore()
        {
            if(At(0))return true;
            if(!At(-1))return false;
            int i=roster.FindIndexOfTroop(troop);
            if(i>=0)roster.AddToCountsAtIndex(i,1,0,0,true);
            else roster.AddToCounts(troop,1,false,0,xp,true,Math.Min(index,roster.Count));
            return At(0);
        }
    }

    internal interface ICompanionRecruit
    {
        void Prepare();
        void Join();
        bool Joined { get; }
        bool Cancel();
    }

    internal static class Commission
    {
        internal const string Granted="已册封";
        internal static bool Eligible(Person p) {return p!=null && p.Active && !p.Wounded && !p.OnMarch;}
        internal static string Label(Person p)
        {
            if(p==null)return "请选择士兵";
            if(p.Exit==Granted)return Granted;
            if(p.Stationed || p.Detached)return "需调回主队";
            if(!p.Active)return "已不在队";
            return p.Wounded?"待伤愈":"册封为同伴";
        }
        internal static bool Selected(Book book,Person p,string kind)
        {
            List<Person> rows;
            return Eligible(p) && p.No>0 && p.No<=book.All.Count && book.All[p.No-1]==p &&
                p.Kind==kind && book.Active.TryGetValue(kind,out rows)&&rows.Contains(p);
        }
        internal static bool Space(int current,int limit) { return current>=0 && current<limit; }
        internal static string Biography(Person p)
        {
            return p.Name+"，"+p.Origin+"人，原为"+p.Unit+"。"+p.Bio+
                "\n军籍 "+p.Number+"　"+p.Joined+"入册。册封前击杀 "+p.BeforeTotal+"。";
        }
        // Exact legacy identity fingerprint only. Never displayed in the roster.
        internal static string LegacyBiography(Person p)
        {
            return p.Name+"，"+p.Origin+"人，原为"+p.Unit+"。"+p.Bio+
                "\n军籍 "+p.Number+"　"+p.Joined+"入册。册封前实战击杀 "+p.Kills+"，估算击杀 "+p.EstimatedKills+"。";
        }
        internal static string ConfirmText(Person p)
        {
            return FontText.Visible("军籍 "+p.Number+"  "+p.Name+"  "+p.Unit+"\n累计击杀 "+p.TotalKills+"  高阶斩杀 "+p.EliteTotal+
                "\n主队中该兵种将减少 1 人，"+p.Name+"将以同伴身份入队，继承兵种战斗装备和技能。"+
                "\n称号、荣誉和战功沿用原军籍，在「已册封」续记。确认后无法降回普通兵，建议先另存一档。");
        }
        private static void Record(Book book,Person p,int day,string date)
        {
            var group=book.Active[p.Kind];
            group.Remove(p);
            if(group.Count==0) book.Active.Remove(p.Kind);
            // 2.x already persists the exit reason, date and complete service record.
            p.Exit=Granted;p.LeftDay=day;p.Squad=false;
            NoteCommission(p,date);
        }
        internal static void NoteCommission(Person p,string date)
        {
            // Freeze the awards as they stood on this day. The current ones
            // continue to be computed from the same service record.
            string granted=String.IsNullOrEmpty(p.CustomTitle)?"":" · 赐号 "+p.CustomTitle;
            string honors=p.Honors;
            p.Note(date,"册封为同伴 · "+p.Unit+" · 军籍 "+p.Number+granted+
                " · 册封时荣誉 "+(honors.Length==0?"暂无":honors)+
                " · 击杀 "+p.TotalKills+
                " · 高阶斩杀 "+p.EliteTotal);
        }
        internal static string Run(Book book,Person p,string kind,int day,string date,
            SoldierStack stack,ICompanionRecruit recruit,out bool uncertain)
        {
            uncertain=false;
            if(!Selected(book,p,kind) || !stack.Agrees(book.Active[kind]))
                return "名册或队伍人数有变化，请重新打开名册选择。";
            bool attempted=false;
            try
            {
                recruit.Prepare();
                if(!Selected(book,p,kind) || !stack.Agrees(book.Active[kind]))
                    throw new InvalidOperationException("Selection changed.");
                attempted=true;
                stack.RemoveOne();
                recruit.Join();
                if(!recruit.Joined || !stack.At(-1))throw new InvalidOperationException("Join incomplete.");
            }
            catch(Exception error)
            {
                Debug.Print("[YiGuMuster] Commission: "+error);
                // A listener can fail after the engine already applied the operation.
                bool complete=false;
                try { complete=attempted && stack.At(-1) && recruit.Joined; }
                catch(Exception ex) {Debug.Print("[YiGuMuster] Verify: "+ex);}
                if(!complete)
                {
                    bool released=false,restored=!attempted;
                    try {released=recruit.Cancel();}
                    catch(Exception ex){Debug.Print("[YiGuMuster] Cleanup: "+ex);}
                    try {if(attempted) restored=stack.Restore();}
                    catch(Exception ex){Debug.Print("[YiGuMuster] Restore: "+ex);}
                    uncertain=!released||!restored;
                    return uncertain?"册封中断，队伍状态无法核实。请不要覆盖存档，退出并读回册封前的存档。":
                        "册封未完成，原兵员仍在队。请检查兵种和同伴模组是否兼容。";
                }
            }
            Record(book,p,day,date);
            return null;
        }
    }
}
