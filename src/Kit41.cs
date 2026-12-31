using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private static readonly int[] LeftKit41={5,9,6,8,7}, RightKit41={0,1,2,3};
        private readonly MBBindingList<RosterChoiceVM> kitBody=new MBBindingList<RosterChoiceVM>(),
            kitWeapons=new MBBindingList<RosterChoiceVM>(),kitBag=new MBBindingList<RosterChoiceVM>();
        private readonly Dictionary<RosterChoiceVM,Arm40> kitLinks=new Dictionary<RosterChoiceVM,Arm40>();
        private readonly List<KeyValuePair<Arm40,int>> kitStock=new List<KeyValuePair<Arm40,int>>();
        private string kitFilter="",kitTip="";
        private int kitPage,kitPages,kitTab,kitCount,kitSlot=-1;
        private Arm40 kitChoice,kitPrior;
        private Equipment kitBase;
        private ArmoryFigure41 kitFigure=new ArmoryFigure41();
        private Person KitPerson {get{return CurrentHall==null?null:CurrentHall.Armor;}}
        [DataSourceProperty] public bool KitOpen41 {get{return HallBrowse && KitPerson!=null && !PickOpen;}}
        [DataSourceProperty] public ArmoryFigure41 ArmorFigure {get{return kitFigure;}}
        [DataSourceProperty] public bool KitNoFigure {get{return !kitFigure.IsTableauEnabled;}}
        [DataSourceProperty] public string KitInitial {get{return KitPerson==null?"":Initial41(KitPerson.Name);}}
        [DataSourceProperty] public string KitPersonInfo {get{return KitPerson==null?"":KitPerson.Number+"    "+Clip(KitPerson.Unit,13)+"    "+StateOf(KitPerson);}}
        [DataSourceProperty] public string KitTitle {get{return KitOpen41?HallTitle:"";}}
        [DataSourceProperty] public bool KitReady {get{return KitOpen41 && kitChoice!=null && !book.Lock40;}}
        [DataSourceProperty] public bool KitIdle {get{return !KitReady;}}
        [DataSourceProperty] public bool KitAll {get{return kitTab==0;}}
        [DataSourceProperty] public bool KitOffense {get{return kitTab==1;}}
        [DataSourceProperty] public bool KitDefense {get{return kitTab==2;}}
        [DataSourceProperty] public bool KitNothing {get{return kitCount==0;}}
        [DataSourceProperty] public string KitNumber {get{return "可用 "+kitCount+" 种";}}
        [DataSourceProperty] public string KitNote {get{return Clip(kitTip,53);}}
        [DataSourceProperty] public string KitSearch
        {
            get{return kitFilter;}
            set{if(KitOpen41 && kitFilter!=(value??"")){kitPage=0;kitFilter=value??"";BagRows41();}}
        }
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> KitBody41 {get{return kitBody;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> KitWeapons41 {get{return kitWeapons;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> KitBag41 {get{return kitBag;}}
        [DataSourceProperty] public string KitPage {get{return PageText(kitPage,Math.Max(1,kitPages));}}
        [DataSourceProperty] public bool KitPrev {get{return kitPage>0;}}
        [DataSourceProperty] public bool KitNext {get{return kitPage+1<kitPages;}}
        [DataSourceProperty] public string KitAction {get{return kitPrior==null?"确认赐装":"确认换装";}}
        [DataSourceProperty] public string KitDeal {get{return !KitReady?"":Arm40.Place(kitChoice.Slot)+"    "+kitChoice.Name+"  × 1";}}
        [DataSourceProperty] public string KitDetail {get{return !KitReady?"":kitPrior==null?
            "从背包取一件。兵种原装留在原处。":"换下的「"+kitPrior.Label+"」原品质退回背包，结清旧军械号。";}}
        [DataSourceProperty] public bool KitMayName42 {get{return KitOpen41 && !KitReady && !book.Lock40 &&
            book.Gear40.Any(g=>g.Owner==KitPerson.No);}}
        public void ExecuteKitName42()
        {
            if(!KitMayName42 || hallBusy || KitDragging)return;
            var p=KitPerson;
            var items=book.Gear40.Where(g=>g.Owner==p.No).OrderBy(g=>g.Slot).ToList();
            if(items.Count==1){NameGear42(p,items[0],false);return;}
            Page40(p.Name+" · 兵甲赐名","已赐 "+items.Count+" 件",()=>{
                foreach(var gear in items)
                {
                    var g=gear;
                    if(book.Slot40(p,g.Slot)==g)
                        Row40(Arm40.Place(g.Slot),g.Label,()=>NameGear42(p,g,true),"赐名");
                }
            });
        }
        private void NameGear42(Person p,Arm40 g,bool fromList)
        {
            if(book.Slot40(p,g.Slot)!=g || book.Lock40)return;
            Input40("兵甲赐名",p.Name+"  ·  "+Arm40.Place(g.Slot)+"  ·  "+g.Name,g.Alias,8,name=>{
                bool done=book.NameArm40(p,g,name,date);
                if(fromList && hallStack.Count>1)hallStack.RemoveAt(hallStack.Count-1);
                string note=done?(name==""?"已恢复本名":"赐名「"+name+"」"):"名称未变";
                Refresh40(note);
                if(KitOpen41){kitTip=note;Notify("KitNote");}
            });
        }
        private void ResetKit41()
        {
            ResetDrag41();
            kitChoice=kitPrior=null;kitSlot=-1;kitBase=null;
            kitStock.Clear();kitBody.Clear();kitWeapons.Clear();kitBag.Clear();kitLinks.Clear();
            kitFigure=new ArmoryFigure41();
            OnPropertyChangedWithValue(kitFigure,"ArmorFigure");
        }
        private void OpenKit41(Person p)
        {
            ResetKit41();
            if(!book.Known40(p))return;
            kitTip=p.Active?"":"未随主队";
            kitBase=ArmoryVisual41.Uniform(p);
            if(p.Active && !book.Lock40)
            {
                try
                {
                    var stock=Stock40.Bag(p);
                    if(stock!=null)
                    {
                        // Merge the four weapon destinations into a single bag row.
                        foreach(int n in LeftKit41.Concat(new[]{0}))
                            kitStock.AddRange(stock.Available(n));
                    }
                }
                catch(Exception ex){kitStock.Clear();Debug.Print("[YiGuMuster] Backpack unavailable: "+ex.Message);}
                if(kitStock.Count==0)kitTip="暂无可用兵甲";
            }
            if(book.Lock40)kitTip="军械簿封存，请勿保存，读取交接前的存档。";
            SetKit41();
        }
        private void SetKit41()
        {
            var p=KitPerson;
            if(p==null)return;
            Equipment copy=kitBase==null?null:kitBase.Clone(false);
            kitBody.Clear();kitWeapons.Clear();
            foreach(int slot in LeftKit41.Concat(RightKit41))
            {
                var receipt=book.Slot40(p,slot);
                bool preview=kitChoice!=null && slot==kitChoice.Slot;
                var g=preview?kitChoice:receipt;
                var item=g!=null?Stock40.Resolve(g):copy==null?default(EquipmentElement):copy[slot];
                if(copy!=null && g!=null && item.Item!=null)copy[slot]=item;
                string name=g!=null?g.Label:copy==null?"兵种原装":item.Item==null?"空栏":Intake.Text(item.GetModifiedItemName());
                var group=slot<4?kitWeapons:kitBody;
                group.Add(new RosterChoiceVM(slot.ToString(),Arm40.Place(slot),slot==kitSlot,
                    row=>{if(KitOpen41 && KitPerson==p && group.Contains(row))TouchSlot41(slot,receipt);},
                    Clip(name,11),ArmoryVisual41.ItemImage(item),slot<4?"兵":"甲",preview?"试穿":g==null?"":"已赐"));
            }
            kitFigure=copy==null?new ArmoryFigure41():ArmoryVisual41.Figure(p,copy,book.Seed);
            OnPropertyChangedWithValue(kitFigure,"ArmorFigure");
            BagRows41();
            Notify("KitOpen41","KitTitle","KitReady","KitIdle","KitPersonInfo","KitNoFigure","KitInitial","KitNote",
                "KitMayName42","KitAction","KitDeal","KitDetail");
        }
        private static bool SameKit41(Arm40 a,Arm40 b)
        {return a!=null && b!=null && a.Item==b.Item && a.Modifier==b.Modifier;}
        private static bool MatchSlot41(int a,int b){return a==b || (a>=0 && a<4 && b>=0 && b<4);}
        private void BagRows41()
        {
            ResetDrag41();
            kitLinks.Clear();kitBag.Clear();
            var query=kitFilter.Trim();
            var rows=kitStock.Where(x=>(kitTab==0 || (kitTab==1?x.Key.Slot<4:x.Key.Slot>=5)) &&
                (query=="" || Contains(x.Key.Name,query) || Contains(Arm40.Place(x.Key.Slot),query))).ToList();
            kitCount=rows.Count;kitPages=Pages41(kitCount,8);kitPage=Math.Min(kitPage,kitPages-1);
            foreach(var item in rows.Skip(kitPage*8).Take(8))
            {
                var g=item.Key;
                var choice=new RosterChoiceVM(g.Item,Clip(g.Name,18),SameKit41(kitChoice,g),SelectBag41,
                    g.Slot<4?"兵器":Arm40.Place(g.Slot),ArmoryVisual41.ItemImage(Stock40.Resolve(g)),
                    g.Slot<4?"兵":"甲","",item.Value.ToString());
                kitLinks.Add(choice,g);
                kitBag.Add(choice);
            }
            Notify("KitSearch","KitPage","KitNumber","KitPrev","KitNext","KitAll","KitOffense","KitDefense","KitNothing");
        }
        private void KitFilter41(int tab){if(!KitOpen41)return;kitTab=tab;kitPage=0;kitFilter="";BagRows41();}
        public void ExecuteKitAll(){KitFilter41(0);}
        public void ExecuteKitOffense(){KitFilter41(1);}
        public void ExecuteKitDefense(){KitFilter41(2);}
        public void ExecuteKitClear(){KitSearch="";}
        public void ExecuteKitPrev(){if(KitOpen41 && KitPrev){kitPage--;BagRows41();}}
        public void ExecuteKitNext(){if(KitOpen41 && KitNext){kitPage++;BagRows41();}}
        private void SelectBag41(RosterChoiceVM row)
        {
            if(IgnoreKitClick41(row))return;
            Arm40 gear;
            if(!KitOpen41 || !kitLinks.TryGetValue(row,out gear))return;
            int target=gear.Slot;
            if(target<4)
            {
                if(kitSlot>=0 && kitSlot<4)target=kitSlot;
                else target=RightKit41.OrderBy(x=>book.Slot40(KitPerson,x)!=null)
                    .ThenBy(x=>kitBase!=null && kitBase[x].Item!=null).First();
            }
            DropKit41(row,target);
        }
        private void TouchSlot41(int slot,Arm40 receipt)
        {
            if(kitChoice!=null && MatchSlot41(kitChoice.Slot,slot))
            {
                kitSlot=slot;kitChoice.Slot=slot;kitPrior=receipt;
                SetKit41();return;
            }
            kitChoice=kitPrior=null;
            if(receipt!=null){InspectArm40(KitPerson,receipt);return;}
            kitSlot=slot;kitFilter=slot<4?"":Arm40.Place(slot);kitTab=slot<4?1:2;kitPage=0;
            kitTip="已筛选"+Arm40.Place(slot)+"可用装备";SetKit41();
        }
        private void DropKit41(RosterChoiceVM row,int slot)
        {
            Arm40 gear;
            if(!KitOpen41 || book.Lock40 || row==null || !kitLinks.TryGetValue(row,out gear))return;
            kitChoice=kitPrior=null;kitSlot=-1;
            if(!Arm40.ValidSlot(slot) || !MatchSlot41(gear.Slot,slot))
            {kitTip="装备栏不符，请放入"+(gear.Slot<4?"兵器栏":Arm40.Place(gear.Slot))+"。";SetKit41();return;}
            kitSlot=slot;kitPrior=book.Slot40(KitPerson,slot);
            kitChoice=new Arm40{Slot=slot,Name=gear.Name,Item=gear.Item,Modifier=gear.Modifier};
            SetKit41();
        }
        public void ExecuteKitCancel()
        {
            if(!KitOpen41)return;
            kitChoice=kitPrior=null;kitSlot=-1;
            kitTip="已取消试穿";SetKit41();
        }
        public void ExecuteKitGive()
        {
            if(!KitReady || hallBusy)return;
            hallBusy=true;
            var who=KitPerson;var gear=kitChoice;var prior=kitPrior;
            kitChoice=kitPrior=null;
            string result;
            try
            {
                var stock=Stock40.Bag(who);
                var current=stock==null?null:stock.Available(gear.Slot).Select(x=>x.Key).FirstOrDefault(g=>SameKit41(g,gear));
                result=current==null?"此物已不可交接，请核对背包。":book.Equip41(who,prior,current,stock,date);
                if(result==null)hallDirty=true;
            }
            catch(Exception ex){Debug.Print("[YiGuMuster] Kit: "+ex);result="未能核实交接，请先核对军械簿与背包。";}
            finally{hallBusy=false;}
            Rebuild40("");
            kitTip=book.Lock40?"军械簿封存，请勿保存，读取交接前的存档。":result??(who.Name+" 已穿戴「"+gear.Name+"」。"+(prior==null?"":prior.Name+" 已退回背包。"));
            Notify("KitNote");
        }
    }
}
