using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using YiGuMuster;

internal static partial class Scenarios
{
    private static string localityDirectory43;
    private static List<Locality43> LocalitySample43()
    {
        // Optional data-only fixture. Never copy or distribute the game's XML.
        var args=Environment.GetCommandLineArgs();
        string directory=localityDirectory43??(args.Length>2?args[2]:"");
        string file=Path.Combine(directory,"settlements.xml");
        if(!File.Exists(file))return new List<Locality43>{
            Locality43.Create("city_yizhou_shujun_chengdu","蜀郡-成都",true,false,1325.553f,1062.517f),
            Locality43.Create("city_youzhou_guangyang_jixian","广阳郡-蓟县",true,false,1914.086f,1608.033f),
            Locality43.Create("city_sili_henanyin_luoyang","河南尹-洛阳",true,false,1727.98f,1281.563f),
            Locality43.Create("city_jiaozhou_nanhai_panyu","南海郡-番禺",true,false,1759.935f,647.201f),
            Locality43.Create("city_yangzhou_danyang_jianye","丹阳郡-建业",true,false,2034.136f,1132.068f),
            Locality43.Create("town_jingzhou_nanyang_yexian","南阳郡-叶县",false,true,1753.238f,1215.025f),
            Locality43.Create("pass_henanyin_hulaoguan","河南尹-虎牢关",false,true,1767.089f,1307.303f),
            Locality43.Create("pass_dongjun_baimajin","东郡-白马津",false,true,1828.951f,1349.932f)
        };
        var loaded=new List<Locality43>();
        var doc=new XmlDocument{XmlResolver=null};
        using(var reader=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))doc.Load(reader);
        foreach(XmlElement town in doc.SelectNodes("/Settlements/Settlement/Components/Town"))
        {
            var place=(XmlElement)town.ParentNode.ParentNode;
            bool castle=XmlConvert.ToBoolean(town.GetAttribute("is_castle"));
            var item=Locality43.Create(place.GetAttribute("id"),Clean(place.GetAttribute("name")),!castle,castle,
                XmlConvert.ToSingle(place.GetAttribute("posX")),XmlConvert.ToSingle(place.GetAttribute("posY")));
            if(item==null)throw new InvalidDataException("Unmapped fortification "+place.GetAttribute("id"));
            loaded.Add(item);
        }
        loaded.Sort(Locality43.Compare);
        return loaded;
    }
    private static void CheckLocalities43(string folder)
    {
        localityDirectory43=folder;
        var towns=LocalitySample43();
        Check(towns.All(t=>t.X>=4 && t.X<=866 && t.Y>=4 && t.Y<=956 && t.Position!=null) &&
            towns.Select(t=>t.Id).Distinct().Count()==towns.Count,"fortification coordinates and distinct campaign IDs");
        var north=towns.Single(t=>t.Name=="广阳郡-蓟县");
        var south=towns.Single(t=>t.Name=="南海郡-番禺");
        var east=towns.Single(t=>t.Name=="丹阳郡-建业");
        var west=towns.Single(t=>t.Name=="蜀郡-成都");
        Check(north.Y<south.Y && east.X>west.X && Math.Abs(north.Y-145.18f)<.3f &&
            Math.Abs(west.X-195.33f)<.3f,"YiGu chart north up, east right");
        var gate=towns.Single(t=>t.Name=="河南尹-虎牢关");
        Check(gate.Kind==3 && gate.Short=="虎牢关" && gate.Matches("河南尹虎牢") && gate.Matches(" 虎牢 关 ") &&
            gate.Matches("河南尹－虎牢关") && gate.Matches("PASS_HENANYIN_HULAOGUAN") && !gate.Matches("白马津"),
            "place search by jurisdiction, suffix or ID");
        Check(towns.Single(t=>t.Name=="东郡-白马津").Kind==3 && Locality43.Create("village_test","江关",false,false,1583,1110)==null &&
            Locality43.Create("town_test","坏坐标",false,true,0,float.NaN)==null,"passes determined by campaign ID, not suffix");
        if(!File.Exists(Path.Combine(folder,"settlements.xml")))return;
        Check(towns.Count(t=>t.Kind==1)==114 && towns.Count(t=>t.Kind==2)==194 && towns.Count(t=>t.Kind==3)==35,
            "YiGu 0.3.1 campaign 114 towns, 194 other castles and 35 passes");
        Check(towns.All(t=>t.Id.StartsWith(t.Kind==3?"pass_":t.Kind==2?"town_":"city_",StringComparison.Ordinal)),
            "including pass castles with no literal gate in their name");
        Check(towns.Count(t=>t.Short=="揭阳")==2 && towns.Count(t=>t.Short=="南城")==2 &&
            towns.Count(t=>t.Short=="雒县")==2 && towns.Single(t=>t.Name=="齐国-临菑").Matches("临淄") &&
            towns.Single(t=>t.Name=="汉中郡-东部-上庸").Short=="上庸","do not merge namesakes or multi-part jurisdictions");
    }
}
