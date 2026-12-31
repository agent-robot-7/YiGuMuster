using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace YiGuMuster
{
    // Runtime only. A loaded save or a remote battle never triggers a pop-up.
    internal sealed class DispatchQueue
    {
        private WarReport last;
        private WarReport pending;
        internal void Reset(Book b){last=b.Reports.LastOrDefault();pending=null;}
        internal void Defer(WarReport report)
        {
            if(report!=null && report.Own && pending==null) pending=report;
        }
        internal WarReport Poll(Book b,bool ready)
        {
            if(b.MuteReports){ Reset(b);return null; }
            if(last!=b.Reports.LastOrDefault())
            {
                for(int i=b.Reports.Count-1;i>=0 && b.Reports[i]!=last;i--)
                    if(b.Reports[i].Own){pending=b.Reports[i];break;}
                last=b.Reports.LastOrDefault();
            }
            if(!ready)return null;
            var next=pending;pending=null;
            return next;
        }
    }

    public sealed partial class MusterBehavior
    {
        private readonly DispatchQueue reports=new DispatchQueue();

        internal static int MarkFounders(Book roster,string date,string kingdom)
        {
            int count=0;
            foreach(var p in roster.All)
            {
                if(p.Founder || !(p.Active || p.Stationed || p.Detached ||
                   (p.Career!=null && p.Career.End<0 && p.Career.Family)))continue;
                p.Founder=true;
                p.Note(date,"开国元勋 · "+kingdom+"立国时在册");
                count++;
            }
            roster.Kingdom50(date);
            return count;
        }

        private void RecognizeFounders(Kingdom kingdom)
        {
            if(!live || failed || kingdom==null)return;
            try
            {
                if(Clan.PlayerClan==null || kingdom.RulingClan!=Clan.PlayerClan ||
                   Hero.MainHero==null || kingdom.Leader!=Hero.MainHero)return;
                int n=MarkFounders(book,Date,Intake.Text(kingdom.Name));
                if(n>0)Message(n+" 位在册将士获「开国元勋」。",Colors.Cyan);
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Founders: "+e);}
        }

        internal static int Bonus(Person p)
        {
            if(p==null || !p.Active)return 0;
            return Math.Min(5,p.Badges.Count);
        }

        // Applied once per spawned, identified player regular. No CharacterObject,
        // equipment, saved health or shared troop attribute is ever modified.
        private void ApplyVeteran(Agent soldier,Person p)
        {
            if(!book.VeteranBonus || soldier==null)return;
            try
            {
                int bonus=Bonus(p);
                if(bonus<=0 || !soldier.IsHuman || soldier.IsHero || soldier.Health<=0)return;
                float cap=soldier.HealthLimit, hp=soldier.Health;
                if(cap<=0 || hp>cap || cap>=10000f)return;
                soldier.HealthLimit=cap+bonus;
                if(hp>=cap-0.01f)soldier.Health=cap+bonus;
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Veteran health: "+e);}
        }
    }
}
