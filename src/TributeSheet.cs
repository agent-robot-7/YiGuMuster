using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        internal List<LedgerLeaf> ShrineSheets(List<Person> fallen)
        {
            var pages=new List<LedgerLeaf>();
            int companions=fallen.Count(p=>p.Exit==Commission.Granted);
            long kills=fallen.Sum(p=>(long)p.TotalKills);
            long elite=fallen.Sum(p=>p.EliteTotal);
            bool filtered=fallen.Count!=All.Count(IsMartyr);
            for(int first=0;first<Math.Max(1,fallen.Count);first+=4)
            {
                var page=new LedgerLeaf("英名录",filtered?"仅统计本次查到的英烈":"愿名字留在军中，功业长记。",
                    "阵亡将士  ·  由近及远","点左侧姓名，查看生平与碑文。");
                page.Stat("阵亡将士",fallen.Count);
                page.Stat("其中同伴",companions);
                page.Stat("累计斩敌",kills);
                page.Stat("其中高阶",elite);
                var names=new List<string>();
                if(fallen.Count==0)
                    page.Row("英烈祠",filtered?"未查到相符的英名。":"尚无人阵亡。","",-1,
                        filtered?"清空搜索可查看全部英烈。":"愿诸君出征，皆能归来。");
                for(int i=first;i<Math.Min(first+4,fallen.Count);i++)
                {
                    var p=fallen[i];
                    string badge=p.DisplayTitle;
                    string role=p.Exit==Commission.Granted?"册封同伴":p.Unit;
                    string slayer=LastBlow.Of(p);
                    page.Row(p.Name,role+(badge.Length>0?"  「"+badge+"」":""),p.CombatCount+" 战",-1,
                        "军籍 "+p.Number+"  ·  "+MemorialDate(p)+(slayer.Length>0?"  殁于 "+slayer:""),p);
                    names.Add(p.Number+"  "+p.Name+"  "+role+"  "+badge+"\n"+MemorialDate(p)+
                        "  参战 "+p.CombatCount+" 场  斩敌 "+p.TotalKills+" 人"+
                        (slayer.Length>0?"\n致命一击  "+slayer:""));
                }
                if(names.Count>0)page.Detail("阵亡 "+fallen.Count+" 人，其中同伴 "+companions+" 人\n累计斩敌 "+kills+
                    " 人，其中高阶 "+elite+" 人\n\n"+String.Join("\n\n",names));
                pages.Add(page);
            }
            return pages;
        }

        // Let an inscription use both lines before falling back to the full text.
        private static void TributeLine(LedgerLeaf page,string label,string text)
        {
            if(text.Length<=18){page.Row(label,text);return;}
            int cut=Char.IsHighSurrogate(text[17])?17:18;
            page.Row(label,text.Substring(0,cut),"",-1,text.Substring(cut));
        }

        internal List<LedgerLeaf> TributeSheets(Person p)
        {
            if(!ListedComrade(p) || !IsMartyr(p))return ShrineSheets(new List<Person>());
            int day=MartyrDay(p);
            WarReport death=null,last=null;
            WarRow fatality=null,lastRow=null;
            // Only a death marked on the recorded day can establish the place.
            // An earlier engagement is still useful for the separate battle page.
            for(int i=Reports.Count-1;i>=0;i--)
            {
                var report=Reports[i];
                if(day>=0 && report.Day>day)continue;
                var row=ComradeRow(report,p.No);
                if(row==null)continue;
                if(last==null && row.Fought){last=report;lastRow=row;}
                if(death==null && row.Dead && day>=0 && report.Day==day){death=report;fatality=row;}
                if(last!=null && death!=null)break;
            }
            string date;
            string place=DeathNote(p,out date);
            string source=place.Length==0?"":"据个人履历";
            if(death!=null)
            {
                if(date.Length==0)date=death.Date;
                place=String.IsNullOrWhiteSpace(death.Title)?"战地未录":death.Title;
                source=fatality.Inferred?"按兵种伤亡推定":"据阵亡战报";
            }
            if(String.IsNullOrEmpty(date))date="日期未录";
            if(place.Length==0)place="未能核对阵亡地点。";
            string role=p.Exit==Commission.Granted?"册封同伴":p.Unit;
            string title=p.Name+(p.DisplayTitle.Length==0?"":"  「"+p.DisplayTitle+"」");
            string identity="军籍 "+p.Number+"  ·  "+role;
            string slayer=LastBlow.Of(p);
            string days=day>=p.JoinedDay && p.JoinedDay>=0?p.Days(day).ToString():"—";
            string inscription=String.IsNullOrWhiteSpace(p.Memo)?"尚未题写":p.Memo;
            string origin=String.IsNullOrWhiteSpace(p.Source)?"来源未记录":p.Source;
            long elites=p.EliteTotal;
            var front=new LedgerLeaf(title,identity,"从军始末","下一卷查看功勋、碑文与小传。");
            front.Stat("在册天数",days);
            front.Stat("参战场次",p.CombatCount);
            front.Stat("累计斩敌",p.TotalKills);
            front.Stat("其中高阶",elites);
            front.Row("入册",p.Joined,p.Initial,-1,origin);
            if(slayer.Length==0)front.Row("战历","守城 "+p.Defenses+" 场    负伤 "+p.Wounds+" 次");
            front.Row("阵亡",date,source,-1,place);
            if(slayer.Length!=0)TributeLine(front,"致命一击",slayer);
            TributeLine(front,"碑文",inscription);
            front.Detail(title+"  "+identity+"\n"+p.Joined+" 入册  "+p.Initial+"\n"+origin+
                "\n"+date+" 阵亡  "+source+"\n"+place+(slayer.Length>0?"\n致命一击  "+slayer:"")+
                "\n在册 "+days+" 日  负伤 "+p.Wounds+" 次"+
                "\n参战 "+p.CombatCount+" 场  守城 "+p.Defenses+" 场\n累计斩敌 "+p.TotalKills+
                " 人，其中高阶 "+elites+" 人\n\n碑文\n"+inscription);

            string honors=String.IsNullOrEmpty(p.Honors)?"尚无功勋记录":p.Honors;
            string bio=String.IsNullOrWhiteSpace(p.Bio)?"未录小传":p.Bio;
            var life=new LedgerLeaf(title,identity,"生平与碑文","详文收录完整碑文与小传。");
            life.Stat("守城场次",p.Defenses);
            life.Stat("负伤次数",p.Wounds);
            life.Stat("单场最高",p.Peak);
            life.Stat("老兵荣誉",p.Badges.Count);
            TributeLine(life,"碑文",inscription);
            TributeLine(life,"功勋",honors);
            string service="初录为 "+p.Initial+"  "+origin;
            if(p.Exit==Commission.Granted && p.Career!=null)
            {
                service="册封前 "+p.BeforeTotal+" 杀  册封后 "+(p.TotalKills-p.BeforeTotal)+" 杀";
                TributeLine(life,"册封前后",service);
            }
            else life.Row("入伍",origin,p.Initial);
            TributeLine(life,"小传",bio);
            life.Detail("碑文\n"+inscription+"\n\n功勋\n"+honors+"\n\n"+service+"\n\n小传\n"+bio);

            var friends=Comrades(p);
            string battle,comment,fate="—";
            if(last!=null)
            {
                battle=last.Title;
                comment=last.Date+"  "+lastRow.Unit+(lastRow.Away?"  别部":"");
                if(last!=death)comment+="  此役无个人阵亡标记";
                fate=lastRow.Dead?"阵亡":lastRow.Wounded?"负伤":"无伤亡记录";
                if(lastRow.Inferred && (lastRow.Dead || lastRow.Wounded))fate="推定"+fate;
            }
            else
            {
                string entry=p.History.LastOrDefault(h=>{
                    int split=h.IndexOf(" · ",StringComparison.Ordinal);
                    return split>0 && h.IndexOf(" · 参战 · ",StringComparison.Ordinal)==split;
                });
                battle=entry==null?"无可核对的参战记录。":KillText.Clean(entry);
                comment=entry==null?"":"据个人履历";
            }
            var final=new LedgerLeaf(p.Name+" · 最后参战",battle,"历年同袍  ·  按共战场次",comment);
            final.Stat("本场斩敌",lastRow==null?"—":lastRow.TotalKills.ToString());
            final.Stat("其中高阶",lastRow==null || !last.EliteKnown?"未录":lastRow.Elites.Sum(e=>(long)e.TotalKills).ToString());
            final.Stat("本场伤亡",fate);
            final.Stat("历年同袍",friends.Count);
            foreach(var f in friends.Take(4))
                final.Row(f.Person.Name,f.Status+"  "+f.Person.Number,f.Count+" 场",f.Count/(float)friends[0].Count,
                    target:f.Person);
            if(friends.Count==0)final.Row("同袍","无共同参战记录。");
            final.Detail(comment+"\n"+battle+(lastRow==null?"":"\n"+ComradeResult(p,lastRow))+
                "\n\n历年同袍\n"+String.Join("\n",friends.Take(4).Select(ComradeLabel)));
            return new List<LedgerLeaf>{front,life,final};
        }
    }
}
