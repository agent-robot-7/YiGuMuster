using System;
using System.Linq;
using System.Collections.Generic;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private string GearBrief40(Person p)
        {
            var held=book.Gear40.Where(g=>g.Owner==p.No).ToList();
            if(held.Count==0)return p.Active?"从背包赐予兵器、盾牌和甲胄":"此人名下没有保管的兵甲";
            return (Book.IsMartyr(p)?"遗物 ":"已赐 ")+held.Count+" 件 · "+String.Join("、",held.Select(g=>g.Label));
        }
        private void ShowArmory40(Person p)
        {
            kitPage=kitTab=0;kitFilter="";
            Page40(p.Name+" · 个人兵甲",p.Active?
                "主队亲战时替换对应栏。兵种原装不入库，换装时退回旧赐物。弓弩请预留对应箭矢栏。":
                "不在主队时保留军械簿。可收回原物，阵亡者可将遗物传给在队弟子。",()=>{
                foreach(int n in new[]{0,1,2,3,5,6,7,8,9})
                {
                    int slot=n;
                    var g=book.Slot40(p,slot);
                    if(g!=null)
                        Row40(Arm40.Place(slot),g.Label+" · 随历 "+g.Fights+" 战",()=>InspectArm40(p,g),Book.IsMartyr(p)?"遗物":"点验");
                    else if(p.Active)
                        Row40(Arm40.Place(slot),"沿用兵种原装",()=>SelectArm40(p,slot),"赐装");
                }
                if(!p.Active && !book.Gear40.Any(x=>x.Owner==p.No))
                    Row40("无留存兵甲",p.Exit==Commission.Granted?"已移交的兵甲请到同伴物品栏查看。":"只向在队的普通士兵赐装。");
            },p);
        }
        private void ShowAllGear40()
        {
            Page40("全军军械簿","按遗物、军籍、兵甲栏排列。可查姓名、兵甲名或军籍号，点选后收回、赐名或传承。",()=>{
                if(book.Gear40.Count==0)Row40("尚无兵甲","在将士军籍中进入个人兵甲，可从背包赐装。");
                foreach(var g in book.Gear40.OrderByDescending(x=>Book.IsMartyr(book.All[x.Owner-1])).ThenBy(x=>x.Owner).ThenBy(x=>x.Slot))
                {
                    var p=book.All[g.Owner-1];
                    Row40(p.Number+"  "+p.Name,Arm40.Place(g.Slot)+" · "+g.Label+" · "+g.Fights+" 战",
                        ()=>InspectArm40(p,g),Book.IsMartyr(p)?"遗物":p.State);
                }
            });
        }
        private void FinishArm40(string result,int levels)
        {
            if(book.Lock40){Base40();Refresh40(result??"交接暂停，请读回完整存档。");return;}
            if(result==null)
            {
                while(levels-->0 && hallStack.Count>1)hallStack.RemoveAt(hallStack.Count-1);
                Refresh40("交接已记入军械簿和个人战历。");
            }
            else Refresh40(result);
        }
        private void SelectArm40(Person p,int slot)
        {
            Page40(p.Name+" · "+Arm40.Place(slot),"仅列背包中可辨识的实物，保留原品质。上锁、任务物、外观和自锻品不列入。",()=>{
                var stock=Stock40.Bag(p);
                if(stock==null){Row40("暂缓交接","请在大地图非战斗状态下打开军府。");return;}
                var choices=stock.Available(slot).OrderBy(k=>k.Key.Name).ToList();
                if(choices.Count==0)Row40("暂无合适兵甲","请核对背包库存与所选栏位。");
                foreach(var pair in choices)
                {
                    var g=pair.Key;
                    Row40(g.Name,"背包 "+pair.Value+" 件 · "+Arm40.Place(slot)+" · "+g.Name,
                        ()=>Confirm40("赐装 · "+p.Name,p.Number+"  "+p.Name+"  ·  "+Arm40.Place(slot)+"\n"+
                            "从背包移出 1 件「"+g.Name+"」。阵亡后可取回，册封时转入同伴装备。卸载前请先收回，回退请读旧档。",
                            ()=>FinishArm40(book.Issue40(p,g,Stock40.Bag(p),date),1)),"赐予");
                }
            });
        }
        private void InspectArm40(Person p,Arm40 g)
        {
            Page40(p.Name+" · "+Arm40.Place(g.Slot),"军械第 "+g.Id+" 号  ·  "+g.Name+"  ·  随历 "+g.Fights+" 战",()=>{
                if(book.Slot40(p,g.Slot)!=g){Row40("已经移交","请返回军械簿。");return;}
                Row40("收回背包",g.Label+" · 原品质 1 件",()=>Confirm40("收回 · "+p.Name,
                    "收回 "+p.Number+"  "+p.Name+" 名下的「"+g.Label+"」1 件。此件从军械簿结清，归还背包后不保留赐名。",
                    ()=>FinishArm40(book.Recover40(p,g,Stock40.Bag(),date),1)),"收回");
                Row40("为兵甲赐名",g.Alias.Length>0?g.Alias:"以名记功，承继后沿用",()=>Input40("兵甲赐名",
                    g.Name+" · 仅在军械簿和战历中使用，留空恢复本名。",g.Alias,8,
                    name=>Refresh40(book.NameArm40(p,g,name,date)?"已记下赐名。":"名称未变。")),"赐名");
                if(Book.IsMartyr(p))Row40("传给弟子","整件传承，沿用原品质、赐名及随军经历",()=>Heirs40(p,g),"传承");
                Row40("查看军籍",p.Number+" · "+p.Name+" · "+p.State,()=>Visit40(p),"前往");
                for(int i=g.Trail.Count-1;i>=0;i--)Row40("随军记",g.Trail[i]);
            });
        }
        private void Heirs40(Person p,Arm40 g)
        {
            var pupils=book.Pupils40(p).Where(b=>b.Closed<0 && b.Student.Active).Select(b=>b.Student).ToList();
            var heirs=pupils.Where(x=>book.Slot40(x,g.Slot)==null).ToList();
            string slot=Arm40.Place(g.Slot);
            if(heirs.Count==0)
            {
                Rebuild40(pupils.Count==0?"暂无在队弟子，可将遗物收回背包。":"在队弟子的"+slot+"均已占用，请先收回原物。");return;
            }
            PickOne41("承继 · "+p.Name+"的遗物",heirs,heir=>{
                if(!HallBrowse || book.Lock40)return;
                if(book.Slot40(p,g.Slot)!=g || !Book.IsMartyr(p) || !heir.Active || !book.IsPupil40(heir,p) || book.Slot40(heir,g.Slot)!=null)
                {Rebuild40("师承或兵甲栏有变，请重新核对。");return;}
                Confirm40("承继 · "+heir.Name,
                    "将先师"+p.Name+"的「"+g.Label+"」交给 "+heir.Number+"  "+heir.Name+"，置于"+slot+"，沿用原军械号。",
                    ()=>FinishArm40(book.Transfer40(p,heir,g,date),1));
            },"核对传承",heir=>slot+" 空闲 · "+g.Label);
        }
    }
}
