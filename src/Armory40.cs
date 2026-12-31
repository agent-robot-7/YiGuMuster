using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using Debug=TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    internal sealed class Arm40
    {
        internal int Id,Owner,Slot,Start,Fights;
        internal string Item="",Modifier="",Name="",Alias="";
        internal readonly List<string> Trail=new List<string>();
        internal string Label {get{return Alias.Length==0?Name:"「"+Alias+"」"+Name;}}
        internal void Note(string date,string text){Trail.Add(date+" · "+text);}
        internal static bool ValidSlot(int n){return n>=0 && n<=9 && n!=4;}
        internal static string Place(int slot)
        {
            return new[]{"兵器一","兵器二","兵器三","兵器四","军旗","头盔","身甲","腿甲","护手","披风"}[slot];
        }
    }
    internal interface IStock40
    {
        int Count(Arm40 g); // negative if ambiguous, unavailable or unresolved
        void Change(Arm40 g,int delta);
    }
    internal sealed partial class Book
    {
        internal readonly List<Arm40> Gear40=new List<Arm40>();
        private int lastArm40;
        private bool moving40;
        internal Arm40 Slot40(Person p,int slot){return Gear40.Find(x=>x.Owner==p.No && x.Slot==slot);}
        internal bool Known40(Person p){return p!=null && p.No>0 && p.No<=All.Count && All[p.No-1]==p;}
        private bool Holds40(Person p,Arm40 gear)
        {
            return Known40(p) && gear!=null && gear.Owner==p.No && Slot40(p,gear.Slot)==gear;
        }
        // No two-way swaps: a single request changes exactly one native stack.
        // Some item listeners may throw AFTER mutation. Observe the result once
        // instead of blindly retrying or compensating and creating a duplicate.
        private string MoveArm40(Person p,Arm40 gear,IStock40 stock,string date,bool issue)
        {
            if(moving40 || Lock40 || !Known40(p) || stock==null || gear==null || !Arm40.ValidSlot(gear.Slot))
                return "本次未能核对军籍或背包。";
            if(issue)
            {
                if(gear.Id!=0 || gear.Owner!=0 || !p.Active || Slot40(p,gear.Slot)!=null ||
                    lastArm40==Int32.MaxValue || String.IsNullOrEmpty(gear.Item) || String.IsNullOrEmpty(gear.Name))
                    return "军籍或装备栏已变，请重新选择。";
            }
            else if(!Holds40(p,gear))return "此件已移交或收回。";
            int delta=issue?-1:1;
            moving40=true;
            try
            {
                int before=stock.Count(gear);
                if(before<0 || (!issue && before==Int32.MaxValue))
                    return "兵甲或品质无法核对，原物保持原处。请核对物品模组。";
                if(issue && before==0)return "背包中已无此件。";
                try{stock.Change(gear,delta);}
                catch(Exception ex){Debug.Print("[YiGuMuster] Stock listener: "+ex);}
                int after;
                try{after=stock.Count(gear);}catch{after=-1;}
                if(after==before)return "背包没有变化，未办交接。";
                if(after<0 || after!=before+delta)
                {
                    Lock40=true;
                    return "背包变动与军械簿不符，已停办。请勿继续保存，读回上次完整存档。";
                }
                if(issue)
                {
                    gear.Id=++lastArm40;gear.Owner=p.No;gear.Start=Reports.Count;
                    Gear40.Add(gear);
                    gear.Note(date,"初赐 "+p.Number+" "+p.Name);
                    p.Note(date,"赐装 · "+gear.Label+" · "+Arm40.Place(gear.Slot));
                }
                else
                {
                    Gear40.Remove(gear);
                    p.Note(date,"缴还 · "+gear.Label+" · 随历 "+gear.Fights+" 战");
                }
                return null;
            }
            finally{moving40=false;}
        }
        internal string Issue40(Person p,Arm40 gear,IStock40 stock,string date)
        {return MoveArm40(p,gear,stock,date,true);}
        internal string Recover40(Person p,Arm40 gear,IStock40 stock,string date)
        {return MoveArm40(p,gear,stock,date,false);}
        internal string Transfer40(Person p,Person heir,Arm40 gear,string date)
        {
            if(moving40 || Lock40 || !Holds40(p,gear) || !Known40(heir) || !IsMartyr(p) ||
                !IsPupil40(heir,p) || !heir.Active || Slot40(heir,gear.Slot)!=null)
                return "须由在队弟子承继，且对应兵甲栏须空。";
            gear.Owner=heir.No;gear.Start=Reports.Count;
            gear.Note(date,p.Name+" 传予 "+heir.Number+" "+heir.Name);
            p.Note(date,"传器 · "+gear.Label+" 归弟子"+heir.Name);
            heir.Note(date,"承继 · 先师"+p.Name+"遗物 "+gear.Label);
            Award40(heir,"遗甲传心",date);
            return null;
        }
        internal bool NameArm40(Person p,Arm40 gear,string name,string date)
        {
            if(Lock40 || moving40 || !Holds40(p,gear) || name==null || name.Length>8 ||
                !RosterVM.AllowedText(name) || name==gear.Alias)return false;
            gear.Alias=name;
            gear.Note(date,name.Length==0?"复用本名":"赐名 "+name);
            p.Note(date,"赐名 · "+gear.Label);return true;
        }
        private void SettleGear40(WarReport report)
        {
            if(Gear40.Count==0)return;
            var fought=new HashSet<int>(report.Rows.Where(r=>r.Fought).Select(r=>r.No));
            foreach(var g in Gear40)
            {
                if(g.Start>settledHall40 || !fought.Contains(g.Owner))continue;
                g.Fights++;
                if(g.Fights==1 || g.Fights==10 || g.Fights==30 || g.Fights==100)
                    g.Note(report.Date,"随"+All[g.Owner-1].Name+"历第 "+g.Fights+" 战 · "+report.Title);
                if(IsMartyr(All[g.Owner-1]))g.Note(report.Date,All[g.Owner-1].Name+"殉于 "+report.Title+" · 遗物留存");
            }
        }

        // Commission is already committed at this point. Never write to a troop
        // template or a second inventory. A failed equip remains redeemable.
        internal void Promote40(Person p,Hero hero,string date)
        {
            if(hero==null || Lock40 || !Known40(p) || p.Exit!=Commission.Granted)return;
            try
            {
                Award40(p,"布衣封将",date);
                foreach(var g in Gear40.Where(x=>x.Owner==p.No).ToList())
                    GiveHero40(p,g,date,()=>Stock40.ToHero(hero,g));
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Handoff: "+e);}
        }
        internal bool GiveHero40(Person p,Arm40 g,string date,Func<bool> verified)
        {
            if(moving40 || Lock40 || !Holds40(p,g) || p.Exit!=Commission.Granted)return false;
            moving40=true;
            try
            {
                if(!verified())return false;
                Gear40.Remove(g);
                p.Note(date,"移交兵甲 · "+g.Label+" · 转入同伴随身装备");
                return true;
            }
            catch(Exception ex)
            {
                Lock40=true;
                Debug.Print("[YiGuMuster] Handoff frozen: "+ex);return false;
            }
            finally{moving40=false;}
        }
        private void WriteGear40(BinaryWriter w)
        {
            w.Write(lastArm40);w.Write(Gear40.Count);
            foreach(var g in Gear40)
            {
                w.Write(g.Id);w.Write(g.Owner);w.Write(g.Slot);w.Write(g.Start);w.Write(g.Fights);
                w.Write(g.Item);w.Write(g.Modifier);w.Write(g.Name);w.Write(g.Alias);
                w.Write(g.Trail.Count);foreach(var s in g.Trail)w.Write(s);
            }
        }
        private void ReadGear40(BinaryReader r)
        {
            int last=r.ReadInt32(),count=r.ReadInt32();
            if(last<0 || count<0 || count>last || count>9L*All.Count)throw new InvalidDataException("Armory length");
            var arms=new List<Arm40>();
            var ids=new HashSet<int>();var slots=new HashSet<long>();
            for(int i=0;i<count;i++)
            {
                var g=new Arm40 {Id=r.ReadInt32(),Owner=r.ReadInt32(),Slot=r.ReadInt32(),Start=r.ReadInt32(),Fights=r.ReadInt32(),
                    Item=r.ReadString(),Modifier=r.ReadString(),Name=r.ReadString(),Alias=r.ReadString()};
                int n=r.ReadInt32();
                if(g.Id<1 || g.Id>last || !ids.Add(g.Id) || g.Owner<1 || g.Owner>All.Count ||
                    !Arm40.ValidSlot(g.Slot) || !slots.Add(g.Owner*16L+g.Slot) || g.Start<0 || g.Start>Reports.Count ||
                    g.Fights<0 || g.Item.Length==0 || g.Name.Length==0 || g.Alias.Length>8 || n<1 || n>1000000)
                    throw new InvalidDataException("Invalid armory record");
                while(n-->0)g.Trail.Add(r.ReadString());
                arms.Add(g);
            }
            lastArm40=last;Gear40.AddRange(arms);
        }
    }
}
