using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using YiGuMuster;

internal static partial class Scenarios
{
    private static IEnumerable<string> BrokenBranch55(string id)
    {
        yield return "partial";
        throw new InvalidOperationException("unloaded troop");
    }

    internal static void CheckUpgradeTree55(string folder)
    {
        var links=new Dictionary<string,string[]>(StringComparer.Ordinal);
        foreach(string region in new[]{"jingzhou","dongwu_empire"})
        {
            var xml=new XmlDocument{XmlResolver=null};
            xml.Load(Path.Combine(folder,"sg_spnpccharacters","lz201_troops_"+region+".xml"));
            foreach(XmlElement node in xml.SelectNodes("//NPCCharacter"))
                links[node.GetAttribute("id")]=node.SelectNodes("upgrade_targets/upgrade_target")
                    .Cast<XmlElement>().Select(x=>x.GetAttribute("id").Replace("NPCCharacter.","")).ToArray();
        }
        int reads=0;
        Func<string,IEnumerable<string>> find=id=>{
            reads++;
            string[] next;
            return links.TryGetValue(id,out next)?next:null;
        };
        var tree=new UpgradeTree55(find);
        const string jing="lz_jingzhou_Infantry_";
        const string soldier=jing+"T2_junshi",sword=jing+"T3_chijianjiashi",spear=jing+"T3_chimaojiashi";
        const string blade=jing+"T4_changjianruishi",pike=jing+"T4_changmaoruishi",officer=jing+"T7_xiaodaoshou";
        Check(tree.Children(soldier).SequenceEqual(new[]{sword,spear}) &&
            tree.Distance(soldier,officer)==5 && tree.Distance(spear,officer)==4 &&
            tree.Distance(sword,officer)==-1,"actual Jingzhou fork reaches 校刀手 only through 荆州持矛甲士");
        Check(tree.Distance(blade,officer)==3 && tree.Distance(pike,officer)==-1 &&
            tree.Distance(sword,jing+"T5_jiandunwuwei")==2 && tree.Distance(officer,soldier)==-1,
            "actual second fork follows the long blade, never the long spear or a reversed path");
        Check(tree.Children("lz_dongwu_Infantry_T2_jianshi").Length==3,"actual three-way Wu fork");
        int after=reads;
        tree.Children(soldier)[0]="invalid";
        Check(tree.Children(soldier)[0]==sword && tree.Distance(spear,officer)==4 && reads==after,
            "repeated lookup reuses one batch snapshot, caller cannot mutate it");
        CheckPromotion55(tree);
        links[soldier]=new[]{sword};
        Check(new UpgradeTree55(find).Distance(soldier,officer)==-1 && tree.Distance(soldier,officer)==5,
            "next batch resolves current templates again");
        links["a"]=new[]{null," ","a","b","b","c"};
        links["b"]=new[]{"a","d"};links["d"]=new[]{"e"};links["c"]=new[]{"e"};
        tree=new UpgradeTree55(find);
        Check(tree.Children("a").SequenceEqual(new[]{"b","c"}) && tree.Distance("a","e")==2 &&
            tree.Distance("a","a")==0 && tree.Distance("a","missing")==-1,
            "cycles, duplicates and merging paths use the shortest valid route");
        Check(tree.Distance("a",null)==-1 && tree.Distance(null,null)==-1 && tree.Children(null).Length==0 &&
            tree.Distance("unavailable","a")==-1 && new UpgradeTree55(null).Children("a").Length==0 &&
            new UpgradeTree55(BrokenBranch55).Distance("a","partial")==-1,
            "missing or partially enumerated templates yield no inferred branch");
    }
}
