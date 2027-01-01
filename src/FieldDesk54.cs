using System;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private Action command54;
        [DataSourceProperty] public bool ShowCommand54 {get{return DeskList50 && Leaf53 && command54!=null;}}
        [DataSourceProperty] public string CommandLabel54 {get;private set;}
        public void ExecuteCommand54(){if(ShowCommand54)Run50(command54);}

        private static bool IsReturn54(Letter53 l)
        {
            return l.Kind==Letter53.Receipt && l.Place.StartsWith("field54/",StringComparison.Ordinal);
        }
        private static March54 ActiveBattle54(Courier53 m,Letter53 l)
        {
            March54 o;
            return !m.Field.Locked && m.Field.Orders.TryGetValue(l.Trail,out o) && o.Number==l.Number && o.InFight?o:null;
        }
        private static void Simulate54(Courier53 m,string date)
        {
            m.Date54=()=>date;m.WithdrawalReady54=()=>true;
            m.Send54=delegate(March54 o,out string note)
            {
                note="末将已领命，立刻"+o.Title+"。";return true;
            };
            m.Cancel54=o=>true;m.Request54=o=>true;
            var fight=new March54{From="关平",Area="新野",Party="gp",Subject="遭遇强敌",Hour=101,Until=173,
                Own=86,Action=March54.Fighting,Destination="exercise"};
            m.Field.Orders.Add(fight.Party,fight);
            fight.Number=m.Notice54(fight,fight.Subject,"我部在新野遭敌截击，现有八十六人可战。敌众我寡，恳请示下。",86,213).Number;
        }
        private void FieldButton54(Courier53 m,Letter53 l)
        {
            var s=m.SourceOf54(l);
            March54 o;
            if(m.Field.Locked){Foot50="军令簿未能读入，分队仍由原有军令调度。";return;}
            if(s==null){Foot50="此信没有独立领兵的报信分队。盯防不改变各部原有路线。";return;}
            if(m.Field.Orders.TryGetValue(s.Party,out o))
            {
                Foot50="该部现令    "+o.Title+"    可查看军令及进展。";
                CommandLabel54="查看现令";command54=()=>OpenOrder54(m,o);return;
            }
            if(!m.MayOrder54){Foot50="此时无法传令。";return;}
            if(m.Assigned54(s.Party)){Foot50="此部奉命驰援城池，暂不另调。";return;}
            if(!m.Latest54(l)){Foot50="请从六个游戏小时内的最新目击传令，旧信只供查阅。";return;}
            Foot50="可直接给"+Clip(l.From,12)+"传令。出兵前会再次核对敌踪与战场。";
            CommandLabel54="临阵传令";
            command54=()=>Push50(()=>Commands54(m,l));
        }
        private void Commands54(Courier53 m,Letter53 l)
        {
            var src=m.SourceOf54(l);
            Tabs50("临阵传令");
            Flank50(m==book.Mail53?"分队军令":"沙盘演令",l.From,l.Name,l.Subject,"","令");
            Explanation50="来报兵势";
            Aside50="本部 "+l.Own+" 人\n敌约 "+l.Foes+" 人";
            Head50="传令    "+l.From;
            if(src==null || !m.Latest54(l) || m.Assigned54(src.Party) || !m.MayOrder54)
            {EmptyHint50="军情或军务有变。请返回信匣查阅。";return;}
            Subhead50=l.Foes>=2L*l.Own && l.Own>0?"敌众我寡。点选即发令，撤军仍可能遭追击。":"点选即发令。战况有变或原目标已失，军令即止。";
            string[] details={"","尾随眼前这支敌军，寻机接战","向远离此敌的方向撤走","驰往来信所报战场，援助我军",
                "赶来与主队会合，抵近后自行行动","前往附近未受围的友城","前去阻击劫掠本方村庄的敌军"};
            string[] notes={"","失去视野即止","敌军仍可能追上","战斗已结束时不发兵","不会并入主队","入城后仍由守将自行决定去留","村庄解围后不继续追赶"};
            foreach(int choice in March54.Choices(src.Kind))
            {
                int act=choice;
                Entry50(March54.Names[act],details[act],March54.Hours[act]+" 小时内    "+notes[act],"传令",()=>{
                    string note;
                    if(m.Issue54(l,act,out note))Pop50(note);
                    else Build50(note);
                },mark:Initial41(March54.Names[act]));
            }
            Foot50="下令后可在「分队军令」撤回。行军沿用原有寻路，接战前仍可能改道。";
            Actions50("暂不发令",()=>Pop50());
        }
        private void Marches54(Courier53 m)
        {
            bool sim=m!=book.Mail53;
            var f=m.Field;
            Flank50(sim?"沙盘演令":"分队军令","临敌方略",f.Locked?"暂停传令":f.Manual?"听候军令":"保全兵力",
                f.Orders.Count+" 部","",f.Manual?"令":"守");
            Explanation50=f.Manual?"由主公决断":"强敌临近";
            Aside50=f.Manual?"不代发军令\n各部照常应敌":"可自行避敌\n不擅改现令";
            Head50="分队军令    "+f.Orders.Count+" 部";
            if(f.Locked){EmptyHint50="军令簿未能读入。请保留旧档。";return;}
            Subhead50=f.Manual?"听候军令    新的避敌与撤军令由你下达，原有战斗规则照常生效。":
                m.CanWithdraw54?"保全兵力    独立野战中敌众达到两倍，或本部可战减半且敌达一倍半，尝试撤离。":
                "保全兵力    可提前避敌。战中撤军当前不可用。";
            foreach(var o in f.Orders.Values.OrderByDescending(x=>x.InFight).ThenByDescending(x=>x.Hour))
            {
                var current=o;
                string status=o.InFight?"战事未止":"余 "+Math.Max(0,o.Until-m.Now53)+" 小时    "+(o.Number==0?"自主避敌":"奉令行军");
                Entry50(o.From,o.Title+"    "+o.Area,status,o.InFight?"战况":"查看",()=>OpenOrder54(m,current),
                    mark:o.InFight?"战":"令");
            }
            EmptyHint50="暂无出征军令。请在「沿途军情」点开分队来报，选择临阵传令。";
            Foot50=sim?"沙盘推演，离开后不留军令。":"切换方略仅影响后续决断。撤离仍需冲过追兵，无法保证全身而退。";
            Actions50(f.Manual?"保全兵力":"听候军令",m.MayOrder54?(Action)(()=>{f.Manual=!f.Manual;Build50();}):null,
                "沿途军情",()=>{leaf50.Tab=3;leaf50.Page=0;leaf50.Search="";Build50();},sim?"":"沙盘演令",sim?null:(Action)Drill53);
        }
        private void OpenOrder54(Courier53 m,March54 o)
        {
            if(!m.InForce54(o)){Build50("军令已变。");return;}
            var letter=m.Letters.FirstOrDefault(x=>x.Number==o.Number && x.Trail==o.Party && IsReturn54(x));
            if(o.InFight && letter!=null){LetterPage53(m,letter);return;}
            Push50(()=>{
                Flank50(m==book.Mail53?"分队军令":"沙盘演令",o.From,o.Area,o.Title,"","令");
                Tabs50("现行军令");
                Head50=o.Title+"    "+o.From;
                if(!m.InForce54(o)){EmptyHint50="军令已止，详见信匣回报。";return;}
                Subhead50=o.Subject+"    "+o.Area+"    "+(o.InFight?"战事未止":"时限尚余 "+Math.Max(0,o.Until-m.Now53)+" 小时");
                Entry50("发令时",o.Own+" 人可战",o.InFight?"本次战斗结束后即止":"只调动原部，不调新任领军者",mark:"军");
                Foot50="只撤本次仍在执行的行军令。部队已接战或改变目标时不再干预。";
                if(!o.InFight && m.MayOrder54)Actions50("撤回军令",()=>{string note;if(m.StopMarch54(o,out note))Pop50(note);else Build50(note);});
                else if(m.CanRetire54(o))Actions50("设法撤离",()=>Retire54(m,o));
            });
        }
        private void Retire54(Courier53 m,March54 o)
        {
            string note;m.OrderWithdrawal54(o,out note);Build50(note);
        }
        private void ReturnPage54(Courier53 m,Letter53 l)
        {
            pageLetter53=l;
            var o=ActiveBattle54(m,l);
            int age=Math.Max(0,m.Now53-l.Hour);
            Flank50(m==book.Mail53?"分队军书":"沙盘演令",l.From,l.Name,l.Subject,"",o==null?"报":"战");
            Explanation50="发信时日";Aside50=l.Date;
            LetterHead53=Clip(l.Name,7)+"  ·  "+l.Subject;LetterDate53=l.Date;
            SealText53=o==null?"报":"急";Signed53=Clip(l.From,16)+(l.From=="主公"?"  令":"  谨报");
            MessageBody53=Clip(l.Body,85);
            Garrison53=l.Own>0?l.Own+" 人":"未报";Enemy53=l.Foes>0?l.Foes+" 人":"未报";
            Supplies53=age==0?"刚刚":age<24?age+" 小时":age/24+" 日";
            Instruction53=o==null?"此信留存备查。":"当前军令    "+o.Title;
            bool may=m.CanRetire54(o);
            Return53=o==null?"兵力为发信时所报。":o.Action==March54.Withdraw?"已令设法脱离。仍在交战，静候回报。":
                may?"可命原部脱离战斗。追击中仍有折损之险。":"此时无法下达撤离令。";
            Foot50="只限本家独立分队的普通陆上野战。主公参战、友军合战与剧情战不代为撤军。";
            Actions50(may?"设法撤离":"返回信匣",may?(Action)(()=>Retire54(m,o)):()=>Pop50(),
                may?"返回信匣":"",may?(Action)(()=>Pop50()):null);
        }
    }
}
