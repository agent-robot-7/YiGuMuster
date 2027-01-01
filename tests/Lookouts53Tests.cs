using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckLookouts53()
    {
        Check(Eye53.List(null).Count==0,"no observers outside campaign");
        var book=TrainingBook50(100);var u=book.Corps[0];
        var fort=BattleObject<Settlement>();BattleSet(fort,"<StringId>k__BackingField","post_53");
        var chief=BattleObject<Hero>();var governor=BattleObject<Hero>();
        BattleSet(chief,"_name",new TextObject("陈盛"));
        BattleSet(governor,"_name",new TextObject("陈盛"));
        var here=new Dictionary<string,Hero>(StringComparer.Ordinal);
        u.ChiefId="a";u.DeputyId="b";
        Check(Eye53.PostOfficer53(book,fort,here,governor,false,p=>true)==null,"empty fort and absent governor");
        var point=Eye53.PostOfficer53(book,fort,here,governor,true,p=>true);
        Check(point.Leader==null && point.Name=="守城军吏" && point.Camp=="" && point.Fort==fort && point.Party==null,
            "only a real garrison supports generic reports");
        string key=point.Id;
        here["g"]=governor;
        point=Eye53.PostOfficer53(book,fort,here,governor,true,p=>true);
        Check(point.Office=="太守" && point.Leader==governor && point.Id==key,"the same fort remains one source after handover");
        here["a"]=chief;
        point=Eye53.PostOfficer53(book,fort,here,governor,true,p=>true);
        Check(point.Leader==chief && point.Office=="主将" && point.Camp==u.Name,"namesakes cannot claim the command");
        here.Remove("a");here["b"]=chief;
        point=Eye53.PostOfficer53(book,fort,here,governor,true,p=>true);
        Check(point.Leader==chief && point.Office=="副将代领","hero deputy present at the fort");
        here.Remove("b");
        var soldier=book.All[0];u.DeputyId="ygm:deputy51:1";
        soldier.Post=fort.StringId;book.Posts[soldier.Post]=new List<Person>{soldier};
        point=Eye53.PostOfficer53(book,fort,here,governor,true,p=>p==soldier);
        Check(point.Leader==null && point.Office=="副将代领" && point.Name==soldier.Name,"live garrison deputy");
        point=Eye53.PostOfficer53(book,fort,here,governor,true,p=>false);
        Check(point.Office=="太守" && point.Camp=="","no false officer from a stale slot after losses");
        soldier.Wounded=true;
        Check(Eye53.PostOfficer53(book,fort,here,governor,true,p=>true).Office=="太守","wounded deputy sits out");
    }
}
