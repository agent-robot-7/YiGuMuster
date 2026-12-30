using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckColumnViews(Dictionary<string,object> views)
    {
        var book=new Book(301);
        var day="建安六年九月初五";
        var label="赵云所部";
        var vm=new RosterVM(book,128,day,"陈昭",x=>{},(id,no)=>"");
        vm.SectionTabs[2].ExecuteChoose();
        Check(vm.ColumnTabs && vm.IsEmpty && vm.EmptyHint.Contains("家族分队"),"explain empty postings");
        vm.ExecuteReportSwitch();
        Check(vm.AwayReports && vm.Body.Contains("尚无别部战报"),"explain empty away reports");
        vm.OnFinalize();

        var battle=new WarReport{Day=127,Date="建安六年九月初四",Own=false,
            Title=label+" · 宛城附近 · 野战进攻 · 对阵张绣 · 胜利 · 自动战斗",Wounded=1};
        var previous=new WarReport{Day=123,Date="建安六年八月廿九",Own=false,
            Title="关羽所部 · 新野 · 守城战 · 胜利 · 自动战斗"};
        var together=new WarReport{Day=128,Date=day,Own=true,Title="博望附近 · 野战防守 · 胜利"};
        var names=new[]{"张衡","周通","王绍","李霖","韩宁","孙广","卫林","曹礼","戴平","杨鲁","马松","汪毅","顾吉","皇甫原","崔齐","王璋"};
        for(int i=0;i<names.Length;i++)
        {
            var member=new Person{No=i+1,Name=names[i],Unit=i%3==0?"白马义从":"中原轻骑",Kind=i%3==0?"white":"horse",
                JoinedDay=46,Joined="建安六年六月初三",Initial="幽州骑手",Origin="幽州涿郡",Source="村庄招募 · 涿县",
                Bio="出身涿郡，自幼在山野牧马。入伍时仅有一张旧弓，随骑军转战各地，渐渐练就了马上射箭的本领。"};
            member.Note(member.Joined,"入伍 · 村庄招募 · 涿县");
            if(i<14)
            {
                member.ColumnId=i<9?"zhao":"guan";
                member.ColumnName=i<9?label:"关羽所部";
                member.ColumnLeader="hero_"+member.ColumnId;
                if(i==10)member.Note("建安六年七月初三","调入赵云所部");
                member.Note("建安六年八月初六","调入"+member.ColumnName+" · "+member.Unit);
                member.Note("建安六年八月廿二","分队负伤 · "+member.ColumnName);
                member.Note("建安六年八月廿八","分队伤愈 · "+member.ColumnName);
                var fight=i<9?battle:previous;
                var row=new WarRow{No=member.No,Unit=member.Unit,Away=true,Fought=true,Kills=i==0?4:i%3,Wounded=i==2};
                if(i==0)
                {
                    member.CustomTitle="白马先锋";member.Favorite=true;
                    row.Elites.Add(new EliteKill{Id="elite",Name="虎豹骑",Tier=7,Kills=1});
                    row.Elites[0].Accumulate(member.Elites);
                    together.Rows.Add(new WarRow{No=member.No,Unit=member.Unit,Fought=true,Away=true});
                }
                member.Wounded=row.Wounded;
                member.Kills=6+row.Kills;member.Battles=6;member.CombatCount=5;
                member.Note(fight.Date,"参战 · "+fight.Title+(row.Kills>0?" · 击杀 "+row.Kills:"")+EliteKill.Summary(row.Elites));
                fight.Rows.Add(row);
            }
            if(i==14){member.Post="luoyang";member.PostName="洛阳";member.PostOwner="own";}
            book.Register(member);
        }
        book.Reports.AddRange(new[]{previous,battle,together});
        vm=new RosterVM(book,128,day,"陈昭",x=>{},(id,no)=>"");
        Check(vm.SectionTabs.Count==9 && vm.SectionTabs[2].Title=="分队 14" &&
              vm.Sections[0].Title=="在队 1" && vm.Sections[1].Title=="驻军 1" &&
              vm.Sections[2].Title=="负伤 1" && vm.Sections[4].Title=="离队 0","stable posting counts");
        vm.ExecuteBatch();vm.SectionTabs[2].ExecuteChoose();
        Check(vm.GroupColumn && vm.ColumnTabs && !vm.BatchPicking && !vm.RecallTools && !vm.TroopTabs &&
            vm.Groups.Count==3 && !vm.CanSelect && !vm.CanCommission && !vm.ShowTeamButton,"transfer tab excludes party actions");
        vm.Groups.Single(x=>x.Title==label).ExecuteChoose();
        vm.ExecuteSort();vm.SortOptions[1].ExecuteChoose();
        Check(vm.ListHeader.Contains("9 人") && vm.Card.NumberLine.Contains(label) && vm.Soldiers.Count==8 && vm.HaveNext &&
            vm.Card.HistoryRows.Any(x=>x.HistoryTag=="调防") && vm.Card.HistoryRows.Any(x=>x.HistoryTag=="伤愈"),"group by captain with history");
            Check(vm.Soldiers.Single(x=>x.Person.Wounded).Status=="负伤·赵云所部","wounded status legible in column");
        views["columns"]=CaptureDesk(vm);
        vm.ExecuteNext();Check(vm.Soldiers.Count==1 && vm.Card.Person.ColumnId=="zhao" && vm.HavePrevious,"column paging");
        vm.SearchText="关羽";Check(vm.IsEmpty && vm.GroupFiltered,"filter does not leak across parties");
        vm.ExecuteAll();Check(vm.ListHeader.Contains("5 人"),"search by current commander");
        vm.SearchText="赵云";Check(vm.ListHeader.Contains("9 人"),"old transfers excluded from commander search");
        vm.ExecuteClear();vm.ExecuteGroupName();Check(vm.GroupName && vm.Groups.Count==3,"troop groups within detachments");
        vm.ExecuteGroupColumn();vm.ExecuteReportSwitch();
        Check(vm.AwayReports && vm.Brief && vm.Groups.Count==2 && vm.Groups.All(x=>x.Mark=="别部") &&
            vm.SummaryResult=="胜利" && vm.SummaryPlace.Contains(label) && vm.SummaryPlace.Contains("自动战斗"),"away reports preserve simulation result");
        views["column-report"]=CaptureDesk(vm);
        vm.SearchText="#0001";Check(vm.Groups.Count==1 && vm.Soldiers.Single().Person.No==1,"away military ID filter");
        vm.ExecuteReportSwitch();vm.SearchText="#0001";
        Check(!vm.AwayReports && vm.Groups.Count==2,"joint and detached reports by ID");
        vm.ExecuteStats();Check(vm.ArmyColumns.Contains("分队 2 支") && vm.ArmyColumns.Contains("在册 14 人") &&
            vm.ArmyColumns.Contains("负伤 1 人") && vm.ArmyColumns.Contains("别部军报 2 场"),"statistics distinguish detached soldiers");
        vm.Sections[1].ExecuteChoose();Check(vm.GroupPost && vm.Soldiers.Count==1,"independent garrison grouping");
        vm.Sections[0].ExecuteChoose();Check(vm.GroupName && vm.HaveCard && vm.Card.Person.Active && vm.ShowTeamButton,"revert to party");
        vm.OnFinalize();
    }
}
