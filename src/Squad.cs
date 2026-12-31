using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;

namespace YiGuMuster
{
    // Slots are zero based. No external formation mod or synthetic troop is required.
    internal interface ISquadField
    {
        int Slot(Agent a);
        int Count(int slot);
        bool Empty(int slot);
        bool Manual(int slot);
        bool Movable(Agent a,Person p);
        bool Transfer(int target,Dictionary<Agent,Person> wanted);
    }

    internal sealed class MusterSquad
    {
        private readonly Dictionary<Agent,Person> members=new Dictionary<Agent,Person>();
        private readonly HashSet<Agent> placed=new HashSet<Agent>();
        private int slot=-1;
        private readonly string colour;
        internal MusterSquad(string name=null){colour=name;}
        internal const int Slots=(int)FormationClass.NumberOfRegularFormations;

        internal static bool Pressed()
        {
            return Input.IsKeyPressed(InputKey.B) &&
                (Input.IsKeyDown(InputKey.LeftControl)||Input.IsKeyDown(InputKey.RightControl)) &&
                !Input.IsKeyDown(InputKey.LeftShift) && !Input.IsKeyDown(InputKey.RightShift) &&
                !Input.IsKeyDown(InputKey.LeftAlt) && !Input.IsKeyDown(InputKey.RightAlt);
        }

        private bool Chosen(Person p)
        {
            return p!=null && (p.Squad || colour!=null) && p.Active && !p.Wounded;
        }
        internal void Register(Agent body,Person person)
        {
            if(body!=null && Chosen(person))members[body]=person;
        }
        internal void Forget(Agent body)
        {
            if(body!=null){members.Remove(body);placed.Remove(body);}
        }
        internal void Reset()
        {
            members.Clear();placed.Clear();slot=-1;
        }

        internal void Gather(Mission mission,PartyBase party,MapEvent battle)
        {
            if(mission==null || Mission.Current!=mission || mission.IsMissionEnding || mission.MissionEnded ||
               mission.MissionIsEnding || GameNetwork.IsMultiplayerOrReplay || party!=PartyBase.MainParty ||
               party==null || party.MapEvent!=battle || battle==null || battle.IsFinalized ||
               mission.Mode==MissionMode.Conversation || mission.Mode==MissionMode.CutScene ||
               InformationManager.IsAnyInquiryActive())return;
            var screen=ScreenManager.TopScreen as MissionScreen;
            var focus=ScreenManager.FocusedLayer;
            if(screen==null || screen.Mission!=mission || screen.IsPhotoModeEnabled ||
               screen.IsFocusLost || screen.IsConversationActive || screen.IsRadialMenuActive ||
               (focus!=null && focus.IsFocusedOnInput()))return;
            var team=mission.PlayerTeam;
            var player=mission.MainAgent;
            if(screen.IsDeploymentActive || mission.IsTeleportingAgents || mission.Mode!=MissionMode.Battle ||
               mission.CombatType!=Mission.MissionCombatType.Combat || battle.IsHideoutBattle ||
               !(battle.IsFieldBattle || battle.IsSiegeAssault || battle.IsSallyOut || battle.IsSiegeOutside) ||
               !(mission.IsFieldBattle || mission.IsSiegeBattle || mission.IsSallyOutBattle) ||
               mission.IsNavalBattle || mission.IsNavalRaidBattle ||
               team==null || player==null || !player.IsActive() || !player.IsPlayerControlled ||
               player.Team!=team || !team.IsPlayerGeneral || team.PlayerOrderController==null ||
               team.PlayerOrderController.Owner!=player)
            {
                MusterBehavior.Message("部署结束后，在你指挥全军的陆战中按 "+(colour==null?"Ctrl+B 集合自选队。":"Shift+B 集合部曲。"),Colors.Yellow);
                return;
            }
            bool success;
            string text=Gather(new NativeSquadField(team,player,party),out success);
            if(colour!=null)text=text.Replace("自选队",colour).Replace("Ctrl+B","Shift+B");
            MusterBehavior.Message(text,success?Colors.Green:Colors.Yellow);
        }

        internal string Gather(ISquadField field,out bool success)
        {
            success=false;
            if(members.Count==0)return "场上还没有自选队士兵。先在名册选人，待他们出场后再按 Ctrl+B。";

            // A slot can be reused by reinforcements or other formation mods.
            // Refill only a formation we actually created and still own.
            int previous=slot<0?0:placed.Count(a=>field.Slot(a)==slot);
            if(previous==0)slot=-1;
            else if(previous!=field.Count(slot) || !field.Manual(slot))
                return "第 "+(slot+1)+" 队已混编或委托指挥，未继续调人。";

            var wanted=new Dictionary<Agent,Person>();
            foreach(var item in members)
            {
                // Do not pull a soldier back after a later manual reassignment.
                if(!placed.Contains(item.Key) && Chosen(item.Value) && field.Movable(item.Key,item.Value))
                    wanted.Add(item.Key,item.Value);
            }
            if(wanted.Count==0)
            {
                if(previous>0)return "第 "+(slot+1)+" 队已有 "+previous+" 人，暂无可补入的自选队士兵。";
                return "暂无可调的自选队士兵。请检查委托指挥、扩展队、旗手及器械操作状态。";
            }
            if(slot<0)
            {
                // Prefer 5–8 so that new regular formations 1–4 can still spawn.
                for(int i=0;i<Slots;i++)
                {
                    int candidate=(i+4)%Slots;
                    if(field.Empty(candidate)){slot=candidate;break;}
                }
                if(slot<0)return "原版 1 至 8 队没有可用空位，未调动任何人。请先腾出一队再按 Ctrl+B。";
            }

            bool complete=field.Transfer(slot,wanted);
            int moved=0;
            foreach(var a in wanted.Keys)
            {
                if(field.Slot(a)!=slot)continue;
                placed.Add(a);moved++;
            }
            int key=slot+1;
            if(!complete || moved!=wanted.Count || field.Count(slot)!=previous+moved || !field.Manual(slot))
                return "调兵中止，已调入 "+moved+"/"+wanted.Count+" 人，请检查第 "+key+" 队。";
            success=true;
            int skipped=members.Count-placed.Count;
            return "自选队 "+(previous==0?"已编入":"已补入")+"第 "+key+" 队，现有 "+(previous+moved)+
                " 人。按 "+key+" 选队下令。"+(skipped>0?"场上另有 "+skipped+" 人暂时无法调动。":"");
        }
    }

    internal sealed class NativeSquadField:ISquadField
    {
        private readonly Team team;
        private readonly Agent player;
        private readonly PartyBase party;
        private readonly OrderController orders;

        internal NativeSquadField(Team team,Agent player,PartyBase party)
        {
            this.team=team;this.player=player;this.party=party;
            orders=team.PlayerOrderController;
        }

        private bool Authority()
        {
            return player.IsActive() && player.IsPlayerControlled && player.Team==team &&
                team.IsPlayerGeneral && orders==team.PlayerOrderController && orders.Owner==player;
        }
        internal static Formation NativeAt(Team team,int index)
        {
            if(team==null || index<0 || index>=MusterSquad.Slots)return null;
            var normal=team.FormationsIncludingEmpty;
            var all=team.FormationsIncludingSpecialAndEmpty;
            if(normal==null || normal.Count!=MusterSquad.Slots ||
               all==null || all.Count<MusterSquad.Slots)return null;
            var f=team.GetFormation((FormationClass)index);
            return f!=null && f.Team==team && f.Index==index && normal[index]==f ? f : null;
        }
        private Formation At(int index){return NativeAt(team,index);}
        public int Slot(Agent a)
        {
            // YiGuFormations extra squads share a native index. Require the object itself.
            if(a==null || !a.IsActive() || a.Team!=team)return -1;
            var f=a.Formation;
            return f!=null && At(f.Index)==f?f.Index:-1;
        }
        public int Count(int slot)
        {
            var f=At(slot);
            return f==null?-1:f.CountOfUnits;
        }
        public bool Empty(int slot)
        {
            var f=At(slot);
            return f!=null && f.CountOfUnits==0 && f.Captain==null && !f.IsPlayerTroopInFormation &&
                (f.PlayerOwner==null || f.PlayerOwner==player) && f.IsConvenientForTransfer;
        }
        public bool Manual(int slot)
        {
            var f=At(slot);
            return f!=null && f.CountOfUnits>0 && f.PlayerOwner==player && !f.IsAIControlled &&
                   f.IsConvenientForTransfer && orders.IsFormationSelectable(f);
        }
        public bool Movable(Agent a,Person p)
        {
            int from=Slot(a);
            return from>=0 && a!=player && a.IsHuman && !a.IsHero && !a.IsPlayerUnit &&
                a.IsAIControlled && !a.IsFadingOut() && a!=a.Formation.Captain &&
                a.Banner==null && !a.IsDetachedFromFormation && !a.IsUsingGameObject &&
                !a.IsRunningAway && !a.IsRetreating() && a.Origin!=null &&
                ReferenceEquals(a.Origin.BattleCombatant,party) && a.Origin.Troop!=null &&
                a.Origin.Troop.StringId==p.Kind && Manual(from);
        }
        public bool Transfer(int slot,Dictionary<Agent,Person> wanted)
        {
            var target=At(slot);
            if(!Authority() || target==null || wanted.Count==0)return false;
            int expected=target.CountOfUnits;
            if(expected==0?!Empty(slot):!Manual(slot))return false;
            var batches=wanted.Keys.GroupBy(a=>a.Formation).OrderBy(g=>g.Key.Index).ToList();
            var selected=orders.SelectedFormations.ToList();
            var oldOwner=target.PlayerOwner;
            bool oldAI=target.IsAIControlled;
            try
            {
                if(oldOwner==null)target.PlayerOwner=player;
                foreach(var batch in batches)
                {
                    var source=batch.Key;
                    if(source==target || !Authority() || target!=At(slot) || target.PlayerOwner!=player ||
                       target.CountOfUnits!=expected || !target.IsConvenientForTransfer ||
                       source!=At(source.Index) || !Manual(source.Index))return false;
                    orders.ClearSelectedFormations();
                    orders.SelectFormation(source);
                    if(orders.SelectedFormations.Count!=1 || orders.SelectedFormations[0]!=source ||
                       !Authority() || source!=At(source.Index) || !Manual(source.Index) ||
                       target!=At(slot) || target.PlayerOwner!=player || target.CountOfUnits!=expected ||
                       !target.IsConvenientForTransfer)return false;
                    var include=new HashSet<Agent>(batch);
                    var excluded=new List<Agent>();
                    int found=0;
                    // Native transfer accepts a count. Exclude every unrelated
                    // agent including allies, heroes, detached units and crews.
                    source.ApplyActionOnEachUnit(a=>{
                        if(include.Contains(a) && a.Formation==source && Movable(a,wanted[a]))found++;
                        else excluded.Add(a);
                    });
                    if(found!=include.Count || found+excluded.Count!=source.CountOfUnits)return false;
                    orders.TransferUnitWithPriorityFunction(target,found,false,false,false,false,false,false,true,excluded);
                    expected+=found;
                    if(target.CountOfUnits!=expected || include.Any(a=>a.Formation!=target))return false;
                }
                return true;
            }
            finally
            {
                try
                {
                    if(target.CountOfUnits==0)
                    {
                        if(target.PlayerOwner!=oldOwner)target.PlayerOwner=oldOwner;
                        if(target.IsAIControlled!=oldAI)target.SetControlledByAI(oldAI,false);
                    }
                    else if(Authority() && target.PlayerOwner==player && target.IsAIControlled)
                        target.SetControlledByAI(false,false);
                }
                finally
                {
                    if(Authority())
                    {
                        orders.ClearSelectedFormations();
                        foreach(var f in selected)if(orders.IsFormationSelectable(f))orders.SelectFormation(f);
                    }
                }
            }
        }
    }
}
