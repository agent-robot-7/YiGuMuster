using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // Optional, read-only access. No YiGu type is part of our module API or save.
    // Use the behavior already owned by this campaign, never create a TK singleton.
    internal sealed class AnnalYiGu
    {
        private const string Root="YiGu.ThreeKingdoms.Modules.";
        private const BindingFlags Fields=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        private Assembly library;
        private MethodInfo find;
        private object Behavior(string typeName)
        {
            if(library==null)library=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>
                String.Equals(a.GetName().Name,"YiGu.ThreeKingdoms",StringComparison.OrdinalIgnoreCase));
            if(library==null || Campaign.Current==null)return null;
            var t=library.GetType(Root+typeName,false);
            if(t==null || !typeof(CampaignBehaviorBase).IsAssignableFrom(t))return null;
            if(find==null)find=typeof(Campaign).GetMethods().FirstOrDefault(x=>
                x.Name=="GetCampaignBehavior" && x.IsGenericMethodDefinition && x.GetParameters().Length==0);
            return find==null?null:find.MakeGenericMethod(t).Invoke(Campaign.Current,null);
        }

        private static object Read(object obj,string name)
        {
            return obj.GetType().GetProperty(name,Fields).GetValue(obj,null);
        }
        private static object Field(object obj,string name)
        {
            return obj.GetType().GetField(name,Fields).GetValue(obj);
        }

        // Some appointments are carried over from an older campaign. Only use the
        // recorded effective date when it is present, in range, and already reached.
        private static void Dated(Book book,string key,CampaignTime when,int day,string date,string text)
        {
            if(book.HasAnnal(key))return;
            var n=when.ToDays;
            if(n>0)
            {
                if(n>=day+1.0 || when.IsFuture)return;
                string shown;
                try {shown=when.ToString();}
                catch(Exception){shown="战役日 "+(int)n;}
                book.NoteAnnalOnce(key,(int)n,shown,text);
            }
            else
                book.NoteAnnalOnce(key,day,date,"核录 · "+text+"（原日未详）");
        }

        internal void Service(Book book,Hero hero,int day,string date)
        {
            var camp=Behavior("OfficialPositionSystem.CampaignBehaviors.PlayerInCampCampaignBehavior");
            if(camp==null)return;
            var method=camp.GetType().GetMethod("HasPlayerCompletedEnrollParty",Type.EmptyTypes);
            if(method==null)return;
            string value="";
            if((bool)method.Invoke(camp,null))
            {
                var leader=Read(camp,"BelongingPartyLeader") as Hero;
                if(leader==null)return;
                value="在"+Intake.Text(leader.Name)+"麾下从军";
            }
            book.AnnalValue("service","从军",value,day,date);
        }

        internal void Oath(Book book,Hero hero,int day,string date)
        {
            var bonds=Behavior("TaoYuanOath.CampaignBehaviors.TKOathBehavior");
            if(bonds==null)return;
            var getter=bonds.GetType().GetMethod("GetOath",new[]{typeof(Hero)});
            if(getter==null)return;
            var oath=getter.Invoke(bonds,new object[]{hero});
            if(oath==null)return;
            var members=Read(oath,"Brotherhoods") as Hero[];
            if(members==null || !members.Contains(hero))return;
            var others=members.Where(x=>x!=null && x!=hero).Distinct().ToArray();
            if(others.Length==0)return;
            var names=others.Select(x=>Intake.Text(x.Name)).Where(s=>s.Length>0).ToArray();
            if(names.Length==0)return;
            var time=(CampaignTime)Read(oath,"OathDate");
            string key="oath/"+time.ToSeconds.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"/"+
                Annal.Clean(String.Join("/",others.Select(h=>h.StringId).OrderBy(x=>x,StringComparer.Ordinal)),1500);
            Dated(book,key,time,day,date,"结义 · 与"+String.Join("、",names)+"结为手足");
        }

        internal void Offices(Book book,Hero hero,int day,string date)
        {
            var offices=Behavior("LZ201OfficialSystem.UnifiedOfficeBehavior");
            if(offices==null || !(bool)Read(offices,"Initialized"))return;
            var list=Read(offices,"Tenures") as IEnumerable;
            if(list==null)return;
            FieldInfo holder=null;
            foreach(var tenure in list)
            {
                if(tenure==null)continue;
                if(holder==null)holder=tenure.GetType().GetField("Holder",Fields);
                if(holder==null)return;
                if(!ReferenceEquals(holder.GetValue(tenure),hero))continue;
                RecordOffice(book,tenure,day,date);
            }
        }
        internal static void RecordOffice(Book book,object tenure,int day,string date)
        {
            if((bool)Field(tenure,"HistoricalReference"))return;
            string title=Annal.Clean(Field(tenure,"TitleAtGrant") as string);
            if(title.Length==0)return;
            string kind;
            switch((int)Field(tenure,"Category"))
            {
                case 0:kind="朝职";break;
                case 1:kind="地方官";break;
                case 2:kind="军职";break;
                case 3:kind="爵位";break;
                default:kind="官职";break;
            }
            var began=(CampaignTime)Field(tenure,"Began");
            string key="office/"+Annal.Clean(Field(tenure,"TermId") as string)+"/"+
                Annal.Clean(Field(tenure,"SeatId") as string)+"/"+
                began.ToSeconds.ToString("R",System.Globalization.CultureInfo.InvariantCulture);
            Dated(book,key,began,day,date,"入仕 · "+kind+"　"+title+
                ((bool)Field(tenure,"Nominal")?"（名义任职）":""));
            if((bool)Field(tenure,"Ended"))
                Dated(book,key+"/end",(CampaignTime)Field(tenure,"EndDate"),day,date,"离任 · "+kind+"　"+title);
        }
    }
}
