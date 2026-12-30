using System;
using TaleWorlds.Core;

// Identical internal source is compiled into each mod; neither depends on the other.
namespace YiGuTroops
{
    internal static class Branches
    {
        // Order of NewArmyType in YiGu 0.3.1.0.
        internal static readonly string[] Names={"长杆步兵","单手步兵","双手步兵","弓箭手","劲弩手",
            "长杆骑兵","单手骑兵","弓骑兵","弩骑兵"};
        internal const string Other="~other~";
        internal static bool Unknown(string id,string label)
        {
            string key=(id??"").Trim().ToLowerInvariant();
            string title=(label??"").Trim();
            if(title.StartsWith("{=") && title.Contains("}"))title=title.Substring(title.IndexOf('}')+1).Trim();
            switch(key)
            {
                case "":case Other:case "neutral_culture":case "neutral":case "calradia":case "calradian":
                case "unknown":case "none":case "null":return true;
            }
            switch(title.ToLowerInvariant())
            {
                case "":case "其他":case "未详":case "文化未详":case "未知":case "无":case "无文化":
                case "未知文化":case "不明":case "neutral":case "calradia":case "calradian":case "unknown":case "none":
                case "卡拉德":case "卡拉迪亚":case "卡拉德人":return true;
            }
            return false;
        }
        internal static int Training(string id)
        {
            const string prefix="tk_new_army_";
            if(id==null || !id.StartsWith(prefix,StringComparison.Ordinal))return -1;
            int i=prefix.Length;
            if(id.Length<=i || (id.Length>i+1 && id[i+1]!='_'))return -1;
            int n=id[i]-'0';
            return n>=0 && n<Names.Length?n:-1;
        }
        internal static int Decide(bool mounted,bool bow,bool bolts,bool pole,bool heavy)
        {
            if(bow)return mounted?7:3;
            if(bolts)return mounted?8:4;
            if(pole)return mounted?5:0;
            return mounted?6:heavy?2:1;
        }
#if !SIMULATION
        internal static int Of(BasicCharacterObject troop,string id)
        {
            int trained=Training(id);
            if(trained>=0)return trained;
            if(troop==null)return 1;
            FormationClass group=troop.DefaultFormationClass;
            bool mounted=group==FormationClass.Cavalry || group==FormationClass.LightCavalry ||
                group==FormationClass.HeavyCavalry || group==FormationClass.HorseArcher;
            bool bow=false,crossbow=false,pole=false,heavy=false;
            try
            {
                // Stable across dismounts, siege deployment and a soldier dropping a weapon.
                var gear=troop.FirstBattleEquipment;
                if(gear!=null)
                {
                    mounted|=gear.Horse.Item!=null;
                    for(int i=0;i<4;i++)
                    {
                        var item=gear[i].Item;
                        if(item==null)continue;
                        switch(item.ItemType)
                        {
                            case ItemObject.ItemTypeEnum.Bow:bow=true;break;
                            case ItemObject.ItemTypeEnum.Crossbow:crossbow=true;break;
                            case ItemObject.ItemTypeEnum.Polearm:pole=true;break;
                            case ItemObject.ItemTypeEnum.TwoHandedWeapon:heavy=true;break;
                        }
                    }
                }
            }
            catch(Exception){ /* Some third-party templates lack a battle equipment set. */ }
            if(!bow&&!crossbow && (group==FormationClass.Ranged || group==FormationClass.HorseArcher))bow=true;
            return Decide(mounted,bow,crossbow,pole,heavy);
        }
#endif
    }
}
