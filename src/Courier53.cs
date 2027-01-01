using System;
using System.Collections.Generic;
using System.Linq;

namespace YiGuMuster
{
    // A snapshot, never a serialized reference to a map entity.
    internal sealed class Watch53
    {
        internal TaleWorlds.CampaignSystem.Settlements.Settlement Site;
        internal bool CanSeal;
        internal string Id="",Name="",Chief="",Deputy="",Camp="",Enemy="",Commander="",Date="",Office="";
        internal int Hour,Own,Foes,Grain=-1,Started;
        internal bool Siege,Fighting,Player;
        internal string Strength {get{return "城中 "+Own+" 人    围兵 "+(Foes>0?Foes.ToString():"未明")+(Foes>0?" 人":"");}}
        internal string Supply {get{return Grain<0?"粮期未详":Grain==0?"存粮不足一日":"存粮约 "+Grain+" 日";}}
    }

    internal sealed partial class FortOrder53
    {
        internal static readonly string[] Policies={"自行决断","严守不出","先请后战","量敌出战"};
        internal string Rule {get{return Policy==3?"少于 "+Limit+" 人可战":Policies[Policy];}}
        internal string Disposition {get{return Mode==1?"本围坚守":Mode==2?"本围准战":Rule;}}
        internal int Decide(int attackers)
        {
            if(Mode!=0)return Mode;
            if(Policy==0)return 0;
            if(Policy==3 && attackers>0 && attackers<Limit)return 2;
            return 1;
        }
    }
    internal sealed partial class Letter53
    {
        internal const int First=1,Food=2,Succession=3,Sortie=4,Battle=5,End=6,Lost=7,
            Receipt=8,Relief=9,Change=10,Advice=11,Grant=12;
        internal bool Petition {get{return Kind==First || Kind==Food || Kind==Change || Kind==Succession || Kind==Advice;}}
        internal bool Due {get{return Petition && !Closed && Reply=="";}}
    }
    internal sealed partial class Courier53
    {
        internal Func<List<Watch53>> Posts;
        internal int Unread {get{return Letters.Count(x=>!x.Read);}}
        internal bool Alert;
        internal FortOrder53 Order(string id)
        {
            FortOrder53 o;return id!=null && Orders.TryGetValue(id,out o)?o:null;
        }
        internal Letter53 Write(FortOrder53 o,Watch53 s,int kind,string subject,string body,bool outgoing=false)
        {
            var mail=new Letter53{Number=Next++,Place=o.Id,Name=o.Name,Serial=o.Serial,Hour=s.Hour,
                Date=s.Date,From=outgoing?"主公":s.Commander,Subject=subject,Body=body,
                Own=s.Own,Foes=s.Foes,Grain=s.Grain,Policy=o.Policy,Kind=kind,Read=outgoing};
            if(mail.Petition)CloseRequests(o,"已有新报");
            Letters.Add(mail);
            if(!outgoing)Alert=true;
            // Never discard a pending petition to make room for a routine receipt.
            if(Letters.Count>240)
            {
                int at=Letters.FindIndex(x=>x.Read && !Pending54(x));
                if(at<0)at=Letters.FindIndex(x=>!Pending54(x));
                if(at>=0)
                {
                    if(!Field.Locked)Field.Sources.Remove(Letters[at].Number);
                    Letters.RemoveAt(at);
                }
            }
            return mail;
        }
        private void CloseRequests(FortOrder53 o,string why)
        {
            foreach(var x in Letters)
                if(x.Place==o.Id && x.Serial==o.Serial && x.Due){x.Closed=true;x.Reply=why;}
        }
        internal void End(FortOrder53 o,Watch53 s,bool lost)
        {
            if(Locked || o==null || Order(o.Id)!=o)return;
            if(o.Serial>0 || lost)
            {
                CloseRequests(o,lost?"城已易主":"围已解");
                Write(o,s,lost?Letter53.Lost:Letter53.End,lost?"城防交割":"围城已解",
                    lost?"城池已不属本家，原密令一并撤销。":"本次围城结束，临时回令已收回。");
            }
            o.Serial=o.Started=o.Mode=o.Alarm=o.ReliefAt=0;
            o.Enemy=o.Relief=o.ReliefName="";o.InBattle=o.Low=false;
            if(lost)Orders.Remove(o.Id);
        }
        internal FortOrder53 Observe(Watch53 s)
        {
            if(Locked || s==null || String.IsNullOrEmpty(s.Id))return null;
            var o=Order(s.Id);
            if(o==null)Orders.Add(s.Id,o=new FortOrder53{Id=s.Id,Name=s.Name});
            o.Name=s.Name;
            if(o.Serial>0 && (!s.Siege || s.Started!=o.Started))End(o,s,false);
            bool handover=o.Commander!=s.Commander && o.Commander!="";
            o.Chief=s.Chief;o.Deputy=s.Deputy;o.Camp=s.Camp;o.Commander=s.Commander;
            if(!s.Siege)return o;
            bool first=o.Serial==0;
            if(first){o.Serial=Next++;o.Started=s.Started;}
            int alarm=s.Foes<=0?0:s.Foes<o.Limit?1:2;
            bool low=s.Grain>=0 && s.Grain<=o.Food;
            bool changed=!first && (alarm!=o.Alarm || o.Enemy!=s.Enemy);
            bool hunger=low && !o.Low;
            o.Alarm=alarm;o.Low=low;o.Enemy=s.Enemy;
            if(first || handover || changed || hunger)
            {
                // A new attacking force or a newly crossed limit invalidates an open
                // permission to attack. A hold order stays in force.
                if(changed && o.Mode==2)o.Mode=1;
                string who=s.Enemy==""?"敌军":s.Enemy+"所部";
                int kind=first?Letter53.First:handover?Letter53.Succession:hunger?Letter53.Food:Letter53.Change;
                string title=first?"围城急报":handover?"守将交接":hunger?"城粮告急":"敌势有变";
                string news=who+"已临城下。";
                if(handover && !first)news="城防已交由"+s.Commander+"接掌，"+who+"仍在城外。";
                else if(!first && changed)news=who+"围城，敌势有变。";
                string ask=s.Foes<=0?"敌军虚实未明，宜闭城静候。":
                    s.Own>0 && s.Foes>=s.Own*2L?"敌众至少倍于我军，宜固守待援。":
                    s.Own>=s.Foes*2L?"敌军人少，愿伺机出城破敌。":
                    o.Decide(s.Foes)==1?"谨奉前令，已闭城坚守。":"两军相持，请示战守。";
                if(low)ask=o.Relief!=""?"城中粮尽在即，盼援军早至。":"城中存粮告急，恳请主公速派援军。";
                Write(o,s,kind,title,news+ask);
            }
            if(!s.Fighting)o.InBattle=false;
            return o;
        }
        internal bool ChangeOrder(FortOrder53 o,Watch53 s,int policy,int limit,int food)
        {
            if(Locked || o==null || s==null || s.Id!=o.Id || Order(o.Id)!=o ||
                policy<0 || policy>3 || limit<1 || limit>99999 || food<1 || food>90)return false;
            if(o.Policy==policy && o.Limit==limit && o.Food==food && o.Mode==0)return false;
            o.Policy=policy;o.Limit=limit;o.Food=food;o.Mode=0;
            if(o.Serial!=0)
            {
                o.Alarm=s.Foes<=0?0:s.Foes<limit?1:2;
                CloseRequests(o,"已另颁密令");
            }
            Write(o,s,Letter53.Grant,"颁下密令",o.Rule+"，余粮降至 "+food+" 日即报。",true);
            return true;
        }
        internal bool Active(Letter53 letter,FortOrder53 o,Watch53 s)
        {
            return !Locked && letter!=null && o!=null && s!=null && s.Siege && o.Serial>0 &&
                o.Serial==letter.Serial && letter.Place==s.Id && o.Id==s.Id && o.Started==s.Started &&
                Order(o.Id)==o && Letters.Contains(letter);
        }
        internal bool ReplyTo(Letter53 letter,Watch53 s,int stance)
        {
            var o=s==null?null:Order(s.Id);
            if(!Active(letter,o,s) || !letter.Due || s.Player || s.Fighting || stance<1 || stance>2)return false;
            o.Mode=stance;
            letter.Read=letter.Closed=true;letter.Reply=stance==1?"坚守城池":"准其择机出战";
            Write(o,s,Letter53.Receipt,"守将回执",stance==1?"谨遵军令，闭城坚守。":"谨遵军令，待有战机再出城。");
            return true;
        }
        internal void Sortie(FortOrder53 o,Watch53 s)
        {
            if(Locked || o==null || o.Serial==0 || o.InBattle || o.Id!=s.Id)return;
            o.InBattle=true;
            CloseRequests(o,"守军已出战");
            Write(o,s,Letter53.Sortie,"守军出战","守军已出城接战，战果容后再报。");
        }
        internal void ReliefReport(FortOrder53 o,Watch53 s,int state,string note)
        {
            if(Locked || o==null || o.Relief=="" || state==0)return;
            Write(o,s,Letter53.Relief,state==1?"援军抵近":"援军转报",note);
            o.Relief=o.ReliefName="";o.ReliefAt=0;
        }
    }
}
