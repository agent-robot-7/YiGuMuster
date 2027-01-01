using System;
using YiGuMuster;
using TaleWorlds.Library;

internal static partial class Scenarios
{
    internal static void CheckHints42()
    {
        var b=Soldiers40(10);
        var vm=new RosterVM(b,36,"今日","主公",_=>{},(k,n)=>"");
        var ranks=new[]{vm.DutyFilesHint42,vm.DutyTensHint42,vm.DutyFiftiesHint42,vm.DutyHundredsHint42};
        for(int i=0;i<4;i++)
        {
            string text=ranks[i].Text;
            Check(text.Contains(Command40.Rank[i]) && text.Contains("满 "+Command40.Width[i]+" 人") &&
                text.Contains("+"+Math.Min(i+1,3)) && text.Contains("同队同阵"),
                "rank hints agree with file width, non-stacking health and pupil limits");
        }
        Check(ranks[0].Text.Contains("受训") && ranks[1].Text.Contains("武艺") &&
            ranks[2].Text.Contains("军务") && ranks[3].Text.Contains("统军"),
            "role hints explain how instruction and specialties unlock");
        b.Training40=false;
        Check(vm.DutyFilesHint42==ranks[0] && ranks[0].Text.Contains("已关闭"),"bound hints update on hover");
        b.Training40=true;
        Check(vm.DutyMainHint42.Text.Contains("主将") && vm.DutyDeputyHint42.Text.Contains("副将") &&
            vm.DutyGeneralsHint42.Text.Contains("各 1 名") && vm.DutyTeamsHint42.Text.Contains("互换"),"general and team hints");
        vm.ExecuteCorps();Command27(vm,"军职任免");
        Check(vm.DutyAutoHint42.Text.Contains("10 人"),"hint reads pending roster");
        vm.ExecuteDutyAuto();
        Check(vm.DutyOnlyHint42.Text.Contains("10 人") && vm.DutyConfirmHint42.Text.Contains("3 职") &&
            b.Commands40.Count==0,"preview hints never change command state");
        vm.ExecuteDutyConfirm();PickSkill50(vm);vm.ExecuteDutyFiles();
        var row=vm.DutyPosts[0];row.ExecuteChoose();
        var candidate=vm.DutyPeople[0];
        Check(row.DutyPostHint42.Text.Contains("伍长") && candidate.DutyPersonHint42.Text.Contains(candidate.Person.Number) &&
            candidate.DutySeatHint42.Text.Contains("每伍 5 人") && vm.DutySectionHint42.Text.Contains("5 人"),
            "per-row hints identify the post, person and unit");

        // Test the actual native event route without opening a game window.
        string shown=null;
        int opens=0,closes=0;
        Action<Type,object[]> show=(kind,args)=>{if(kind==typeof(string)){shown=(string)args[0];opens++;}};
        Action hide=()=>{shown=null;closes++;};
        InformationManager.OnShowTooltip+=show;
        InformationManager.OnHideTooltip+=hide;
        try
        {
            ranks[0].ExecuteBeginHint();ranks[0].ExecuteBeginHint();
            Check(opens==1 && shown==ranks[0].Text,"native tooltip opens once");
            ranks[1].ExecuteBeginHint();ranks[0].ExecuteEndHint();
            Check(opens==2 && shown==ranks[1].Text,"late hover end cannot dismiss the next hint");
            ranks[1].ExecuteEndHint();
            int prior=closes;RosterHint42.HideActive();
            Check(shown==null && closes==prior,"no stray hide events when no local hint is active");
            candidate.DutyPersonHint42.ExecuteBeginHint();vm.ExecuteDutyTens();
            Check(shown==null,"rebuilding military rows closes obsolete hints");
            vm.DutyUndoHint42.ExecuteBeginHint();vm.ExecuteDutyBack();
            Check(shown==null && vm.AtCamp && !vm.DutyOpen,"return to camp closes active hint");
            ranks[2].ExecuteBeginHint();vm.OnFinalize();
            Check(shown==null,"closing the roster cleans up detached hint widgets");
        }
        finally
        {
            RosterHint42.HideActive();
            InformationManager.OnShowTooltip-=show;
            InformationManager.OnHideTooltip-=hide;
        }
    }
}
