using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class MusterBehavior
    {
        // Use the same verified identity as campaign events. Never match a
        // promoted soldier to a hero by the hero's editable display name.
        internal Hero AttributeOwner43(Book source,Person person)
        {
            return book==source && tracking ? heroes.Find(person) : null;
        }
    }

    // A fresh, read-only snapshot when the player opens the sheet. A regular
    // has a troop template and a wound flag but no campaign HP of his own.
    // Do not carry a mission Agent or save a copy of campaign-model stats.
    internal sealed class AttributeSnapshot43
    {
        internal int Tier=-1,Level=-1,Health=-1,Limit=-1;
        internal string Portrait="";
        internal int[] Points=Enumerable.Repeat(-1,6).ToArray();
        internal int[] Skills=Enumerable.Repeat(-1,18).ToArray();

        internal static AttributeSnapshot43 Read(Book book,Person p)
        {
            var a=new AttributeSnapshot43();
            if(Campaign.Current==null)return a;
            bool raised=p.Exit==Commission.Granted;
            var live=MusterBehavior.Live;
            var hero=raised && live!=null?live.AttributeOwner43(book,p):null;
            if(raised && hero==null)return a;
            var unit=raised?hero.CharacterObject:CharacterObject.Find(p.Kind);
            if(unit==null || unit.IsHero!=raised)return a;
            try
            {
                a.Level=raised?hero.Level:unit.Level;
                if(!raised)a.Tier=unit.Tier;
            }
            catch(Exception){}
            try
            {
                a.Limit=raised?hero.MaxHitPoints:unit.MaxHitPoints();
                if(raised && hero.IsAlive && !hero.IsDisabled)a.Health=hero.HitPoints;
            }
            catch(Exception){}
            if(raised)
            {
                try
                {
                    var code=CharacterCode.CreateFrom(unit);
                    if(code!=null)a.Portrait=code.Code??"";
                }
                catch(Exception){}
                var points=new[]{DefaultCharacterAttributes.Vigor,DefaultCharacterAttributes.Control,
                    DefaultCharacterAttributes.Endurance,DefaultCharacterAttributes.Cunning,
                    DefaultCharacterAttributes.Social,DefaultCharacterAttributes.Intelligence};
                for(int i=0;i<points.Length;i++)
                    if(points[i]!=null)try{a.Points[i]=hero.GetAttributeValue(points[i]);}catch(Exception){}
            }
            var skills=new[]{DefaultSkills.OneHanded,DefaultSkills.TwoHanded,DefaultSkills.Polearm,
                DefaultSkills.Bow,DefaultSkills.Crossbow,DefaultSkills.Throwing,
                DefaultSkills.Riding,DefaultSkills.Athletics,DefaultSkills.Crafting,
                DefaultSkills.Scouting,DefaultSkills.Tactics,DefaultSkills.Roguery,
                DefaultSkills.Charm,DefaultSkills.Leadership,DefaultSkills.Trade,
                DefaultSkills.Steward,DefaultSkills.Medicine,DefaultSkills.Engineering};
            for(int i=0;i<skills.Length;i++)
                if(skills[i]!=null)try{a.Skills[i]=unit.GetSkillValue(skills[i]);}catch(Exception){}
            return a;
        }
    }

    public sealed partial class RosterChoiceVM
    {
        [DataSourceProperty] public string SkillGain50 {get;internal set;}
        [DataSourceProperty] public string SkillId431 {get;internal set;}
        [DataSourceProperty] public bool SkillMuted431 {get{return Count=="0" || Count=="未详";}}
        [DataSourceProperty] public bool SkillNormal431 {get{return !Active && !SkillMuted431;}}
    }

    public sealed partial class RosterVM
    {
        private static readonly string[] abilityNames43={"活力","控制","耐力","狡诈","社交","智力"};
        private static readonly string[] skillNames43={"单手","双手","长杆","弓术","弩术","投掷","骑术","跑动","锻造",
            "侦察","战术","流氓习气","魅力","统御","交易","管理","医术","工程"};
        // Native character-sheet order differs from the registration order of DefaultSkills.
        // Keep the sprite keys independent of campaign state and the localized names.
        private static readonly string[] skillIds431={"OneHanded","TwoHanded","Polearm","Bow","Crossbow","Throwing",
            "Riding","Athletics","Crafting","Scouting","Tactics","Roguery","Charm","Leadership","Trade",
            "Steward","Medicine","Engineering"};
        private readonly MBBindingList<RosterChoiceVM>[] skills43=Enumerable.Range(0,6)
            .Select(i=>new MBBindingList<RosterChoiceVM>()).ToArray();
        private readonly string[] abilities43=new string[6];
        internal Func<Book,Person,AttributeSnapshot43> AttributeSource43=AttributeSnapshot43.Read;
        [DataSourceProperty] public bool AttributesOpen43 {get{return HallBrowse && activity42==Action42.Attributes;}}
        [DataSourceProperty] public string AttributeKind43 {get;private set;}
        [DataSourceProperty] public string AttributeRank43 {get;private set;}
        [DataSourceProperty] public string AttributeName43 {get;private set;}
        [DataSourceProperty] public string AttributeService43 {get;private set;}
        [DataSourceProperty] public string AttributeTitle43 {get;private set;}
        [DataSourceProperty] public string HealthLabel43 {get;private set;}
        [DataSourceProperty] public string AttributeHealth43 {get;private set;}
        [DataSourceProperty] public string HealthState43 {get;private set;}
        [DataSourceProperty] public string HealthGain43 {get;private set;}
        [DataSourceProperty] public string HealthSources43 {get;private set;}
        [DataSourceProperty] public string MoraleGain43 {get;private set;}
        [DataSourceProperty] public string MoraleTerm43 {get;private set;}
        [DataSourceProperty] public string AttributeVigor43 {get{return abilities43[0]??"";}}
        [DataSourceProperty] public string AttributeControl43 {get{return abilities43[1]??"";}}
        [DataSourceProperty] public string AttributeEndurance43 {get{return abilities43[2]??"";}}
        [DataSourceProperty] public string AttributeCunning43 {get{return abilities43[3]??"";}}
        [DataSourceProperty] public string AttributeSocial43 {get{return abilities43[4]??"";}}
        [DataSourceProperty] public string AttributeIntelligence43 {get{return abilities43[5]??"";}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> VigorSkills43 {get{return skills43[0];}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> ControlSkills43 {get{return skills43[1];}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> EnduranceSkills43 {get{return skills43[2];}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> CunningSkills43 {get{return skills43[3];}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> SocialSkills43 {get{return skills43[4];}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> IntelligenceSkills43 {get{return skills43[5];}}

        public void ExecuteDossierAttributes43()
        {
            if(!CanStart42 || !ShowCard || !book.Known40(Card.Person))return;
            var p=Card.Person;
            // No audit, appointment, or reward behind a read-only click.
            subject40=p;activity42=Action42.Attributes;hallDirty=false;
            Page40(p.Name+" · 个人属性","",()=>ReadAttributes43(p));
        }
        private void ReadAttributes43(Person p)
        {
            AttributeSnapshot43 stats=null;
            try{stats=AttributeSource43(book,p);}
            catch(Exception e){Debug.Print("[YiGuMuster] Attributes: "+e.Message);}
            if(stats==null)stats=new AttributeSnapshot43();
            bool raised=p.Exit==Commission.Granted;
            SubjectImage42=raised?stats.Portrait:art.Portrait(p.Kind,p.No);
            AttributeName43=Clip(p.Name,10);
            AttributeTitle43=Clip(p.DisplayTitle,10);
            AttributeService43=Clip(Parts42(SubjectCamp42,HallDuty),16);
            bool trained=!raised && (p.Training50.Gain.Any(n=>n>0) || p.Merit51!=null);
            AttributeKind43=raised?"武将属性":trained?"个人本领":Book.Regular40(p)?"兵种属性":"原兵种属性";
            AttributeRank43=Parts42(stats.Tier>=0 && !raised?stats.Tier+" 阶":"",
                stats.Level>0?stats.Level+" 级":"");
            if(trained)AttributeRank43+=(book.Skills50?"     绿字为历练所得，已计入总值":"     含历练所得，战场效果已停用");
            HealthLabel43=raised?(stats.Health>=0?"当前生命":"生命上限"):"兵种生命上限";
            AttributeHealth43=stats.Limit<=0?"未详":
                (raised && stats.Health>=0?stats.Health+" / ":"")+stats.Limit;
            HealthState43=Clip(StateOf(p),14);
            // Shown separately from the campaign model. Mission and party
            // modifiers can change the actual spawn cap independently.
            bool field=p.Active && !p.Wounded && !book.Lock40;
            int veteran=field && book.VeteranBonus?MusterBehavior.Bonus(p):0;
            int command=field && book.Training40?book.CommandBonus40(p):0;
            int training=command;
            int silver=field && p.Inspired40?1:0;
            int total=veteran+training+silver;
            HealthGain43=total>0?"+"+total:"无";
            string drill=command>0?"统带+"+command+"（同阵）":"";
            HealthSources43=Parts42(veteran>0?"老兵+"+veteran:"",drill,silver>0?"军赏+1":"");
            int morale=Book.Regular40(p) && !book.Lock40?p.MoraleBonus43(day):0;
            MoraleGain43=morale>0?"+"+morale:"无";
            MoraleTerm43=morale>0?(p.Wounded?"待伤愈":p.Detached?"随分队":!p.Active?"待归队":"军赏")+" · 余 "+p.MoraleDays43(day)+" 日":"";
            var values=(int[])stats.Skills.Clone();
            for(int k=0;k<values.Length;k++)if(values[k]>=0 && !raised)values[k]+=p.Additional51(k,values[k]);
            int peak=values.Max();
            for(int i=0;i<6;i++)
            {
                abilities43[i]=abilityNames43[i]+(raised && stats.Points[i]>=0?"  "+stats.Points[i]:"");
                skills43[i].Clear();
                for(int j=i*3;j<i*3+3;j++)
                {
                    int n=values[j];
                    var r=new RosterChoiceVM(j.ToString(),skillNames43[j],n>0 && n==peak,null,count:n<0?"未详":n.ToString());
                    r.SkillId431=skillIds431[j];
                    r.SkillGain50=!raised && n>=0 && values[j]>stats.Skills[j]?"+"+(values[j]-stats.Skills[j]):"";
                    skills43[i].Add(r);
                }
            }
            Notify("AttributeKind43","AttributeRank43","AttributeName43","AttributeService43","AttributeTitle43",
                "HealthLabel43","AttributeHealth43","HealthState43","HealthGain43","HealthSources43","MoraleGain43","MoraleTerm43",
                "AttributeVigor43","AttributeControl43","AttributeEndurance43","AttributeCunning43","AttributeSocial43","AttributeIntelligence43");
        }
    }
}
