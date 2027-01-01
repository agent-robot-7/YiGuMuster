using System;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        // Describe the very same move that Appoint42 will revalidate and apply.
        // An appointment outside the officer's current file can move a second
        // soldier even when the office itself has always been vacant.
        internal string PersonalMove42(Command40 view,int key,Person p,out string transfer)
        {
            transfer="";
            int destination;
            string error=Appointment42(view,key,p,out destination);
            if(error!=null || destination<0)return error;
            int other;
            string from=Command40.Label(Command40.Key(view.Seats[p.No].Slot,0));
            string to=Command40.Label(Command40.Key(destination,0));
            transfer=from+"调入"+to;
            if(view.BySlot.TryGetValue(destination,out other))
            {
                var q=All[other-1];
                transfer+="，与"+q.Name+"（"+q.Number+"）对调";
            }
            return null;
        }
    }

    public sealed partial class RosterVM
    {
        private void PersonalDuty42(Person p)
        {
            if(!HallBrowse || !book.Known40(p) || book.Lock40)return;
            Page40(Clip(p.Name,8)+" · 授予军职","",()=>PersonalPosts42(p));
        }

        private CorpsUnit PersonalCommandCamp42(Person p)
        {
            if(p.Exit!=Commission.Granted || String.IsNullOrEmpty(p.HeroId))return null;
            return book.Corps.FirstOrDefault(u=>u.ChiefId==p.HeroId || u.DeputyId==p.HeroId);
        }
        private string PersonalDutyBrief42(Person p)
        {
            var seat=PersonalCommandCamp42(p);
            if(seat!=null)return seat.Name+" · "+(seat.ChiefId==p.HeroId?"主将":"副将");
            var camp=book.CorpsOf(p);
            if(camp==null)return "未入营";
            var duty=book.Duty40(p);
            return camp.Name+(String.IsNullOrEmpty(duty)?"":" · "+duty);
        }
        private string PersonalGeneral42(Person p,out string name)
        {
            name="";
            if(!Book.CorpsEligible(p))return "此人已故，不能再任新职。";
            if(String.IsNullOrEmpty(p.HeroId))return "尚未核实册封后的武将身份。";
            LoadPeople42(false);
            var hero=GeneralFor42(p.HeroId);
            if(hero==null || !hero.Active)return "此人已不在可任职的将领之列。";
            if(hero.Record!=p)return "武将与军籍未能一一对应。";
            if(hero.Captive)return "此人尚在敌方手中，暂不能任职。";
            if(hero.Child)return "此人尚未成年，暂不能任职。";
            name=hero.Name;
            return null;
        }

        private void PersonalPosts42(Person p)
        {
            subject40=p;
            CurrentHall.Info="";
            if(!book.Known40(p) || book.Lock40){Row40("暂不能任免","请返回核对军籍。");return;}
            var member=book.CorpsOf(p);
            var seat=PersonalCommandCamp42(p);
            var unit=seat??member;
            if(unit==null)
            {
                if(p.Exit==Commission.Granted)
                {
                    string name;
                    string error=PersonalGeneral42(p,out name);
                    if(error!=null){Row40("暂不能授职",error);return;}
                }
                if(!book.AvailableForCorps(p))
                {
                    Row40("暂不能授职",Book.IsMartyr(p)?"将士已阵亡，可返回封赏页追授称号。":"此人已经离队，不能编入部曲。");
                    return;
                }
                ChoosePersonalCamp42(p);
                return;
            }
            if(p.Exit==Commission.Granted){PersonalLeaders42(p,unit,seat);return;}
            var view=book.Preview42(unit);
            if(view==null || !book.Assigned40(view,p))
            {Row40("暂无可任军职","此人已不在本营普通军士之列。");return;}
            CurrentHall.Info=unit.Name+" · "+Command40.Label(Command40.Key(view.Seats[p.No].Slot,0))+
                (p.Wounded?" · 养伤中":"");
            if(book.IsDeputy51(p))
            {
                CurrentHall.Info=unit.Name+" · 军士副将";
                string expected=unit.DeputyId;
                var same=SamePersonalOffer42(p,unit);
                Row40("副将","本人在任 · 卸任后可另授军职",()=>
                    Confirm40("卸任副将","确认卸去"+p.Name+"的"+unit.Name+"副将一职？原队率不自动复任。",()=>{
                        if(!same() || book.SoldierDeputy51(unit)!=p){PersonalChanged42();return;}
                        Func<bool> ignored;
                        var error=book.RelieveDeputy51(unit,"","",expected,date,out ignored);
                        PersonalRefresh42(error??"已卸任副将，保留军籍及所学。");
                    }),"卸任");
                return;
            }
            if(book.CaptainPost51(view,p)>=0)
            {
                string expected=unit.DeputyId;
                Row40("副将",expected==""?"本营队率可擢升 · 原职留空":"接替"+book.DeputyName51(unit)+" · 原职留空",
                    ()=>OfferDeputy51(view,p,expected,true),"擢升");
            }
            if(view.Posts.Count==0)
            {
                Row40("尚未设职",view.Seats.Count<5?"本营普通军士 "+view.Seats.Count+" 人，满 5 人可任伍长。":
                    "各伍尚未满员，可在本营调伍或补入军士。");
                AddPersonalRecruits42(p,unit);
                return;
            }

            int pending=book.Pending40(unit).Count;
            var options=view.Posts.Select(entry=>{
                string transfer;
                string reason=book.PersonalMove42(view,entry.Key,entry.Value.Chief==p.No?null:p,out transfer);
                return new{entry.Key,entry.Value,Reason=reason,Move=transfer};
            }).ToList();
            var offices=options.Where(x=>x.Reason==null).OrderBy(x=>x.Value.Chief==p.No?0:
                (x.Value.Chief==0?1:3)+(view.Holds(x.Key,p.No)?0:1))
                .ThenByDescending(x=>x.Key%4).ThenBy(x=>x.Key).ToList();
            if(offices.Count==0){Row40("暂无可任军职",options[0].Reason);return;}
            int available=offices.Count(x=>x.Value.Chief!=p.No);
            if(available>0)CurrentHall.Info+=" · 可任 "+available+" 职";
            foreach(var entry in offices)
            {
                int key=entry.Key,old=entry.Value.Chief;
                string title=OfficeName40(key);
                bool remove=old==p.No;
                string move=entry.Move;
                string action=remove?"卸任":old==0?"任命":"改任";
                string incumbent=old==0?"":book.All[old-1].Name+"（"+book.All[old-1].Number+"）";
                string info=remove?"本人在任":old==0?"空缺":"现任 "+incumbent;
                if(remove && options.Any(x=>x.Reason!=null && Command40.Key(x.Key/4,key%4)!=key))
                    info+=" · 跨"+Command40.Kind[key%4]+"任职须先卸任";
                if(move!="")info+=" · 跨伍 "+move;
                else if(!remove)info+=" · 本部";
                Row40(title,info,()=>{
                    string question=remove?"确认卸去"+p.Name+"的"+title+"一职？该职留空。":
                        (old==0?"":"将卸去"+incumbent+"的现职。")+"确认任命"+p.Name+"为"+unit.Name+title+"？";
                    if(move!="")question+=" 跨伍由"+move+"。";
                    if(pending>0)question+=" 同时编入本营待编军士 "+pending+" 人。";
                    if(!remove && p.Wounded)question+=" 养伤期间可由本部军士代理。";
                    PersonalOrder50(p,unit,key,"确认"+action+" · "+title,question,remove,choice=>{
                        Func<bool> undo;
                        var message=book.Appoint42(view,key,remove?null:p,old,date,out undo);
                        if(undo!=null && !remove)book.Install50(unit,key,book.Officer50(p,true),choice,date,undo);
                        PersonalRefresh42(undo==null || remove?message:p.Name+" 出任"+title+"。");
                    });
                },action);
            }
        }

        private void PersonalRefresh42(string tip)
        {
            CurrentHall.Search="";
            CurrentHall.Index=0;
            Refresh40(tip);
        }
        // Non-soldier posts and enrollment do not use a Command40 projection.
        // Recheck both sides of the exact offer, including same-day reentry.
        private Func<bool> SamePersonalOffer42(Person p,CorpsUnit unit)
        {
            var member=book.CorpsOf(p);var seat=PersonalCommandCamp42(p);
            string id=p.HeroId,name=p.Name,exit=p.Exit;
            int reports=book.Reports.Count,notes=p.History.Count;
            string camp=unit==null?"":unit.Name;
            int terms=unit==null?0:unit.Terms.Count;
            string chief=unit==null?"":unit.ChiefId,deputy=unit==null?"":unit.DeputyId;
            string chiefName=unit==null?"":unit.ChiefName,deputyName=unit==null?"":unit.DeputyName;
            return ()=>!book.Lock40 && book.Known40(p) && subject40==p && p.HeroId==id && p.Name==name && p.Exit==exit &&
                p.History.Count==notes && book.Reports.Count==reports && book.CorpsOf(p)==member && PersonalCommandCamp42(p)==seat &&
                (unit==null || (book.Corps.Contains(unit) && unit.Name==camp && unit.Terms.Count==terms && unit.ChiefId==chief &&
                unit.DeputyId==deputy && unit.ChiefName==chiefName && unit.DeputyName==deputyName));
        }
        private void PersonalChanged42(){PersonalRefresh42("军籍或任职已有变动，未更动原职，请重新核对。");}

        private void ChoosePersonalCamp42(Person p)
        {
            CurrentHall.Info="编入部曲 · "+p.Name+" · 未入营";
            foreach(var unit in book.Corps)
            {
                var same=SamePersonalOffer42(p,unit);
                int count=book.CorpsMembers(unit).Count(Book.Regular40);
                Row40(unit.Name,"普通军士 "+count+" 人"+(count<4 && Book.Regular40(p)?" · 加入后仍不足五人":""),()=>
                    Confirm40("确认加入"+unit.Name,"将"+p.Name+"（"+p.Number+"）编入"+unit.Name+"？只登记营籍，不授职，所在部队和调令不变。",()=>{
                        if(!same() || !book.AvailableForCorps(p)){PersonalChanged42();return;}
                        string err=book.EnlistCorps(unit,date,new[]{p});
                        PersonalRefresh42(err??("已编入"+unit.Name+"。"));
                    }),"加入");
            }
            var permitted=SamePersonalOffer42(p,null);
            Row40("另立新营",p.Name+" · 开营元老",()=>
                Input40("新营番号","输入营名，确认后由"+p.Name+"建营。普通军士满五人方设伍长。","",8,text=>{
                    if(!permitted() || !book.AvailableForCorps(p)){PersonalChanged42();return;}
                    string err=book.CreateCorps(text,date,new[]{p});
                    PersonalRefresh42(err??("已立"+text+"。"));
                }),"建营");
        }
        private void AddPersonalRecruits42(Person p,CorpsUnit unit)
        {
            var source=book.All.Where(x=>Book.Regular40(x) && book.AvailableForCorps(x)).ToList();
            if(source.Count==0){Row40("暂无补员","暂无可以补入本营的军士。");return;}
            var same=SamePersonalOffer42(p,unit);
            Row40("补入军士","未入营 "+source.Count+" 人",()=>
                PickMany41("补入"+unit.Name,source,people=>{
                    if(people.Count==0)return;
                    Confirm40("确认补入"+unit.Name,"确认将所选 "+people.Count+" 人编入"+unit.Name+"？只记营籍，不改变部队和调令。",()=>{
                        if(!same() || people.Any(x=>!Book.Regular40(x) || !book.AvailableForCorps(x)))
                        {PersonalChanged42();return;}
                        string err=book.EnlistCorps(unit,date,people);
                        PersonalRefresh42(err??("已补入 "+people.Count+" 人。"));
                    });
                },"核对入营"),"补员");
        }
        private void PersonalLeaders42(Person p,CorpsUnit unit,CorpsUnit seat)
        {
            CurrentHall.Info=unit.Name+" · 册封将领 · "+(seat==null?"待任":seat.ChiefId==p.HeroId?"主将":"副将");
            string name;
            string blocked=PersonalGeneral42(p,out name);
            if(seat!=null && book.All.Count(x=>x.Exit==Commission.Granted && x.HeroId==p.HeroId)!=1)
            {Row40("暂不能任免","同一武将对应多份军籍，请先核对。");return;}
            if(seat==null && blocked!=null){Row40("暂不能授职",blocked);return;}
            var same=SamePersonalOffer42(p,unit);
            foreach(bool deputy in new[]{false,true})
            {
                string role=deputy?"副将":"主将";
                string prior=deputy?book.DeputyName51(unit):unit.ChiefName;
                string id=deputy?unit.DeputyId:unit.ChiefId;
                bool filled=!String.IsNullOrEmpty(id),remove=filled && id==p.HeroId;
                if(!remove && seat!=null)continue;
                string action=remove?"卸任":filled?"改任":"任命";
                Row40(role,remove?"本人在任 · 改任"+(deputy?"主将":"副将")+"须先卸任":filled?"现任 "+prior:"空缺",()=>{
                    string question=remove?"确认卸去"+prior+"的"+unit.Name+role+"一职？":
                        (filled?"将卸去"+prior+"的现职。":"")+"确认由"+name+"担任"+unit.Name+role+"？";
                    PersonalOrder50(p,unit,deputy?-2:-1,"确认"+action+" · "+role,question,remove,choice=>{
                        string current;
                        if(!same() || (!remove && (PersonalGeneral42(p,out current)!=null || current!=name)))
                        {PersonalChanged42();return;}
                        string err=book.OfficerCorps(unit,deputy,remove?"":p.HeroId,remove?"":name,date);
                        if(err==null)
                        {
                            if(filled && !remove)
                            {
                                var replaced=book.All.Where(x=>x.Exit==Commission.Granted && x.HeroId==id).Take(2).ToArray();
                                if(replaced.Length==1)replaced[0].Note(date,"卸任 · "+unit.Name+" · "+role);
                            }
                            if(!remove)book.Install50(unit,deputy?-2:-1,book.Officer50(p,true),choice,date,null);
                            p.Note(date,(remove?"卸任":"任命")+" · "+unit.Name+" · "+role);
                        }
                        PersonalRefresh42(err??(remove?"已卸任"+role+"。":name+" 出任"+unit.Name+role+"。"));
                    });
                },action);
            }
        }
    }
}
