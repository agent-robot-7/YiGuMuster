using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // Preserve the text pages and their order for keyboard navigation and
        // tests. The view reads the underlying entries without parsing names.
        private sealed class LootRow
        {
            public string Soldier="";
            public EliteKill Troop;
            public string Line {get{return (Soldier==""?"":Soldier+"   ")+Enemy(Troop);}}
        }
        private sealed class MeritLeaf
        {
            public string Caption,Total;
            public List<LootRow> Rows;
        }
        private readonly List<MeritLeaf> meritLeaves=new List<MeritLeaf>();
        private IEnumerable<string> PrintMerits(string caption,string total,List<LootRow> lines)
        {
            if(lines.Count==0)
            {
                meritLeaves.Add(null);
                yield return caption+"\n"+total+"\n\n尚无 6 阶及以上普通士兵的斩杀记录。";
                yield break;
            }
            const int perPage=8;
            for(int offset=0;offset<lines.Count;offset+=perPage)
            {
                var page=lines.GetRange(offset,Math.Min(perPage,lines.Count-offset));
                var leaf=new MeritLeaf{Caption=caption,Total=total,Rows=page};
                meritLeaves.Add(leaf);
                yield return caption+"\n"+total+"\n\n"+String.Join("\n",page.Select(t=>t.Line));
            }
        }
        private void BindEnemyPage()
        {
            var sheet=detail>=8 && detail<=10 && detailPage<meritLeaves.Count?meritLeaves[detailPage]:null;
            EnemyTable=sheet!=null;
            if(EnemyRows.Count>0)EnemyRows.Clear();
            if(sheet!=null)
            {
                EnemyHeading=sheet.Caption;EnemyTotal=sheet.Total;
                EnemyKind=sheet.Rows[0].Soldier==""?"敌军兵种":"立功者";
                foreach(var r in sheet.Rows)
                {
                    string title=r.Soldier==""?r.Troop.Name:r.Soldier;
                    string enemy=r.Soldier==""?"":r.Troop.Name;
                    EnemyRows.Add(Figure(Clip(title,r.Soldier==""?16:7),r.Troop.TotalKills,Clip(enemy,10),r.Troop.Tier+" 阶"));
                }
            }
            Notify("EnemyTable","EnemyHeading","EnemyTotal","EnemyKind");
        }
    }
}
