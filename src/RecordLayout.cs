using System;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Keep the numbers in separate fields. Proportional Chinese fonts and
    // varying digit counts make text padded with spaces drift out of line.
    public sealed partial class SoldierCardVM
    {
        [DataSourceProperty] public string DossierName {get;private set;}
        [DataSourceProperty] public string DossierMeta {get;private set;}
        [DataSourceProperty] public string Headline {get;private set;}
        [DataSourceProperty] public int HeadlineSize {get;private set;}
        [DataSourceProperty] public bool Titled {get;private set;}
        [DataSourceProperty] public string EliteCount {get;private set;}

        [DataSourceProperty] public string BeforeShare {get;private set;}
        [DataSourceProperty] public string PreKills {get;private set;}
        [DataSourceProperty] public string PostKills {get;private set;}
        [DataSourceProperty] public string AfterShare {get;private set;}
        [DataSourceProperty] public string PeakValue {get;private set;}
        [DataSourceProperty] public string CombatValue {get;private set;}
        [DataSourceProperty] public string SiegeValue {get;private set;}
        [DataSourceProperty] public string WoundValue {get;private set;}
        [DataSourceProperty] public string BattleValue {get;private set;}
        [DataSourceProperty] public string HonorTotal {get;private set;}
        [DataSourceProperty] public bool NoHonors {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> AwardsA {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> AwardsB {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> AwardsC {get;private set;}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> AwardsD {get;private set;}
        private void PrepareDossier(Person p)
        {
            AwardsA=new MBBindingList<RosterChoiceVM>();AwardsB=new MBBindingList<RosterChoiceVM>();
            AwardsC=new MBBindingList<RosterChoiceVM>();AwardsD=new MBBindingList<RosterChoiceVM>();
            HeadlineSize=34;
            DossierName=DossierMeta=Headline=EliteCount=BeforeShare=PreKills=PostKills=AfterShare=
                PeakValue=CombatValue=SiegeValue=WoundValue=BattleValue=HonorTotal="";
            if(p==null)return;
            string title=p.DisplayTitle;
            Titled=title.Length>0;
            Headline=FontText.Visible(title);
            HeadlineSize=title.Length<=4?36:title.Length<=5?32:title.Length<=6?28:title.Length<=7?25:22;
            MakeAwards(p);
            if(p.Exit!=Commission.Granted)return;
            DossierName=FontText.Visible(p.Name)+" · 同伴战历";
            DossierMeta=Fit("军籍"+p.Number+" · "+p.CompanionStatus+" · 原"+p.Unit,16);
            var c=p.Career;
            PreKills=p.BeforeTotal.ToString();
            PostKills=c==null?"待核对":(p.Kills-c.Before).ToString();
            if(c!=null && p.TotalKills>0)
            {
                int share=(int)Math.Round(100.0*p.BeforeTotal/p.TotalKills);
                BeforeShare="占总击杀 "+share+"%";AfterShare="占总击杀 "+(100-share)+"%";
            }
            EliteCount=p.EliteTotal.ToString();


        }
    }
}
