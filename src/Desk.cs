using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.Library;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        const string DefaultTip="";
        private bool batch;
        private int detail,detailPage;
        private string buffer="";
        private readonly List<string> pages=new List<string>();
        private readonly List<RosterChoiceVM> years=new List<RosterChoiceVM>();
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Annual {get;private set;}
        [DataSourceProperty] public bool ShowCard {get{return detail==0 && HaveCard;}}
        [DataSourceProperty] public bool Blank {get{return detail==0 && !HaveCard;}}
        [DataSourceProperty] public bool Panel {get{return detail!=0;}}
        [DataSourceProperty] public bool Editing {get{return detail==3 || detail==4 || detail==7;}}
        [DataSourceProperty] public bool Stats {get{return detail==5;}}
        [DataSourceProperty] public bool Brief {get{return detail==1 && currentReport!=null;}}
        [DataSourceProperty] public bool Confirmable {get{return (MarchSheet && detail!=31) || Editing || detail==6 || detail==12 || detail==13 || (RecallSheet && quote.Any(x=>x.Ready));}}
        [DataSourceProperty] public bool Paging {get{return Panel && !MarchSheet && !RecallSheet && !Confirmable && pages.Count>1;}}
        [DataSourceProperty] public bool MorePages {get{return detailPage+1<pages.Count;}}
        [DataSourceProperty] public bool PriorPages {get{return detailPage>0;}}
        [DataSourceProperty] public string DetailTitle {get;private set;}
        [DataSourceProperty] public string DetailStamp {get;private set;}
        [DataSourceProperty] public string Body {get{return pages.Count>detailPage?FontText.Visible(pages[detailPage]):"";}}
        [DataSourceProperty] public string DetailPage {get{return PageText(detailPage,pages.Count);}}
        [DataSourceProperty] public string EditHint {get{return detail==7?"输入称号，留空恢复自动显示":detail==3?"输入新姓名":"填写备注，留空可删除";}}
        [DataSourceProperty] public string EditLabel {get{return detail==7?"新称号":detail==3?"新姓名":"所记之事";}}
        [DataSourceProperty] public float EditHeight {get{return detail==4?132f:68f;}}
        [DataSourceProperty] public string EditCount
        {
            get{return (buffer??"").Trim().Length+" / "+(detail==7?8:detail==3?6:80)+" 字";}
        }
        [DataSourceProperty] public string CommitLabel {get{return detail==32?"确认下令":detail==33?"撤销此令":detail==34?"确认整批撤令":RecallSheet?"确认下令":detail==12?"下达调令":detail==13?"撤销调令":detail==6?"确认清空":"保存修改";}}
        [DataSourceProperty] public string BackLabel {get{return KillPage?KillBack:detail==32?"重选部队":detail==34?"返回此令":MarchSheet?"返回名册":detail==13?"保留调令":detail==8 || detail==35 || FieldPage?"返回军报":detail==37?"同伴战历":detail==9?"全军统计":Confirmable?"取消":HaveCard?"查看军籍":"返回名册";}}
        [DataSourceProperty] public string EditText
        {
            get{return FontText.Visible(buffer);}
            set
            {
                value=value??"";
                if(value==buffer || value==EditText)return;
                buffer=value;
                OnPropertyChangedWithValue(EditText,"EditText");
                OnPropertyChangedWithValue(EditCount,"EditCount");
            }
        }
        [DataSourceProperty] public string FavoriteLabel {get{return ShowCard && Card.Person.Favorite?"已收藏":"收藏";}}
        [DataSourceProperty] public string SquadLabel {get{return ShowCard && Card.Person.Squad?"移出自选":"编入自选";}}
        [DataSourceProperty] public string AllLabel {get{return InBattle?"军报摘要":"看全部";}}
        [DataSourceProperty] public string BatchLabel {get{return RecallTools?(recallPicking?"退出多选":"逐人选择"):batch?"结束选兵":"批量选兵";}}
        [DataSourceProperty] public string TeamLabel {get{return "自选队 "+book.All.Count(p=>p.Squad && !p.Detached);}}
        [DataSourceProperty] public bool CanRename {get{return HaveCard && Card.Person.Exit!=Commission.Granted;}}
        [DataSourceProperty] public bool AllowName {get{return ShowCard && CanRename;}}
        [DataSourceProperty] public bool CanSelect {get{return !picking31 && !RecallTools && ShowCard && !Card.Person.Detached && (Card.Person.Squad || Card.Person.Active);}}
        [DataSourceProperty] public bool CanSelectAll
        {
            get{return RecallTools?ShowCard && visible!=null && visible.Any(p=>p.Stationed&&!p.Ordered&&!p.OnMarch&&!recallPicked.Contains(p)):batch && !InBattle && !Confirmable && visible!=null && visible.Any(p=>p.Active && !p.Squad);}
        }
        [DataSourceProperty] public string SelectAllLabel
        {
            get{return RecallTools?(recallPicked.Count>0 && !visible.Any(p=>p.Stationed&&!p.Ordered&&!p.OnMarch&&!recallPicked.Contains(p))?"已全选":"全选"):visible!=null && visible.Any(p=>p.Active) && !visible.Any(p=>p.Active && !p.Squad)?"已全选":"全选";}
        }
        [DataSourceProperty] public string BonusLabel {get{return "老兵加成  "+(book.VeteranBonus?"开":"关");}}
        [DataSourceProperty] public string AutoLabel {get{return "战后弹报  "+(book.MuteReports?"关":"开");}}
        [DataSourceProperty] public string Caption {get{return ColumnTabs?"分 队 名 册":AwayReports?"别 部 军 报":section==12?"本 营 将 士":section==11?"调 兵 军 令":InBattle?"战 后 军 报":section==8?"我 的 收 藏":section==9?"自 选 队":"士 兵 名 册";}}
        private static string PageText(int n,int count){return (n+1)+" / "+Math.Max(1,count);}
        internal static string Clip(string s,int size)
        {
            if(String.IsNullOrEmpty(s))return "";
            if(s.Length<=size)return FontText.Visible(s);
            int at=size-1;if(Char.IsHighSurrogate(s[at-1]))at--;
            return FontText.Visible(s.Substring(0,at))+"…";
        }
        private void Tip(string text){Footer=FontText.Visible(text);Notify("Footer");}
        private void UpdateTools()
        {
            Notify("CampaignTools42","ReportTools42");
            NotifyRecall();NotifyMarch();
            Notify("IsMarked","IsChosen","NoRecordAction","TeamTools","ShowTeamButton","BatchPicking","CanSelectAll","SelectAllLabel");
            Notify("ShowCard","Blank","FavoriteLabel","SquadLabel","BatchLabel","CanRename","AllowName","CanSelect","TeamLabel","BackLabel");
        }
        private void SetDetail(int kind)
        {
            RosterHint42.HideActive();
            ExecuteCloseSort();
            ExecuteJumpCancel();
            if(kind!=30){reviewedPosting=null;reviewedSite=null;}
            detail=kind;detailPage=0;
            Notify("CampaignTools42","ReportTools42");
            NotifyRecall();NotifyMarch();
            UpdateFolio();
            if(kind==0){pages.Clear();EditText="";}
            Notify("CanSelect","CanSelectAll","SelectAllLabel","AllowName","FavoriteLabel","SquadLabel","CanReturnFromReport","ReportBackLabel");
            Notify("OrderPanel","TextPanel","OriginLabel","CalledName","CalledNumber","CalledUnit","CalledState","ArrivalText","OrderHint");
            Notify("StandardHead43","BriefName43","BriefSize43","GradeAction43","Copper43","Cinnabar43","Ordinary43");
            Notify("ShowCard","Blank","Panel","Editing","Stats","Brief","Dossier","RegularPanel","Confirmable","EditHint","EditCount","EditLabel","EditHeight","CommitLabel",
                "BackLabel","DetailTitle","DetailStamp","Body","DetailPage","MorePages","PriorPages","Paging");
        }
        private void OpenDetail(int kind,string title,string stamp,IEnumerable<string> lines)
        {
            DetailTitle=FontText.Visible(title);DetailStamp=stamp;
            meritLeaves.Clear();pages.Clear();pages.AddRange(lines);
            SetDetail(kind);
        }
        internal bool DismissDetail()
        {
            if(BattleEdit43){ExecuteCancelName43();return true;}
            if(AtlasOpen43){if(Finder43)ExecuteFinder43();else ExecuteAtlasBack43();return true;}
            if(Desk50){ExecutePrior50();return true;}
            if(GeneralOpen42 && !PickOpen){ExecuteGeneralBack42();return true;}
            if(PickOrderOpen){ExecutePickSort();return true;}
            if(KitReady){ExecuteKitCancel();return true;}
            if(PickOpen){ExecutePickCancel();return true;}
            if(HallOpen){ExecuteHallBack();return true;} // includes the command desk
            if(JumpOpen){ExecuteJumpCancel();return true;}
            if(SortOpen){ExecuteCloseSort();return true;}
            if(ArchiveOpen){ExecuteArchiveBack();return true;}
            if(GraphOpen){ExecuteGraphBack();return true;}
            if(!Panel && picking31){ExecuteMarchPick();return true;}
            if(!Panel && recallPicking){ExecuteBatch();return true;}
            if(!Panel && batch){ExecuteBatch();return true;}
            if(InBattle && detail==1)
            {
                if(!CanReturnFromReport)return false;
                ExecuteReturnFromReport();return true;
            }
            if(InBattle && !Panel && currentReport!=null){ShowBrief();BattleListHint();return true;}
            if(!Panel && CanFriendBack){ExecuteFriendBack();return true;}
            if(!Panel)return false;
            ExecuteBack();return true;
        }
        public void ExecuteBack()
        {
            if(KillPage && ReturnFromKills())return;
            if(detail==32 && sending31!=null){ShowMarchDestinations(PlanMarch(sending31));return;}
            if(detail==34 && subject31!=null && subject31.OnMarch){ReadMarch(subject31,false);return;}
            if(detail==8 || detail==35 || FieldPage){ShowBrief();BattleListHint();return;}
            if(detail==37){SetDetail(0);ExecuteRecord();return;}
            if(detail==9){ExecuteStats();return;}
            if(!HaveCard && (Brief || detail==1)){SwitchSection(6);return;}
            SetDetail(0);
            Tip(GroupPosting?PostingHelp():DefaultTip);
        }
        public void ExecuteDetailPrev(){if(PriorPages){detailPage--;UpdatePage();}}
        public void ExecuteDetailNext(){if(MorePages){detailPage++;UpdatePage();}}
        private void UpdatePage()
        {
            if(Stats)AnnualRows();
            if(RecallSheet)ShowRoutes();
            if(MarchSheet)ShowMarchPage();
            UpdateFolio();
            Notify("Body","DetailPage","MorePages","PriorPages");
        }
        private void SwitchSection(int target,bool linkedReport=false)
        {
            if(!linkedReport)reportTrail.Clear();
            ResetMarchChoice();
            if(section==1 || target==1){ClearRecallSelection();batch=false;}
            bool changedMode=section>=8 || target>=8;
            if(target!=12)rosterCamp=null;
            section=target;grade55=0;reverse41=false;sort=section==5?1:0;scope=0;
            if(changedMode){search="";OnPropertyChangedWithValue("","SearchText");}
            if(InBattle||ColumnTabs)batch=false;
            foreach(var tab in SectionTabs)tab.Active=tab.Key==section.ToString();
            if(!InBattle){currentReport=null;rows.Clear();}
            Notify("Caption","BookTitle","AllLabel","SearchHint","BatchLabel");
            Filter();
            Tip(GroupPosting?PostingHelp():InBattle && visible.Count==0?BattleEmptyHint:DefaultTip);
        }
        public void ExecuteFavorites(){SwitchSection(8);}
        public void ExecuteTeam(){SwitchSection(9);}
        public void ExecuteBatch()
        {
            if(ShowReportSwitch)return;
            if(picking31){ResetMarchChoice();Redraw(false);}
            if(RecallTools)
            {
                if(Confirmable)return;
                if(recallPicking)ClearRecallSelection();else recallPicking=true;
                Redraw(false);
                Tip(recallPicking?"调回选兵":"已退出多选，原有调令不变。");return;
            }
            // Keep the current group and search. A report or the team itself
            // is a separate view, so start those two pickers from the party.
            if(!batch && (InBattle || section==9))SwitchSection(0);
            batch=!batch;SetDetail(0);Notify("BatchLabel");
            Tip(batch?"自选队点兵":"已保留自选名单");
        }
        private IEnumerable<Person> OrderByMetric(IEnumerable<Person> view)
        {
            Func<Person,long> metric;
            switch(sort)
            {
                case 1:metric=Score;break;
                case 2:metric=p=>p.Days(day);break;
                case 3:metric=p=>-(long)p.JoinedDay;break;
                case 4:metric=p=>p.CombatCount;break;
                case 5:metric=p=>p.Wounds;break;
                case 6:metric=p=>p.Peak;break;

                case 7:metric=p=>p.EliteTotal;break;
                case 8:metric=OfficerDefeats;break;
                case 9:metric=MeritValue51;break;
                default:metric=p=>p.No;break;
            }
            return reverse41?view.OrderBy(metric).ThenByDescending(p=>p.No):view.OrderByDescending(metric).ThenBy(p=>p.No);
        }
        private string Metric(Person p)
        {
            switch(sort)
            {
                case 2:case 3:return p.Days(day)+" 天";
                case 4:return "参战 "+p.CombatCount;
                case 5:return "负伤 "+p.Wounds;
                case 6:return "最高 "+p.Peak;

                case 7:return "高阶 "+p.EliteTotal;
                case 8:return "击败 "+OfficerDefeats(p)+" 次";
                case 9:return "军功 "+MeritValue51(p);
                default:return Score(p)+" 杀";
            }
        }
        private RosterChoiceVM SoldierRow(Person p)
        {
            WarRow r=null;
            if(InBattle)rows.TryGetValue(p.No,out r);
            string title=Clip(p.Name,6)+"   "+p.Number;
            string sub=r==null?(sort==3?p.Joined:p.Unit):r.Unit;
            string slayer=LastBlow.InReport(p,currentReport,r);
            if(slayer.Length>0)sub="殁于 "+slayer;
            var unit27=book.CorpsOf(p);
            if(r==null && unit27!=null && sort!=3)sub=unit27.Name+" · "+p.Unit;
            string state=r==null?StateOf(p):Outcome(r);
            if(RecallTools && p.Posting!=null && !p.Wounded && (ByPost && group!="" || GroupPosting && group==""))
                state="第"+p.Posting.Id+"批";
            if(r==null && p.Detached && p.Wounded)state="负伤·"+ColumnLabel(p);
            if(r==null && p.Ordered)state=OrderStatus(p);
            if(r==null && p.OnMarch)state=p.Marching.Wait.Length>0?"暂缓调遣":p.Marching.Due<=ReadHour()?"待交接":March.Span(p.Marching.Due-ReadHour())+"后调动";
            if(GroupPosting && group!="")
            {
                if(p.OnMarch)state="调遣中";
                else if(p.Wounded && !p.Ordered)state="负伤";
            }
            string count=r==null?Metric(p):r.TotalKills+" 杀";
            if(r!=null && scope==7)
            {

                count="高阶 "+r.Elites.Sum(e=>(long)e.TotalKills);
            }
            if(r!=null && r.Officers.Length>0)
            {
                if(scope==8)
                {
                    sub="击败 "+String.Join("、",r.Officers);
                    count="击败 "+r.Officers.Length+" 次";
                }
                else if(!r.Dead && !r.Wounded)state="击败 "+r.Officers[0]+(r.Officers.Length>1?"等":"");
            }
            return new RosterChoiceVM(p.Number,title,false,PickSoldier,Clip(sub,12),art.Portrait(p.Kind,p.No),
                p.Name.Substring(0,1),Clip(state,8),count,p){MarkedForRecall=picking31?(bool?)picks31.Contains(p):RecallTools?(bool?)recallPicked.Contains(p):null};
        }
        private void PickSoldier(RosterChoiceVM row)
        {
            ChoosePerson(row);
            if(picking31)Pick31(row.Person);
            else if(RecallTools && recallPicking)ToggleRecallPerson(row.Person);
            else if(batch)ExecuteSquad();
            else if(InBattle)Tip(DefaultTip);
        }
        private void Redraw(bool membership)
        {
            var person=HaveCard?Card.Person:null;
            int index=person==null?0:Math.Max(0,visible.IndexOf(person));
            if(!membership){ShowPeople(index%PageSize);return;}
            var report=currentReport;
            RefreshGroups(true);
            if(InBattle)
            {
                // Re-filtering can drop the edited soldier or even the whole battle.
                // Never open another person's card in place of the one just edited.
                if(currentReport==null || currentReport!=report || person==null)return;
                int at=visible.IndexOf(person);
                if(at<0)return;
                soldierPage=at/PageSize;
                ShowPeople(at%PageSize);
                return;
            }
            if(person==null || visible.Count==0)return;
            // Keep the same service record, or the nearest row after a removal.
            FocusListedMember(visible.Contains(person)?person:visible[Math.Min(index,visible.Count-1)]);
        }
        public void ExecuteFavorite()
        {
            if(!HaveCard)return;
            var p=Card.Person;p.Favorite=!p.Favorite;
            Redraw(section==8);Tip(p.Name+(p.Favorite?" 已加入收藏。":" 已取消收藏。"));
        }
        public void ExecuteSquad()
        {
            if(!CanSelect)return;
            var p=Card.Person;
            p.Squad=!p.Squad;
            Redraw(section==9);
            Tip(p.Name+(p.Squad?" 已编入":" 已移出")+"  ·  "+TeamLabel+" 人");
        }
        public void ExecutePageAdd()
        {
            if(!TeamTools || InBattle || Confirmable)return;
            AddToTeam(Soldiers.Select(row=>row.Person),"本页");
        }
        public void ExecuteSelectAll()
        {
            if(!CanSelectAll)return;
            if(RecallTools){MarkForRecall(visible);return;}
            // visible is already constrained by section, text search and group.
            // Soldiers contains only the currently displayed page.
            AddToTeam(visible,"全选");
        }
        private void AddToTeam(IEnumerable<Person> candidates,string scopeName)
        {
            int added=0,kept=0,skipped=0;
            foreach(var person in candidates)
            {
                if(!person.Active){skipped++;continue;}
                if(person.Squad){kept++;continue;}
                person.Squad=true;
                added++;
            }
            Redraw(false);
            Tip(scopeName+"新增 "+added+" 人  ·  已选 "+kept+" 人  ·  略过 "+skipped+" 人");
        }
        public void ExecuteClearTeam()
        {
            if(RecallTools){ExecuteClearCalls();return;}
            if(!book.All.Any(p=>p.Squad && !p.Detached)){Tip("自选队为空。");return;}
            OpenDetail(6,"清空自选名单","令",new[]{TeamLabel+" 人\n\n清空所有页面的编组标记。士兵仍留在原部队，军籍及战功保留。"});
        }
        public void ExecuteRename(){EditPerson(true);}
        public void ExecuteMemo(){EditPerson(false);}
        public void ExecuteTitle()
        {
            if(!ShowCard)return;
            var p=Card.Person;
            OpenDetail(7,"授予称号","封",new[]{p.Number+"    "+p.Name+"    "+Clip(p.Unit,11)+
                "\n当前称号    "+(p.DisplayTitle.Length==0?"无":p.DisplayTitle)+
                "\n\n最多 8 个字，可给多人授予同一称号。\n留空保存可恢复自动称号，已获荣誉保留。\n自定义称号不增加生命值。"});
            EditText=p.CustomTitle;
            Tip("");
        }
        private void EditPerson(bool rename)
        {
            if(!HaveCard || (rename && !CanRename))return;
            var p=Card.Person;
            OpenDetail(rename?3:4,rename?"修改姓名":"行伍备注","录",new[]{
                p.Number+"    "+p.Name+"    "+p.Unit+"\n\n"+(rename?
                    "输入 1 至 6 个字，不能与现有军籍重名。\n改名会记入个人履历，军籍号保持不变。":
                    "最多 80 个字，可在名册内搜索。\n所书之言，将随军籍留存。")});
            EditText=rename?p.Name:p.Memo;
            Tip("");
        }
        internal static bool AllowedText(string value)
        {
            return value.All(c=> !Char.IsControl(c) && !Char.IsSurrogate(c) &&
                Char.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.Format && "<>{}".IndexOf(c)<0);
        }
        public void ExecuteCommit()
        {
            if(MarchSheet){CommitMarch();return;}
            if(RecallSheet){CommitGroup();return;}
            if(detail==12 || detail==13){CommitRecall();return;}
            if(detail==6)
            {
                foreach(var person in book.All)person.Squad=false;
                batch=false;Redraw(section==9);Tip("自选名单已清空。");return;
            }
            if(!Editing || !HaveCard)return;
            var p=Card.Person;
            string s=buffer.Trim();
            if(!AllowedText(s)){Tip("请去掉特殊标记、换行或表情符号。");return;}
            if(detail==3)
            {
                if(!CanRename)return;
                if(s.Length==0 || s.Length>6 || !s.All(c=>Char.IsLetter(c)||c=='·') || !s.Any(Char.IsLetter))
                {Tip("姓名限 1 至 6 个汉字或字母，可使用间隔号。");return;}
                if(book.All.Any(x=>x!=p && String.Equals(x.Name,s,StringComparison.OrdinalIgnoreCase)))
                {Tip("名册中已有此姓名，请换一个。");return;}
                if(p.Name!=s)
                {
                    string old=p.Name;
                    p.Name=s;book.Names.Add(s);
                    if(!book.All.Any(x=>x.Name==old))book.Names.Remove(old);
                    p.Note(date,"更名 · "+old+" → "+s);
                }
            }
            else if(detail==7)
            {
                if(s.Length>8){Tip("称号最多 8 个字，请缩短后保存。");return;}
                if(s.Length>0 && book.StandardTitle50(s)){Tip("此号用于部曲，请另取个人称号。");return;}
                if(p.CustomTitle!=s)
                {
                    p.Note(date,s.Length==0?"撤号 · "+p.CustomTitle:"赐号 · "+s);
                    p.CustomTitle=s;
                }
            }
            else
            {
                if(s.Length>80){Tip("备注超出 80 字，请缩短后保存。");return;}
                p.Memo=s;
            }
            Redraw(search.Trim().Length>0);Tip("军籍 "+p.Number+" 已修改，下次保存战役时写入存档。");
        }
        public void ExecuteBonus(){book.VeteranBonus=!book.VeteranBonus;Notify("BonusLabel");Tip("已设置老兵加成，将在下一场亲自进场的战斗生效。");}
        public void ExecuteAuto(){book.MuteReports=!book.MuteReports;Notify("AutoLabel");Tip("自动军报"+(book.MuteReports?"已关闭，仍可手动打开。":"已开启。"));}
    }
}
