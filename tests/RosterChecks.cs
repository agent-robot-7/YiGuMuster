using System;
using System.Linq;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckSampleWindow(Book sample,Person featured)
    {
        bool? closed=null;
        var before=String.Join("",Storage.Pack(sample));
        var vm=new RosterVM(sample,41,"今日","陈昭",c=>closed=c,(k,n)=>k+"."+n);
        Check(vm.Sections.Count==8 && vm.Groups.Count>1 && vm.HaveCard && vm.Card.HasPortrait,"large window opens");
        vm.Sections[1].ExecuteCommand("ExecuteChoose",new object[0]);
        Check(vm.Groups.Count==3 && vm.ListHeader.Contains("4 人"),"posted city groups");
        vm.Groups.Single(row=>row.Title=="洛阳").ExecuteChoose();
        Check(vm.Soldiers.Count==2&&vm.Soldiers.All(row=>row.Person.PostName=="洛阳"),"filter by city");
        vm.Sections[5].ExecuteChoose();
        Check(vm.Card.Person==featured && vm.Card.Kills==(6+featured.EstimatedKills).ToString() && vm.Card.EliteKills==featured.EliteTotal.ToString(),"merged kills and elite subset");
        Check(vm.Card.CanOlder && vm.Card.HistoryRows.Count==5 && vm.Card.Entry1.Contains("调回") &&
            vm.Card.Entry3.Contains("击杀"),"service log latest");
        vm.Card.ExecuteOlder();
        Check(vm.Card.CanNewer&&vm.Card.Entry1.Length>0,"service log earlier");
        vm.Card.ExecuteNewer();
        Check(!vm.Card.CanNewer,"log back");
        vm.Scroll(1175,730,true);
        Check(vm.Card.CanNewer && vm.Card.Person==featured,"right column wheel only pages history");
        vm.Sections[6].ExecuteChoose();
        vm.SetPropertyValue("SearchText",featured.Number);
        Check(vm.Card.Person==featured && vm.Soldiers.Count==1,"search binding");
        vm.SearchText="找不到这个人";
        Check(vm.IsEmpty && !vm.HaveCard && vm.Soldiers.Count==0 && vm.Card.Name=="" && vm.Card.Entry1=="","no stale preview");
        vm.ExecuteClear();
        Check(vm.Soldiers.Count==8 && vm.Groups[0].Active && vm.SearchText=="","reset");
        vm.ExecuteClose(); Check(closed==false,"exit");
        Check(before==String.Join("",Storage.Pack(sample)),"read only");
        vm.OnFinalize();
    }
    private static void CheckRoster(Book large)
    {
        int calls=0;
        var vm=new RosterVM(large,91,"今日","赵甲",b=>{},(k,n)=>{calls++;return k+"_"+n;});
        Check(calls==15 && vm.Soldiers.Count==8 && vm.Groups.Count==8,"lazy portrait request on large roster");
        Check(vm.GetPropertyValue("Card")==vm.Card && (string)vm.Card.GetPropertyValue("Unit")==vm.Card.Person.Unit,
            "native VM lookup");
        string image=vm.Card.PortraitId;
        var id=vm.Card.Person.No;
        vm.Scroll(800,125,true);
        Check(!vm.HavePrevious&&!vm.HavePreviousGroup,"wheel ignores search and header");
        vm.Scroll(810,301,true);
        Check(vm.HavePrevious&&!vm.HavePreviousGroup,"scroll people only");
        vm.Scroll(810,301,false);
        int cached=calls;
        vm.Soldiers[1].ExecuteChoose();
        Check(vm.Card.Person.No!=id&&vm.Card.PortraitId!=image&&vm.Soldiers.Count(x=>x.Active)==1,"individual faces and single focus");
        vm.Soldiers[0].ExecuteChoose();
        Check(vm.Card.PortraitId==image && calls==cached,"consistent portrait");
        vm.ExecuteNext();Check(vm.HavePrevious&&vm.Card.Person.No==id-8,"next");
        vm.Move(-1);Check(!vm.HavePrevious&&vm.Card.Person.No==id-7,"cross page up");
        vm.Move(1);Check(vm.Card.Person.No==id-8,"cross page down");
        vm.ExecutePrevious();
        vm.Scroll(225,456,true);Check(vm.HavePreviousGroup&&!vm.HavePrevious,"scroll groups only");
        var kind=vm.Groups[4];kind.ExecuteChoose();
        Check(vm.ListHeader.Contains(kind.Title),"keep chosen group on heading");
        Check(vm.Soldiers.All(x=>x.Person.Kind==kind.Key)&&vm.HaveNext&&vm.Soldiers.Count==8,"filter exactly one kind");
        vm.ExecuteNext();Check(vm.Soldiers.Count==4&&!vm.HaveNext,"partial last");
        vm.ExecuteGroupBack();
        vm.ExecuteAll();
        Check(vm.Card.Person.No==id && vm.Groups[0].Active,"restore all");
        vm.ExecuteSort();vm.SortOptions[1].ExecuteChoose();Check(vm.SortTitle.Contains("击杀"),"rank sort");
        vm.ExecuteSort();vm.SortOptions[2].ExecuteChoose();Check(vm.SortTitle.Contains("资历"),"days sort");
        vm.Sections[2].ExecuteChoose();
        Check(vm.ListHeader.Contains("421 人")&&vm.Soldiers.All(row=>row.Person.Wounded),"injured filter");
        vm.Sections[6].ExecuteChoose();
        vm.SearchText=" "+large.All[1].Number+" ";
        Check(vm.Card.Person.No==2&&!vm.HaveNext,"search across all pages");
        var empty=new RosterVM(new Book(1),0,"","",b=>{},(k,n)=>null);
        Check(empty.IsEmpty&&empty.Groups.Count==1&&!empty.HavePrevious&&!empty.HaveNext,"empty roster");
        var noImages=new RosterVM(large,2,"","",b=>{},(k,n)=>null);
        Check(noImages.HaveCard && noImages.Card.HasMark && noImages.Groups[1].HasMark && noImages.Soldiers[0].Mark.Length>0,"initial fallback");
        Check(new RosterArt(large.Seed,(k,n)=>k+"_"+n).Portrait(large.All.Last().Kind,id)==image,"stable face seed");
        var longest=large.All.Max(p=>p.Bio.Length);
        Check(longest<=96,"bio size "+longest);
        Console.WriteLine("PASS: roster VM, tab/group selection, personal details, history, portrait cache; longest bio "+longest);
    }
}
