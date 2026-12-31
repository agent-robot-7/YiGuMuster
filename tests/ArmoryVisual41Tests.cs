using System.Runtime.Serialization;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using YiGuMuster;

internal static partial class Scenarios
{
    internal static void CheckArmoryVisual41()
    {
        Check(ArmoryVisual41.Uniform(null)==null && ArmoryVisual41.Uniform(new Person())==null &&
            ArmoryVisual41.SoldierImage(null,null)=="" && ArmoryVisual41.ItemImage(default(EquipmentElement))=="",
            "no troop, image or backing inventory required for empty slots");
        var empty=ArmoryVisual41.Figure(new Person(),new Equipment(),8);
        Check(!empty.IsTableauEnabled && empty.EquipmentCode=="" && empty.ImageId=="","no stale figure on invalid troop");
        var scarf=(ItemObject)FormatterServices.GetUninitializedObject(typeof(ItemObject));
        var mantle=(ItemObject)FormatterServices.GetUninitializedObject(typeof(ItemObject));
        scarf.StringId="yigu_scarf";mantle.StringId="yigu_mantle";
        scarf.Type=mantle.Type=ItemObject.ItemTypeEnum.Cape;
        var issued=new EquipmentElement(scarf);
        var native=new ItemImageIdentifier(scarf,"");
        Check(native.TextureProviderName=="ItemImageTextureProvider" && ArmoryVisual41.ItemImage(issued)==native.Id &&
            native.Id=="yigu_scarf","item provider and icon id");
        var kit=new Equipment();
        kit[EquipmentIndex.Cape]=new EquipmentElement(scarf,null,mantle,false);
        var visible=ArmoryVisual41.VisibleKit(kit);
        Check(visible[EquipmentIndex.Cape].Item==mantle && kit[EquipmentIndex.Cape].Item==scarf &&
            kit[EquipmentIndex.Cape].CosmeticItem==mantle,"cosmetic mesh used on display copy only");
        kit[EquipmentIndex.Cape]=issued;
        string outfit=ArmoryVisual41.VisibleKit(kit).CalculateEquipmentCode();
        var code=CharacterCode.CreateFrom(outfit,default(BodyProperties),true,false,135u,247u,FormationClass.Cavalry,1);
        var dressed=new ArmoryFigure41("cavalry",code,"");
        Check(dressed.IsTableauEnabled && dressed.CharStringId=="cavalry" && dressed.ImageId==code.Code &&
            dressed.EquipmentCode==outfit && outfit.Contains("yigu_scarf") && !outfit.Contains("yigu_mantle") &&
            dressed.ArmorColor1==135 && dressed.ArmorColor2==247 && dressed.Race==1 && dressed.IsFemale &&
            dressed.BodyProperties==code.BodyProperties.ToString(),"native thumbnail and tableau share the issued shoulder item");
        empty.OnFinalize();dressed.OnFinalize();
    }
}
