using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;
using TaleWorlds.Library;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        internal List<Person> Signalled50(CorpsUnit u,int k)
        {
            Command40 c;
            if(k==-1)return CorpsMembers(u).Where(Regular40).ToList();
            if(k<0 || !Commands40.TryGetValue(u,out c) || k!=Command40.Key(k/4,k%4))return new List<Person>();
            return Group40(c,k).ToList();
        }
        internal string SignalId50(CorpsUnit u,int k){return Corps.IndexOf(u)+":"+k;}
        internal bool Signals50(CorpsUnit u,int k)
        {return Signal50.Split(',').Contains(SignalId50(u,k));}
        internal IEnumerable<KeyValuePair<CorpsUnit,int>> Outfits50()
        {
            foreach(string signal in Signal50.Split(','))
            {
                var fields=signal.Split(':');int camp,k;
                if(fields.Length!=2 || !Int32.TryParse(fields[0],out camp) || !Int32.TryParse(fields[1],out k) ||
                    camp<0 || camp>=Corps.Count || k< -1 || k>Int32.MaxValue/5)continue;
                yield return new KeyValuePair<CorpsUnit,int>(Corps[camp],k);
            }
        }
        internal string ToggleSignal50(CorpsUnit u,int k)
        {
            if(Lock40 || !Corps.Contains(u))return "营籍已变。";
            var active=Outfits50().ToList();
            var set=active.FirstOrDefault(x=>x.Key==u && x.Value==k);
            if(set.Key!=null)active.Remove(set);
            else
            {
                var people=new HashSet<Person>(Signalled50(u,k));
                if(people.Count==0)return "本部尚无可编军士。";
                if(active.Any(x=>x.Key==u && Signalled50(u,x.Value).Any(people.Contains)))
                    return "此部已与出阵名单重合。请先撤下重叠的队伍。";
                if(active.Count>=3)return "已选三部，请先撤下一部，留出战场空队。";
                active.Add(new KeyValuePair<CorpsUnit,int>(u,k));
            }
            Signal50=String.Join(",",active.Select(x=>SignalId50(x.Key,x.Value)));
            return set.Key==null?"已立阵令。陆战部署后按 Shift+B 集合。":"已撤阵令。";
        }
    }
    // Native regular slots are also visible to Advanced Formations. Never
    // edit its drafts, seize an occupied slot or override a manual reassignment.
    internal sealed class ColoursField50
    {
        private readonly List<MusterSquad> divisions=new List<MusterSquad>();
        private readonly Dictionary<int,MusterSquad> map=new Dictionary<int,MusterSquad>();
        internal ColoursField50(Book b)
        {
            if(b==null || b.Lock40)return;
            foreach(var pair in b.Outfits50().Take(3))
            {
                var group=b.Signalled50(pair.Key,pair.Value).Where(p=>p.Active && !p.Wounded).ToList();
                if(group.Count==0 || group.Any(p=>map.ContainsKey(p.No)))continue;
                var slot=new MusterSquad(pair.Key.Name+(pair.Value<0?"":" "+Command40.Label(pair.Value)));
                divisions.Add(slot);
                foreach(var p in group)map.Add(p.No,slot);
            }
        }
        internal void Bind(Agent a,Person p)
        {
            MusterSquad unit;
            if(p!=null && map.TryGetValue(p.No,out unit))unit.Register(a,p);
        }
        internal void Forget(Agent a){foreach(var unit in divisions)unit.Forget(a);}
        internal void Clear(){foreach(var unit in divisions)unit.Reset();}
        internal void Handle(Mission m,PartyBase party,MapEvent battle)
        {
            if(!Input.IsKeyPressed(InputKey.B) ||
               (Input.IsKeyDown(InputKey.LeftControl) || Input.IsKeyDown(InputKey.RightControl)) ||
               !(Input.IsKeyDown(InputKey.LeftShift) || Input.IsKeyDown(InputKey.RightShift)) ||
               Input.IsKeyDown(InputKey.LeftAlt) || Input.IsKeyDown(InputKey.RightAlt))return;
            if(divisions.Count==0){MusterBehavior.Message("暂无已出阵的部曲。请到部曲的营旗页立阵令。",Colors.Yellow);return;}
            foreach(var unit in divisions)unit.Gather(m,party,battle);
        }
    }
    // Livery is purely a spawn colour override. Retain every real item,
    // including the native template's cape and privately named rewards.
    internal static class Livery50
    {
        internal static readonly string[] Names={"各依旧制","朱砂 · 玄边","苍山 · 米边","黛蓝 · 银边","玄甲 · 金边","赭黄 · 赤边"};
        internal static readonly uint[] Primary={0,0xFF8B3023,0xFF22594C,0xFF304970,0xFF242931,0xFFA47434};
        internal static readonly uint[] Trim={0,0xFF241D1A,0xFFE4D4AE,0xFFCFD7DA,0xFFDAAF66,0xFF7F251C};
        internal static int Scheme(Book b,Person p)
        {
            if(b==null || b.Lock40 || !b.Uniform50 || p==null || !p.Active || p.Wounded || !b.Known40(p))return 0;
            var u=b.CorpsOf(p);Banner50 flag;
            if(u==null || !b.Banners50.TryGetValue(u,out flag))return 0;
            int i;
            return Int32.TryParse(flag.Cloak,out i) && i>0 && i<Names.Length?i:0;
        }
        internal static bool Prepare(Book b,Agent a,Person p)
        {
            int i=Scheme(b,p);
            if(i==0 || a==null || a.IsHero || !a.IsHuman || a.Mission==null || a.Mission.DoesMissionRequireCivilianEquipment ||
               a.SpawnEquipment==null || a.Equipment==null || a.Origin==null || a.Origin.Troop==null || a.Origin.Troop.StringId!=p.Kind ||
               !CombatGear41.Pristine(a.SpawnEquipment,x=>a.Equipment[x]))return false;
            a.SetRandomizeColors(false);a.SetClothingColor1(Primary[i]);a.SetClothingColor2(Trim[i]);
            return true;
        }
    }
}
