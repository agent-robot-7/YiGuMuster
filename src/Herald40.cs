using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        internal Book HeraldBook40 {get{return book;}}
        internal int EncounterKills40(Person p){return ledger==null?0:ledger.WitnessedKills40(p);}
    }

    // One instance per live mission. No draws from a roster, writes to the
    // ledger, simulation messages or references carried into the next battle.
    internal sealed class Herald40
    {
        private readonly Book book;
        private readonly Dictionary<Agent,Person> field=new Dictionary<Agent,Person>();
        private readonly Dictionary<Person,BasicCharacterObject> portraits42=new Dictionary<Person,BasicCharacterObject>();
        private readonly Dictionary<Person,int> detachedKills=new Dictionary<Person,int>();
        private readonly List<Notice> pending=new List<Notice>(6);
        private bool stopped,listening52,sending52;
        private string recent52="";
        private float recentUntil52;
        private float clock,ready,lastAt;
        private Person previous;
        private const int Ordinary=1,Merit=2,Officer=3;
        internal sealed class Notice
        {
            internal string OrderKey;
            internal string Enemy,Receipt;
            internal Person Soldier;
            internal string Text;
            internal int Priority;
            internal bool Warning;
            internal float Expires;
        }

        internal Herald40(Book source){book=source;}
        internal void Listen52()
        {
            if(stopped || listening52 || !Enabled)return;
            MBInformationManager.FiringQuickInformation+=External52;
            listening52=true;
        }
        private void External52(string text,int duration,BasicCharacterObject source,Equipment gear,string sound)
        {
            // Yield the shared native channel to YiGu. Do not consume, hide or clear a foreign notice.
            if(sending52 || stopped)return;
            ready=Math.Max(ready,clock+2.5f);
            recent52=text??"";recentUntil52=clock+4.5f;
            foreach(var n in pending)Receipt52(n);
        }
        private static readonly string[] defeatWords52={"阵斩敌方","杀退敌方","击败","击退","击倒","斩杀"};
        private void Receipt52(Notice notice)
        {
            if(String.IsNullOrEmpty(notice.Enemy) || String.IsNullOrEmpty(notice.Receipt) || clock>recentUntil52)return;
            // “张辽阵斩敌方徐晃” reports Xu Huang's defeat, not Zhang Liao's.
            foreach(string verb in defeatWords52)
            {
                int at=recent52.IndexOf(verb,StringComparison.Ordinal);
                if(at<0 || recent52.IndexOf(notice.Enemy,at+verb.Length,StringComparison.Ordinal)<0)continue;
                notice.Text=notice.Receipt;break;
            }
        }
        internal void Command52(string key,string text)
        {
            if(!Enabled)return;
            Withdraw52(key);
            Push(null,text,4,false,key);
        }
        internal void Withdraw52(string key)
        {
            if(key!=null)pending.RemoveAll(x=>x.OrderKey==key);
        }
        internal bool Enabled {get{return !stopped && book!=null && book.HeraldMode40>0;}}
        internal void Stop()
        {
            if(listening52){MBInformationManager.FiringQuickInformation-=External52;listening52=false;}
            stopped=true;
            pending.Clear();field.Clear();portraits42.Clear();detachedKills.Clear();previous=null;
        }
        internal void Bind(Agent agent,Person person,BasicCharacterObject character=null)
        {
            if(Enabled && agent!=null && person!=null && person.No>0 && person.No<=book.All.Count &&
                book.All[person.No-1]==person)
            {
                field[agent]=person;
                if(character!=null)portraits42[person]=character;
            }
        }
        internal Person Witness(Agent agent)
        {
            Person actual;
            return Enabled && agent!=null && field.TryGetValue(agent,out actual)?actual:null;
        }
        internal static string Label(Person p,int kills,string duty)
        {
            string text=LabelRules.BattleTitle(p,kills);
            return String.IsNullOrEmpty(duty)?text:duty+" "+text;
        }
        private static string Short(string text,int max)
        {
            string s=(text??"").Replace('\r',' ').Replace('\n',' ').Trim();
            if(s.Length<=max)return s;
            return s.Substring(0,Char.IsHighSurrogate(s[max-2])?max-2:max-1)+"…";
        }
        internal void Down(Agent agent)
        {
            var p=Witness(agent);
            if(p==null)return;
            string duty=book.Duty40(p);
            if(duty.Length==0)return;
            // The battle settlement can reverse a mission casualty.
            Push(p,duty+p.Name+" 倒下了！",Officer,true);
        }

        internal void Victory(Person p,bool killed,EliteKill victim,string general,int scene,int encounter,Prize52 prize=null)
        {
            if(!Enabled || p==null || (!killed && String.IsNullOrWhiteSpace(general)))return;
            // ColumnBattle settles separately. Only use its directly witnessed
            // victories for this mission, never guess a lifetime threshold.
            if(p.Detached && killed)
            {
                detachedKills.TryGetValue(p,out scene);
                detachedKills[p]=++scene;
            }
            if(killed && scene<=0 && prize==null)return;
            long career=killed && !p.Detached?(long)p.TotalKills+encounter:0;
            bool first=career==1, milestone=career==10 || career==50 || career==100 || career==500 || career==1000;
            bool streak=killed && (scene==5 || scene==10 || scene==15 || scene==20 || scene==30 || scene==50);
            bool special=!String.IsNullOrWhiteSpace(general);
            bool elite=killed && victim!=null && victim.Tier>=EliteKill.MinimumTier;
            bool all=book.HeraldMode40==2;
            Person master=null,pupil=null;
            if(killed)
            {
                if(all && previous!=null && previous!=p && clock-lastAt<=8f)
                {
                    if(book.Serves50(p,previous)){master=previous;pupil=p;}
                    else if(book.Serves50(previous,p)){master=p;pupil=previous;}
                }
                previous=p;lastAt=clock;
            }
            if(!special && !milestone && !streak && !first && master==null && !(all && elite))return;
            string duty=book.Duty40(p);
            string who=duty+p.Name;
            string note=first?"从军以来首次斩敌":milestone?"累计斩敌 "+career+" 人":"";
            if(streak)note="本场斩敌 "+scene+" 人"+(note.Length==0?"":"，"+note);
            if(special)
            {
                if(prize!=null)
                {
                    Withdraw52(prize.Key);
                    Push(p,who+" 奉令拿下"+Short(prize.Name,12)+"，记 "+prize.Total+" 军功。",4,false,
                        null,general,who+" 奉令立功，记 "+prize.Total+" 军功。");
                    return;
                }
                string deed=(killed?"斩杀敌将 ":"击败敌将 ")+Short(general,12);
                Push(p,who+" "+deed+"，记 "+Prize52.Base+" 军功"+(note.Length==0?"":"，"+note)+"。",Officer,false,
                    null,general,who+" 破将，记 "+Prize52.Base+" 军功。");
                return;
            }
            if(milestone || streak){Push(p,who+" "+note+"。",Merit,false);return;}
            if(master!=null)
            {
                Push(p,master.Name+"与部属"+pupil.Name+"先后斩敌。",Merit,false);
                return;
            }
            if(first)
            {
                var captain=book.Chain50(p).Select(x=>x.Key).FirstOrDefault();
                string relation=captain==null?"":"随"+book.OfficerName50(captain)+"出阵";
                if(!all && duty.Length==0 && !p.Favorite && relation.Length==0 && p.Career==null)return;
                Push(p,who+" "+note+"。"+(relation.Length==0?"":"  "+relation),Ordinary,false);
            }
            else if(all && elite)Push(p,who+" 斩敌军精锐 "+Short(victim.Name,12)+"。",Ordinary,false);
        }

        // Bound the feed during a mass charge. New milestones can supersede an
        // unread lesser feat; never let an everyday kill evict an officer alert.
        private void Push(Person p,string text,int rank,bool warning,string orderKey=null,string enemy=null,string receipt=null)
        {
            int lowest=0;
            for(int i=0;i<pending.Count;i++)
            {
                var old=pending[i];
                if(old.Soldier==p && old.Warning==warning && old.Priority<Officer)
                {
                    if(rank<old.Priority)return;
                    pending.RemoveAt(i);
                    break;
                }
                if(old.Priority<pending[lowest].Priority)lowest=i;
            }
            if(pending.Count>=6)
            {
                if(pending[lowest].Priority>rank)return;
                pending.RemoveAt(lowest);
            }
            var notice=new Notice{Soldier=p,Text=text,Priority=rank,Warning=warning,OrderKey=orderKey,Enemy=enemy,Receipt=receipt,
                Expires=clock+(rank>Officer?18f:rank==Officer?9f:5f)};
            Receipt52(notice);pending.Add(notice);
        }
        internal Notice Next(float dt)
        {
            if(!Enabled){pending.Clear();return null;}
            if(dt>0 && !Single.IsInfinity(dt))clock+=dt;
            if(pending.Count==0 || clock<ready)return null;
            int best=-1;
            for(int i=pending.Count-1;i>=0;i--)
                if(pending[i].Expires<=clock)pending.RemoveAt(i);
            for(int i=0;i<pending.Count;i++)
                if(best<0 || pending[i].Priority>pending[best].Priority)best=i;
            if(best<0)return null;
            var item=pending[best];pending.RemoveAt(best);
            ready=clock+(book.HeraldMode40==2?1.1f:1.8f);
            return item;
        }
        internal void Tick(float dt)
        {
            var item=Next(dt);
            if(item==null)return;
            // Share YiGu's milestone queue. Do not clear native or other mods' notices.
            var text=Short(FontText.Visible(item.Text).Replace("{","").Replace("}","")
                .Replace("<","").Replace(">","").Replace("\t"," "),58);
            if(text.Length==0)return;
            BasicCharacterObject source=null;
            if(item.Soldier!=null)portraits42.TryGetValue(item.Soldier,out source);
            ready=clock+2.4f;
            sending52=true;
            try{MBInformationManager.AddQuickInformation(new TextObject("{=!}"+text),0,source,null,"");}
            finally{sending52=false;}
        }

        internal static string Obituary(Book book,Person p)
        {
            if(book==null || !Book.IsMartyr(p))return "";
            int end=p.Career==null?p.LeftDay:p.Career.End;
            string who=Short(p.Name,6);
            if(!String.IsNullOrWhiteSpace(p.Initial))who+="，初为"+Short(p.Initial,8);
            string line=who+"。"+(end>=p.JoinedDay?"在册"+p.Days(end)+"日，":"")+
                "参战"+p.CombatCount+"场"+(p.TotalKills>0?"，斩敌"+p.TotalKills+"人":"")+"。";
            string by=LastBlow.Of(p);
            if(by.Length>0)line+="殁于"+by+"之手。";
            else if(p.OfficerVictory)line+="生前曾击败敌将。";
            return Short(line,52);
        }
    }
}
