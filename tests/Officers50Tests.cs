using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void PickSkill50(RosterVM vm,int index=6)
    {
        Check(vm.Desk50 && vm.Order50,"appointment review active");
        if(vm.File51)
        {
            Check(!vm.Single51 && !vm.Company51 && vm.FirstFour50.Count+vm.LastFour50.Count==0 &&
                vm.Fields51.Count+vm.Commands51.Count==0,"file leaders confirm without a specialty");
            vm.ExecuteIssue51();
            Check(!vm.Order50,"one confirmation completes the file order");
            return;
        }
        Check(vm.Desk50 && vm.Order50 && vm.FirstFour50.Count==4 && vm.LastFour50.Count==4,"all eight appointment specialties");
        bool multi=vm.Company51;
        (index<4?vm.FirstFour50:vm.LastFour50)[index%4].ExecuteChoose();
        if(multi)
        {
            Check(vm.Company51 && vm.Fields51.Count==3 && vm.Commands51.Count==(vm.Senior51?3:0) &&
                (index<4?vm.FirstFour50:vm.LastFour50)[index%4].Active,
                "upper ranks review all specialties together before issuing an order");
            vm.ExecuteIssue51();
        }
        Check(!vm.Order50,"selected specialties committed together");
    }
}
