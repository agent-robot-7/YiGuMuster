using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // Permanent units are membership records only. Native soldiers, hero
        // assignments and the campaign party are never changed by this page.
        private void FillCamps()
        {
            ArchiveLabel="部曲名录";ArchiveHint="搜营名或将领";
            var items=book.Corps.Where(c=>Contains(c.Name,archiveQuery.Trim()) ||
                Contains(c.ChiefName,archiveQuery.Trim()) || Contains(c.DeputyName,archiveQuery.Trim())).ToList();
            if(!items.Contains(camp27))camp27=items.FirstOrDefault();
            foreach(var u in items)
            {
                var n=book.CorpsMembers(u).Count;
                Row27(u.Name,u.Name,"主将  "+(u.ChiefName==""?"待任":u.ChiefName),u.Name.Substring(0,1),n+" 人",
                    ()=>{camp27=u;CampPage(0);});
            }
            if(camp27!=null)archiveKey=camp27.Name;
            CampPage(campTab);
        }

        private void CampPage(int tab)
        {
            campTab=tab;
            var u=camp27;
            string focus=subject27==null?"未选人":Clip(subject27.Name,6)+"  "+subject27.Number;
            var current=book.CorpsOf(subject27);
            if(u==null)
            {
                Display27("营","部曲 · 建营",new List<string>{
                    (book.Corps.Count>0?"没有匹配的部曲。清空搜索可看全部。":"尚未立营。")+
                    "\n\n在名册里点「批量选兵」，\n勾选同一营的士兵，点「部曲」。\n也可以从一人起家，日后逐次扩编。"+
                    "\n\n开营元老、历代成员、所属战绩\n都会随番号保留。空营仍可补充。"+
                    "\n\n指派将领只登记职务，\n不会改变游戏中的领军权与官职。"});
            }
            else
            {
                Sheets("营",book.CampSheets(u,tab));
                Action27("现役成员",()=>OpenCampMembers(u));
                Action27(tab==1?"返回营册":"历次战事",()=>CampPage(tab==1?0:1));
                Action27(tab==2?"返回营册":"历代成员",()=>CampPage(tab==2?0:2));
                Action27("设为战斗自选队",SelectCompany);
                Action27("将领任免",OfficerMenu);
                if(current==u)Action27("调离 · "+subject27.Name,()=>Assign(false,false,true));
                else if(current!=null)Action27("前往所属营",()=>BeginArchive(3,subject27));
                else if(book.AvailableForCorps(subject27))Action27("调入 · "+subject27.Name,()=>Assign(false,false,false));
                if(book.All.Any(p=>p.Squad && p.Active))
                {
                    Action27("补入自选队成员",()=>Assign(false,true,false));
                    if(book.All.Any(p=>p.Squad && book.CorpsOf(p)==u))
                        Action27("调离本营已选成员",()=>Assign(false,true,true));
                }
                Action27("变更番号",RenameCamp);
            }
            Action27("新建部曲",NewCamp);
            Info27("所选  "+focus+"\n所属  "+(current==null?"无":current.Name)+"\n"+TeamLabel+" 人\n"+
                (current!=null && current!=u?"请先从原营调离。":"集结  Ctrl + B"));
        }
        private void NewCamp()
        {
            var selected=book.All.Where(p=>p.Squad && p.Active).ToList();
            int free=selected.Count(book.AvailableForCorps);
            var current=book.CorpsOf(subject27);
            Display27("立","新建部曲",new List<string>{"选择开营人选，再为部曲命名。\n\n自选队  "+selected.Count+
                " 人\n可入营  "+free+" 人    已有营籍  "+(selected.Count-free)+" 人"+
                "\n\n当前军籍  "+(subject27==null?"未选人":subject27.Name+" "+subject27.Number)+
                (current==null?"":"\n所属  "+current.Name)+
                "\n\n已有营籍者须先从原营调离。\n批量建营只编入尚无营籍者。"});
            if(free>0)Action27("用自选队建营",()=>Assign(true,true,false));
            if(book.AvailableForCorps(subject27))Action27("用当前一人建营",()=>Assign(true,false,false));
            else if(current!=null)Action27("前往所属营",()=>BeginArchive(3,subject27));
            Action27("返回部曲名录",()=>CampPage(0));
            Info27(free==0 && selected.Count>0?"自选队已全部入营，略过 "+selected.Count+" 人。\n请先从原营调离。":"入营前的战绩仍在个人军籍中，不计入新营。");
        }
        private void AskCamp(string caption,string body,string verb,Action commit,string input=null)
        {
            pending27=commit;Drafting=input!=null;
            ArchiveDraft=input??"";
            Display27("令",caption,new List<string>{body});
            Action27(verb,()=>{if(pending27!=null)pending27();});
            Action27("取消",RestoreCamp27);
            Info27(Drafting?"营名限 1 至 8 字。\n确认前不改动军籍。":"确认后生效，取消可返回营册。");
        }
        private void RestoreCamp27()
        {
            selectingOfficer=false;pending27=null;Drafting=false;ArchiveDraft="";
            SetArchiveQuery("");campTab=0;FillArchive();
        }
        private void FinishCamp(string error,string message)
        {
            if(error!=null){Info27(error);return;}
            refreshRoster=true;RestoreCamp27();Info27(message);
        }
        private void Assign(bool build,bool selected,bool remove)
        {
            var target=build?null:camp27;
            var members=selected?book.All.Where(p=>p.Squad && p.Active).ToList():new List<Person>{subject27};
            int skipped=remove?members.RemoveAll(p=>book.CorpsOf(p)!=target):
                members.RemoveAll(p=>!book.AvailableForCorps(p));
            string note=skipped==0?"":"略过 "+skipped+" 名"+(remove?"非本营成员。":"已有营籍者。");
            if(members.Count==0)
            {
                Info27(!remove && skipped>0?note+"\n请先从原营调离。":"没有需要变更归属的人。");
                return;
            }
            string action=build?"新建部曲":remove?"调离"+target.Name:"调入"+target.Name;
            string names=String.Join("、",members.Take(4).Select(p=>p.Name))+(members.Count>4?" 等":"");
            string body=action+"  "+members.Count+" 人\n\n"+names+
                (skipped>0?"\n\n"+note:"")+
                "\n\n"+(remove?"只从营册中调离，士兵仍在原部队。":"原有个人履历保留，战绩从入营起计。");
            AskCamp(action,body,build?"确认建营":remove?"确认调离":"确认调入",()=>{
                if(!remove && members.Any(p=>!book.AvailableForCorps(p)))
                {Info27("军籍已有变动，请取消后重新选人。");return;}
                string err;
                if(build)
                {
                    if(!AllowedText(draft)){Info27("请去掉特殊标记和换行。");return;}
                    err=book.CreateCorps(draft,date,members);
                    if(err==null)camp27=book.Corps.Last();
                }
                else err=remove?book.LeaveCorps(target,date,members):book.EnlistCorps(target,date,members);
                FinishCamp(err,"已"+(remove?"调离":"编入")+" "+members.Count+" 人。"+(skipped>0?"\n"+note:"")+"\n自选队保持原样。");
            },build?"":null);
        }
        private void RenameCamp()
        {
            var u=camp27;
            AskCamp("变更番号","当前番号  "+u.Name+"\n\n变更后保留全营成员与战史。","确认更名",()=>{
                if(!AllowedText(draft)){Info27("请去掉特殊标记和换行。");return;}
                string error=book.NameCorps(u,draft);
                FinishCamp(error,"现用番号  "+u.Name);
            },u.Name);
        }
        private void SelectCompany()
        {
            var list=book.CorpsMembers(camp27).Where(p=>p.Active).ToList();
            if(list.Count==0){Info27("本营暂无主队普通士兵。原自选队未变。");return;}
            AskCamp("设为战斗自选队",camp27.Name+"  "+list.Count+" 名主队士兵\n\n将替换现有的 "+TeamLabel+" 人。"+
                "\n主将、副将、同伴与驻军不会被调动。\n\n战斗中按 Ctrl + B 集合已出场者。\n伤员待康复、援军待上场后再集合。",
                "确认替换",()=>{
                foreach(var p in book.All)p.Squad=false;
                foreach(var p in list)p.Squad=true;
                batch=false;
                FinishCamp(null,camp27.Name+" 已选 "+list.Count+" 人。\n战斗中按 Ctrl + B 集合。");
            });
        }
        internal Func<IEnumerable<KeyValuePair<string,string>>> OfficerSource=CampaignOfficers;
        private static IEnumerable<KeyValuePair<string,string>> CampaignOfficers()
        {
            if(Campaign.Current==null || Clan.PlayerClan==null)yield break;
            var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach(var hero in new[]{Hero.MainHero}.Concat(Clan.PlayerClan.Companions))
            {
                if(hero==null || !hero.IsAlive || String.IsNullOrEmpty(hero.StringId))continue;
                string key=HeroBinding.Key(hero)??hero.StringId;
                if(!seen.Add(key))continue;
                string label=Intake.Text(hero.Name);
                if(label.Length>0)yield return new KeyValuePair<string,string>(key,label);
            }
        }
        private void OfficerMenu()
        {
            var u=camp27;
            Display27("将",u.Name+" · 将领任免",new List<string>{
                "主将  "+(u.ChiefName.Length==0?"待任":u.ChiefName)+
                "\n副将  "+(u.DeputyName.Length==0?"待任":u.DeputyName)+
                "\n\n选择职务后可任命或卸任将领。\n同一人只能在一营担任一项职务。"});
            Action27("任命主将",()=>ChooseOfficer(false));
            Action27("任命副将",()=>ChooseOfficer(true));
            Action27("返回营册",()=>CampPage(campTab));
            Info27("营中职务不改变实际领军权。");
        }
        private void ChooseOfficer(bool deputy)
        {
            selectingOfficer=true;deputy27=deputy;SetArchiveQuery("");FillArchive();
        }
        private void FillOfficers()
        {
            var u=camp27;string rank=deputy27?"副将":"主将",name=deputy27?u.DeputyName:u.ChiefName;
            ArchiveLabel="选任"+rank;ArchiveHint="搜主角或同伴";
            Display27("将",u.Name+" · 任命"+rank,new List<string>{
                "现任"+rank+"  "+(name.Length==0?"待任":name)+"\n\n在左侧选择主角或存活的家族同伴。\n"+
                "同一人只能在一营担任一项职务。\n\n此处登记的是营中职务。\n战场队长仍由战前部署决定。\n"+
                "只有登记为营内成员的军籍贡献战功。"});
            try
            {
                foreach(var pair in OfficerSource())
                {
                    string id=pair.Key,label=pair.Value;
                    if(!Contains(label,archiveQuery.Trim()))continue;
                    Row27(id,label,"选为"+rank,"将",id==(deputy27?u.DeputyId:u.ChiefId)?"现任":"",()=>ConfirmOfficer(id,label));
                }
            }
            catch(Exception ex){Debug.Print("[YiGuMuster] Officer list: "+ex);}
            if(name!="")Action27("卸任"+rank,()=>ConfirmOfficer("",""));
            Action27("返回营册",RestoreCamp27);
            Info27("任命不改变武将实际所在部队。\n若已在另一营任职，请先卸任。");
        }
        private void ConfirmOfficer(string id,string label)
        {
            string action=(id.Length==0?"卸任":"任命")+(deputy27?"副将":"主将");
            string prior=deputy27?camp27.DeputyName:camp27.ChiefName;
            AskCamp(action,camp27.Name+"\n\n原任  "+(prior.Length==0?"待任":prior)+"\n新任  "+(id.Length==0?"待任":label),
                "确认"+action,()=>FinishCamp(book.OfficerCorps(camp27,deputy27,id,label),"已更新营内职务。"));
        }
    }
}
