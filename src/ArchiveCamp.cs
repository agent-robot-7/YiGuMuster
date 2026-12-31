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
            var current=book.CorpsOf(subject27);
            if(u==null)
            {
                Display27("营","部曲 · 建营",new List<string>{
                    (book.Corps.Count>0?"没有匹配的部曲。清空搜索可看全部。":"尚未立营。")+
                    "\n\n点「新建部曲」，选定开营将士。\n核对名单，填好番号，再确认建营。\n一人也可开营，日后可随时补员。"+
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
                Action27("军职任免",OpenCampDuty);
                Action27("补入本营",()=>PickCamp41(u,false));
                Action27("调离本营",()=>PickCamp41(u,true));
                if(current!=null && current!=u)Action27("前往所属营",()=>BeginArchive(3,subject27));
                Action27("变更番号",RenameCamp);
            }
            Action27("新建部曲",NewCamp);
            Info27((current!=null && current!=u?Clip(subject27.Name,6)+" 所属 "+current.Name+"\n":"")+
                "先选操作，再勾选将士。\n已有营籍者须先调离。\n可搜「自选队」选兵。");
        }
        private void NewCamp(){PickCamp41(null,false);}
        private void PickCamp41(CorpsUnit target,bool remove)
        {
            if(PickOpen || !AtCamp || !CanBrowseArchive || (target!=null && target!=camp27))return;
            string action=target==null?"新建部曲":(remove?"调离":"调入")+target.Name;
            // Match JoinCorps and LeaveCorps. Keep the eligibility list independent
            // of the card under the archive and of the combat detachment.
            var officers=new HashSet<string>(book.Corps.Where(c=>remove?c==target:c!=target)
                .SelectMany(c=>new[]{c.ChiefId,c.DeputyId}).Where(id=>!String.IsNullOrEmpty(id)));
            var pool=remove?book.CorpsMembers(target):book.All.Where(book.AvailableForCorps).ToList();
            var available=pool.Where(p=>p.Exit!=Commission.Granted || !officers.Contains(p.HeroId)).ToList();
            if(available.Count==0)
            {
                Info27(pool.Count>0?"人选仍任主将或副将。\n请先到「军职任免」卸任。":
                    remove?"本营暂无可调离的成员。":"暂无可入营的将士。\n已有营籍者须先从原营调离。");
                return;
            }
            PickMany41(action,available,people=>{
                if(!AtCamp || !CanBrowseArchive || (target!=null && target!=camp27) || people.Count==0)return;
                ReviewCamp41(action,target,remove,people);
            },"核对名单",p=>remove?target.Name+" · 调离后仍在原部队":target==null?"开营元老":"编入"+target.Name);
        }
        private void AskCamp(string caption,string body,string verb,Action commit,string input=null)
        {
            AskCamp(caption,new List<string>{body},verb,commit,input);
        }
        private void AskCamp(string caption,List<string> pages,string verb,Action commit,string input)
        {
            pending27=commit;Drafting=input!=null;
            ArchiveDraft=input??"";
            Display27("令",caption,pages);
            Action27(verb,()=>{if(pending27==commit)commit();});
            Action27("取消",()=>{if(pending27==commit)RestoreCamp27();});
            Info27(Drafting?"营名限 1 至 8 字。\n确认前不改动军籍。":"确认后生效，取消可返回营册。");
        }
        private void RestoreCamp27()
        {
            pending27=null;Drafting=false;ArchiveDraft="";
            FillArchive();
        }
        private void FinishCamp(string error,string message)
        {
            if(error!=null){Info27(error);return;}
            refreshRoster=true;SetArchiveQuery("");campTab=0;RestoreCamp27();Info27(message);
        }
        private void ReviewCamp41(string action,CorpsUnit target,bool remove,List<Person> people)
        {
            bool build=target==null;
            var members=people.Distinct().ToList();
            var pages=new List<string>();
            for(int i=0;i<members.Count;i+=PageSize)
            {
                var rows=members.GetRange(i,Math.Min(PageSize,members.Count-i));
                pages.Add(action+"  "+members.Count+" 人\n"+
                    (remove?"调离后卸去本营军职，仍在原部队。":"个人履历保留，营中战绩从入营算起。")+"\n\n"+
                    String.Join("\n",rows.Select(p=>p.Number+"    "+Clip(p.Name,6)+"    "+Clip(p.Unit,10)+"    "+Clip(StateOf(p),8))));
            }
            AskCamp(action,pages,build?"确认建营":remove?"确认调离":"确认调入",()=>{
                if(members.Any(p=>remove?book.CorpsOf(p)!=target:!book.AvailableForCorps(p)))
                {Info27("军籍已有变动，请取消后重新选人。");return;}
                string err;
                if(build)
                {
                    if(!AllowedText(draft)){Info27("请去掉特殊标记和换行。");return;}
                    err=book.CreateCorps(draft,date,members);
                    if(err==null)camp27=book.Corps.Last();
                }
                else err=remove?book.LeaveCorps(target,date,members):book.EnlistCorps(target,date,members);
                FinishCamp(err,"已"+(remove?"调离":"编入")+" "+members.Count+" 人。\n自选队保持原样。");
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
    }
}
