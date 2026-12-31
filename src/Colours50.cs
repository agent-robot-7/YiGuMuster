using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        internal static readonly string[] BannersList50={"初捷开牙","百阵长旌","连营二十捷","摧城铁旗","十围不坠",
            "夺节破军","余烬再燃","横扫千军","从龙开国"};
        internal static readonly string[] BannerRules50={"本营初次得胜","实战满一百场","连胜二十场","攻城十捷",
            "守城十捷","累计击败敌将三十人次","一战折损过半，补足后再胜","累计斩敌一千人","立国之日仍有将士在籍"};
        private static readonly HashSet<string> Personal50=new HashSet<string>(new[]{"沙场健卒","初破强敌","初露锋芒","浴血老兵","陷阵先锋",
            "摧锋锐士","铁壁卫士","九死一生","折将先锋","破军骁将","百战老卒","百人斩","孤城磐石","万夫莫敌","精锐克星","开国元勋",
            "千人斩","遗甲传心","将才初显","以身作则","爱兵如子","一军之胆","布衣封将","雪刃报故","忠烈可风","阵前死节","追授什长","追授屯长","追授队率","追授副将","追授主将","追授大将军","师徒合璧","为师雪恨","学有所成","开宗授业","继承遗志"});
        internal static bool Victory50(ReportHeading h){return h.Result=="胜利" || h.Result=="敌军撤退";}
        internal bool StandardTitle50(string name)
        {
            return BannersList50.Contains(name) || Banners50.Values.Any(x=>x.Honors.Any(y=>y.Title==name));
        }
        internal string Bestow50(CorpsUnit u,string title,string date)
        {
            if(Lock40 || !Corps.Contains(u))return "营籍有变，未授旗号。";
            title=(title??"").Trim();var b=Colours50(u);
            if(title.Length<1 || title.Length>8 || !RosterVM.AllowedText(title))return "旗号限一至八字，请去掉特殊标记。";
            if(Personal50.Contains(title) || SkillNames40.Contains(title) || All.Any(x=>x.CustomTitle==title || x.Badges.Contains(title)))
                return "此号已用于个人，请另赐营号。";
            if(BannersList50.Contains(title))return "此号须凭战功取得，请另赐营号。";
            if(b.Honors.Any(x=>x.Title==title))return "本营已有此号，请直接选用。";
            if(b.Honors.Count(x=>x.Custom)>=64)return "本营已存六十四道赐号。";
            b.Honors.Add(new Citation50{Title=title,Date=date,Reason="主公亲授",Custom=true});
            b.Chosen=title;
            return null;
        }
        private void Flag50(CorpsUnit u,int id,string date,int n)
        {
            var b=Colours50(u);string name=BannersList50[id];
            if(b.Honors.Any(x=>x.Title==name))return;
            b.Honors.Add(new Citation50{Title=name,Date=date,Battle=n,Reason=BannerRules50[id]});
            if(n>=0)Reports[n].Standards50.Add(u.Name+" · "+name);
        }
        internal void Kingdom50(string date)
        {
            if(!Lock40)foreach(var u in Corps)if(CorpsMembers(u).Any(p=>p.Founder))Flag50(u,8,date,-1);
        }
        private void Collect50(CorpsUnit u,WarReport r,ReportHeading h,int n,List<WarRow> rows)
        {
            if(rows.Count==0)return;
            var b=Colours50(u);
            b.Battles++;b.Kills+=rows.Sum(x=>(long)x.TotalKills);
            b.Heroes+=rows.Sum(x=>x.Officers.Length);
            int dead=rows.Count(x=>x.Dead);
            if(Victory50(h))
            {
                b.Streak++;b.Victories++;
                if(h.Action.Contains("攻城"))b.Sacked++;
                if(h.Action.Contains("守城"))b.Defended++;
                if(b.Victories==1)Flag50(u,0,r.Date,n);
                if(b.Rebuild>0 && rows.Count-dead>=b.Rebuild){Flag50(u,6,r.Date,n);b.Rebuild=0;}
            }
            else b.Streak=0;
            if(rows.Count>=5 && dead*2>=rows.Count)b.Rebuild=Math.Max(b.Rebuild,rows.Count);
            if(b.Battles==100)Flag50(u,1,r.Date,n);
            if(b.Streak==20)Flag50(u,2,r.Date,n);
            if(b.Sacked==10)Flag50(u,3,r.Date,n);
            if(b.Defended==10)Flag50(u,4,r.Date,n);
            if(b.Heroes>=30)Flag50(u,5,r.Date,n);
            if(b.Kills>=1000)Flag50(u,7,r.Date,n);
        }
        // Old reports already include precise [from,until) membership but no
        // trustworthy per-battle office or specialty. Only the unit earns credit.
        private void Legacy50()
        {
            Settled50=settledHall40;
            // Existing 4.x scores are reliable aggregate totals. Never infer
            // identities or exposure counts from these, or re-credit a battle.
            foreach(var pair in CommandScores40)
            {
                var old=pair.Value;
                if(pair.Key<1 || pair.Key>All.Count || old.Battles<=0 || old.Battles>Settled50)continue;
                var history=Officer50(All[pair.Key-1],true);
                history.Led=old.Battles;history.Steady=old.Safe;history.Kills=old.Kills;
                history.EarlierLoss=old.Loss;
            }
            ObservePosts50("旧籍在任");
            for(int n=0;n<Settled50;n++)
            {
                var r=Reports[n];var h=new ReportHeading(r);
                foreach(var u in Corps)
                    Collect50(u,r,h,n,r.Rows.Where(x=>Actual50(x) && Serving50(u,x.No,n)).ToList());
            }
        }
        internal List<Person> Successors50(Leader50 l,Command40 board,int key)
        {
            if(l==null || board==null || key<0 || !board.Posts.ContainsKey(key))return new List<Person>();
            return Group40(board,key).Where(x=>x.No!=l.No && !x.Wounded && CanAppoint42(board,key,x)==null)
                .OrderByDescending(x=>l.Followers.ContainsKey(x.No)?l.Followers[x.No].Shared:0)
                .ThenByDescending(x=>x.CombatCount).ThenByDescending(x=>x.TotalKills).ThenBy(x=>x.No).ToList();
        }
        internal string RememberFallen50(Person p,bool promote,string date)
        {
            var l=Officer50(p);
            if(Lock40 || l==null || l.Death<0 || !IsMartyr(p))return "请先核对阵亡军官的军籍。";
            string[] ranks={"什长","屯长","队率","副将","主将","大将军"};
            string title=promote?"追授"+ranks[Level50(l.LastPost)]:"忠烈可风";
            if(p.Extra40.Contains(title))return "已追授，无须再办。";
            if(p.Extra40.Count>=100)return "本页勋录已满。";
            Award40(p,title,date);
            return null;
        }
    }
}
