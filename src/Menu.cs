using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace YiGuMuster
{
    internal sealed class Menu
    {
        private const int PageSize=60;
        private readonly Book book;
        private readonly int day;
        private readonly string date,owner;
        private bool closed;
        private Action pending;
        internal bool Pending { get { return !closed && pending!=null; } }
        internal Menu(Book b,int day,string date,string owner)
        {
            book=b;this.day=day;this.date=date;this.owner=owner;
        }
        internal void Close() { closed=true;pending=null; }
        internal void Step() { var todo=pending; pending=null; if(!closed && todo!=null) todo(); }
        private void Queue(Action a) { if(!closed) pending=a; }

        private static InquiryElement Row(object id,string title,string hint="",bool enabled=true)
        {
            return new InquiryElement(id,title,null,enabled,hint);
        }
        private static bool Injured(Person p) { return (p.Active || p.Stationed || p.Career!=null) && p.Wounded; }
        private static bool Away(Person p) { return !p.Active && !p.Stationed && p.State!="阵亡" && p.Exit!=Commission.Granted; }
        private static string City(Person p)
        {
            if(!String.IsNullOrWhiteSpace(p.PostName)) return p.PostName;
            return String.IsNullOrWhiteSpace(p.Post)?"驻地未记":p.Post;
        }
        private static string Status(Person p)
        {
            return p.Stationed?City(p)+"驻军"+(p.Wounded?" · 负伤":""):RosterVM.StateOf(p);
        }
        private static long Total(Person p) { return (long)p.Kills+p.EstimatedKills; }
        private static string Record(Person p)
        {
            return "击杀 "+Total(p)+"　确认 "+p.Kills+"　估算 "+p.EstimatedKills;
        }
        private void Pick(string title,string caption,List<InquiryElement> options,Action<object> choose,Action back,bool search)
        {
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                title,caption,options,true,1,1,"查看",back==null?"关闭":"返回", choice=>{
                    if(choice==null || choice.Count!=1) return;
                    object id=choice[0].Identifier;
                    Queue(()=>choose(id));
                }, ignored=>Queue(back),"",search),true);
        }
        internal void Open()
        {
            int n=book.All.Count, active=book.All.Count(p=>p.Active);
            int stationed=book.All.Count(p=>p.Stationed), injured=book.All.Count(Injured);
            int dead=book.All.Count(p=>p.State=="阵亡"||p.CompanionStatus=="阵亡"), away=book.All.Count(Away);
            var rows=new List<InquiryElement> {
                Row("current","在队名册　"+active+" 人","含负伤士兵，按军籍号倒序",active>0),
                Row("posts","驻军名册　"+stationed+" 人","按城查看驻军，含负伤士兵",stationed>0),
                Row("unit","按兵种查阅","查看主队各兵种现有人数",active>0),
                Row("rank","战绩排行","全册按确认与估算击杀总数排序，同数按军籍号升序",n>0),
                Row("commission","册封为同伴","挑选主队健康士兵，确认后加入家族。不限击杀数。",book.All.Any(Commission.Eligible)),
                Row("granted","已册封　"+book.All.Count(p=>p.Exit==Commission.Granted)+" 人","查看同伴的军籍和历次战斗",book.All.Any(p=>p.Exit==Commission.Granted)),
                Row("find","搜索全册","姓名、军籍号、兵种、来源、籍贯、驻地或经历",n>0),
                Row("hurt","负伤　"+injured+" 人","含主队、驻军及已册封的伤员",injured>0),
                Row("dead","阵亡　"+dead+" 人","仅记战损记录中确认的死亡人数",dead>0),
                Row("left","离队与逃亡　"+away+" 人","不含仍在驻守城池的士兵",away>0),
                Row("export","导出离线名册","保存到文档目录，浏览器打开即可查阅",n>0)
            };
            Pick("士兵名册 · "+owner,"累计登记 "+n+" 人。姓名、籍贯和小传为创作，同兵种内的个人履历为模拟分配。",rows,id=>{
                switch((string)id)
                {
                    case "unit": Units();break;
                    case "posts": Posts();break;
                    case "rank": List("战绩排行",book.All,Open,true);break;
                    case "commission": List("选人册封",book.All.Where(Commission.Eligible),Open,false,true);break;
                    case "granted": List("已册封",book.All.Where(p=>p.Exit==Commission.Granted),Open);break;
                    case "find": Search();break;
                    case "export": Export();break;
                    case "current": List("在队名册",book.All.Where(p=>p.Active),Open);break;
                    case "hurt": List("负伤",book.All.Where(Injured),Open);break;
                    case "dead": List("阵亡",book.All.Where(p=>p.State=="阵亡"||p.CompanionStatus=="阵亡"),Open);break;
                    case "left": List("离队与逃亡",book.All.Where(Away),Open);break;
                }
            },null,false);
        }

        private void Export()
        {
            string text;
            try { text="离线名册已保存，用浏览器打开即可。\n"+Report.Write(book,owner,date,day); }
            catch(Exception e) { text="导出失败，名册仍在游戏里。\n"+e.Message; }
            InformationManager.ShowInquiry(new InquiryData("导出名册",text,true,true,"返回","关闭",()=>Queue(Open),Close),true);
        }
        private void Search()
        {
            InformationManager.ShowTextInquiry(new TextInquiryData("搜索全册","输入姓名、军籍号、兵种、来源、籍贯、驻地或经历。",true,true,"搜索","返回",
                input=>Queue(()=>{
                    string key=(input??"").Trim();
                    List("查找 · "+key,book.All.Where(p=>p.Name.Contains(key)||p.Number.Contains(key)||
                        p.Unit.Contains(key)||p.Initial.Contains(key)||p.Origin.Contains(key)||p.Bio.Contains(key)||
                        Status(p).Contains(key)||(p.Post??"").Contains(key)||p.Source.Contains(key)||
                        p.History.Any(h=>h.Contains(key))),Search);
                }),()=>Queue(Open)),true);
        }
        private void Posts()
        {
            var rows=book.All.Where(p=>p.Stationed)
                .GroupBy(p=>String.IsNullOrWhiteSpace(p.Post)?City(p):p.Post)
                .Select(g=>g.ToList()).OrderBy(g=>City(g[0]))
                .Select(g=>Row(g,City(g[0])+"　"+g.Count+" 人　负伤 "+g.Count(Injured)+" 人")).ToList();
            if(rows.Count==0) { Open();return; }
            Pick("驻军名册","选择驻地查看士兵，人数含负伤者。",rows,id=>{
                var troop=(List<Person>)id;
                List(City(troop[0])+"驻军",troop,Posts);
            },Open,true);
        }
        private void Units()
        {
            var rows=book.Active.Values.Where(list=>list.Count>0).OrderByDescending(list=>list.Count)
                .Select(list=>Row(list,list[0].Unit+"　"+list.Count+" 人","负伤 "+list.Count(p=>p.Wounded)+" 人")).ToList();
            if(rows.Count==0) { Open();return; }
            Pick("按兵种查阅","选择兵种查看在队士兵。",rows,id=>{
                var troop=(List<Person>)id;
                List(troop.Count==0?"兵种名册":troop[0].Unit,troop,Units);
            },Open,true);
        }
        private void List(string title,IEnumerable<Person> chosen,Action back,bool rank=false,bool commission=false)
        {
            var soldiers=(rank?chosen.OrderByDescending(Total).ThenBy(p=>p.No):chosen.OrderByDescending(p=>p.No)).ToList();
            if(soldiers.Count==0)
            {
                InformationManager.ShowInquiry(new InquiryData("士兵名册","没有符合条件的士兵。",true,true,
                    "返回","关闭",()=>Queue(back),Close),true);
                return;
            }
            Page(title,soldiers,0,back,rank,commission);
        }
        private void Page(string title,List<Person> people,int index,Action back,bool rank,bool commission=false)
        {
            int pages=(people.Count+PageSize-1)/PageSize;
            var rows=new List<InquiryElement>();
            if(index>0) rows.Add(Row(-1,"〈 上一页"));
            if(index+1<pages) rows.Add(Row(1,"下一页 〉"));
            foreach(var p in people.Skip(index*PageSize).Take(PageSize))
            {
                string label=rank?Record(p):p.Unit+(p.State=="在队"?"":"  "+Status(p));
                rows.Add(Row(p,p.Number+"  "+p.Name+"  ·  "+label,
                    p.Unit+"  ·  "+Status(p)+"\n"+Record(p)+"\n籍贯  "+p.Origin+"（虚构）\n入伍来源  "+p.Source+"\n"+p.Bio));
            }
            string caption=people.Count+" 人　·　第 "+(index+1)+" / "+pages+" 页　·　搜索框仅筛选本页";
            if(rank) caption+="\n实战按战场身份记录，估算按同兵种已确认的击杀分配。";
            Pick(title,caption,rows,id=>{
                if(id is int) Page(title,people,index+(int)id,back,rank,commission);
                else if(commission)ConfirmCommission((Person)id);
                else Details((Person)id,()=>Page(title,people,index,back,rank));
            },back,true);
        }
        internal void ConfirmCommission(Person p)
        {
            if(!Commission.Selected(book,p,p.Kind)){Close();return;}
            string expected=p.Kind;
            bool answered=false;
            InformationManager.ShowInquiry(new InquiryData("册封 "+p.Name+" 为同伴？",Commission.ConfirmText(p),
                true,true,"确认册封","取消",()=>{
                    if(answered)return;
                    answered=true;
                    Queue(()=>{
                        var campaign=MusterBehavior.Live;
                        string error=campaign==null?"请先回到战役大地图。":campaign.Enlist(p,expected);
                        Close();
                        InformationManager.ShowInquiry(new InquiryData(error==null?"册封完成":"未完成册封",
                            error??(p.Name+" 已成为家族同伴，随主队行动。可在部队与角色界面查看。"),
                            true,false,"知道了","",null,null),true);
                    });
                },()=>{answered=true;Close();}),true);
        }
        private void Details(Person p,Action back)
        {
            string title=p.Name+"　·　"+p.Unit+"　"+p.Number;
            string body="籍贯 "+p.Origin+"（虚构）　·　"+Status(p)+"　·　登记 "+p.Days(day)+" 天\n"+
                Record(p)+"\n"+p.Service+"\n"+p.Joined+" 入册 · 初录为"+p.Initial+
                "\n入伍来源  "+(String.IsNullOrWhiteSpace(p.Source)?"未记录":p.Source)+"\n"+p.Bio;
            InformationManager.ShowInquiry(new InquiryData(title,body,true,true,"查看履历","返回",
                ()=>Queue(()=>History(p,back,0)),()=>Queue(back)),true);
        }
        private void History(Person p,Action back,int page)
        {
            int pages=(p.History.Count+4)/5;
            string body=String.Join("\n",p.History.AsEnumerable().Reverse().Skip(page*5).Take(5));
            InformationManager.ShowInquiry(new InquiryData(p.Name+" · 履历 "+(page+1)+"/"+pages,
                body,true,true,page+1<pages?"更早记录":"小传","返回列表",
                ()=>Queue(()=>{if(page+1<pages) History(p,back,page+1); else Details(p,back);}),()=>Queue(back)),true);
        }
    }
}
