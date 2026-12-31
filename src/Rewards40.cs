using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    internal sealed partial class Person
    {
        internal bool Inspired40,Compensated40;
        // True only after a live, bound ordinary soldier received the extra
        // health. Retreat and re-entry can share a report. Never save Agents.
        internal bool Bolstered40;
        internal int Silver40,Feasts40;
    }

    // The game owns the purse. Only a verified debit permits a receipt.
    internal sealed class Purse40
    {
        internal Func<int> Balance;
        internal Action<int> Take,Restore;
        internal static Purse40 Player()
        {
            try
            {
                var hero=Hero.MainHero;
                if(hero==null)return null;
                return new Purse40{
                    Balance=()=>Hero.MainHero==hero?hero.Gold:-1,
                    Take=n=>hero.ChangeHeroGold(-n),Restore=n=>hero.Gold=n
                };
            }
            catch(Exception){return null;}
        }
    }
    internal enum Grant40 { Silver,Relief,Feast }
    internal sealed class Invoice40
    {
        internal Grant40 Kind;
        internal Person Person;
        internal CorpsUnit Camp;
        internal List<Person> People;
        internal int At,Cost;
        internal bool Spent;
    }

    internal sealed partial class Book
    {
        private bool paying40,freezePay40;
        private int rewardCursor40;

        internal Invoice40 QuoteReward40(Person p,Grant40 kind)
        {
            if(Lock40 || freezePay40 || !ListedComrade(p))return null;
            var plan=new Invoice40{Kind=kind,Person=p,At=Reports.Count,People=new List<Person>{p}};
            if(kind==Grant40.Relief)
            {
                if(!IsMartyr(p) || p.Compensated40)return null;
                plan.Cost=300;
            }
            else if(kind==Grant40.Silver)
            {
                if(!Regular40(p) || p.Inspired40)return null;
                plan.Cost=100;
            }
            else if(kind==Grant40.Feast)
            {
                plan.Camp=CorpsOf(p);
                if(plan.Camp==null)return null;
                plan.People=CorpsMembers(plan.Camp).Where(x=>x.Active && !x.Inspired40).ToList();
                if(plan.People.Count==0 || plan.People.Count>Int32.MaxValue/20)return null;
                plan.Cost=plan.People.Count*20;
            }
            else return null;
            return plan;
        }

        internal string PayReward40(Invoice40 requested,Purse40 purse,string date)
        {
            if(paying40 || freezePay40 || Lock40 || requested==null || requested.Spent)return "此笔不可重复发放，请重新核对。";
            requested.Spent=true;
            var plan=QuoteReward40(requested.Person,requested.Kind);
            if(plan==null || plan.Cost!=requested.Cost || plan.At!=requested.At || requested.Camp!=plan.Camp ||
                !plan.People.SequenceEqual(requested.People))return "人员或战况有变，请重新核对。";
            if(purse==null)return "暂时无法核对军资。";
            int before;
            try{before=purse.Balance();}
            catch(Exception){return "未能核对军资，本次未支出。";}
            if(before<plan.Cost)return "军资不足，尚需 "+(plan.Cost-(long)Math.Max(0,before))+" 钱。";
            bool relief=plan.Kind==Grant40.Relief,feast=plan.Kind==Grant40.Feast;
            string receipt=relief?"抚恤 · 赙赠家属 300 钱":feast?"犒军 · "+plan.Camp.Name+"设宴 · 每人 20 钱":"赏金 · 受赏 100 钱";
            int done=0;
            paying40=true;
            try
            {
                purse.Take(plan.Cost);
                if(purse.Balance()!=before-plan.Cost)throw new InvalidOperationException("Reward payment");
                var check=QuoteReward40(plan.Person,plan.Kind);
                if(check==null || check.Camp!=plan.Camp || check.At!=plan.At ||
                    !check.People.SequenceEqual(plan.People))throw new InvalidOperationException("Reward roster changed");
                foreach(var p in plan.People)
                {
                    p.Note(date,receipt);
                    if(relief)p.Compensated40=true;
                    else{p.Inspired40=true;p.Bolstered40=false;if(feast)p.Feasts40++;else p.Silver40++;}
                    done++;
                }
                rewardCursor40=Reports.Count;
                return (relief?"已发抚恤":feast?"已设宴犒赏 "+done+" 人":"赏金已发")+"，共支出 "+plan.Cost+" 钱。";
            }
            catch(Exception)
            {
                for(int i=0;i<done;i++)
                {
                    var p=plan.People[i];
                    p.History.RemoveAt(p.History.Count-1);
                    if(relief)p.Compensated40=false;
                    else{p.Inspired40=false;if(feast)p.Feasts40--;else p.Silver40--;}
                }
                try
                {
                    if(purse.Balance()!=before)purse.Restore(before);
                    if(purse.Balance()==before)return "支付未完成，军资已核对，未记封赏。";
                }
                catch(Exception){}
                freezePay40=true;
                return "军资未能恢复，已暂停封赏。请勿覆盖原存档。";
            }
            finally{paying40=false;}
        }
        internal void SettleRewards40(WarReport r)
        {
            if(r==null || rewardCursor40>=Reports.Count)return;
            int position=Reports[rewardCursor40]==r?rewardCursor40+1:Reports.LastIndexOf(r)+1;
            if(position<=rewardCursor40)return;
            rewardCursor40=position;
            foreach(var row in r.Rows)
            {
                if(row.No<1 || row.No>All.Count)continue;
                var p=All[row.No-1];
                if(row.Dead || (r.Own && !row.Away && p.Bolstered40))p.Inspired40=p.Bolstered40=false;
            }
        }
        internal void WriteRewards40(BinaryWriter w)
        {
            var people=All.Where(p=>p.Silver40>0 || p.Feasts40>0 || p.Compensated40 || p.Inspired40).ToList();
            w.Write(1);w.Write(Seed);w.Write(rewardCursor40);w.Write(people.Count);
            foreach(var p in people)
            {
                w.Write(p.No);w.Write(p.Silver40);w.Write(p.Feasts40);
                w.Write((byte)((p.Inspired40?1:0)|(p.Compensated40?2:0)));
            }
            w.Write(4041);
        }
        internal void ReadRewards40(BinaryReader r)
        {
            try
            {
                if(r.ReadInt32()!=1 || r.ReadInt32()!=Seed)throw new InvalidDataException("Rewards header");
                int cursor=r.ReadInt32(),count=r.ReadInt32(),prior=0;
                if(cursor<0 || cursor>Reports.Count || count<0 || count>All.Count)throw new InvalidDataException("Rewards size");
                var incoming=new List<int[]>();
                for(int i=0;i<count;i++)
                {
                    int no=r.ReadInt32(),silver=r.ReadInt32(),feasts=r.ReadInt32(),flags=r.ReadByte();
                    if(no<=prior || no>All.Count || All[no-1].No!=no || silver<0 || feasts<0 ||
                        (long)silver+feasts>cursor+1L || flags>3 ||
                        ((flags&2)!=0 && !IsMartyr(All[no-1])))throw new InvalidDataException("Rewards entry");
                    incoming.Add(new[]{no,silver,feasts,flags});prior=no;
                }
                if(r.ReadInt32()!=4041)throw new InvalidDataException("Rewards end");
                foreach(var p in All){p.Inspired40=p.Compensated40=p.Bolstered40=false;p.Silver40=p.Feasts40=0;}
                foreach(var data in incoming)
                {
                    var p=All[data[0]-1];p.Silver40=data[1];p.Feasts40=data[2];
                    p.Inspired40=(data[3]&1)!=0;p.Compensated40=(data[3]&2)!=0;
                }
                rewardCursor40=cursor;
            }
            catch(EndOfStreamException e){throw new InvalidDataException("Truncated rewards section",e);}
        }
    }
}
