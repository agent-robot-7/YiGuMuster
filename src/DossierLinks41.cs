using System;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // A card already identifies its owner. Only explicit changes of
        // recipient, or actions over a whole report, open a picker.
        private enum Action42 { None, Gear, School, Reward, Armory, Settings, Attributes }
        private Action42 activity42;
        private bool CanStart42 {get{return !PickOpen && !GeneralOpen42 && Nominee==null &&
            NormalView && !Confirmable && !SortOpen && !JumpOpen;}}
        private bool CanChange42 {get{return HallBrowse && !DutyOpen && !PickOpen &&
            !book.Lock40 && !hallBusy && !KitReady && !KitDragging;}}
        [TaleWorlds.Library.DataSourceProperty] public bool CampaignTools42 {get{return
            !Brief && !CanFriendBack && !CanReturnFromReport && !Confirmable;}}
        [TaleWorlds.Library.DataSourceProperty] public bool ReportTools42 {get{return
            Brief && !CanFriendBack && !CanReturnFromReport && !Confirmable;}}
        [TaleWorlds.Library.DataSourceProperty] public bool IsArmory42 {get{return HallBrowse &&
            activity42==Action42.Armory && hallStack.Count==1;}}
        [TaleWorlds.Library.DataSourceProperty] public bool MaySwitch42 {get{return HallPerson &&
            (activity42==Action42.School || activity42==Action42.Reward) && hallStack.Count==1;}}
        [TaleWorlds.Library.DataSourceProperty] public string SubjectImage42 {get;private set;}
        [TaleWorlds.Library.DataSourceProperty] public bool SubjectPortrait42 {get{return !String.IsNullOrEmpty(SubjectImage42);}}
        [TaleWorlds.Library.DataSourceProperty] public bool SubjectSeal42 {get{return !SubjectPortrait42;}}
        [TaleWorlds.Library.DataSourceProperty] public string SubjectMerit42 {get{return subject40==null?"":
            "参战 "+subject40.CombatCount+" 场    斩敌 "+subject40.TotalKills+" 人";}}
        [TaleWorlds.Library.DataSourceProperty] public string SubjectCamp42 {get{
            var u=subject40==null?null:book.CorpsOf(subject40);
            return u==null?"":Clip(u.Name,12);
        }}
        private bool StartHall41(Person focus)
        {
            if(!book.Lock40)book.Audit40(date);
            if(book.Lock40){Tip("军籍封存，请读取上次完整存档。");return false;}
            activity42=Action42.None;subject40=focus;hallDirty=false;SubjectImage42="";
            return true;
        }
        private void Personal42(Person p,Action42 action)
        {
            if(!book.Known40(p) || book.Lock40 || PickOpen || hallBusy)return;
            if(HallOpen)
            {
                if(!CanChange42)return;
                hallStack.Clear();
                ResetKit41();
            }
            else if(!CanStart42 || !StartHall41(p))return;
            subject40=p;activity42=action;
            SubjectImage42=art.Portrait(p.Kind,p.No);
            if(action==Action42.Gear)ShowArmory40(p);
            else if(action==Action42.School)ShowMentor40(p);
            else ShowRewards40(p);
        }
        private void FromCard42(Action42 action)
        {
            if(!CanStart42 || !ShowCard)return;
            if(book.Lock40){Tip("军籍封存，请读取上次完整存档。");return;}
            Personal42(Card.Person,action);
        }
        public void ExecuteDossierMentor(){FromCard42(Action42.School);}
        public void ExecuteDossierReward(){FromCard42(Action42.Reward);}
        public void ExecuteArmory42()
        {
            if(!CanStart42 || !CampaignTools42 || !StartHall41(null))return;
            activity42=Action42.Armory;ShowAllGear40();
        }
        public void ExecuteSettings42()
        {
            if(!CanStart42 || !CampaignTools42 || !StartHall41(null))return;
            activity42=Action42.Settings;Settings40();
        }
        public void ExecuteDebrief42(){if(CanStart42 && ReportTools42 && !book.Lock40)ShowDebrief40(currentReport);}
        public void ExecuteRelief42(){if(CanStart42 && ReportTools42 && !book.Lock40)ShowDebrief40(currentReport,true);}
        public void ExecuteSubjectCard42()
        {
            if(!MaySwitch42 || !CanChange42 || !book.Known40(subject40))return;
            if(ShowCard && Card.Person==subject40)Leave40();
            else Visit40(subject40);
        }
        public void ExecuteSwitchPerson42()
        {
            if(!MaySwitch42)return;
            if(activity42==Action42.School)ExecuteChangeMentor42();
            else ExecuteChangeReward42();
        }
        public void ExecuteChangeGear42()
        {
            if(!CanChange42 || !(KitOpen41 || IsArmory42))return;
            var items=book.Gear40.ToLookup(g=>g.Owner);
            PickOne41("个人兵甲",book.All.Where(p=>p.Active || items.Contains(p.No)),
                p=>Personal42(p,Action42.Gear),"查看兵甲",p=>!items.Contains(p.No)?"沿用兵种原装":
                    (Book.IsMartyr(p)?"遗物 ":"已赐 ")+items[p.No].Count()+" 件");
        }
        public void ExecuteChangeMentor42()
        {
            if(!MaySwitch42 || !CanChange42 || activity42!=Action42.School)return;
            PickOne41("拜师授艺",book.All,p=>Personal42(p,Action42.School),"查看师承",p=>book.Tutor40(p));
        }
        public void ExecuteChangeReward42()
        {
            if(!MaySwitch42 || !CanChange42 || activity42!=Action42.Reward)return;
            if(Brief){ShowDebrief40(currentReport);return;}
            PickOne41("封赏",book.All,p=>Personal42(p,Action42.Reward),"前往封赏",
                p=>Book.IsMartyr(p)?(p.Compensated40?"已发抚恤":"可追授、抚恤"):
                    p.MoraleDays43(day)>0?"士气 +"+p.MoraleBonus43(day)+" · 余 "+p.MoraleDays43(day)+" 日":
                    p.Inspired40?"已领军赏":"参战 "+p.CombatCount+" 场 · "+p.TotalKills+" 杀");
        }
    }
}
