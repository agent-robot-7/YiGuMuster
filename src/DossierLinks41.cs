using System;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private bool direct41;
        private bool CanDossier41
        {
            get{return !PickOpen && Nominee==null && ((HallBrowse && !book.Lock40) ||
                (NormalView && ShowCard && !SortOpen && !JumpOpen));}
        }

        // The original card stays in place under the hall. Do not reopen a
        // soldier by number, which would discard their search and return trail.
        private void DossierLink41(Person person,Action open)
        {
            if(!book.Known40(person))return;
            if(HallOpen)
            {
                if(!HallBrowse || book.Lock40)return;
                subject40=person;
                Base40();
                Rebuild40("");
            }
            else
            {
                StartHall41(person);
                direct41=true;
            }
            if(HallPerson)open(); // A failed audit presents the sealed hall only.
        }
        public void ExecuteDossierGear()
        {
            if(!CanDossier41)return;
            // Include custodians outside the main party, even after death.
            var items=book.Gear40.ToLookup(g=>g.Owner);
            PickOne41("个人兵甲",book.All.Where(p=>p.Active || items.Contains(p.No)),
                p=>DossierLink41(p,ExecuteHallGear),"查看兵甲",p=>!items.Contains(p.No)?"沿用兵种原装":
                    (Book.IsMartyr(p)?"遗物 ":"已赐 ")+items[p.No].Count()+" 件");
        }
        public void ExecuteDossierMentor()
        {
            if(!CanDossier41)return;
            PickOne41("拜师授艺",book.All,p=>DossierLink41(p,ExecuteHallMentor),"查看师承",p=>{
                string tie=book.Tutor40(p);
                return tie.Length!=0?tie:book.ReadyMentor40(p)?"可择师或收徒":"查阅师承";
            });
        }
        public void ExecuteDossierReward()
        {
            if(!CanDossier41)return;
            PickOne41("封赏",book.All,p=>DossierLink41(p,ExecuteHallReward),"前往封赏",
                p=>Book.IsMartyr(p)?(p.Compensated40?"已发抚恤":"可追授、抚恤"):
                    p.Inspired40?"士气正盛":"参战 "+p.CombatCount+" 场 · "+p.TotalKills+" 杀");
        }
    }
}
