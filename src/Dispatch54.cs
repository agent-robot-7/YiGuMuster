using System;
using System.Linq;
using System.Collections.Generic;

namespace YiGuMuster
{
    internal sealed partial class March54
    {
        internal const int Chase=1,Evade=2,Help=3,Rally=4,Shelter=5,Village=6,Fighting=7,Withdraw=8;
        internal static readonly string[] Names={"","追击敌军","避开敌军","支援友军","与我会合","就近入城","驰救村庄","正在接战","设法撤离"};
        internal static readonly int[] Hours={0,6,12,6,24,24,6,72,72};
        internal string Title {get{return Names[Action];}}
        internal bool InFight {get{return Action>=Fighting;}}
        internal static bool Outmatched(int own,int foes,int initial)
        {
            if(own<=0 || foes<=0)return false;
            return foes>=own*2L || initial>0 && own*2L<=initial && foes*2L>=own*3L;
        }
        internal static int[] Choices(int kind)
        {
            int first=kind==3?Help:kind==4?Village:kind==5?0:Chase;
            return (kind==6?new[]{Evade,Shelter,Rally,first}:new[]{first,Evade,Rally,Shelter}).Where(x=>x>0).ToArray();
        }
    }
    internal sealed partial class Courier53
    {
        internal delegate bool SendOrder54(March54 order,out string note);
        internal delegate int CheckOrder54(March54 order,out string note);
        internal SendOrder54 Send54;
        internal CheckOrder54 Check54;
        internal Func<March54,bool> Cancel54,Request54;
        internal Func<bool> WithdrawalReady54;
        internal Func<string> Date54;
        internal bool MayOrder54 {get{return !Field.Locked && MayDirect53;}}
        internal bool Pending54(Letter53 l)
        {
            March54 order;
            return (!Levy.Locked && LevyLetter55(l) && Levy.Orders.Any(x=>x.Pending==l.Number && x.Key==l.Place)) || l.Due || (!Field.Locked && l.Kind==Letter53.Receipt && l.Trail!="" &&
                Field.Orders.TryGetValue(l.Trail,out order) && order.Number==l.Number && order.Action==March54.Fighting);
        }
        internal bool CanWithdraw54 {get{return !Field.Locked && WithdrawalReady54!=null && WithdrawalReady54();}}
        internal bool Assigned54(string party,bool autoDodge=false)
        {
            return (!autoDodge && Levy.Orders.Any(x=>x.Party==party)) || Field.Orders.ContainsKey(party) || Orders.Values.Any(x=>x.Relief==party && party!="");
        }
        internal Source54 SourceOf54(Letter53 l)
        {
            Source54 source;
            return l!=null && l.Kind==0 && !Field.Locked && Field.Sources.TryGetValue(l.Number,out source) &&
                source.Trail==l.Trail && source.Party!="" && Letters.Contains(l)?source:null;
        }
        internal bool Latest54(Letter53 l)
        {
            var s=Trace53(l);
            return s!=null && l.Hour==s.Hour && Now53>=l.Hour && Now53-l.Hour<6 &&
                !Letters.Any(x=>x.Kind==0 && x.Trail==l.Trail && x.Number>l.Number);
        }
        internal Letter53 Notice54(March54 order,string subject,string text,int own,int enemy,bool sent=false)
        {
            var post=new FortOrder53{Id="field54/"+order.Party,Name=order.Area};
            var snap=new Watch53{Date=Date54==null?"":Date54(),Commander=order.From,Hour=Now53,Own=Math.Max(0,own),Foes=Math.Max(0,enemy)};
            var letter=Write(post,snap,Letter53.Receipt,subject,text,sent);
            letter.Trail=order.Party;
            return letter;
        }
        internal bool InForce54(March54 order)
        {
            March54 stored;
            return !Locked && !Field.Locked && order!=null && Field.Orders.TryGetValue(order.Party,out stored) && stored==order;
        }
        internal bool Issue54(Letter53 l,int action,out string note)
        {
            var source=SourceOf54(l);
            note="没有可调的原报信分队。";
            if(!MayOrder54 || source==null || !March54.Choices(source.Kind).Contains(action))return false;
            if(!Latest54(l)){note="军情已旧，请从六小时内最新目击下令。";return false;}
            if(Assigned54(source.Party)){note="该部已有军务，请先查看现令。";return false;}
            var o=new March54{Number=l.Number,Action=action,Hour=Now53,Until=Now53+March54.Hours[action],Own=l.Own,
                Party=source.Party,From=l.From,Area=l.Name,Target=l.Trail,Subject=l.Subject};
            if(action==March54.Help || action==March54.Village)
            {
                if(source.Battle==""){note="无法辨认原战场，未发令。";return false;}
                o.Destination=source.Battle;
            }
            return StartMarch54(o,l.Foes,out note);
        }
        internal bool StartMarch54(March54 o,int enemy,out string note)
        {
            note="此时无法传令。";
            if(Locked || Field.Locked || Send54==null || Field.Orders.Count>=512 || Assigned54(o.Party,o.Number==0 && o.Action==March54.Evade) ||
                o.Hour!=Now53 || o.Until<=o.Hour || o.Action<1 || o.InFight || o.Party=="")return false;
            if(!Send54(o,out note))return false;
            Field.Orders[o.Party]=o;
            Notice54(o,o.Number==0?"临敌避让":"行军回执",note,o.Own,enemy);
            return true;
        }
        internal bool StopMarch54(March54 o,out string note)
        {
            note="军令已变，请核对。";
            if(!MayOrder54 || !InForce54(o) || o.InFight || Cancel54==null)return false;
            if(!Cancel54(o)){note="这道军令已无法撤回，未改动当前行军。";return false;}
            Field.Orders.Remove(o.Party);
            Pause54(o.Party,6);
            note="已撤回「"+o.Title+"」，后续由领军者自行决定。";
            Notice54(o,"撤回军令",note,0,0,true);
            return true;
        }
        internal void Pause54(string id,int hours)
        {
            if(Field.Cooldown.Count<512 || Field.Cooldown.ContainsKey(id))Field.Cooldown[id]=Now53+hours;
        }
        internal void Patrol54(IEnumerable<Finding53> threats)
        {
            if(Field.Manual || !MayOrder54)return;
            foreach(var f in threats.Where(x=>x.Kind==6 && x.Party!="").OrderByDescending(x=>x.Size))
            {
                int until;
                if(Assigned54(f.Party,true) || Field.Cooldown.TryGetValue(f.Party,out until) && Now53<until)continue;
                var o=new March54{Action=March54.Evade,Hour=Now53,Until=Now53+12,Party=f.Party,From=f.From,
                    Target=f.Id,Area=f.Area,Subject=f.Subject,Own=f.Own};
                string note;
                if(StartMarch54(o,f.Size,out note))Pause54(f.Party,12);
            }
        }
        internal void ReviewMarch54()
        {
            if(Locked || Field.Locked || Check54==null)return;
            int now=Now53;
            foreach(var id in Field.Cooldown.Where(x=>x.Value<=now).Select(x=>x.Key).ToArray())Field.Cooldown.Remove(id);
            foreach(var o in Field.Orders.Values.Where(x=>!x.InFight).ToArray())
            {
                string text;
                int status=Check54(o,out text);
                if(!InForce54(o))continue;
                if(status==0)
                {
                    if(now>=o.Hour && now<o.Until)continue;
                    text="「"+o.Title+"」时限已到，未收到抵达回报。";status=2;
                }
                bool recalled=false;
                if(Cancel54!=null && status!=3)recalled=Cancel54(o);
                Field.Orders.Remove(o.Party);
                if(status==4)text=recalled?"敌踪已失，已停止按原令追赶。":"敌踪已失，未能撤回原行军。此后由领军者自行决定。";
                else if(status==2 && !recalled && (now>=o.Until || text.Contains("战局已变") || text.Contains("原定城池")))
                    text+="未能撤回原行军，请留意后续动向。";
                Notice54(o,status==1?"军令回报":status==3?"途中接敌":"行军有变",text,0,0);
            }
        }
        internal bool CanRetire54(March54 o)
        {
            try
            {
                return MayOrder54 && CanWithdraw54 && InForce54(o) && o.Action==March54.Fighting &&
                    Request54!=null && Request54(o);
            }
            catch(Exception){return false;}
        }
        internal bool OrderWithdrawal54(March54 o,out string note)
        {
            note="此战已变，不能下达撤军令。";
            if(!CanRetire54(o))return false;
            o.Action=March54.Withdraw;
            note="已令该部设法脱离。追兵未退，仍有折损之险。";
            Notice54(o,"撤军令",note,0,0,true);
            return true;
        }
    }
}
