using System;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;

namespace YiGuMuster
{
    // The campaign owns both rosters. Keep the two native count changes in
    // one synchronous transaction, without replacing either roster object.
    internal static class RecallTransfer
    {
        private sealed class Stack
        {
            internal readonly TroopRoster Roster;
            internal readonly CharacterObject Unit;
            internal readonly int Index, Count, Wounded, Xp, Rows, Total, Injured;

            internal Stack(TroopRoster roster,CharacterObject unit)
            {
                Roster=roster;Unit=unit;
                Rows=roster.Count;Total=roster.TotalManCount;Injured=roster.TotalWounded;
                Index=roster.FindIndexOfTroop(unit);
                if(Index<0)return;
                Count=roster.GetElementNumber(Index);
                Wounded=roster.GetElementWoundedNumber(Index);
                Xp=roster.GetElementXp(Index);
                if(Count<=0 || Wounded<0 || Wounded>Count || Xp<0)
                    throw new InvalidOperationException("Invalid troop stack");
            }

            internal bool At(int delta,int hurt,int xp)
            {
                int n=Count+delta, i=Roster.FindIndexOfTroop(Unit);
                int rows=Rows+(n>0?1:0)-(Count>0?1:0);
                if(Roster.Count!=rows || Roster.TotalManCount!=Total+delta ||
                   Roster.TotalWounded!=Injured+delta*hurt)return false;
                if(n==0)return i<0 && xp==0;
                return i==(Index<0?Rows:Index) && Roster.GetElementNumber(i)==n &&
                    Roster.GetElementWoundedNumber(i)==Wounded+delta*hurt && Roster.GetElementXp(i)==xp;
            }

            // A native size-change listener can throw after the move has
            // already happened. Only reverse a change we can account for.
            internal bool Undo(int delta,int hurt,int movedXp)
            {
                if(At(0,0,Xp))return true;
                if(!At(delta,hurt,Xp+delta*movedXp))return false;
                try
                {
                    if(delta>0)Roster.AddToCountsAtIndex(Roster.FindIndexOfTroop(Unit),-1,-hurt,-movedXp,true);
                    else Roster.AddToCounts(Unit,1,false,hurt,movedXp,true,Index);
                }
                catch(Exception e){Log(e);}
                return At(0,0,Xp);
            }
        }

        private static void Log(Exception e)
        {
            TaleWorlds.Library.Debug.Print("[YiGuMuster] Recall: "+e);
        }

        // PartyBase.OnXpChanged clamps XP using the actual owner's upgrade
        // costs. Ownerless native dummy rosters have no such limit.
        private static int? Limit(TroopRoster roster,CharacterObject unit)
        {
            var property=typeof(TroopRoster).GetProperty("OwnerParty",
                BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            if(property==null)throw new MissingMemberException("TroopRoster.OwnerParty");
            var owner=(PartyBase)property.GetValue(roster,null);
            if(owner==null)return null;
            if(!ReferenceEquals(owner.MemberRoster,roster))throw new InvalidOperationException("Not a member roster");
            var targets=unit.UpgradeTargets;
            int max=0;
            if(targets!=null)
                for(int i=0;i<targets.Length;i++)max=Math.Max(max,unit.GetUpgradeXpCost(owner,i));
            return max;
        }

        internal static string Move(TroopRoster from,TroopRoster to,CharacterObject troop,bool wounded,out bool uncertain)
        {
            return MoveLimited(from,to,troop,wounded,Limit,out uncertain);
        }

        internal static string MoveLimited(TroopRoster from,TroopRoster to,CharacterObject troop,bool wounded,
            Func<TroopRoster,CharacterObject,int?> limit,out bool uncertain)
        {
            uncertain=false;
            if(from==null || to==null || ReferenceEquals(from,to) || troop==null)return "调兵对象不可用";
            int hurt=wounded?1:0, xp=0;
            Stack source,destination;
            try
            {
                if(troop.IsHero)return "仅限普通士兵";
                source=new Stack(from,troop);destination=new Stack(to,troop);
                if((wounded?source.Wounded:source.Count-source.Wounded)<=0)return "原队人数或伤情已变化";
                if(destination.Total==Int32.MaxValue || destination.Count==Int32.MaxValue)return "接收方人数已满";
                // Native left-to-right TransferTroop takes up to one main-party
                // upgrade's worth, never a proportional share. Keep all the XP
                // on the last member, otherwise the depleted stack would drop it.
                if(source.Xp>0)
                {
                    int? src=limit(from,troop), dst=limit(to,troop);
                    xp=source.Count==1?source.Xp:Math.Min(source.Xp,dst??0);
                    long newXp=(long)destination.Xp+xp;
                    long originLimit=(long)source.Count*src.GetValueOrDefault();
                    long remainingLimit=(long)(source.Count-1)*src.GetValueOrDefault();
                    long receiverLimit=(long)(destination.Count+1)*dst.GetValueOrDefault();
                    if(xp<0 || newXp>Int32.MaxValue ||
                       (xp>0 && dst.HasValue && (receiverLimit>Int32.MaxValue || newXp>receiverLimit)) ||
                       (src.HasValue && (originLimit>Int32.MaxValue || source.Xp>originLimit ||
                           source.Xp-xp>remainingLimit)))
                        return "暂无法完整保留兵种经验";
                }
                if(!source.At(0,0,source.Xp) || !destination.At(0,0,destination.Xp))return "部队状态已变化";
            }
            catch(Exception e){Log(e);return "暂时无法核对兵种数据";}

            bool attempted=false;
            try
            {
                from.AddToCountsAtIndex(source.Index,-1,-hurt,-xp,true);
                if(!source.At(-1,hurt,source.Xp-xp) || !destination.At(0,0,destination.Xp))
                    throw new InvalidOperationException("Roster changed during withdrawal");
                attempted=true;
                to.AddToCounts(troop,1,false,hurt,xp,true,-1);
                if(source.At(-1,hurt,source.Xp-xp) && destination.At(1,hurt,destination.Xp+xp))return null;
                throw new InvalidOperationException("Roster changed during arrival");
            }
            catch(Exception e)
            {
                Log(e);
                uncertain=true;
                try
                {
                    if((attempted?destination.Undo(1,hurt,xp):destination.At(0,0,destination.Xp)) &&
                        source.Undo(-1,hurt,xp) && destination.At(0,0,destination.Xp))uncertain=false;
                }
                catch(Exception rollback){Log(rollback);}
                return uncertain?"调兵异常，请勿覆盖存档":"调兵中断，双方人数已恢复";
            }
        }
    }
}
