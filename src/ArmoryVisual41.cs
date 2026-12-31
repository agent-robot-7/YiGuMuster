using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Same data as the native party screen's CharacterTableauWidget. Nothing
    // here outlives the page or holds a reference to a troop's equipment.
    public sealed class ArmoryFigure41 : ViewModel
    {
        [DataSourceProperty] public string CharStringId {get;private set;}
        [DataSourceProperty] public string EquipmentCode {get;private set;}
        [DataSourceProperty] public string BodyProperties {get;private set;}
        [DataSourceProperty] public bool IsFemale {get;private set;}
        [DataSourceProperty] public int Race {get;private set;}
        [DataSourceProperty] public int StanceIndex {get{return 0;}}
        [DataSourceProperty] public uint ArmorColor1 {get;private set;}
        [DataSourceProperty] public uint ArmorColor2 {get;private set;}
        [DataSourceProperty] public string MountCreationKey {get;private set;}
        [DataSourceProperty] public string ImageId {get;private set;}
        [DataSourceProperty] public bool IsTableauEnabled {get{return ImageId.Length!=0;}}

        internal ArmoryFigure41()
        {
            CharStringId=EquipmentCode=BodyProperties=MountCreationKey=ImageId="";
        }
        internal ArmoryFigure41(string kind,CharacterCode code,string mount)
        {
            CharStringId=kind;
            EquipmentCode=code.EquipmentCode;
            BodyProperties=code.BodyProperties.ToString();
            IsFemale=code.IsFemale;
            Race=code.Race;
            ArmorColor1=code.Color1;
            ArmorColor2=code.Color2;
            MountCreationKey=mount??"";
            ImageId=code.Code??"";
        }
    }

    internal static class ArmoryVisual41
    {
        private static CharacterObject Troop(Person p)
        {
            if(p==null || String.IsNullOrEmpty(p.Kind))return null;
            var t=CharacterObject.Find(p.Kind);
            return t==null || t.IsHero ? null : t;
        }
        internal static Equipment Uniform(Person p)
        {
            try
            {
                var t=Troop(p);
                var kit=t==null?null:t.FirstBattleEquipment;
                return kit==null?null:kit.Clone(false);
            }
            catch(Exception){return null;}
        }
        // ImageIdentifierWidget with ItemImageTextureProvider uses the base
        // item's id, without its quality prefix or any inventory stack index.
        internal static string ItemImage(EquipmentElement item)
        {
            try{return item.Item==null?"":new ItemImageIdentifier(item.Item,"").Id??"";}
            catch(Exception){return "";}
        }

        // CalculateEquipmentCode omits cosmetic meshes. Reflect those on a
        // display-only copy so that the paper doll matches the battle model.
        internal static Equipment VisibleKit(Equipment personal)
        {
            var kit=personal;
            for(int i=0;i<=(int)EquipmentIndex.Cape;i++)
            {
                var e=personal[i];
                if(e.Item==null || e.CosmeticItem==null || e.Item==e.CosmeticItem ||
                    String.IsNullOrEmpty(e.CosmeticItem.StringId))continue;
                if(kit==personal)kit=personal.Clone(false);
                kit[i]=new EquipmentElement(e.CosmeticItem);
            }
            return kit;
        }
        private static CharacterCode Code(Person p,Equipment personal,int seed)
        {
            if(personal==null)return null;
            var t=Troop(p);
            if(t==null || t.BodyPropertyRange==null)return null;
            var culture=t.Culture;
            // Keep the same face as this person's roster card after equipping.
            var body=t.GetBodyProperties(t.FirstBattleEquipment??personal,RosterArt.Face(seed,p.No));
            return CharacterCode.CreateFrom(VisibleKit(personal).CalculateEquipmentCode(),body,t.IsFemale,false,
                culture==null?0xFFFFFFFFu:culture.Color,culture==null?0xFFFFFFFFu:culture.Color2,
                t.DefaultFormationClass,t.Race);
        }
        internal static string SoldierImage(Person p,Equipment personal)
        {
            return SoldierImage(p,personal,0);
        }
        internal static string SoldierImage(Person p,Equipment personal,int seed)
        {
            try
            {
                var code=Code(p,personal,seed);
                return code==null?"":code.Code??"";
            }
            catch(Exception){return "";}
        }
        internal static ArmoryFigure41 Figure(Person p,Equipment personal,int seed)
        {
            try
            {
                var code=Code(p,personal,seed);
                if(code!=null)
                {
                    var horse=personal[EquipmentIndex.Horse].Item;
                    var key=horse==null?"":MountCreationKey.GetRandomMountKeyString(horse,Common.GetDJB2(p.Kind));
                    return new ArmoryFigure41(p.Kind,code,key);
                }
            }
            catch(Exception){}
            return new ArmoryFigure41();
        }
    }
}
