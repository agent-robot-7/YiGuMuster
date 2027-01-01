using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // A commander's record is independent of where his men serve today.
        // Keep old battle totals even when there was no individual return.
        private sealed class DutyBattle51
        {
            internal int Index;
            internal WarReport Report;
            internal ReportHeading Heading;
            internal After50 Command;
            internal WarRow Captain;
            internal WarRow[] Men;
            internal bool Complete {get{return Men.Length==Command.Men;}}
            internal string Place
            {
                get
                {
                    string place=WarReport.Place43(Heading.Site);
                    return place==""?Heading.Action:place;
                }
            }
            internal string Title {get{return Report.Name43!=""?Report.Name43:Place;}}
            internal string Enemy {get{return Heading.Foe==""?"敌军未详":Heading.Foe;}}
            internal int Wounds {get{return Men.Count(x=>x.Wounded && !x.Dead);}}
            internal string Roll
            {
                get{return Complete?"所部 "+Men.Length+" 人    阵亡 "+Command.Loss+"    负伤 "+Wounds:
                    "所部 "+Command.Men+" 人    阵亡 "+Command.Loss+"    未留姓名";}
            }
            internal bool Storm {get{return Heading.Action.Contains("攻城");}}
            internal bool Defend {get{return Heading.Action.Contains("守城");}}
            internal bool Siege {get{return Storm || Defend || Heading.Action.Contains("城池攻防");}}
        }
        private DutyBattle51 DutyBattleAt51(Leader50 l,int i)
        {
            if(i<0 || i>=book.Reports.Count)return null;
            var report=book.Reports[i];var command=report.Commanders50.FirstOrDefault(x=>x.Id==l.Id);
            if(command==null)return null;
            var ids=new HashSet<int>(book.Served51(l,i));
            var d=new DutyBattle51{Report=report,Index=i,Command=command,Heading=new ReportHeading(report)};
            d.Captain=report.Rows.FirstOrDefault(x=>x.No==l.No && Book.Actual50(x));
            d.Men=ids.Count==0?new WarRow[0]:report.Rows.Where(x=>x.No>0 && x.No<=book.All.Count &&
                x.No!=l.No && ids.Contains(x.No) && Book.Actual50(x)).ToArray();
            return d;
        }
        private List<DutyBattle51> DutyBattles51(Leader50 l)
        {
            var list=new List<DutyBattle51>();
            for(int i=book.Reports.Count-1;i>=0;--i)
            {
                var d=DutyBattleAt51(l,i);
                if(d!=null)list.Add(d);
            }
            return list;
        }
        private static string DutyWhere51(Person p)
        {
            if(Book.IsMartyr(p))return "已阵亡";
            if(p.Exit==Commission.Granted)return "已册封 · "+p.CompanionStatus;
            if(!Book.Regular40(p))return p.State;
            var site=p.Active?"主队":p.Detached?Clip(p.ColumnName,10):Clip(p.PostName,9)+"驻军";
            return site+(p.Wounded?"养伤":p.Active?"在列":"")+(p.Ordered || p.OnMarch?" · 已领调令":"");
        }
        private void DutySide51(Leader50 l,string title,string section,string summary)
        {
            var p=l.No>0?book.All[l.No-1]:null;
            string name=book.OfficerName50(l);
            var current=CurrentJob50(l);
            string rank=current.HasValue?current.Value.Key.Name+" · "+Book.Job50(current.Value.Value):
                l.Death>=0?"故将 · "+Book.Job50(l.LastPost):"历任将校";
            Flank50(title,name,rank,section,LeaderImage50(l,p,""),Initial41(name));
            Explanation50="领兵 "+l.Led+" 战    旧部 "+l.Followers.Count+" 人";
            Aside50=summary;
        }
        internal void OpenDutyBook51(Leader50 l,bool senior)
        {
            if(l==null || book.Lock40 || PickOpen)return;
            int branch=senior?l.Command51:l.Field51;
            if(branch<0 || branch>2){Tip("请先选定专精。");return;}
            if(senior && branch==2){HeirPage51(l);return;}
            int kind=senior?branch+3:branch;
            var battles=kind==4?null:DutyBattles51(l);
            Push50(()=>{
                if((senior?l.Command51:l.Field51)!=branch)
                {Head50="专精已变";EmptyHint50="请返回领兵录重新查看。";return;}
                switch(kind)
                {
                    case 0: Medical51(l,battles);break;
                    case 1: Intelligence51(l,battles);break;
                    case 2: SiegeList51(l,battles);break;
                    case 3: Tactics51(l,battles);break;
                    case 4: Supply51(l);break;
                }
            });
        }
        private void Whereabouts51(Leader50 l,bool awayOnly=false)
        {
            var people=l.Followers.Values.Where(x=>x.No>0 && x.No<=book.All.Count)
                .OrderByDescending(x=>x.Shared).ThenBy(x=>x.No).Select(x=>book.All[x.No-1]).ToList();
            var away=people.Where(CanReturn51).ToList();
            Head50=awayOnly?"可召旧部  ·  "+away.Count+" 人":"旧部去向  ·  "+people.Count+" 人";
            Subhead50="主队 "+people.Count(x=>x.Active)+"    驻军 "+people.Count(x=>x.Stationed)+
                "    分队 "+people.Count(x=>x.Detached)+"    册封 "+people.Count(x=>x.Exit==Commission.Granted)+
                "    阵亡 "+people.Count(Book.IsMartyr);
            foreach(var p in awayOnly?away:people)
            {
                var bond=l.Followers[p.No];
                Entry50(p.Name,p.Number+"    "+Clip(p.Unit,10)+"    同阵 "+bond.Shared+" 战",
                    DutyWhere51(p)+(bond.Avenged?" · 已雪恨":""),"军籍",()=>OpenCard50(p),p);
            }
            EmptyHint50=awayOnly?"在外旧部尚无可调遣者。":"尚无同阵的旧部记录。";
            Foot50="点姓名查看现今军籍。同阵场数随履历保留，不随调任清零。";
            if(away.Count!=0)Actions50("召集旧部",()=>Gather51(l));
        }
        // Only a unique, literal battle note followed by an explicit recovery
        // can establish the date. A healthy roster flag by itself never can.
        private static string HealingDate51(Person p,WarReport r)
        {
            if(String.IsNullOrEmpty(r.Date) || String.IsNullOrEmpty(r.Title))return "";
            string battle=r.Date+" · 参战 · "+r.Title;
            int index=-1;
            for(int i=0;i<p.History.Count;i++)
            {
                string line=p.History[i];
                if(line!=battle && !line.StartsWith(battle+" · ",StringComparison.Ordinal))continue;
                if(index>=0)return "";
                index=i;
            }
            if(index<0)return "";
            for(int i=index+1;i<p.History.Count;i++)
            {
                string line=p.History[i];
                int split=line.IndexOf(" · ",StringComparison.Ordinal);
                if(split<=0)continue;
                string what=line.Substring(split+3);
                if(what=="伤愈归列")return line.Substring(0,split);
                if(what.StartsWith("参战 · ",StringComparison.Ordinal) || what.Contains("阵亡") ||
                    what.Contains("调离") || what.Contains("调遣") || what.Contains("晋升") ||
                    what.Contains("驻防") || what.Contains("分队") || what.Contains("离队") ||
                    what.Contains("被俘") || what.Contains("册封"))break;
            }
            return "";
        }
        private void Medical51(Leader50 l,List<DutyBattle51> battles)
        {
            var injuries=battles.Where(d=>d.Wounds>0).ToList();
            var last=injuries.SelectMany(d=>d.Men.Where(s=>s.Wounded && !s.Dead)
                .Select(s=>new{Battle=d,Person=book.All[s.No-1]})).GroupBy(x=>x.Person).Select(x=>x.First()).ToList();
            int ready=last.Count(x=>x.Person.Active && !x.Person.Wounded);
            int hurt=last.Count(x=>x.Person.Wounded && Book.Regular40(x.Person));
            DutySide51(l,"伤兵簿","医术  ·  随军伤簿","负伤 "+last.Count+" 人    共 "+injuries.Sum(x=>x.Wounds)+" 人次\n主队在列 "+ready+" 人    仍在养伤 "+hurt+" 人");
            int tab=Tabs50("历战伤簿","仍在养伤","主队归列","旧部去向");
            if(tab==3){Whereabouts51(l);return;}
            if(tab==0)
            {
                Head50="麾下负伤  ·  "+injuries.Count+" 场";
                Subhead50="按当时领兵名册记伤，点战场查伤员姓名与今日去向。";
                foreach(var d in injuries)
                {
                    var men=d.Men.Where(x=>x.Wounded && !x.Dead).Select(x=>book.All[x.No-1]).ToList();
                    Entry50(Clip(d.Title,9),d.Report.Date+"    "+d.Heading.Action,
                        "负伤 "+men.Count+" 人    今在主队归列 "+men.Count(p=>p.Active && !p.Wounded)+" 人",
                        "伤员簿",()=>DutyReview51(l,d,0),mark:"伤");
                }
                EmptyHint50="尚无可核实的部属负伤记录。";
                Foot50="仅录随战名单中明确负伤的军士。旧报无逐人名录时，不补写伤员。";
                return;
            }
            Head50=tab==1?"仍在养伤  ·  "+hurt+" 人":"伤后归列  ·  "+ready+" 人";
            Subhead50="每人只列随本将负伤的最近一战，伤情以今日军籍为准。";
            foreach(var x in last)
            {
                var p=x.Person;var d=x.Battle;
                if(tab==1?!(p.Wounded && Book.Regular40(p)):!p.Active || p.Wounded)continue;
                var date=tab==1?"":HealingDate51(p,d.Report);
                Entry50(p.Name,d.Report.Date+"   "+d.Heading.ShortFight,date==""?
                    p.Number+"    "+DutyWhere51(p):date+"    伤愈归列","军籍",()=>OpenCard50(p),p);
            }
            Foot50="只在军籍确有伤愈日期时写明归期。";
            EmptyHint50=tab==1?"当前没有仍在养伤的在役伤员。":"暂未见伤员在主队归列。";
        }
        private void Intelligence51(Leader50 l,List<DutyBattle51> battles)
        {
            // A missing hero key must not merge two similarly named opponents.
            var tracked=battles.Where(d=>d.Heading.Id!="").GroupBy(d=>d.Heading.Id).ToList();
            var repeat=tracked.Where(g=>g.Count()>1).ToList();
            var enemies=book.Leaders50.Values.Where(x=>x.Death>=0 && x.Death<book.Reports.Count &&
                x.KillerId!="" && (x.Followers.ContainsKey(l.No) || l.Followers.ContainsKey(x.No)))
                .OrderByDescending(x=>x.Death).ToList();
            DutySide51(l,"敌情簿","侦察  ·  敌军往来","再遇敌将 "+repeat.Count+" 人\n故将宿怨 "+enemies.Count+" 桩");
            int tab=Tabs50("交锋","再遇","宿敌","旧部去向");
            if(tab==3){Whereabouts51(l);return;}
            if(tab==2)
            {
                Head50="故将宿怨";Subhead50="记历任长官与旧部中有明确致命敌将的殉职将校。";
                foreach(var lost in enemies)
                {
                    var officer=lost.No>0?book.All[lost.No-1]:null;
                    string by=lost.Killer.StartsWith("武将 ",StringComparison.Ordinal)?lost.Killer.Substring(3):lost.Killer;
                    var battle=book.Reports[lost.Death];
                    Entry50(by==""?"敌将":Clip(by,9),book.OfficerName50(lost)+"殉职    "+new ReportHeading(battle).ShortFight,
                        battle.Date+"   "+(lost.Followers.Values.Any(x=>x.Avenged)?"旧部已雪恨":"尚未雪恨"),
                        "身后事",()=>OfficerPage50(lost,officer,4),mark:"仇");
                }
                EmptyHint50="尚无可核实的宿敌。";Foot50="只认武将身份。击败同名之人不记雪恨。";
                return;
            }
            Head50=tab==0?"历次交锋":"再遇之敌";
            Subhead50=tab==0?"最近一战在前。敌军人数按开战时军报所载。":"点敌将回看历次交手，查当时同行的军士。";
            if(tab==0)
            {
                foreach(var d in battles)Contact51(l,d);
            }
            else foreach(var group in repeat)
            {
                var last=group.First();
                Entry50(Clip(last.Enemy,9),"交手 "+group.Count()+" 战    我军胜 "+group.Count(x=>Book.Victory50(x.Heading))+" 战",
                    "上次 · "+last.Heading.ShortFight,"查往战",()=>Push50(()=>{
                        DutySide51(l,"敌情簿","对阵 "+last.Enemy,"交手 "+group.Count()+" 战");
                        Tabs50("历次交锋");Head50="对阵 "+Clip(last.Enemy,14);
                        Subhead50="初遇于"+group.Last().Heading.ShortFight+"，最近交手在"+last.Heading.ShortFight+"。";
                        foreach(var d in group)Contact51(l,d);
                        Foot50="点一战可查当时部属。";
                    }),mark:last.Heading.Mark,image:marshals.Portrait(last.Heading.Id,""));
            }
            Foot50="军报未记敌将身份时，保留单场交锋，不因同名归并战果。";
            EmptyHint50=tab==1?"暂未再次遇到同一名敌将。":"尚未留有领军交锋的记录。";
        }
        private void Contact51(Leader50 l,DutyBattle51 d)
        {
            string enemy=d.Report.Field!=null && d.Report.Field.Enemy>=0?"    敌军 "+d.Report.Field.Enemy+" 人":"";
            Entry50(Clip(d.Enemy,9),d.Report.Date+"   "+d.Heading.ShortFight,
                d.Heading.Result+enemy+"    部属斩敌 "+d.Command.Kills,"战况",()=>DutyReview51(l,d,1),
                mark:d.Heading.Mark,image:d.Heading.Id==""?"":marshals.Portrait(d.Heading.Id,""));
        }
        private void SiegeList51(Leader50 l,List<DutyBattle51> battles)
        {
            var sieges=battles.Where(x=>x.Siege).ToList();
            DutySide51(l,"城战簿","工程  ·  城池攻守","攻城 "+sieges.Count(x=>x.Storm)+" 战    守城 "+sieges.Count(x=>x.Defend)+" 战\n所部斩敌 "+sieges.Sum(x=>x.Command.Kills)+" 人");
            int tab=Tabs50("城池攻守","攻城","守城","旧部去向");
            if(tab==3){Whereabouts51(l);return;}
            Head50="城下旧事";Subhead50="点城名查看当年的部属和今日去向。";
            foreach(var d in sieges.Where(x=>tab==0 || (tab==1?x.Storm:x.Defend)))
            {
                var survived=d.Men.Count(x=>Book.CorpsEligible(book.All[x.No-1]));
                Entry50(Clip(d.Place,9),d.Report.Date+"    "+d.Heading.Action+"   "+d.Heading.Result,
                    "所部 "+d.Command.Men+" 人    "+(d.Complete?"今仍在役 "+survived+" 人":"旧报未留姓名"),
                    "查战况",()=>DutyReview51(l,d,2),mark:d.Storm?"攻":d.Defend?"守":"城");
            }
            EmptyHint50="尚无此类城战记载。";Foot50="兵种与战果依当日军报。城外野战、突围与驰援不并入攻守城。";
        }
        private void Tactics51(Leader50 l,List<DutyBattle51> battles)
        {
            var example=battles.FirstOrDefault(x=>x.Index==l.Case51);
            DutySide51(l,"战例与阵法","战术  ·  故阵重列",example==null?"尚未选定战例":"本部战例    "+Clip(example.Title,9)+"\n"+Clip(example.Heading.ShortFight,15));
            int tab=Tabs50("亲历战役","所选战例","旧部去向");
            if(tab==2){Whereabouts51(l);return;}
            Head50=tab==0?"亲历战役  ·  "+battles.Count+" 场":"所选战例";
            Subhead50="选一场领兵旧战，可将尚在主队的原班人马编为自选队。";
            foreach(var d in battles.Where(x=>tab==0 || x==example).OrderByDescending(x=>x==example))
            {
                bool selected=example==d;
                Entry50(Clip(d.Title,9),d.Report.Date+"    "+d.Heading.Action+"   "+d.Heading.Result,d.Roll,
                    selected?"已选战例":"看战例",()=>DutyReview51(l,d,3),mark:selected?"定":"战");
                if(selected){entries50.Last().Pennant50=true;entries50.Last().Hanging50=true;}
            }
            EmptyHint50=tab==0?"尚未留下领兵战报。":"先在「亲历战役」选择一场，再点「定为战例」。";
            Foot50="沿用当时的人员名单。自选队在战斗中按 Ctrl + B 集合已出场者。";
            if(example!=null)TacticsActions51(l,example);
        }
        private void DutyReview51(Leader50 l,DutyBattle51 d,int kind)
        {
            Push50(()=>{
                bool medical=kind==0,model=kind==3;
                bool selected=model && l.Case51==d.Index;
                BattleFlank50=true;
                Flank50(Career51.Charges[kind],d.Title,d.Heading.ShortFight,d.Report.Date,"","令");
                Explanation50=d.Heading.Result;
                Aside50="领军 "+book.OfficerName50(l)+"    所部 "+d.Command.Men+" 人\n斩敌 "+d.Command.Kills+" 人    阵亡 "+d.Command.Loss+" 人";
                int tab=medical?Tabs50("当场负伤","全体部属"):Tabs50("同阵将士","今在主队","当场阵亡");
                var rows=d.Men.AsEnumerable();
                if(medical && tab==0)rows=rows.Where(x=>x.Wounded && !x.Dead);
                if(model && d.Complete && d.Captain!=null)rows=new[]{d.Captain}.Concat(rows);
                if(!medical && tab==1)rows=rows.Where(x=>book.All[x.No-1].Active);
                if(!medical && tab==2)rows=rows.Where(x=>x.Dead);
                var list=rows.ToList();
                Head50=(medical && tab==0?"当场负伤":!medical && tab==1?"今在主队":!medical && tab==2?"当场阵亡":"当日将士")+
                    (d.Complete?"  ·  "+list.Count+" 人":"");
                Subhead50="对阵 "+Clip(d.Enemy,10)+"    "+d.Roll;
                foreach(var row in list)
                {
                    var p=book.All[row.No-1];
                    string status=row==d.Captain?"领军":row.Dead?"殉阵":row.Wounded?"负伤":row.Officers.Length>0?"破将":"参战";
                    string recovered=medical && row.Wounded?HealingDate51(p,d.Report):"";
                    string past=Clip(row.Unit,10)+"   "+status+"   斩敌 "+row.TotalKills;
                    Entry50(p.Name,past,(recovered==""?p.Number:recovered+"归列")+"    今 · "+DutyWhere51(p),"军籍",()=>OpenCard50(p),p);
                }
                EmptyHint50=d.Complete?"本栏没有军士。":"旧报未留逐人名册，可查原军报。";
                Foot50=model?"阵容含当日领军者。只编入仍在主队的普通军士，伤员待康复后集合。":
                    "上行记当日兵种与战功，下行记今日去向。点将士姓名查看军籍。";
                if(selected)TacticsActions51(l,d);
                else if(model)Actions50("定为战例",()=>SetExample51(l,d),"查军报",()=>ReadFights50(d.Report));
                else Actions50("查军报",()=>ReadFights50(d.Report));
            });
        }
        private void SetExample51(Leader50 l,DutyBattle51 d)
        {
            if(l.Command51!=0 || book.Lock40 || d.Index>=book.Reports.Count || book.Reports[d.Index]!=d.Report ||
                !d.Report.Commanders50.Any(x=>x.Id==l.Id)){Build50("战报有变，请重新核对。");return;}
            l.Case51=d.Index;
            Build50("已定为战例，现有自选队不变。");
        }
        private Person[] OriginalTeam51(DutyBattle51 d)
        {
            if(d==null || !d.Complete || d.Captain==null)return new Person[0];
            return new[]{d.Captain}.Concat(d.Men).Select(x=>book.All[x.No-1]).Where(p=>p.Active).Distinct().ToArray();
        }
        private void TacticsActions51(Leader50 l,DutyBattle51 d)
        {
            var party=OriginalTeam51(d);
            var old=book.All.Where(p=>p.Squad).ToArray();
            int away=d.Men.Count(x=>CanReturn51(book.All[x.No-1]));
            Foot50=!d.Complete?"旧报未留逐人名单，可查军报，不据此重编。":
                "主队可编 "+party.Length+" 人，含伤员 "+party.Count(p=>p.Wounded)+" 人。战斗中按 Ctrl + B 集合。";
            Action confirm=()=>Question50("沿用阵容",
                "以"+Clip(d.Title,9)+"原部 "+party.Length+" 人替换自选队 "+old.Length+" 人。\n只改自选标记，不调动驻军或分队。",s=>{
                var latest=DutyBattleAt51(l,d.Index);
                if(l.Command51!=0 || l.Case51!=d.Index || latest==null || latest.Report!=d.Report ||
                    !party.SequenceEqual(OriginalTeam51(latest)) || !old.SequenceEqual(book.All.Where(x=>x.Squad)))
                {Build50("名单已变，原自选队保留。");return;}
                foreach(var p in old)p.Squad=false;
                foreach(var p in party)p.Squad=true;
                batch=false;
                if(HallOpen)hallDirty=true;
                else Redraw(section==9);
                Notify("TeamLabel","SquadLabel","BatchLabel","CanSelectAll");
                Build50("已编 "+party.Length+" 人，战斗中按 Ctrl + B 集合。");
            });
            Actions50("沿用阵容",party.Length==0?null:confirm,
                "重聚旧部",away>0 && d.Complete?(Action)(()=>Reunion51(d.Report,l)):null,"查军报",()=>ReadFights50(d.Report));
        }
        private void Supply51(Leader50 l)
        {
            var job=CurrentJob50(l);
            int key=job.HasValue?job.Value.Value:-1;
            var u=job.HasValue?job.Value.Key:null;
            bool whole=key==-2;
            Command40 board=null;
            bool current=u!=null && (whole || (key>=0 && key%4==3));
            if(current)book.Commands40.TryGetValue(u,out board);
            var people=!current?new List<Person>():whole?book.CorpsMembers(u).Where(Book.Regular40).ToList():
                board==null?new List<Person>():book.Group40(board,key).ToList();
            var missing=board==null?new List<int>():board.Posts.Where(x=>x.Value.Chief==0 &&
                (whole || Command40.Key(x.Key/4,3)==key) && book.Group40(board,x.Key).Any())
                .Select(x=>x.Key).OrderByDescending(x=>x%4).ThenBy(x=>x).ToList();
            int away=l.Followers.Values.Count(x=>CanReturn51(book.All[x.No-1]));
            int vacancy=!current?0:whole?board==null?0:board.Posts.Keys.Where(k=>k%4==0)
                .Sum(k=>5-book.Group40(board,k).Count()):Math.Max(0,100-people.Count);
            int pending=current?book.Pending40(u).Count:0;
            string scope=current?(whole?"全营":Command40.Label(key)):"往日旧部";
            DutySide51(l,"整补军籍","管理  ·  "+scope,current?"缺员 "+vacancy+" 人    空职 "+missing.Count+
                " 席\n在外可调旧部 "+away+" 人":"在外可调旧部 "+away+" 人");
            int tab=Tabs50("整补","空职","可调旧部","旧部去向");
            if(tab>=2){Whereabouts51(l,tab==2);return;}
            Head50=current?u.Name+" · "+scope+"    在籍 "+people.Count+" 人":"暂未领队";
            Subhead50=current?"主队 "+people.Count(x=>x.Active)+"    分队 "+people.Count(x=>x.Detached)+
                "    驻军 "+people.Count(x=>x.Stationed)+"    其中负伤 "+people.Count(x=>x.Wounded):"担任队率或副将时，可核对编制与空职。";
            EmptyHint50=current?"现有编制内没有空职。":"可从「旧部去向」查曾经同阵的将士。";
            Action direct=()=>SupplyDesk51(l,u,missing.FirstOrDefault());
            if(tab==0 && current)
            {
                Entry50("缺员 "+vacancy+" 人",whole?"依各已设伍的空位合计":"每队一百人，调离和阵亡留下缺额",
                    "全营待编 "+pending+" 人    "+(pending>0?"可先编入本营新人":"调遣旧部不会自动补缺"),
                    "查编制",()=>SupplyDesk51(l,u,whole?None41:key),mark:"编");
                Entry50("空职 "+missing.Count+" 席","屯长 "+missing.Count(x=>x%4==2)+"    什长 "+missing.Count(x=>x%4==1)+
                    "    伍长 "+missing.Count(x=>x%4==0)+(whole?"    队率 "+missing.Count(x=>x%4==3):""),
                    "只列已设而无人担任的军职",missing.Count>0?"查空职":"",missing.Count>0?(Action)(()=>{
                        leaf50.Tab=1;leaf50.Page=0;leaf50.Search="";Build50();
                    }):null,mark:"职");
                Entry50("在外旧部",away+" 人可调回主队，优先查同阵已久者","已有调令者暂不再请调",
                    "看去向",()=>Gather51(l),mark:"召");
                foreach(var group in people.Where(x=>x.Stationed || x.Detached).GroupBy(March.Origin)
                    .OrderByDescending(x=>x.Count()).ThenBy(x=>x.Key))
                {
                    var g=group;
                    Entry50(Clip(g.Key,9),scope+"在此 "+g.Count()+" 人    负伤 "+g.Count(x=>x.Wounded),
                        "其中旧部 "+g.Count(x=>l.Followers.ContainsKey(x.No))+" 人","军籍",()=>Push50(()=>{
                            DutySide51(l,"整补军籍",g.Key,scope+"在此 "+g.Count()+" 人");
                            Tabs50("在外军士");Head50=g.Key;Subhead50="依现任编制查阅，不另下调令。";
                            foreach(var p in g)Entry50(p.Name,p.Number+"   "+p.Unit,DutyWhere51(p),"军籍",()=>OpenCard50(p),p);
                        }),mark:"驻");
                }
            }
            if(tab==1)foreach(int k in missing)
            {
                var group=book.Group40(board,k).ToList();
                int post=k;
                Entry50(Book.Job50(k),"本部 "+group.Count+" 人    其中负伤 "+group.Count(x=>x.Wounded)+" 人",
                    "主队 "+group.Count(x=>x.Active)+"    分队 "+group.Count(x=>x.Detached)+"    驻军 "+group.Count(x=>x.Stationed),
                    "点将",()=>SupplyDesk51(l,u,post),mark:"缺");
            }
            Foot50="调回只变更驻地。点将须由主公亲自核定。";
            Actions50("补任空职",missing.Count>0?direct:null,"召集旧部",away>0?(Action)(()=>Gather51(l)):null);
        }
        private void SupplyDesk51(Leader50 l,CorpsUnit u,int key)
        {
            var current=CurrentJob50(l);
            if(book.Lock40 || !current.HasValue || current.Value.Key!=u || l.Command51!=1)
            {Build50("任职已变，请重新查看。");return;}
            CloseRoll50();
            if(!DutyDesk || camp41!=u)
            {
                if(GeneralOpen42)ExecuteGeneralBack42();
                if(ArchiveOpen)CloseArchive27();
                if(HallOpen)Leave40();
                var p=l.No>0?book.All[l.No-1]:null;
                if(!StartHall41(p))return;
                OpenDuty41(u,p,false);
            }
            if(!DutyDesk)return;
            level41=-1;query41="";empty41=false;key41=key;right41=0;
            ReadCamp41();RefreshDuty41(true);
        }
    }
}
