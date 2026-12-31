using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private bool CompanionCard {get{return HaveCard && Card.Person.Exit==Commission.Granted;}}
        [DataSourceProperty] public bool Dossier {get{return detail==11 && CompanionCard;}}
        [DataSourceProperty] public bool RegularPanel {get{return Panel && !Dossier;}}
        [DataSourceProperty] public bool CanOpenRecord {get{return CanCommission || CompanionCard || (HaveCard && (Card.Person.Stationed || Card.Person.Detached || Card.Person.OnMarch));}}
        [DataSourceProperty] public string RecordAction
        {
            get
            {
                if(RecallTools && recallPicked.Count>0)return "批量调回";
                if(HaveCard && Card.Person.OnMarch)return "查看调令";
                if(HaveCard && Card.Person.Detached)return "调回主队";
                if(HaveCard && Card.Person.Stationed)return Card.Person.Ordered?"查看调令":"调回部队";
                return CompanionCard?"同伴战历":CommissionLabel;
            }
        }

        // The same archive remains accessible if a hero leaves, dies, or can
        // no longer be linked. A missing link must not fabricate later kills.
        public void ExecuteRecord()
        {
            if(!ShowCard)return;
            if(CanCallGroup){ExecuteCallGroup();return;}
            if(Card.Person.OnMarch){ReadMarch(Card.Person,false);return;}
            if(Card.Person.Detached){StartMarch(new System.Collections.Generic.List<Person>{Card.Person},true);return;}
            if(Card.Person.Stationed){ExecuteRecall();return;}
            if(!CompanionCard){ExecuteCommission();return;}
            var p=Card.Person;
            OpenDetail(11,p.Name+" · 同伴战历","将",new[]{""});
            Tip("军籍贯穿册封前后。点「历次军报」查阅这个人的战斗，含随军记录。");
        }
        public void ExecuteServiceReports()
        {
            if(!Dossier && !ShowCard)return;
            var p=Card.Person;
            FollowReport(null);
            SearchText="#"+p.Number;
            Tip(p.Name+"  ·  军籍 "+p.Number+"  ·  "+(groups.Count==0?"暂无可查的个人军报，按 Esc 返回。":
                "共 "+groups.Count+" 场，含随军。中栏列本人战绩，右页为全场战果。"));
        }
    }
}
