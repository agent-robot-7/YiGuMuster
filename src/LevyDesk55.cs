using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private void OpenLevy55(CorpsUnit u)
        {
            var m=book.Mail53;
            var current=m.Levy.Orders.FirstOrDefault(x=>x.Camp==book.Corps.IndexOf(u));
            if(current!=null){Push50(()=>Progress55(m,current));return;}
            var plan=m.Marshal55==null?new LevyPlan55{Problem="请在大地图上开令"}:m.Marshal55.Plan55(u);
            Draft55(u,plan);
        }
        internal void Draft55(CorpsUnit u,LevyPlan55 plan)
        {
            Push50(()=>RenderLevy55(u,plan));
        }
        private void RenderLevy55(CorpsUnit u,LevyPlan55 plan)
        {
            var o=plan.Order;
            int tab=Tabs50("定点募兵","巡回募兵","按缺额补兵");
            o.Roving=tab!=0;
            if(o.Refill!=(tab==2)){o.Refill=tab==2;o.Kind=o.Unit="";o.Count=5;}
            CampFlank50=true;
            Flank50("募兵令",u.Name,String.IsNullOrEmpty(u.ChiefName)?"尚缺主将":"主将   "+u.ChiefName,
                o.Temporary?"随主队出发":"独立分队","","募");
            Explanation50=o.Temporary?"临时分兵":"原队领令";
            Aside50=o.Temporary?"行粮 15 袋    军资 "+plan.Advance+"\n另计募兵钱，余粮随队归还":"分队空位 "+plan.Space+" 人\n只交接此令新募的将士";
            Head50=tab==2?"按本营阵亡缺额补兵":tab==1?"择一地起行，巡募周边":"指定一处，募足即归";
            Subhead50=tab==2?"按阵亡时的兵种逐批补入，每个缺额只补一次。起点与附近五处均可招募。":
                tab==1?"先往指定地点，再访附近至多五处。兵源不足时，主将将来信请示。":"只在选定城镇或村庄募兵。未满额可经信匣准许巡募。";
            if(!String.IsNullOrEmpty(plan.Problem) || book.Mail53.Levy.Locked)
            {
                Head50="暂缓发令";Subhead50=book.Mail53.Levy.Locked?"募兵簿封存，请保留原存档。":plan.Problem;
                EmptyHint50=String.IsNullOrEmpty(u.ChiefId)?"返回「部曲」，在「军职任免」任命主将。":"主将可带独立分队领令，或从主队带护兵临时出发。";
                Foot50="信匣可查询其他营的军令与回信。";
                Actions50("查募兵簿",()=>Push50(()=>MailList53(book.Mail53),5));return;
            }
            var site=plan.Sites.FirstOrDefault(x=>x.Id==o.Site);
            Entry50(site==null?"选择募兵地点":site.Name,site==null?"本势力的城镇与村庄，按远近排列":site.Town?"城镇  ·  本势力":"村庄  ·  本势力",
                site==null?"":site.Stock.Count+" 名候选","选地点",()=>Push50(()=>Sites55(plan)),mark:"地");
            Entry50(o.Kind==""?"指定兵种":o.Unit,o.Kind==""?(o.Refill?"从本营尚未补齐的缺额中选":"点开查看各地兵源"):"只募此兵种，替用其他兵须另请示",
                site==null || o.Kind==""?"":"当地候选 "+site.Stock.Count(x=>x==o.Kind)+" 人","选兵种",
                ()=>Push50(()=>Kinds55(u,plan),!o.Refill && (site==null || site.Stock.Count==0)?1:0),mark:"兵",image:Likeness55(o.Kind));
            int max=o.Refill?Math.Min(500,book.Mail53.Levy.Gaps(book,u).Count(x=>x.Kind==o.Kind)):500;
            Entry50(o.Refill && o.Kind==""?"待选兵种":o.Count+" 人",o.Refill?"按此兵种缺额核定，允许少募":"以成功入伍人数为准，伤亡不再追补",
                o.Refill?"未补 "+max+" 人":"至多 500 人","改人数",()=>Number55("人数",max,n=>o.Count=n),mark:"额");
            Entry50(o.Budget+" 钱","逐人据实支用，不预扣整笔募资","不含军饷和行粮","改预算",()=>Number55("募兵钱",99999999,n=>o.Budget=n),mark:"资");
            Entry50(o.Days+" 日","自发令起算，期满即停募回师","含路程和等候","改期限",()=>Number55("天数",90,n=>o.Days=n),mark:"期");
            if(o.Temporary)
            {
                Entry50(o.Guards.Count==0?"挑选护兵":o.Guards.Count+" 名护兵","从主队点选可战将士，随主将出发与归队",
                    "至少 1 人","选护兵",()=>PickMany41("募兵令 · 挑选护兵",book.All.Where(book.CanGuard55),list=>{
                        o.Guards=list.Select(x=>x.No).ToList();Build50();},"拨作护兵",p=>p.Unit+"   "+p.Name),mark:"护");
            }
            else Entry50(u.ChiefName+"所部","沿用现有分队，不调走主队士兵","余 "+plan.Space+" 个空位",mark:"将");
            Foot50="新兵当场登记入营。归队时只接回实有将士，若主队已满则等候交接。";
            Actions50("核发军令",()=>{
                if(site==null || o.Kind=="" || o.Temporary && o.Guards.Count==0 || o.Count>max)
                {Build50(site==null?"请先选募兵地点。":o.Kind==""?"请指定兵种。":o.Count>max?"所需人数超过缺额。":"请挑选护兵。");return;}
                Question50("发令",u.ChiefName+"赴"+o.Place+(o.Roving?"一带":"")+"募"+o.Unit+" "+o.Count+" 人，限 "+o.Days+" 日、"+o.Budget+" 钱。\n"+
                    (o.Temporary?"另拨护兵 "+o.Guards.Count+" 人、谷物 15 袋、军资 "+plan.Advance+" 钱。军资归主将。":"沿用原分队，主队无需另拨护兵。"),x=>{
                        var m=book.Mail53;
                        string issue=m.Marshal55==null?"未连接行军地图。":m.Marshal55.Issue55(plan,u);
                        if(issue!=null){Build50(issue);return;}
                        leaf50.Build=()=>Progress55(m,o);leaf50.Tab=0;Build50("军令已下，信匣可查。");
                    });
            },"查募兵簿",()=>Push50(()=>MailList53(book.Mail53),5));
        }
        private string Likeness55(string kind)
        {
            if(String.IsNullOrEmpty(kind))return "";
            try{return art.Portrait(kind,1)??"";}catch(Exception){return "";}
        }
        private void Number55(string name,int max,Action<int> set)
        {
            if(max==0){Build50("请先选择有缺额的兵种。");return;}
            Question50("核定","请填写"+name+"，范围 1 至 "+max+"。",v=>{
                int n;
                if(!Int32.TryParse(v,out n) || n<1 || n>max){Build50("请输入 1 至 "+max+" 的整数。");return;}
                set(n);Build50();
            },true);
        }
        private void Sites55(LevyPlan55 plan)
        {
            var o=plan.Order;
            int tab=Tabs50("全部","城镇","村庄","有此兵种");
            CampFlank50=true;
            Flank50("募兵地点",o.Name,o.ChiefName+"领令",o.Roving?"巡回募兵":"定点募兵","","地");
            Explanation50="所募兵种";Aside50=o.Kind==""?"尚未指定\n可先选地点":o.Unit+"   "+o.Count+" 人";
            Head50=o.Roving?"选择巡募起点":"选择募兵地点";
            Subhead50="从主将所在处由近到远排列。列出当前兵源，抵达时以当地实有兵员为准。";
            foreach(var s in plan.Sites)
            {
                int match=s.Stock.Count(id=>id==o.Kind);
                if(tab==1 && !s.Town || tab==2 && s.Town || tab==3 && match==0)continue;
                var x=s;
                Entry50(s.Name,s.Stock.Count==0?"暂缺兵源":String.Join("、",s.Stock.Distinct().Take(3).Select(k=>plan.Troops[k])),
                    o.Kind==""?"可募 "+s.Stock.Count+" 人":"所需兵种 "+match+" 人",o.Site==s.Id?"已选":"定于此地",
                    ()=>{o.Site=x.Id;o.Place=x.Name;Pop50();},mark:s.Town?"城":"村");
            }
            EmptyHint50=o.Kind==""?"先指定兵种，再查有此兵种的地点。":"目前没有匹配的兵源，可改选其他兵种。";
            Foot50="仅列本势力未遇袭的城镇、村庄。发令前还会核对陆路。";
        }
        private void Kinds55(CorpsUnit u,LevyPlan55 plan)
        {
            var o=plan.Order;var s=plan.Sites.FirstOrDefault(x=>x.Id==o.Site);
            int tab=o.Refill?Tabs50("本营缺额"):Tabs50("当地兵源","各地兵源","本营兵种");
            CampFlank50=true;
            Flank50("指定兵种",o.Name,o.ChiefName+"领令",s==null?"尚未定地点":s.Name,"","兵");
            Explanation50="招募规则";Aside50="兵种须与军令相符\n无兵可募时来信请示";
            Head50=o.Refill?"选择待补兵种":"选择要招募的士卒";
            Subhead50="按当前可募人数排列。指定兵种后，可在地点页查看哪里有此兵种。";
            var pool=plan.Sites.SelectMany(x=>x.Stock).GroupBy(x=>x).ToDictionary(g=>g.Key,g=>g.Count());
            var local=(s==null?new List<string>():s.Stock).GroupBy(x=>x).ToDictionary(g=>g.Key,g=>g.Count());
            var labels=new Dictionary<string,string>(plan.Troops);
            var needs=(o.Refill?book.Mail53.Levy.Gaps(book,u):book.CorpsMembers(u)).GroupBy(x=>x.Kind)
                .ToDictionary(g=>g.Key,g=>g.ToList());
            foreach(var pair in needs)labels[pair.Key]=pair.Value[0].Unit;
            var ids=o.Refill || tab==2?needs.Keys.AsEnumerable():tab==0?local.Keys.AsEnumerable():pool.Keys.AsEnumerable();
            foreach(var k in ids.OrderByDescending(x=>local.ContainsKey(x)?local[x]:0)
                .ThenByDescending(x=>pool.ContainsKey(x)?pool[x]:0).ThenBy(x=>labels[x]))
            {
                var id=k;int count=pool.ContainsKey(k)?pool[k]:0;
                int here=local.ContainsKey(k)?local[k]:0;
                var f=UnitFacet.Lookup(k);
                Entry50(labels[k],f.Category+(f.Tier>0?"  ·  "+f.Tier+" 阶":"")+"   "+f.CultureName,
                    (o.Refill?"缺 "+needs[k].Count+" 人    ":s==null?"":"当地 "+here+"    ")+"各地 "+count,
                    o.Kind==k?"已选":"选定",()=>{o.Kind=id;o.Unit=labels[id];if(o.Refill)o.Count=Math.Min(500,needs[id].Count);Pop50();},
                    mark:"兵",image:Likeness55(k));
            }
            EmptyHint50=o.Refill?"本营暂无待补的阵亡缺额。":"当地暂缺兵员，可查看「各地兵源」。";
            Foot50="若各地均无此兵种，主将只能等候或请示，不能凭空募得精锐。";
        }
        private void LevyBook55(Courier53 m)
        {
            var orders=m.Levy.Orders;
            CampFlank50=true;
            Flank50("军中信匣","募兵簿","奉令 "+orders.Count+" 营","待回 "+orders.Count(o=>o.Pending!=0)+" 封","","募");
            Explanation50="发令处";Aside50="部曲  ·  选定一营\n点「募兵令」";
            Head50="各营募兵进度";Subhead50="点营名可查所募人员、批复来信或命主将回师。";
            foreach(var order in orders.OrderByDescending(x=>x.Pending!=0).ThenByDescending(x=>x.Batch))
            {
                var o=order;
                Entry50(o.Name,o.Summary,o.ChiefName+"  ·  "+o.Status,o.Pending!=0?"查请示":"查军令",()=>Push50(()=>Progress55(m,o)),mark:"募");
                entries50.Last().Pennant50=true;entries50.Last().Hanging50=o.Pending!=0;
            }
            foreach(var l in m.Letters.Where(x=>Courier53.LevyLetter55(x) && !orders.Any(o=>o.Key==x.Place))
                .OrderByDescending(x=>x.Number).GroupBy(x=>x.Place).Select(g=>g.First()))
            {
                var past=l;
                Entry50(l.Name,l.Subject+"    "+l.From,l.Date,"阅回执",()=>LetterPage53(m,past),mark:"结");
            }
            EmptyHint50=m.Levy.Locked?"募兵簿未能核验，已暂停调遣。":"暂无募兵令。可从「部曲」选营发令。";
            Foot50="归队只接回该批在册将士。已结军令留最近一封回执，往来详情见军书。";
        }
        private void Progress55(Courier53 m,Levy55 o)
        {
            int tab=Tabs50("军令","新募将士","随行护兵","往来军书");
            CampFlank50=true;
            Flank50("募兵令",o.Name,"主将   "+o.ChiefName,"第 "+o.Batch+" 批","","募");
            Explanation50=o.Status;Aside50="已募 "+o.Hired.Count+" / "+o.Count+" 人\n已支 "+o.Spent+" / "+o.Budget+" 钱";
            if(!m.Levy.Orders.Contains(o)){Head50="此令已结";EmptyHint50="请返回信匣查阅回执。";return;}
            if(tab==3)
            {
                Head50="往来军书";Subhead50="最新来信在前。";
                foreach(var l in m.Letters.Where(x=>x.Place==o.Key).OrderByDescending(x=>x.Number))
                {var x=l;Entry50(l.Subject,l.Date,l.Reply,"拆阅",()=>{l.Read=true;Push50(()=>Receipt55(m,x));},mark:"书");}
                return;
            }
            if(tab==1 || tab==2)
            {
                Head50=tab==1?"本批新募将士":"随行护兵";
                Subhead50="显示当前军籍，调离、伤亡与归队照实记录。";
                foreach(var p in (tab==1?o.Hired:o.Guards).Select(ByNumber).Where(p=>p!=null))
                    Entry50(p.Name,p.Number+"   "+p.Unit,p.State,p:p);
                EmptyHint50=tab==1?"本批尚未募得士卒。":"本令沿用原分队，未从主队拨兵。";return;
            }
            Head50=o.Status+"    "+o.ChiefName+"所部";
            Subhead50=o.Note;
            Entry50(o.Place,o.Roving?"巡募周边  ·  至多 "+Math.Min(o.Hold==0?6:12,o.Route.Count)+" 处":"定点募兵",
                o.Back?"正向主队会合":"余 "+Math.Max(0,o.Until-m.Now53)+" 时","",mark:"地");
            Entry50(o.Unit,o.Similar?"已准同阶同类替补":o.Refill?"按阵亡缺额补兵":"只募指定兵种","已募 "+o.Hired.Count+" / "+o.Count+" 人",mark:"兵",image:Likeness55(o.Kind));
            Entry50("钱粮交接",o.Cost,o.Temporary?"含护兵 "+o.Guards.Count+" 人":"原队领令",mark:"资");
            bool pending=o.Pending!=0 && !o.Back;
            if(pending)
            {
                var letter=m.Letters.FirstOrDefault(x=>x.Number==o.Pending);
                if(letter!=null)letter.Read=true;
                Entry50("再候一日","等候新兵补入，再按原令招募","期满即回","批复",()=>Respond55(m,o,0),mark:"候");
                if(o.Hold==0 && o.Route.Count>1)Entry50("扩大巡募","准赴起点及附近至多十二处","兵种要求不变","批复",()=>Respond55(m,o,1),mark:"巡");
                if(!o.Similar)Entry50("准募同类","允许同阶、同类别的兵种替补","预算不变","批复",()=>Respond55(m,o,2),mark:"允");
            }
            Foot50=o.Back?"主队须留足空位。若交接受阻，请先处理来信所述问题，稍后自动重试。":
                pending?"点上方任一批复立即送令。未予批复时，到期即回。":"期满、钱尽或分队满员时收兵。主将遇敌仍可能受伤或被俘。";
            Actions50(o.Back?"":"立即回师",o.Back?null:(Action)(()=>Respond55(m,o,3)),
                "自行接管",()=>Question50("接管","撤销催调，现有分队与实兵留在原地，由你自行管理。已用军资不退。",x=>{
                    bool ok=m.Marshal55!=null && m.Marshal55.Release55(o);
                    if(ok)Pop50("已停止催调。");else Build50("暂不能交接，请稍后再试。");
                }));
        }
        private void Respond55(Courier53 m,Levy55 o,int action)
        {
            Build50(m.Reply55(o,action)?"已遣使传令。":"军情有变，未下达新令。");
        }
        private void Receipt55(Courier53 m,Letter53 l)
        {
            pageLetter53=l;
            Flank50("募兵回执",l.Name,l.From,l.Date,"","募");
            SealText53="募";LetterHead53=l.Subject;LetterDate53=l.Date;
            Signed53=l.From+"   谨报";Garrison53=l.Own+" 人";Enemy53=l.Foes+" 人";Supplies53="第 "+l.Place.Substring(7)+" 批";
            MessageBody53=l.Body;Instruction53=l.Reply==""?"军书存照":l.Reply;
            Return53=m.Levy.Orders.Any(x=>x.Key==l.Place)?"当前军令仍在执行，返回募兵簿可查进度。":"此令已结。";
        }
    }
}
