using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void PickSkill50(RosterVM vm,int index=6)
    {
        Check(vm.Desk50 && vm.Order50 && vm.FirstFour50.Count==4 && vm.LastFour50.Count==4,"all eight appointment specialties");
        (index<4?vm.FirstFour50:vm.LastFour50)[index%4].ExecuteChoose();
        Check(!vm.Order50,"one choice completes the order");
    }
}
