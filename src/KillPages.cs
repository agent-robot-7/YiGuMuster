using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class SoldierCardVM
    {
        internal Action OpenKills;
        public void ExecuteKillDetails(){if(OpenKills!=null)OpenKills();}
    }

    public sealed partial class RosterChoiceVM
    {
        [DataSourceProperty] public float KillBar {get;internal set;}
    }

    public sealed partial class RosterVM
    {
        // Build the index only when the player asks for this soldier's ledger.
        // An old undated balance can be viewed but must never invent a battle.
        private sealed class VictimGroup
        {
            internal string Name;
            internal int Tier,Total;
            internal readonly List<KeyValuePair<WarReport,int>> Fights=new List<KeyValuePair<WarReport,int>>();
            internal void Add(WarReport battle,int count)
            {
                if(count<=0)return;
                Total+=count;
                Fights.Add(new KeyValuePair<WarReport,int>(battle,count));
            }
        }
        private const int VictimPageSize=7;
        private int killOrigin,killReturnPage,killTypeIndex;
        private readonly MBBindingList<RosterChoiceVM> victimRows=new MBBindingList<RosterChoiceVM>();
        private readonly List<RosterChoiceVM> victimTypes=new List<RosterChoiceVM>(),victimFights=new List<RosterChoiceVM>();
        private string victimSummary;
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> VictimRows {get{return victimRows;}}
        [DataSourceProperty] public bool KillPage {get{return detail==41 || detail==42;}}
        [DataSourceProperty] public bool KillTypes {get{return detail==41;}}
        [DataSourceProperty] public bool KillFights {get{return detail==42;}}
        [DataSourceProperty] public bool KillsEmpty {get{return KillTypes && victimTypes.Count==0;}}
        [DataSourceProperty] public string KillCaption {get;private set;}
        [DataSourceProperty] public string KillAmount {get;private set;}
        private string KillBack {get{return KillFights?"返回汇总":killOrigin==11?"同伴战历":killOrigin==2?"返回荣誉":"查看军籍";}}
        private void BindKills()
        {
            if(victimRows.Count!=0)victimRows.Clear();
            if(KillPage)
            {
                var list=KillTypes?victimTypes:victimFights;
                foreach(var item in list.Skip(detailPage*VictimPageSize).Take(VictimPageSize))victimRows.Add(item);
            }
            Notify("KillPage","KillTypes","KillFights","KillsEmpty","KillCaption","KillAmount");
        }
        private void OpenKillList(bool types,string title,string caption,int total)
        {
            KillCaption=FontText.Visible(caption);
            KillAmount="共 "+total+" 杀";
            var choices=types?victimTypes:victimFights;
            var leaves=new List<string>();
            for(int i=0;i<choices.Count;i+=VictimPageSize)
                leaves.Add(String.Join("\n",choices.Skip(i).Take(VictimPageSize).Select(r=>r.Title+"  "+r.Status+"  "+r.Count)));
            if(leaves.Count==0)leaves.Add("尚无击杀记录");
            OpenDetail(types?41:42,title,"斩",leaves);
        }
        private void ShowVictimSummary()
        {
            var person=Card.Person;
            OpenKillList(true,Clip(person.Name,8)+" · 击杀明细",victimSummary,person.TotalKills);
            Tip(KillsEmpty?"立下战功后，此处将按敌军兵种汇总。":"点兵种查看历次交战  ·  兵种未详收录旧军报或未辨明的战果");
        }
        public void ExecuteKillDetails()
        {
            if(!HaveCard || (!ShowCard && !Dossier && !HonorsFront))return;
            killOrigin=detail;
            var p=Card.Person;
            victimTypes.Clear();victimFights.Clear();
            var groups=new Dictionary<Tuple<string,int>,VictimGroup>();
            var unknown=new VictimGroup{Name="兵种未详",Tier=-2};
            int remaining=p.TotalKills;
            foreach(var battle in book.Reports.AsEnumerable().Reverse())
            {
                if(remaining==0)break;
                var row=battle.Rows.FirstOrDefault(x=>x.No==p.No);
                if(row==null || row.TotalKills==0)continue;
                int balance=Math.Min(remaining,row.TotalKills);
                remaining-=balance;
                IEnumerable<EliteKill> known=row.Elites;
                if(row.OtherVictims!=null)known=known.Concat(row.OtherVictims);
                foreach(var v in known)
                {
                    if(balance==0)break;
                    int count=Math.Min(balance,v.TotalKills);
                    if(count<=0)continue;
                    var key=Tuple.Create(v.Id,v.Tier);
                    VictimGroup group;
                    if(!groups.TryGetValue(key,out group))
                        groups.Add(key,group=new VictimGroup{Name=v.Name,Tier=v.Tier});
                    group.Add(battle,count);
                    balance-=count;
                }
                unknown.Add(battle,balance);
            }
            unknown.Add(null,remaining);
            victimSummary="已辨明 "+(p.TotalKills-unknown.Total)+" 杀    ·    未详 "+unknown.Total+" 杀";
            var ordered=groups.Values.OrderByDescending(g=>g.Total).ThenByDescending(g=>g.Tier)
                .ThenBy(g=>g.Name,StringComparer.Ordinal).ToList();
            if(unknown.Total>0)ordered.Add(unknown);
            foreach(var g in ordered)
            {
                var item=g;
                string rank=g.Tier==-2?"未详":g.Tier==-1?"武将":g.Tier+" 阶";
                int fights=g.Fights.Count(x=>x.Key!=null);
                victimTypes.Add(new RosterChoiceVM("",Clip(g.Name,13),false,x=>{
                    if(!KillTypes || !victimRows.Contains(x))return;
                    killTypeIndex=victimTypes.IndexOf(x);ShowVictimFights(item);
                },
                    rank,"","",fights==0?"未记":fights+" 场",g.Total.ToString()){
                    KillBar=Math.Max(2f,271f*g.Total/p.TotalKills)});
            }
            ShowVictimSummary();
        }
        private void ShowVictimFights(VictimGroup group)
        {
            if(!KillTypes)return;
            killReturnPage=detailPage;
            victimFights.Clear();
            foreach(var pair in group.Fights)
            {
                var battle=pair.Key;
                if(battle==null)
                {
                    victimFights.Add(new RosterChoiceVM("","早年战功",false,x=>Tip("这部分战功只有击杀总数，没有对应军报。"),
                        "未留军报","","","",pair.Value.ToString()));
                    continue;
                }
                var h=new ReportHeading(battle);
                string foe=h.Foe.Length==0?h.Result:"对阵"+h.Foe;
                victimFights.Add(new RosterChoiceVM("",Clip(h.ShortFight,16),false,x=>OpenKillBattle(battle),
                    Clip((battle.Date??"").Replace(" ",""),18),"","",Clip(foe,8),pair.Value.ToString()));
            }
            OpenKillList(false,Clip(group.Name,11)+" · 战历",Clip(Card.Person.Name,8)+"    ·    军籍 "+Card.Person.Number,group.Total);
            Tip("点交战地点查看当场军报  ·  最近的战斗排在前面");
        }
        private void OpenKillBattle(WarReport battle)
        {
            if(!KillFights)return;
            var p=Card.Person;
            FollowReport(battle);
            int index=visible.IndexOf(p);
            if(index<0)return;
            soldierPage=index/PageSize;ShowPeople(index%PageSize);
            ShowBrief();
            Tip("军籍 "+p.Number+"  ·  "+p.Name+"  ·  本场共 "+rows[p.No].TotalKills+" 杀");
        }
        private bool ReturnFromKills()
        {
            if(KillFights)
            {
                ShowVictimSummary();
                if(killReturnPage>0){detailPage=killReturnPage;UpdatePage();}
                return true;
            }
            if(killOrigin==11){SetDetail(0);ExecuteRecord();return true;}
            if(killOrigin==2){ExecuteHonors();return true;}
            return false;
        }
    }
}
