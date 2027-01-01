using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    internal static void CheckOfficerLine55()
    {
        var b=TrainingBook50(100);
        var u=b.Corps[0];var c=b.Commands40[u];
        var file=b.All[0];var man=b.All[1];var section=b.All[2];var platoon=b.All[3];var captain=b.All[4];
        file.Kind="spear";section.Kind="sword";platoon.Kind="bow";captain.Kind="horse";
        b.Appoint40(c,1,section,0,"初十");
        b.Appoint40(c,2,platoon,0,"初十");
        b.Appoint40(c,3,captain,0,"初十");
        int notes=b.All.Sum(p=>p.History.Count);
        var lines=b.OfficerLines55(b.All);
        Check(lines[2].SequenceEqual(new[]{"spear","sword","bow","horse"}) &&
            lines[6].SequenceEqual(new[]{"sword","bow","horse"}) &&
            lines[11].SequenceEqual(new[]{"bow","horse"}) && lines[51].SequenceEqual(new[]{"horse"}),
            "officer routes use the soldier's exact seat, nearest rank first");
        Check(lines[file.No].SequenceEqual(new[]{"sword","bow","horse"}) &&
            lines[section.No].SequenceEqual(new[]{"bow","horse"}) &&
            lines[platoon.No].SequenceEqual(new[]{"horse"}) && !lines.ContainsKey(captain.No),
            "neither a chief nor his juniors determine that chief's own upgrade");
        file.Kind="other";
        Check(lines[man.No][0]=="spear" && b.OfficerLines55(new[]{man})[man.No][0]=="other" &&
            b.All.Sum(p=>p.History.Count)==notes,"immutable pre-upgrade snapshot without history changes");
        file.Wounded=true;man.Kind="acting";c.Posts[0].Acting=man.No;
        Check(b.OfficerLines55(new[]{man})[man.No][0]=="sword","acting officer does not follow himself");
        var privateMan=b.All[5];
        b.Appoint40(c,1,null,section.No,"十一");
        Check(b.OfficerLines55(new[]{section})[section.No][0]=="acting" &&
            b.OfficerLines55(new[]{privateMan})[privateMan.No][0]=="bow","valid local acting officer and vacant section");
        man.Wounded=true;
        Check(b.OfficerLines55(new[]{section})[section.No][0]=="bow","no ad hoc election while both leaders wounded");
        man.Wounded=false;file.Wounded=false;
        file.ColumnId="camp";file.ColumnLeader="a";
        Check(b.OfficerLines55(new[]{section})[section.No][0]=="bow","absent file chief cannot direct an upgrade");
        section.ColumnId="camp";section.ColumnLeader="b";
        Check(!b.OfficerLines55(new[]{section}).ContainsKey(section.No),"reused detached-party ID has a different owner");
        section.ColumnLeader="a";
        Check(b.OfficerLines55(new[]{section})[section.No].SequenceEqual(new[]{"other"}),"same detachment");
        section.ColumnId=file.ColumnId="";
        file.Post=section.Post="town";
        Check(b.OfficerLines55(new[]{section})[section.No][0]=="other","same garrison");
        file.Post=section.Post="";
        file.Exit="阵亡";
        Check(b.OfficerLines55(new[]{section})[section.No][0]=="bow","fallen chief ignored before office audit");
        file.Exit="";
        Check(b.LeaveCorps(u,"十二",new[]{file})==null && b.CreateCorps("乙营","十三",new[]{file})==null &&
            b.OfficerLines55(new[]{section})[section.No][0]=="bow","old command cannot cross camps");
        Check(b.LeaveCorps(b.Corps[1],"十四",new[]{file})==null && b.EnlistCorps(u,"十五",new[]{file})==null &&
            b.OfficerLines55(new[]{section})[section.No][0]=="bow","returning to the camp does not restore a former term");

        b=DeputyFixture51();u=b.Corps[0];c=b.Commands40[u];file=b.All[0];
        b.Appoint40(c,1,b.All[2],0,"十六");
        Check(!b.OfficerLines55(b.All).ContainsKey(file.No),"captain who also commands a file ignores subordinate section");
        Func<bool> undo;
        b.PromoteDeputy51(b.Preview42(u),file,"","十七",out undo);
        lines=b.OfficerLines55(b.All);
        Check(undo!=null && !lines.ContainsKey(file.No) && !lines.ContainsKey(51) &&
            lines[2].Length==1,"camp deputy relinquishes file and captain commands and has no junior superior");
    }
}
