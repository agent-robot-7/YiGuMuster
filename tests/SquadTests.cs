using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;
using YiGuMuster;

internal static partial class Scenarios
{
    // Actual Bannerlord identities, but detached from the native renderer.
    private sealed class SquadMock:ISquadField
    {
        internal readonly Dictionary<Agent,int> At=new Dictionary<Agent,int>();
        internal readonly HashSet<Agent> Busy=new HashSet<Agent>();
        internal readonly HashSet<int> Locked=new HashSet<int>();
        internal int Calls,Limit=Int32.MaxValue;
        internal Agent Add(int slot)
        {
            var a=BattleObject<Agent>();
            At.Add(a,slot);
            return a;
        }
        public int Slot(Agent a){int n;return At.TryGetValue(a,out n)?n:-1;}
        public int Count(int n){return At.Values.Count(v=>v==n);}
        public bool Empty(int n){return n>=0 && n<8 && Count(n)==0 && !Locked.Contains(n);}
        public bool Manual(int n){return n>=0 && n<8 && Count(n)>0 && !Locked.Contains(n);}
        public bool Movable(Agent a,Person p){return Manual(Slot(a)) && !Busy.Contains(a);}
        public bool Transfer(int target,Dictionary<Agent,Person> wanted)
        {
            Calls++;
            foreach(var a in wanted.Keys.Take(Limit)) At[a]=target;
            return Limit>=wanted.Count;
        }
    }

    private static Person SquadPick(int no)
    {
        return new Person{No=no,Name="王"+no,Kind="inf",Squad=true};
    }
    private static class SquadKeys
    {
        internal static readonly HashSet<InputKey> Held=new HashSet<InputKey>();
        internal static InputKey Pressed;
        private static bool SquadPress(InputKey __0,ref bool __result){__result=__0==Pressed;return false;}
        private static bool SquadHold(InputKey __0,ref bool __result){__result=Held.Contains(__0);return false;}
    }
    private static void CheckSquad()
    {
        var teamData=BattleObject<Team>();
        var regular=new TaleWorlds.Library.MBList<Formation>();
        var all=new TaleWorlds.Library.MBList<Formation>();
        BattleSet(teamData,"<FormationsIncludingEmpty>k__BackingField",regular);
        BattleSet(teamData,"<FormationsIncludingSpecialAndEmpty>k__BackingField",all);
        Check(NativeSquadField.NativeAt(teamData,0)==null,"skip incomplete native formation list");
        for(int i=0;i<8;i++)
        {
            var formation=BattleObject<Formation>();
            BattleSet(formation,"Team",teamData);BattleSet(formation,"Index",i);
            regular.Add(formation);all.Add(formation);
        }
        var extension=BattleObject<Formation>();
        BattleSet(extension,"Team",teamData);BattleSet(extension,"Index",4);
        all.Add(extension);
        Check(NativeSquadField.NativeAt(teamData,4)==regular[4] &&
            NativeSquadField.NativeAt(teamData,extension.Index)!=extension &&
            NativeSquadField.NativeAt(teamData,8)==null,"reject same-index off-bar formation by reference");
        all[4]=extension;
        Check(NativeSquadField.NativeAt(teamData,4)==null,"reject rewritten native formation slot");
        var field=new SquadMock();
        var team=new MusterSquad();
        bool ok;
        Check(MusterSquad.Slots==8 && team.Gather(field,out ok).Contains("没有") && !ok,"no selected volunteers");
        var ordinary=field.Add(0);
        var other=field.Add(1);
        var fifth=field.Add(4);
        var busy=field.Add(1);
        var extra=field.Add(8);
        var a=field.Add(0);
        var b=field.Add(1);
        var p=SquadPick(1);
        var q=SquadPick(2);
        var wounded=field.Add(0);
        var promoted=field.Add(0);
        var stored=field.Add(0);
        team.Register(a,p);team.Register(a,p);team.Register(b,q);
        team.Register(busy,SquadPick(3));team.Register(extra,SquadPick(4));
        team.Register(ordinary,new Person{No=5});
        team.Register(wounded,new Person{No=6,Wounded=true,Squad=true});
        team.Register(promoted,new Person{No=7,Exit=Commission.Granted,Squad=true});
        team.Register(stored,new Person{No=8,Post="city",Squad=true});
        field.Busy.Add(busy);
        string text=team.Gather(field,out ok);
        Check(ok && text.Contains("第 6 队") && text.Contains("2 人") && field.Count(5)==2,"prefer first free slot 5 through 8");
        Check(field.Slot(a)==5 && field.Slot(b)==5 && field.Slot(ordinary)==0 && field.Slot(other)==1 &&
            field.Slot(fifth)==4 && field.Slot(busy)==1 && field.Slot(extra)==8,"only selected available soldiers from regular formations");
        Check(field.Slot(wounded)==0 && field.Slot(promoted)==0 && field.Slot(stored)==0,"never move wounded, promoted or stationed soldiers");
        team.Gather(field,out ok);
        Check(field.Calls==1,"no duplicate order");
        var later=field.Add(0);
        team.Register(later,SquadPick(9));
        Check(field.Slot(later)==0,"reinforcements wait for an explicit command");
        field.Locked.Add(5);
        Check(team.Gather(field,out ok).Contains("委托") && !ok && field.Calls==1,"AI control respected");
        field.Locked.Clear();
        var foreign=field.Add(5);
        Check(team.Gather(field,out ok).Contains("混编") && !ok && field.Calls==1,"do not refill a mixed formation");
        field.At.Remove(foreign);
        field.At[a]=0;
        field.Busy.Clear();
        team.Gather(field,out ok);
        Check(ok && field.Slot(a)==0 && field.Slot(busy)==5 && field.Slot(later)==5 && field.Count(5)==3,
            "refill the same formation while respecting manual transfers");
        team.Forget(later);field.At.Remove(later);
        team.Forget(b);field.At.Remove(b);
        team.Forget(busy);field.At.Remove(busy);
        var second=field.Add(1);team.Register(second,SquadPick(10));
        field.Locked.Add(5);
        team.Gather(field,out ok);
        Check(ok && field.Slot(second)==6,"replace vanished target without touching a locked slot");
        team.Reset();
        team.Gather(field,out ok);
        Check(!ok && field.Calls==3,"scene reset removes bindings");
        field=new SquadMock();
        for(int n=0;n<8;n++)field.Add(n);
        a=field.Add(1);b=field.Add(1);
        team.Register(a,p);team.Register(b,q);
        Check(team.Gather(field,out ok).Contains("没有可用空位") && !ok && field.Calls==0,"all eight slots occupied");
        field.At.Remove(field.At.Keys.Single(k=>field.Slot(k)==2));
        field.Limit=1;
        text=team.Gather(field,out ok);
        Check(!ok && text.Contains("1/2") && field.Count(2)==1,"partial transfer reports actual amount");
        field.Limit=Int32.MaxValue;
        team.Gather(field,out ok);
        Check(ok && field.Count(2)==2 && field.Calls==2,"partial transfer retry takes only missing agents");

        var book=new Book(3);
        book.Active["inf"]=new List<Person>{new Person{No=3,Kind="inf"},q,p};
        var ledger=new BattleLedger(book,9);
        Check(ledger.Bind(a,"inf")==p && ledger.Bind(b,"inf")==q && ledger.Bind(a,"inf")==p,
            "squad priority shares the ledger identity with names and kills");
        ledger.Lost(a,"inf",true);ledger.BeginMission();
        Check(ledger.Bind(new object(),"inf")==q,"re-entry does not bind a casualty");

        const string id="yigu.muster.test.squad";
        var h=new Harmony(id);
        try
        {
            var squadHeld=SquadKeys.Held;
            h.Patch(AccessTools.Method(typeof(Input),"IsKeyPressed"),prefix:new HarmonyMethod(typeof(SquadKeys),"SquadPress"));
            h.Patch(AccessTools.Method(typeof(Input),"IsKeyDown"),prefix:new HarmonyMethod(typeof(SquadKeys),"SquadHold"));
            SquadKeys.Pressed=InputKey.B;
            Check(!MusterSquad.Pressed(),"bare B not consumed");
            foreach(var ctrl in new[]{InputKey.LeftControl,InputKey.RightControl})
            {
                squadHeld.Clear();squadHeld.Add(ctrl);SquadKeys.Pressed=InputKey.B;
                Check(MusterSquad.Pressed(),"Ctrl+B");
                foreach(var mod in new[]{InputKey.LeftAlt,InputKey.RightAlt,InputKey.LeftShift,InputKey.RightShift})
                {
                    squadHeld.Add(mod);Check(!MusterSquad.Pressed(),"extra modifier ignored");squadHeld.Remove(mod);
                }
                foreach(var key in new[]{InputKey.M,InputKey.N,InputKey.Invalid})
                {
                    SquadKeys.Pressed=key;Check(!MusterSquad.Pressed(),"Ctrl+M/N and hold ignored");
                }
            }
        }
        finally { SquadKeys.Held.Clear();h.UnpatchAll(id); }
        Console.WriteLine("PASS: Ctrl+B and simulated selection, native slot priority, reinforcements, partial transfer, re-entry.");
    }
}
