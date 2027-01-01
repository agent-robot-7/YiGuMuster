using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    internal sealed partial class Courier53
    {
        internal MusterBehavior Marshal55;
        internal LevyState55 Levy=new LevyState55();
        internal static bool LevyLetter55(Letter53 letter)
        {return letter!=null && letter.Kind==Letter53.Receipt && letter.Place.StartsWith("levy55/",StringComparison.Ordinal);}
        internal void Signal55(Levy55 o,string title,string text,bool request=false)
        {
            var previous=Letters.FirstOrDefault(x=>x.Number==o.Pending);
            if(previous!=null){previous.Closed=true;if(previous.Reply=="")previous.Reply="另有新令";}
            o.Pending=0;o.Note=text;
            var l=Write(new FortOrder53{Id=o.Key,Name=o.Name},new Watch53{Hour=Now53,
                Date=Date54==null?"":Date54(),Commander=o.ChiefName,Own=o.Hired.Count,Foes=o.Count},
                Letter53.Receipt,title,text+"\n"+o.Summary+"\n"+o.Cost);
            if(request)o.Pending=l.Number;
        }
        internal bool Reply55(Levy55 o,int action)
        {
            if(o==null || Levy.Locked || !MayOrder54 || !Levy.Orders.Contains(o) || action<0 || action>3 ||
                o.Back || (action!=3 && (o.Pending==0 || o.Until<=Now53)))return false;
            var l=Letters.FirstOrDefault(x=>x.Number==o.Pending);
            if(l!=null){l.Read=l.Closed=true;l.Reply=new[]{"再候一日","扩大巡募","准募同类","即刻归队"}[action];}
            o.Pending=0;o.Next=Now53;o.Note="";
            if(action==0)o.Next=Math.Min(Now53+24,o.Until);
            if(action==1){o.Roving=true;o.Hold=Math.Max(1,Now53);o.Cursor=0;o.Next=Now53;}
            if(action==2)o.Similar=true;
            if(action==3){o.Back=true;o.Next=Now53+48;Signal55(o,"奉令回师","已传令停募，待道路畅通后向主队会合。");}
            return true;
        }
    }
    internal sealed class LevyState55
    {
        internal bool Locked;
        internal int Next=1;
        internal readonly HashSet<int> Filled=new HashSet<int>();
        internal readonly List<Levy55> Orders=new List<Levy55>();
        internal List<Person> Gaps(Book b,CorpsUnit u)
        {
            return b.CorpsMembers(u,true).Where(p=>u.Last[p.No].Until<0 && Book.IsMartyr(p) &&
                p.Exit!=Commission.Granted && !Filled.Contains(p.No)).OrderByDescending(p=>p.No).ToList();
        }
    }
    // Orders contain stable identities, never native party or roster references.
    internal sealed class Levy55
    {
        internal int Batch,Camp,Count=5,Budget=5000,Spent,Days=14,Until,Next,Pending,Cursor,Handed,Hold;
        internal bool Temporary,Back,Roving,Similar,Refill;
        internal string Party="",Chief="",ChiefName="",Name="",Site="",Place="",Kind="",Unit="",Note="";
        internal List<int> Guards=new List<int>(),Hired=new List<int>(),Gaps=new List<int>(),Waiting=new List<int>();
        internal List<string> Route=new List<string>();
        internal string Key {get{return "levy55/"+Batch;}}
        internal string Summary {get{return Place+" · "+Unit+"    已募 "+Hired.Count+" / "+Count+" 人";}}
        internal string Cost {get{return "已支 "+Spent+" / "+Budget+" 钱    已交接 "+Handed+" 人";}}
        internal string Status {get{return Back?(Pending>0?"待交接":"回师中"):Pending!=0?"待批复":Roving?"沿途巡募":"定点招募";}}
        internal bool Accepts(string id)
        {
            if(String.IsNullOrEmpty(id))return false;
            if(id==Kind)return true;
            if(!Similar)return false;
            var a=UnitFacet.Lookup(Kind);var b=UnitFacet.Lookup(id);
            return a.Tier>=1 && b.Tier==a.Tier && a.Category==b.Category;
        }
        internal void Record(LevyState55 ledger,int number,int paid)
        {
            if(number<=0 || Waiting.Contains(number) || Hired.Contains(number) || Hired.Count>=Count || paid<0 ||
                paid>Budget-Spent || (Refill && !ledger.Filled.Add(Gaps[Hired.Count])))throw new InvalidOperationException("Levy receipt mismatch");
            Hired.Add(number);Waiting.Add(number);Spent+=paid;
        }
    }
}
