using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private Letter53 pageLetter53;
        [DataSourceProperty] public bool Leaf53 {get{return pageLetter53!=null;}}
        [DataSourceProperty] public bool StandardPage53 {get{return !Leaf53;}}
        [DataSourceProperty] public string Inbox53
        {
            get
            {
                int n=book.Mail53.Unread;
                return n==0?"信匣":"信匣 "+(n>99?"99+":n.ToString());
            }
        }
        [DataSourceProperty] public string SealText53 {get;private set;}
        [DataSourceProperty] public string MessageBody53 {get;private set;}
        [DataSourceProperty] public string Instruction53 {get;private set;}
        [DataSourceProperty] public string Return53 {get;private set;}
        [DataSourceProperty] public string Signed53 {get;private set;}
        [DataSourceProperty] public string LetterHead53 {get;private set;}
        [DataSourceProperty] public string LetterDate53 {get;private set;}
        [DataSourceProperty] public string Garrison53 {get;private set;}
        [DataSourceProperty] public string Enemy53 {get;private set;}
        [DataSourceProperty] public string Supplies53 {get;private set;}
        private bool HirePage55 {get{return Leaf53 && Courier53.LevyLetter55(pageLetter53);}}
        private bool FieldPage53 {get{return Leaf53 && (pageLetter53.Kind==0 || IsReturn54(pageLetter53));}}
        [DataSourceProperty] public string FirstMetric53 {get{return HirePage55?"本批已募":FieldPage53?"报信所部":"城中可战";}}
        [DataSourceProperty] public string SecondMetric53 {get{return HirePage55?"军令定额":FieldPage53?"所见敌军":"敌军可战";}}
        [DataSourceProperty] public string ThirdMetric53 {get{return HirePage55?"募兵批次":FieldPage53?(pageLetter53.Kind==0?"目击距今":"来信距今"):"预计存粮";}}
        [DataSourceProperty] public bool RecordLink53 {get{return Leaf53 && pageLetter53.Report>0 &&
            pageLetter53.Report<=book.Reports.Count && book.Mail53.Letters.Contains(pageLetter53);}}
        public void ExecuteReadRecord53()
        {
            if(DeskList50 && RecordLink53)ReadFights50(book.Reports[pageLetter53.Report-1]);
        }
        private static List<Watch53> CheckMail53(Courier53 m)
        {
            return m.Posts==null?new List<Watch53>():m.Posts();
        }
        private static Watch53 Here53(Courier53 m,string id)
        {
            return CheckMail53(m).FirstOrDefault(x=>x.Id==id);
        }
        public void ExecuteCourier53()
        {
            if(!CanStart42 || !Under50)return;
            if(book.Mail53.Locked){Tip("军书封存，请读取上次完整存档。");return;}
            Push50(()=>MailList53(book.Mail53));
        }
        private void MailList53(Courier53 m)
        {
            var posts=CheckMail53(m);
            int due=m.Letters.Count(m.Pending54);
            int tab=Tabs50("军书","待回","守城密令","沿途军情","分队军令","募兵令");
            bool drill=m!=book.Mail53;
            Flank50(drill?"沙盘演令":"军中信匣",tab==2?"各城守备":"往来军书",
                "未读 "+m.Unread+" 封    待回 "+due+" 封","受围 "+posts.Count(x=>x.Siege)+" 城","","驿");
            Explanation50=drill?"沙盘推演":"军书送抵";
            Aside50=drill?"离开演练即清空\n不调动实兵":"只报新信，不打断行军\n来信均存于此";
            if(tab==5){LevyBook55(m);return;}
            if(tab==4){Marches54(m);return;}
            if(tab==2)
            {
                Head50="守城密令    "+posts.Count+" 处";
                Subhead50="点城池定下常令。主将不在城中时，由在城副将代领。";
                foreach(var post in posts.OrderByDescending(x=>x.Siege).ThenBy(x=>x.Name))
                {
                    var s=post;var o=m.Order(s.Id);
                    if(o==null)continue;
                    Entry50(s.Name,s.Office+"  "+s.Commander+(s.Camp==""?"":"   ·   "+s.Camp),
                        (s.Siege?"受围    ":"驻军 "+s.Own+"    ")+o.Disposition,"定密令",
                        ()=>Rules53(m,s.Id),mark:s.Siege?"急":"守");
                }
                EmptyHint50="尚无本家城镇或城堡。可先在沙盘试令。";
                Foot50="未发令时守军自行决断。密令随城保留，城池易主即撤销。";
            }
            else
            {
                Head50=tab==0?"往来军书":tab==1?"待回军情":m.Quiet53?"沿途军情    只收急报与盯防回信":"沿途军情    各部见闻";
                Subhead50=tab==3?"点开独立分队的最新军情即可传令。军情所列为发信时的见闻。":"待回在前，同城以新报为准。点来信可直接批复。";
                foreach(var l in m.Letters.Where(x=>tab==0 || (tab==3?x.Kind==0:m.Pending54(x))).OrderByDescending(x=>x.Due).ThenByDescending(m.Pending54).ThenByDescending(x=>x.Number))
                {
                    var letter=l;
                    var track=m.Trace53(l);
                    bool danger=IsReturn54(l) && ActiveBattle54(m,l)!=null;
                    string action=Courier53.LevyLetter55(l) && m.Pending54(l)?"看军令":l.Due?"回令":l.Report>0?"查战报":l.Kind==0?"看军情":danger?"看战况":"拆阅";
                    string mark=Courier53.LevyLetter55(l)?"募":l.Due || danger?"急":IsReturn54(l)?"军":l.Kind==0?"探":l.Kind==Letter53.Grant?"令":l.Kind==Letter53.Battle?"战":"报";
                    string note=track!=null && track.Focus>m.Now53?"盯防中":l.Kind==0 && l.Policy==3?"急报":l.Reply;
                    Entry50(l.Name,(l.Read?"":"未读  ·  ")+l.Subject+"    "+l.From,l.Date+(note==""?"":"   "+note),
                        action,()=>LetterPage53(m,letter),mark:mark);
                    if(m.Pending54(l) || danger){entries50.Last().Pennant50=true;entries50.Last().Hanging50=true;}
                }
                if(tab==3)
                {
                    EmptyHint50="暂无军情。独立领军的家将、同伴与各城守军会送来见闻。";
                    Foot50="仅影响沿途军情。守城请示与已下达的盯防令照常送信。";
                    Actions50(m.Quiet53?"恢复常报":"只收急报",()=>{m.Quiet53=!m.Quiet53;Build50();},
                        "尽阅军情",m.Letters.Any(x=>x.Kind==0 && !x.Read)?(Action)(()=>{
                            foreach(var x in m.Letters.Where(x=>x.Kind==0))x.Read=true;
                            Build50("沿途军情已阅。");
                        }):null,drill?"":"沙盘演令",drill?null:(Action)Drill53);
                    return;
                }
                EmptyHint50=tab==1?"暂无待回军情。":"尚无来信。可先定下守城密令，或在沙盘试令。";
                Foot50="保留最近 240 封军书，未批的请示另留。可在分队军令中调整临敌方略。";
                Actions50("守城密令",()=>{leaf50.Tab=2;leaf50.Page=0;leaf50.Search="";Build50();},
                    "尽阅常报",m.Letters.Any(x=>!x.Read && !m.Pending54(x))?(Action)(()=>{
                        foreach(var x in m.Letters.Where(x=>!m.Pending54(x)))x.Read=true;
                        Build50("常报已阅，待回军书保留。");
                    }):null,drill?"":"沙盘演令",drill?null:(Action)Drill53);
                return;
            }
            if(!drill)Actions50("沙盘演令",Drill53);
        }
        private void Drill53()
        {
            var sim=new Courier53();
            var site=new Watch53{Id="drill",Name="宛城",Hour=102,Started=98,Siege=true,CanSeal=true,Office="主将",
                Commander="赵云",Chief="赵云",Deputy="吕阳",Camp="同甘营",Enemy="曹仁",Date="建安八年秋八月初五",Own=628,Foes=1270,Grain=5};
            sim.Posts=()=>new List<Watch53>{site};
            var o=sim.Observe(site);o.Policy=2;sim.Letters[0].Policy=2;
            sim.Letters[0].Body="曹仁率军抵城，西门已见敌骑。存粮仅余五日，敢问主公，宜守宜战？";
            sim.Clock53=()=>102;
            Simulate54(sim,site.Date);
            sim.ObserveIntel(99,site.Date,new[]{new Finding53{Id="scout",From="副将  吕阳",Area="博望",Subject="友军接战",Party="ly",Battle="bo",
                Body="行至博望，见夏侯惇领军与关平所部交锋。敌军人多，若主公欲援，宜早作决断。",Size=410,Own=136,Rank=3,Kind=3}});
            Push50(()=>MailList53(sim));
        }
        private void Rules53(Courier53 m,string id)
        {
            Push50(()=>{
                var s=Here53(m,id);
                if(s==null){Head50="已失去此城的调度权";return;}
                var o=m.Order(id);
                Tabs50("守城密令");
                Flank50(m==book.Mail53?"守城密令":"沙盘演令",o.Name,s.Office+"   "+s.Commander,o.Disposition,"","令");
                Explanation50=s.Camp==""?"城防":s.Camp;
                Aside50=(s.Siege?s.Strength:"驻军可战 "+s.Own+" 人")+"\n"+(s.Deputy==""?"副将未在城中":"副将  "+s.Deputy);
                Head50="常令    "+o.Rule;
                Subhead50=o.Mode==0?"点一项即颁令，下次围城仍沿用。":"已有临时回令。重颁常令即收回临时回令。";
                string[] rules={"由守军按军情自行决断","不许守军自行出城迎敌","遇围先守，等候主公回令",
                    "围兵少于 "+o.Limit+" 人，方准择机出战"};
                for(int i=0;i<4;i++)
                {
                    int policy=i;
                    bool chosen=policy==o.Policy && o.Mode==0;
                    Entry50(FortOrder53.Policies[i],rules[i],i==0?"仍送军情":i==3?"兵力未明时守城":"限陆上自动出击",
                        chosen?"生效中":"颁令",!chosen && (s.CanSeal || i==0)?(Action)(()=>Issue53(m,id,policy,o.Limit,o.Food)):null,
                        mark:chosen?"行":new[]{"自","守","请","战"}[i]);
                    if(chosen)
                    {
                        var row=entries50.Last();row.Pennant50=row.Hanging50=row.Active=true;
                    }
                }
                Entry50("出击界限",o.Limit+" 人","仅用于量敌出战","更改",()=>Edit53(m,o,true),mark:"兵");
                Entry50("缺粮急报",o.Food+" 日","受围时，余粮降到此日数即报","更改",()=>Edit53(m,o,false),mark:"粮");
                Foot50=s.CanSeal?"准战后仍由守将衡量战力。主公亲自在场时，沿用亲征指挥。":"当前不能约束出击，城防听从原有调度。仍可收取军情。";
                var last=m.Letters.LastOrDefault(x=>x.Place==id && x.Due);
                if(last!=null)Actions50("待回军书",()=>LetterPage53(m,last));
            });
        }
        private void Edit53(Courier53 m,FortOrder53 o,bool limit)
        {
            Question50("核定",limit?"输入 1 至 99999 的围兵人数。仅在量敌出战时使用。":"余粮降到几日时来报？输入 1 至 90。",answer=>{
                int n;
                if(!Int32.TryParse(answer,NumberStyles.None,CultureInfo.InvariantCulture,out n) || n<1 || n>(limit?99999:90))
                {Build50("超出可填范围，原密令未改。");return;}
                Issue53(m,o.Id,o.Policy,limit?n:o.Limit,limit?o.Food:n);
            },true);
        }
        private void Issue53(Courier53 m,string id,int policy,int limit,int food)
        {
            var s=Here53(m,id);var o=m.Order(id);
            if(s==null || o==null || !s.CanSeal && policy!=0){Build50("城防有变，未下令。");return;}
            Build50(m.ChangeOrder(o,s,policy,limit,food)?"密令已下达"+s.Name+"。":"仍用原令。");
        }
        private void LetterPage53(Courier53 m,Letter53 letter)
        {
            letter.Read=true;
            if(Courier53.LevyLetter55(letter))
            {
                var order=m.Levy.Orders.FirstOrDefault(x=>x.Key==letter.Place);
                if(order!=null)Push50(()=>Progress55(m,order));
                else Push50(()=>Receipt55(m,letter));
                return;
            }
            if(IsReturn54(letter)){Push50(()=>ReturnPage54(m,letter));return;}
            if(letter.Kind==0){Push50(()=>ScoutLetter53(m,letter));return;}
            Push50(()=>{
                var s=Here53(m,letter.Place);var o=m.Order(letter.Place);
                bool drill=m!=book.Mail53;
                bool active=m.Active(letter,o,s);
                bool answer=active && letter.Due && !s.Player && !s.Fighting && s.CanSeal;
                pageLetter53=letter;
                Flank50(drill?"沙盘演令":"军中信匣",letter.Name,letter.Kind==Letter53.Grant?"主公手令":letter.Subject,
                    active?o.Disposition:letter.From,"","书");
                Explanation50=active?s.Office+"   "+s.Commander:letter.Date;
                Aside50=active?(s.Deputy!=""?"副将  "+s.Deputy+"\n":"")+(o.Relief!=""?o.ReliefName+"驰援中":s.Camp):
                    (letter.Reply==""?"军书存查":letter.Reply);
                SealText53=letter.Due?"急":letter.Kind==Letter53.Grant?"令":"报";
                LetterHead53=Clip(letter.Name,7)+"  ·  "+letter.Subject;
                LetterDate53=letter.Date;
                Garrison53=letter.Own>0?letter.Own+" 人":"未详";
                Enemy53=letter.Foes>0?letter.Foes+" 人":"未详";
                Supplies53=letter.Grain<0?"未详":letter.Grain==0?"不足一日":letter.Grain+" 日";
                MessageBody53=Clip(letter.Body,68);
                Signed53=Clip(letter.From,16)+(letter.Kind==Letter53.Grant?"  令":"  谨报");
                Instruction53=!active?"发信时常令    "+FortOrder53.Policies[letter.Policy]:
                    s.Player?"主公亲临，城防由主公指挥。":!s.CanSeal?"此时由守军自行决断。":
                    s.Own!=letter.Own || s.Foes!=letter.Foes?"最新军情    "+s.Strength:
                    s.Fighting?"眼下两军正在交锋":o.Decide(s.Foes)==1?"奉令守城    未得主公准许，守军不自行出击。":
                    o.Decide(s.Foes)==2?"准战候机    守将仍须衡量双方战力。":"守将自行决断    可下令约束本次战守。";
                Return53=letter.Reply!=""?"批复    "+letter.Reply:!active?"此信存查，无须回令。":
                    s.Player?"主公亲临，战守自决。":s.Fighting?"守军正在接战，战毕再议。":!s.CanSeal?"当前无法接管出城决策。":
                    letter.Due?"请主公示下，本次批复至解围为止。":"军情已报。";
                Foot50=drill?"沙盘演练，不调动实兵。返回主信匣即结束。":answer?
                    "准战仅许择机出击。调援另发军令，可与坚守并行。":"军书所列兵力、存粮为发信时所报。";
                Action aid=active && o.Relief==""?(Action)(()=>Reinforce53(m,letter)):null;
                if(answer)Actions50("坚守城池",()=>Respond53(m,letter,1),"准其出战",()=>Respond53(m,letter,2),"调部驰援",aid);
                else Actions50("返回信匣",()=>Pop50(),"守城密令",s!=null?(Action)(()=>Rules53(m,s.Id)):null,"调部驰援",aid);
            });
        }
        private void ScoutLetter53(Courier53 m,Letter53 l)
        {
            pageLetter53=l;
            var track=m.Trace53(l);int hour=m.Now53;
            bool watching=track!=null && track.Focus>hour;
            bool canWatch=m.MayDirect53 && track!=null && (watching || l.Hour==track.Hour && hour>=l.Hour && hour-l.Hour<24);
            int age=Math.Max(0,hour-l.Hour);
            var prior=m.Letters.LastOrDefault(x=>x.Kind==0 && x.Trail==l.Trail && x.Number<l.Number);
            var next=m.Letters.LastOrDefault(x=>x.Kind==0 && x.Trail==l.Trail && x.Number>l.Number);
            Flank50(m==book.Mail53?"沿途军情":"沙盘演令",l.Name,l.Subject,l.Policy==3?"急报":"探报","","探");
            Explanation50="报信人";
            Aside50=Clip(l.From,16)+"\n"+(watching?"盯防中":"");
            SealText53=l.Policy==3?"急":"探";
            LetterHead53=Clip(l.Name,7)+"  ·  "+l.Subject;
            LetterDate53=l.Date;
            Garrison53=l.Own>0?l.Own+" 人":"未详";
            Enemy53=l.Foes>0?"约 "+l.Foes+" 人":"未详";
            Supplies53=age==0?"刚刚":age<24?age+" 小时":age/24+" 日";
            MessageBody53=Clip(l.Body,85);
            Signed53=Clip(l.From,19)+"  谨报";
            Instruction53=next!=null?"又有新报    "+next.Name+"  ·  "+next.Subject:
                prior!=null?"前报    "+prior.Name+"  ·  "+prior.Subject+(prior.Foes>0?"    敌约 "+prior.Foes+" 人":""):
                "此为首次来报，敌军多寡以当时所见为准。";
            Return53=!m.MayDirect53?"此时无法传令，军情仍可查阅。":
                watching?"盯防令尚余 "+(track.Focus-hour)+" 小时。再见此军，每隔六小时续报。":
                next!=null?"请从最新一封军情下达盯防令。":
                !canWatch?"敌踪已久，留待再探。":"可命各部盯防一日。失去踪迹时不再续报。";
            FieldButton54(m,l);
            var link=next??prior;
            Actions50(watching?"停止盯防":"盯防一日",canWatch?(Action)(()=>{
                if(m.Follow53(l,!watching))Build50(watching?"盯防令已撤。":"已嘱各部留意此军。");
                else Build50("军情有变，请重查来信。");
            }):null,"返回信匣",()=>Pop50(),link==null?"":next!=null?"最新军情":"前次军情",
                link==null?null:(Action)(()=>{Pop50();LetterPage53(m,link);}));
        }
        private void Respond53(Courier53 m,Letter53 l,int mode)
        {
            var s=Here53(m,l.Place);
            bool ok=s!=null && s.CanSeal && m.ReplyTo(l,s,mode);
            Build50(ok?"已回令，守将回执已入信匣。":"军情已变，未重复下令。");
        }
        private void Reinforce53(Courier53 m,Letter53 letter)
        {
            Push50(()=>{
                var s=Here53(m,letter.Place);var o=m.Order(letter.Place);
                bool drill=m!=book.Mail53;
                Tabs50("调部驰援");
                Flank50(drill?"沙盘演令":"援军调令",letter.Name,"守将   "+letter.From,"请援","","援");
                Head50="择一部驰援"+letter.Name;
                Subhead50="仅列本家可调的同伴分队。点将后核对，路程按行军速度估计。";
                EmptyHint50="暂无可调分队。须由同伴独立领军，且有陆路可达。";
                if(!m.Active(letter,o,s) || o.Relief!=""){EmptyHint50="军情已变，请返回信匣。";return;}
                var options=drill?new[]{new Relief53.Option{Id="drill1",Name="黄忠所部",Detail="可战 136 人    陆路约 8 小时"},
                    new Relief53.Option{Id="drill2",Name="马超所部",Detail="可战 241 人    陆路约 1 日"}}:Relief53.Options(s.Site);
                foreach(var option in options)
                {
                    if(m.Assigned54(option.Id))continue;
                    var x=option;
                    Entry50(x.Name,x.Detail,"驰援"+s.Name,"调遣",()=>Question50("发令","调"+x.Name+"驰援"+s.Name+"？现有行军目标将会改变。",
                        ignored=>Send53(m,letter,x)),mark:Initial41(x.Name));
                }
                Foot50="分队实际行军，途中或被截击或改道。抵近、接战或中断均另报。";
            });
        }
        private void Send53(Courier53 m,Letter53 l,Relief53.Option x)
        {
            var s=Here53(m,l.Place);var o=m.Order(l.Place);
            if(!m.Active(l,o,s) || o.Relief!="" || m.Assigned54(x.Id))
            {Pop50("原围城已变或已调援，未重发。");return;}
            string note=x.Name+"已奉命驰援。";
            if(m==book.Mail53 && !Relief53.Send(s.Site,x.Id,out note)){Build50(note);return;}
            o.Relief=x.Id;o.ReliefName=x.Name;o.ReliefAt=s.Hour;
            m.Write(o,s,Letter53.Relief,"援军奉令",note);
            Pop50("援令已下，战守仍可另行批复。");
        }
    }
}
